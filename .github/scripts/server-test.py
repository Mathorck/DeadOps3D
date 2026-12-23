"""Checks a running server: the players see each other by UDP, TCP and WebSocket, the kills are counted, and the launcher finds the game."""
import base64
import os
import socket
import struct
import time

HOST, GAME_PORT, DISCOVERY_PORT, VERSION = "127.0.0.1", 3855, 3856, 6

# The movements, as in MovementFormat.cs. Little endian, without any space between the fields
STATE = struct.Struct("<hhhHhBHB")  # x, y, z in millimetres, yaw, pitch, animation, frame, feet
MOVE = struct.Struct("<iB")  # sequence, 1 if the snapshots arrive by UDP. The state comes after it
SEQUENCE = struct.Struct("<i")
ID = struct.Struct("<H")
MAX_SNAPSHOT_SIZE = 1200


def read_snapshot(data: bytes) -> dict[int, tuple]:
    """States of the players, by number"""
    entry = ID.size + STATE.size
    assert SEQUENCE.size <= len(data) <= MAX_SNAPSHOT_SIZE and (len(data) - SEQUENCE.size) % entry == 0, data
    return {ID.unpack_from(data, i)[0]: STATE.unpack_from(data, i + ID.size) for i in range(SEQUENCE.size, len(data), entry)}


class Player:
    """A player with only TCP, like a PC whose firewall blocks UDP"""

    def __init__(self, name: str, x: float):
        self.name, self.x, self.seq, self.data = name, x, 0, b""
        self.tcp = socket.create_connection((HOST, GAME_PORT), 5)
        self.open()
        self.send(f"J,{name},1")
        _, player_id, token = self.wait("W,").split(",")
        self.id, self.token = int(player_id), struct.pack("<Q", int(token, 16))

    def open(self):
        self.tcp.sendall(f"DEADOPS|{VERSION}\n".encode())

    def send(self, message: str):
        self.tcp.sendall(message.encode() + b"\n")

    def send_move(self, move: bytes):
        self.send("S," + base64.b64encode(move).decode())

    def next(self) -> str | bytes:
        """Text of an event, or bytes of a snapshot"""
        while b"\n" not in self.data:
            received = self.tcp.recv(65536)
            assert received, f"{self.name} was disconnected"
            self.data += received
        line, self.data = self.data.split(b"\n", 1)
        return base64.b64decode(line[2:], validate=True) if line.startswith(b"S,") else line.decode()

    def wait(self, start: str, contains: str = "") -> str:
        """Reads until this message. Everything else is skipped"""
        end = time.time() + 5
        while time.time() < end:
            message = self.next()
            if isinstance(message, str) and message.startswith(start) and contains in message:
                return message
        raise AssertionError(f"{self.name} did not receive {start} {contains}")

    def wait_snapshot(self) -> dict[int, tuple]:
        while not isinstance(message := self.next(), bytes):
            pass
        return read_snapshot(message)

    def wait_state(self, other: "Player"):
        """Reads until this player is seen where it is"""
        end = time.time() + 5
        while time.time() < end:
            if self.wait_snapshot().get(other.id) == other.state():
                return
        raise AssertionError(f"{self.name} did not see {other.name} move")

    def state(self) -> tuple:
        return round(self.x * 1000), 400, 25000, 49152, -1000, 2, 65535, 255

    def next_move(self, hears: int = 0) -> bytes:
        self.seq += 1
        return MOVE.pack(self.seq, hears) + STATE.pack(*self.state())

    def move(self, x: float):
        self.x = x
        self.send_move(self.next_move())


class UdpPlayer(Player):
    """A normal PC: the states use UDP"""

    def __init__(self, name: str, x: float):
        super().__init__(name, x)
        self.udp = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        self.udp.settimeout(3)
        self.udp.connect((HOST, GAME_PORT))

    def move(self, x: float):
        self.x = x
        self.udp.send(self.token + self.next_move(1))

    def wait_datagram(self, other: Player):
        end = time.time() + 3
        while time.time() < end:
            if read_snapshot(self.udp.recv(2048)).get(other.id) == other.state():
                return
            self.move(self.x)  # the server stops UDP one second after the last datagram
        raise AssertionError(f"{self.name} did not see {other.name} move by UDP")


class WebPlayer(Player):
    """A browser: one WebSocket message instead of one line, text for an event and binary for a movement"""

    def open(self):
        self.http(VERSION)

    def http(self, version: int):
        key = base64.b64encode(os.urandom(16)).decode()
        self.tcp.sendall(f"GET /?v={version} HTTP/1.1\r\nHost: {HOST}\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n"
                         f"Sec-WebSocket-Version: 13\r\nSec-WebSocket-Key: {key}\r\n\r\n".encode())
        answer = b""
        while not answer.endswith(b"\r\n\r\n"):
            answer += self.tcp.recv(1)
        assert b" 101 " in answer, answer

    def send(self, message: str):
        self.send_message(0x81, message.encode())

    def send_move(self, move: bytes):
        self.send_message(0x82, move)

    def send_message(self, kind: int, data: bytes):
        size = bytes([0x80 | len(data)]) if len(data) < 126 else bytes([0x80 | 126]) + struct.pack(">H", len(data))
        self.tcp.sendall(bytes([kind]) + size + bytes(4) + data)  # the mask is 0

    def read(self, size: int) -> bytes:
        while len(self.data) < size:
            received = self.tcp.recv(65536)
            assert received, f"{self.name} was disconnected"
            self.data += received
        result, self.data = self.data[:size], self.data[size:]
        return result

    def next(self) -> str | bytes:
        kind, size = self.read(2)
        if size == 126:
            size = struct.unpack(">H", self.read(2))[0]
        data = self.read(size)
        assert kind in (0x81, 0x82), kind
        return data if kind == 0x82 else data.decode()


