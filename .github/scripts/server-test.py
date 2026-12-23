"""Checks a running server: two players must see each other, and the launcher must find the game."""
import socket
import time

HOST, GAME_PORT, DISCOVERY_PORT = "127.0.0.1", 3855, 3856


def join(name: str, x: int) -> socket.socket:
    player = socket.create_connection((HOST, GAME_PORT), 5)
    player.settimeout(3)
    player.sendall(f"DEADOPS\n{x},0.4,25,0,0,1,{name},0,2,0,1,0\n".encode())
    return player


lea, noah = join("lea", 1), join("noah", 2)
time.sleep(1)
assert b"noah" in lea.recv(65536) and b"lea" in noah.recv(65536), "The players do not see each other"

launcher = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
launcher.settimeout(3)
launcher.sendto(b"DEADOPS?|4", (HOST, DISCOVERY_PORT))
reply = launcher.recv(500).decode()
assert reply.endswith("|3855|2|Salle B12"), reply
print("The server works:", reply)
