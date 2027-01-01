"""Run two local batch players and check a full team room and a read-only spectator."""
import argparse
import os
from pathlib import Path
import re
import subprocess
import time

from room_test import executable


def start(player, folder, name, course, role, width, height):
    """Never use a shell to interpret a link. Keep both players off the desktop."""
    flags = {}
    if os.name == "nt":
        info = subprocess.STARTUPINFO()
        info.dwFlags |= subprocess.STARTF_USESHOWWINDOW
        info.wShowWindow = subprocess.SW_HIDE
        flags["startupinfo"] = info
    cmd = [str(player), "-batchmode", "-screen-fullscreen", "0", "-screen-width", str(width),
           "-screen-height", str(height), "-job-worker-count", "4", "-logFile", str(folder / (name+".log")),
           "-tidecourse", str(course), "-tidecapture", str(folder / name), "-tidewatch", role]
    return subprocess.Popen(cmd, cwd=player.parent, **flags)


def get_link(host, log):
    """Only accept a numeric loopback link emitted by the batch host started for this test."""
    deadline = time.monotonic() + 35
    while host.poll() is None and time.monotonic() < deadline:
        if log.is_file():
            match = re.search(r"(?m)^TIDEBREAK_BROADCAST http://127\.0\.0\.1:(3769[1-9]|37700)/\?watch=([0-9]{6})$",
                              log.read_text("utf-8", errors="replace"))
            if match:
                return "http://127.0.0.1:" + match[1] + "/?watch=" + match[2]
        time.sleep(.15)
    raise RuntimeError(f"No batch spectator link in {log}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path)
    parser.add_argument("--logs", required=True, type=Path, help="A new directory for logs and PNGs")
    parser.add_argument("--course", type=int, choices=range(6), default=0)
    parser.add_argument("--portrait", action="store_true")
    args = parser.parse_args()
    player = executable(args.player)
    folder = args.logs.resolve()
    folder.mkdir(parents=True, exist_ok=False)
    players = []
    try:
        players.append(start(player, folder, "host", args.course, "host", 1440, 900))
        link = get_link(players[0], folder / "host.log")
        w, h = (720, 1280) if args.portrait else (1440, 900)
        players.append(start(player, folder, "viewer", args.course, link, w, h))
        for proc in players:
            if proc.wait(timeout=65):
                raise RuntimeError("Player failed. Check " + str(folder))
    finally:
        for proc in players:
            if proc.poll() is None:
                proc.terminate()
                proc.wait(timeout=10)
    for name, mark in [("host", "BROADCAST"), ("viewer", "VIEW")]:
        text = (folder / (name+".log")).read_text("utf-8", errors="replace")
        if f"TIDEBREAK_{mark} Complete" not in text or "Exception:" in text or "Shader error" in text:
            raise AssertionError(f"Incomplete {name} test in {folder}")
    for view in [f"view-{i}" for i in range(6)] + ["partner", "leader"]:
        if not (folder / "viewer" / (view+".png")).is_file():
            raise AssertionError("Missing " + view)
    print(f"Watch test passed, course {args.course}, 6 seats, 6 cameras, crew switch and leader follow.")


if __name__ == "__main__":
    main()
