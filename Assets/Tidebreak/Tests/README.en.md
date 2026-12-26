# Verifying Tidebreak

[中文](README.md) · [Project](../README.en.md) · [Tools](../../../Tools/README.en.md)

Run both suites in Unity Test Runner. See [build instructions](../../../Tools/README.en.md) for command-line examples.

- [EditMode](EditMode) exercises the three courses, clocks, frame-rate independence, gate and barrier crossings, crew timing, story taps, cup points, ghost encoding and finish replays. Scrubbing preserves standings, and recordings end when the local boat crosses the line. Room checks cover seats, deduplicated jumps, stale packets, timeouts, snapshots and listener disposal.
- [PlayMode](PlayMode) loads the actual scene. It exercises cameras, synthetic mouse input, pause, four presets, audio channels, story progression, pausing a finish replay, camera changes and returning to the results. A graphics device is required. Batch runs use temporary game preferences.

## Multiple native players

Build a desktop player. From the project root, start separate player processes over loopback and compare finish order, times, links and final simulation tick across every participant. Choose new log directories.

```sh
python Tools/room_test.py Builds/Windows/Tidebreak.exe --seats 6 --heats 2 --logs Builds/CheckVs
python Tools/room_test.py Builds/Windows/Tidebreak.exe --relay --logs Builds/CheckTeam
```

For macOS, substitute `Builds/macOS/Tidebreak.app` as the first argument. Loopback checks cover transport between host and guest. They cannot verify a physical network or operating system permissions.

## Hardware checks before distribution

1. Use two physical devices on the same subnet. Join with a native player and a browser. Finish versus, team and rematch sessions. Check that a disconnected pilot returns the room to the lobby.
2. On HDR-capable Windows and Mac devices, toggle game HDR. Check status, white text, glints on the water and fallback to SDR. Use F3 to monitor performance.
3. On Intel and Apple silicon Macs, extract the full package and test first launch, audio, Metal rendering, local-network permission and browser joining. Cross-building and inspecting the bundle do not verify launch.