def check_closed(first: bytes):
    """The server must close this connection, and go on"""
    with socket.create_connection((HOST, GAME_PORT), 5) as other:
        other.sendall(first)
        try:
            while data := other.recv(65536):
                assert b" 101 " not in data, "Accepted"
        except ConnectionResetError:
            pass


# Everybody knows everybody
lea, noah, zoe = UdpPlayer("lea", 1), Player("noah", 2), WebPlayer("zoe", 3)
lea.wait("P,", ",noah,1,0,0")
lea.wait("P,", ",zoe,1,0,0")
noah.wait("P,", ",lea,1,0,0")
known = {zoe.wait("P,").split(",", 2)[2] for _ in range(2)}  # in any order
assert known == {"lea,1,0,0", "noah,1,0,0"}, known

# Movements, by the three ways
lea.move(1.5)
noah.move(2.5)
zoe.move(3.5)
lea.wait_datagram(noah)
lea.wait_datagram(zoe)
noah.wait_state(lea)
noah.wait_state(zoe)
zoe.wait_state(lea)
zoe.wait_state(noah)

# An old or false state changes nothing, and nobody can move another player
false = STATE.pack(9250, 400, 25000, 0, 0, 2, 1, 0)
lea.udp.send(lea.token + MOVE.pack(1, 1) + false)
lea.udp.send(lea.token + MOVE.pack(-1, 1) + false)
lea.udp.send(struct.pack("<Q", noah.id) + MOVE.pack(99, 1) + false)
lea.udp.send(lea.token + MOVE.pack(99, 1) + false[:-1])
lea.udp.send(lea.token + MOVE.pack(99, 1) + false + b"\0")
for animation in 17, 255:
    lea.udp.send(lea.token + MOVE.pack(99, 1) + STATE.pack(9250, 400, 25000, 0, 0, animation, 1, 0))
time.sleep(0.2)
for _ in range(20):
    assert noah.wait_snapshot()[lea.id] == lea.state(), "An old or false state was accepted"

# Once UDP works, TCP only carries the events. It takes over when UDP stops
lea.move(1.5)
lea.tcp.settimeout(0.3)
try:
    for _ in range(100):
        lea.next()
    raise AssertionError("The snapshots still use TCP")
except TimeoutError:
    pass
lea.tcp.settimeout(5)
lea.wait_snapshot()

# Shots and kills
zoe.send("F,3.5,0.4,25,0,0,1")
noah.wait(f"F,{zoe.id},3.5,0.4,25,0,0,1")
lea.wait(f"F,{zoe.id},3.5,0.4,25,0,0,1")
noah.send(f"K,{zoe.id}")
for player in lea, noah, zoe:
    player.wait(f"K,{zoe.id},{noah.id},1,1")
noah.send(f"K,{noah.id}")  # not a kill
noah.send("K,999")  # nobody
lea.send(f"K,{zoe.id}")
for player in lea, noah, zoe:
    assert player.wait("K,") == f"K,{zoe.id},{lea.id},2,1", "Wrong score"

# The server goes on after anything
noah.send("S,nan,,;\x01")
noah.send("S,AAAA")
noah.send_move(os.urandom(500))
zoe.send_move(b"")
zoe.send_move(os.urandom(500))
noah.send("F,1,2")
noah.send("")
lea.udp.send(os.urandom(1000))
check_closed(b"garbage\n")
check_closed(b"DEADOPS|5\n")
check_closed(b"GET /?v=5 HTTP/1.1\r\nSec-WebSocket-Key: a\r\n\r\n")
check_closed(f"DEADOPS|{VERSION}\n".encode() + b"x" * 100_000)
rude = socket.create_connection((HOST, GAME_PORT), 5)
rude.sendall(f"DEADOPS|{VERSION}\nJ,rude,0\n".encode())
lea.wait("P,", ",rude,0,0,0")
rude.setsockopt(socket.SOL_SOCKET, socket.SO_LINGER, struct.pack("ii", 1, 0))  # leaves without a word
rude.close()
lea.wait("L,")

# A newcomer receives the scores, and a player who leaves disappears
tom = Player("tom", 4)
tom.wait("P,", f"{zoe.id},zoe,1,2,0")
noah.tcp.close()
tom.wait(f"L,{noah.id}")
zoe.wait(f"L,{noah.id}")

launcher = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
launcher.settimeout(3)
launcher.sendto(f"DEADOPS?|{VERSION}".encode(), (HOST, DISCOVERY_PORT))
reply = launcher.recv(500).decode()
assert reply.endswith("|3855|3|Salle B12"), reply
print("The server works:", reply)
