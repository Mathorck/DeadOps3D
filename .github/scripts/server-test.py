"""Checks a running server: the players see each other by UDP, TCP and WebSocket, the kills are counted, and the launcher finds the game."""
import base64
import os
import socket
import struct
import time

HOST, GAME_PORT, DISCOVERY_PORT, VERSION = "127.0.0.1", 3855, 3856, 5


class Player:
    """A player with only TCP, like a PC whose firewall blocks UDP"""

    def __init__(self, name: str, x: float):
        self.name, self.x, self.seq, self.data = name, x, 0, b""
        self.tcp = socket.create_connection((HOST, GAME_PORT), 5)
        self.open()
        self.send(f"J,{name},1")
        _, self.id, self.token = self.wait("W,").split(",")

    def open(self):
        self.tcp.sendall(f"DEADOPS|{VERSION}\n".encode())

    def send(self, message: str):
        self.tcp.sendall(message.encode() + b"\n")

    def next(self) -> str:
        while b"\n" not in self.data:
            received = self.tcp.recv(65536)
            assert received, f"{self.name} was disconnected"
            self.data += received
        line, self.data = self.data.split(b"\n", 1)
        return line.decode()

    def wait(self, start: str, contains: str = "") -> str:
        """Reads until this message. Everything else is skipped"""
        end = time.time() + 5
        while time.time() < end:
            message = self.next()
            if message.startswith(start) and contains in message:
                return message
        raise AssertionError(f"{self.name} did not receive {start} {contains}")

    def state(self, hears: int = 0) -> str:
        self.seq += 1
        return f"S,{self.seq},{hears},{self.x},0.4,25,0,0,1,2,{self.seq},0"

    def move(self, x: float):
        self.x = x
        self.send(self.state())


class UdpPlayer(Player):
    """A normal PC: the states use UDP"""

    def __init__(self, name: str, x: float):
        super().__init__(name, x)
        self.udp = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        self.udp.settimeout(3)
        self.udp.connect((HOST, GAME_PORT))

    def move(self, x: float):
        self.x = x
        self.udp.send(f"{self.token},{self.state(1)}".encode())

    def wait_datagram(self, contains: str):
        end = time.time() + 3
        while time.time() < end:
            message = self.udp.recv(2048).decode()
            assert message.startswith("S,") and len(message) <= 1200, message
            if contains in message:
                return
            self.move(self.x)  # the server stops UDP one second after the last datagram
        raise AssertionError(f"{self.name} did not receive {contains} by UDP")


class WebPlayer(Player):
    """A browser: one WebSocket message instead of one line"""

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
        data = message.encode()
        size = bytes([0x80 | len(data)]) if len(data) < 126 else bytes([0x80 | 126]) + struct.pack(">H", len(data))
        self.tcp.sendall(b"\x81" + size + bytes(4) + data)  # the mask is 0

    def read(self, size: int) -> bytes:
        while len(self.data) < size:
            received = self.tcp.recv(65536)
            assert received, f"{self.name} was disconnected"
            self.data += received
        result, self.data = self.data[:size], self.data[size:]
        return result

    def next(self) -> str:
        _, size = self.read(2)
        if size == 126:
            size = struct.unpack(">H", self.read(2))[0]
        return self.read(size).decode()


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
zoe.wait("P,", ",lea,1,0,0")
zoe.wait("P,", ",noah,1,0,0")

# Movements, by the three ways
lea.move(1.5)
noah.move(2.5)
zoe.move(3.5)
lea.wait_datagram(f";{noah.id},2.5,")
lea.wait_datagram(f";{zoe.id},3.5,")
noah.wait("S,", f";{lea.id},1.5,")
zoe.wait("S,", f";{lea.id},1.5,")
zoe.wait("S,", f";{noah.id},2.5,")

# An old state changes nothing, and nobody can move another player
lea.udp.send(f"{lea.token},S,1,1,9.25,0.4,25,0,0,1,2,1,0".encode())
lea.udp.send(f"{noah.id},S,99,1,9.25,0.4,25,0,0,1,2,1,0".encode())
time.sleep(0.2)
for _ in range(20):
    assert ",9.25," not in noah.wait("S,"), "An old or false state was accepted"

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
lea.wait("S,")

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
noah.send("F,1,2")
noah.send("")
lea.udp.send(os.urandom(1000))
check_closed(b"garbage\n")
check_closed(b"DEADOPS|4\n")
check_closed(b"GET /?v=4 HTTP/1.1\r\nSec-WebSocket-Key: a\r\n\r\n")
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
