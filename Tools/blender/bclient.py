"""Minimal client for the Blender MCP addon socket (port 9876)."""
import json
import socket
import sys

HOST = "localhost"
PORT = 9876


def send(command, timeout=120):
    with socket.create_connection((HOST, PORT), timeout=10) as s:
        s.settimeout(timeout)
        s.sendall((json.dumps(command) + "\n").encode("utf-8"))
        chunks = []
        while True:
            try:
                data = s.recv(65536)
            except socket.timeout:
                break
            if not data:
                break
            chunks.append(data)
            try:
                json.loads(b"".join(chunks).decode("utf-8"))
                break
            except Exception:
                continue
    raw = b"".join(chunks).decode("utf-8", "replace").strip()
    try:
        return json.loads(raw)
    except Exception:
        return {"raw": raw}


def run_code(code):
    return send({"type": "execute_code", "params": {"code": code}})


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] != "-":
        code = open(sys.argv[1], encoding="utf-8").read()
    else:
        code = sys.stdin.read()
    print(json.dumps(run_code(code), indent=1, ensure_ascii=False))
