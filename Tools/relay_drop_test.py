"""Run a real loopback relay with two native Players, two HTTP entrants and two AI boats."""
import argparse
from http.client import HTTPConnection
import json
from pathlib import Path
import re
import subprocess
import time
from uuid import uuid4

import room_test


class Entrant:
    """Use the same release probe, one-time identity and physical seat as an ordinary guest."""

    def __init__(self, port, code, label):
        self.port = port
        source = Path(__file__).resolve().parents[1] / "Assets/Tidebreak/Runtime/Net/Room.cs"
        wire = source.read_text(encoding="utf-8")
        version = int(re.search(r"public const int Version=(\d+);", wire)[1])
        release = re.search(r'public const string Release="([\d.]+)";', wire)[1]
        self.command = dict(peer=uuid4().hex, version=version, release=release,
                            code=code, serial=0, heat=0, courseCount=6)
        if not self.send(probe=True).get("ready"):
            raise AssertionError("Host did not confirm the test release")
        self.seat = self.send(join=True, nickname=label)["seat"]

    def send(self, **fields):
        self.command["serial"] += 1
        body = json.dumps(dict(self.command, **fields)).encode("ascii")
        connection = HTTPConnection("127.0.0.1", self.port, timeout=6)
        try:
            connection.request("POST", "/sync", body, {"Content-Type": "text/plain"})
            response = connection.getresponse()
            if response.status != 200:
                raise AssertionError(f"Unexpected HTTP {response.status}")
            packet = json.loads(response.read(32_768))
        finally:
            connection.close()
        if "heat" in packet:
            self.command["heat"] = packet["heat"]
        return packet


def check_results(logs, frame):
    """Check both native results against the monitor's final authoritative snapshot."""
    summary = None
    for log, local in zip(logs, (0, 3)):
        text = log.read_text(encoding="utf-8", errors="replace")
        reports = room_test.RESULT.findall(text)
        if len(reports) != 1 or any(s in text for s in ("Exception:", "NET Timed out", "NET Left early")):
            raise AssertionError(f"Incomplete race or failure in {log}")
        mode, seat, heat, links, order, tick, course, bots, groups = reports[0]
        teams = [int(value) for value in groups.split(",")]
        if (mode, int(seat), heat, course, bots) != ("Relay", local, "1", "0", "48"):
            raise AssertionError("Unexpected mode, seat, heat or roster")
        if teams != frame["teamLinks"] or int(links) != teams[local // 2] or int(tick) != frame["tick"]:
            raise AssertionError("Players disagree on the final tick or team links")
        crossings = {int(i): float(t) for i, t in (entry.split(":") for entry in order.split(","))}
        if set(crossings) != set(range(6)) or any(
                p["Finish"] <= 0 or abs(crossings[p["Id"]] - p["Finish"]) > .001
                for p in frame["boats"]):
            raise AssertionError("All six boats must finish with matching times")
        if summary is not None and summary != order:
            raise AssertionError("The two Players disagree on finishing order")
        summary = order
    print("Relay completed on all six seats, including the replacement AI.", summary)


def race(players, logs, args, exe):
    players.append(room_test.run_player(exe, logs[0], args, "-tidehost", "relay"))
    address = room_test.invitation(players[0], logs[0])
    port, code = address.split(":")[1].split("/")
    quitter = Entrant(int(port), code, "Blue")
    monitor = Entrant(int(port), code, "Sun")
    if (quitter.seat, monitor.seat) != (1, 2):
        raise AssertionError("Unexpected lobby seats")
    players.append(room_test.run_player(exe, logs[1], args, "-tidepeer", address))
    deadline = time.monotonic() + 180
    left = handed_over = False
    previous = -1
    while time.monotonic() < deadline and all(p.poll() is None for p in players):
        frame = monitor.send(buttons=1)
        if frame.get("error") or frame.get("aborted") or (left and not frame["started"]):
            raise AssertionError("Relay returned to the lobby or disconnected")
        if not left:
            if frame["started"] and frame["tick"] >= 480:
                if not args.timeout and quitter.send(leave=True).get("error") != "left":
                    raise AssertionError("Departure was not acknowledged")
                left = True
            else:
                quitter.send(buttons=1)
        if frame["started"]:
            if frame["seat"] != 2 or frame["heat"] != 1 or frame["bots"] != 48 or frame["tick"] < previous:
                raise AssertionError("Seat, grid or simulation clock changed unexpectedly")
            previous = frame["tick"]
            if frame["boats"][1].get("StandIn") and not handed_over:
                expected = "expired" if args.timeout else "left"
                if not left or quitter.send(buttons=2).get("error") != expected:
                    raise AssertionError("A stale command could reclaim a replaced boat")
                handed_over = True
                print("AI took over in place at tick", previous)
            if frame["finished"]:
                if not handed_over:
                    raise AssertionError("No AI takeover")
                for player in players:
                    if player.wait(timeout=20):
                        raise AssertionError("Native Player failed")
                check_results(logs, frame)
                return
        time.sleep(.06)
    raise RuntimeError(f"No completed relay. See {args.logs}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path)
    parser.add_argument("--logs", type=Path, required=True)
    parser.add_argument("--timeout", action="store_true", help="Stop polling instead of sending a leave request")
    parser.set_defaults(seats=6, bots=2, course=0, heats=1)
    args = parser.parse_args()
    exe = room_test.executable(args.player)
    args.logs = args.logs.resolve()
    args.logs.mkdir(parents=True, exist_ok=False)
    logs = [args.logs / "host.log", args.logs / "survivor.log"]
    players = []
    try:
        race(players, logs, args, exe)
    finally:
        for proc in players:
            if proc.poll() is None:
                proc.terminate()
                try:
                    proc.wait(timeout=5)
                except subprocess.TimeoutExpired:
                    proc.kill()
                    proc.wait()


if __name__ == "__main__":
    main()
