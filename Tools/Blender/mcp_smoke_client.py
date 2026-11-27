"""Read-only smoke test of the Blender MCP socket (ping + get_scene_info). Never sends code-execution commands."""
import json, socket, sys, time

def call(cmd):
    with socket.create_connection(("127.0.0.1", 9876), timeout=10) as s:
        s.sendall(json.dumps(cmd).encode())
        data = b""
        while True:
            chunk = s.recv(65536)
            if not chunk: break
            data += chunk
            try: return json.loads(data.decode())
            except ValueError: continue

for attempt in range(30):
    try:
        print("ping:", call({"type": "ping", "params": {}})); break
    except OSError:
        time.sleep(1)
else:
    print("FAIL: server not reachable"); sys.exit(1)
info = call({"type": "get_scene_info", "params": {}})
print("scene:", json.dumps(info)[:300])
