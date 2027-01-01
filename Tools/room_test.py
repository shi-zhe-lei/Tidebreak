"""Exercise native Tidebreak LAN games using independent loopback Players."""
import argparse
import os
from pathlib import Path
import plistlib
import re
import subprocess
import time

# Two laps of Gate and Air lines per CourseSpec. Booms and ramps cannot trigger a link.
MAX_LINKS = (26, 40, 48, 50, 70, 88)

INVITE = re.compile(r"TIDEBREAK_INVITE http://127\.0\.0\.1:(3769[1-9]|37700)/\?join=(\d{6}) ")
RESULT = re.compile(
    r"TIDEBREAK_NET_COMPLETE (\w+) seat=(\d+) heat=(\d+) links=(\d+) order=([\d:,\.]+) tick=(\d+) course=(\d+) bots=(\d+) teams=([\d,]*)(?=\s|$)"
)


def executable(path):
    """Resolve a local Windows Player or the executable declared by a Mac app."""
    path = path.resolve(strict=True)
    if path.suffix == ".app":
        contents = path / "Contents"
        name = plistlib.loads((contents / "Info.plist").read_bytes())["CFBundleExecutable"]
        if Path(name).name != name:
            raise ValueError("Unexpected Mac executable name")
        path = contents / "MacOS" / name
    if not path.is_file():
        raise FileNotFoundError(path)
    return path


def run_player(exe, log, args, role, address):
    """Launch a batch-only Player. Hosts in this mode always select loopback."""
    options = {}
    if os.name == "nt":
        info = subprocess.STARTUPINFO()
        info.dwFlags |= subprocess.STARTF_USESHOWWINDOW
        info.wShowWindow = subprocess.SW_HIDE
        options["startupinfo"] = info
        options["creationflags"] = subprocess.BELOW_NORMAL_PRIORITY_CLASS
    command = [str(exe), "-batchmode", "-screen-fullscreen", "0", "-screen-width", "480",
               "-screen-height", "270", "-job-worker-count", "1", "-logFile", str(log),
               "-tideseats", str(args.seats), "-tidebots", str(args.bots), "-tideheats", str(args.heats),
               "-tidespeed", "3", "-tidecourse", str(args.course if role=="-tidehost" else 0), role, address]
    return subprocess.Popen(command, cwd=exe.parent, **options)


def invitation(process, log):
    """Accept invitations only on the batch host's numeric loopback endpoint."""
    until = time.monotonic() + 45
    while time.monotonic() < until and process.poll() is None:
        if log.is_file():
            match = INVITE.search(log.read_text(encoding="utf-8", errors="replace"))
            if match:
                port, code = match.groups()
                return "127.0.0.1:" + port + "/" + code
        time.sleep(.2)
    raise RuntimeError("No loopback invitation. See " + str(log))


def check(logs, args):
    """Every heat must be reported exactly once by each seat with identical results."""
    mode = "Relay" if args.relay else "Versus"
    by_heat = [{} for _ in range(args.heats)]
    expected = set(range(args.seats))
    humans = set(range(args.seats - args.bots))
    bot_mask = (1 << args.seats) - (1 << len(humans))
    for log in logs:
        data = log.read_text(encoding="utf-8", errors="replace")
        if args.discover and log != logs[0]:
            expected_room = f"TIDEBREAK_DISCOVERED course={args.course} relay={args.relay} seats={1+args.bots} bots={args.bots}"
            if data.count(expected_room) != 1:
                raise AssertionError("Missing or incorrect room listing in " + str(log))
        results = RESULT.findall(data)
        if len(results) != args.heats or "Exception:" in data or "TIDEBREAK_NET Timed out" in data:
            raise AssertionError("Incomplete race or Player error in " + str(log))
        for index, (kind, seat, heat, links, order, tick, course, mask, groups) in enumerate(results):
            if kind != mode or int(course) != args.course or int(heat) != index + 1 or int(tick) <= 0:
                raise AssertionError("Unexpected heat in " + str(log))
            teams = tuple(map(int, groups.split(","))) if groups else ()
            if int(mask) != bot_mask or len(teams) != (args.seats // 2 if args.relay else 0):
                raise AssertionError("Room roster or team count differs")
            if (log == logs[0]) != (int(seat) == 0) or seat != results[0][1]:
                raise AssertionError("Host or guest changed seats across a rematch")
            if int(seat) not in humans or int(seat) in by_heat[index]:
                raise AssertionError("Unexpected or duplicate client seat")
            if int(links) != (teams[int(seat) // 2] if teams else 0):
                raise AssertionError("Wrong local link count")
            if teams and min(teams) < 6 + args.course * 2:
                raise AssertionError("A crew did not reach the course link goal")
            if teams and max(teams) > MAX_LINKS[args.course]:
                raise AssertionError("Too many linked gates for this course")
            pairs = [entry.split(":") for entry in order.split(",")]
            if len(pairs) != args.seats or {int(pair[0]) for pair in pairs} != expected:
                raise AssertionError("Invalid finish order in " + str(log))
            times = [float(pair[1]) for pair in pairs]
            if times != sorted(times) or min(times) <= 0:
                raise AssertionError("Invalid finish times in " + str(log))
            by_heat[index][int(seat)] = (teams, order, int(tick))
    for index, seats in enumerate(by_heat, 1):
        if set(seats) != humans or len(set(seats.values())) != 1:
            raise AssertionError(f"Clients disagree in heat {index}: {seats}")
        links, order, tick = seats[0]
        print(f"{mode} heat {index} passed on all {args.seats} seats, tick={tick}, links={links}, order={order}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path)
    parser.add_argument("--logs", type=Path, required=True)
    parser.add_argument("--seats", type=int, choices=range(2, 7), default=2)
    parser.add_argument("--bots", type=int, choices=range(6), default=0, help="AI slots included in --seats")
    parser.add_argument("--heats", type=int, choices=(1, 2), default=1)
    parser.add_argument("--course", type=int, choices=range(len(MAX_LINKS)), default=0)
    parser.add_argument("--relay", action="store_true")
    parser.add_argument("--discover", action="store_true", help="Join by listening for the host, without passing its URL")
    args = parser.parse_args()
    if args.bots >= args.seats:
        parser.error("Reserve a human seat for the host")
    if args.discover and args.seats - args.bots != 2:
        parser.error("Loopback discovery uses one receiver. Choose two human seats.")
    if args.relay and args.seats % 2:
        parser.error("Team races require 2, 4 or 6 boats including AI")
    exe = executable(args.player)
    args.logs = args.logs.resolve()
    args.logs.mkdir(parents=True, exist_ok=False)
    logs = [args.logs / f"player-{seat}.log" for seat in range(args.seats - args.bots)]
    players = []
    try:
        players.append(run_player(exe, logs[0], args, "-tidehost", "relay" if args.relay else "duel"))
        address = "discover" if args.discover else invitation(players[0], logs[0])
        for log in logs[1:]:
            players.append(run_player(exe, log, args, "-tidepeer", address))
        end = time.monotonic() + 75 + 140 * args.heats
        while any(proc.poll() is None for proc in players):
            if time.monotonic() >= end or any(proc.poll() not in (0, None) for proc in players):
                raise RuntimeError("Unexpected Player failure. See " + str(args.logs))
            time.sleep(.25)
        if any(proc.returncode != 0 for proc in players):
            raise RuntimeError("Player failed. See " + str(args.logs))
        check(logs, args)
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
