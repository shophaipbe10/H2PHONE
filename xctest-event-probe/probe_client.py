"""Interactive single-device feasibility client; sends only user-entered commands."""
import argparse
import datetime
import http.client
import json
from pathlib import Path
import uuid


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=12016, help="Local forwarded port to device runner port 12016")
    args = parser.parse_args()
    mode, gesture, sequence = "fresh-suffix", None, -1
    point = [0.5, 0.65]
    output = Path(__file__).parent / "dist"
    output.mkdir(exist_ok=True)
    log = output / (datetime.datetime.now().strftime("probe-%Y%m%d-%H%M%S-") + uuid.uuid4().hex[:6] + ".jsonl")
    print("No phone connected yet. Requires an active XCTest runner and USB port forwarding.")
    print("Commands: caps, prepare, reset, baseline, observe, mode fresh-suffix|retained-suffix, down x y, move x y, up, quit")
    print("Run baseline first. For split requests, pause then observe after DOWN; reverse direction with another MOVE. A success reply alone is not proof.")

    def rpc(request):
        connection = http.client.HTTPConnection(args.host, args.port, timeout=5)
        try:
            connection.request("POST", "/probe", body=json.dumps(request), headers={"Content-Type": "application/json"})
            reply = connection.getresponse()
            raw = reply.read(131073)
            if reply.status != 200 or len(raw) > 131072:
                raise RuntimeError(f"Invalid/oversized response: HTTP {reply.status}")
            result = json.loads(raw)
        finally:
            connection.close()
        with log.open("a", encoding="utf-8") as file:
            file.write(json.dumps({"request": request, "response": result}) + "\n")
        print(json.dumps(result, indent=2, ensure_ascii=False))
        if "error" in result:
            raise RuntimeError(result["error"])
        return result

    try:
        while True:
            try:
                parts = input("probe> ").strip().split()
                if not parts:
                    continue
                command = parts[0]
                if command == "quit":
                    break
                if command == "mode" and len(parts) == 2:
                    if gesture or parts[1] not in ("fresh-suffix", "retained-suffix"):
                        raise ValueError("Release contact first; choose a supported mode")
                    mode = parts[1]; print(mode); continue
                if command in ("caps", "prepare", "reset", "baseline", "observe"):
                    rpc({"method": command}); continue
                if command not in ("down", "move", "up"):
                    raise ValueError("Unknown command")
                if command == "down":
                    if gesture:
                        raise ValueError("Release requested contact first")
                    gesture, sequence = uuid.uuid4().hex, -1
                elif not gesture:
                    raise ValueError("No requested contact")
                if len(parts) == 3:
                    point = [float(parts[1]), float(parts[2])]
                elif command != "up":
                    raise ValueError("Supply normalized x y")
                if not all(0 <= value <= 1 for value in point):
                    raise ValueError("Coordinates must be 0..1")
                sequence += 1
                rpc({"method": "touch", "phase": command, "gesture": gesture,
                     "sequence": sequence, "mode": mode, "x": point[0], "y": point[1]})
                if command == "up":
                    gesture = None
            except (ValueError, OSError, RuntimeError, json.JSONDecodeError) as error:
                print(f"ERROR: {error}. An uncertain synthesis requires restarting the runner; no input is replayed.")
    except (EOFError, KeyboardInterrupt):
        pass
    finally:
        if gesture:
            print("Attempting one release of requested contact; observe the physical phone.")
            try:
                rpc({"method": "touch", "phase": "up", "gesture": gesture,
                     "sequence": sequence + 1, "mode": mode, "x": point[0], "y": point[1]})
            except Exception as error:
                print(f"Release unconfirmed: {error}")
        print(f"Saved: {log}")


if __name__ == "__main__":
    main()
