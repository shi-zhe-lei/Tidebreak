# Verifying Tidebreak

[中文](README.md) · [Project](../README.en.md) · [Tools](../../../Tools/README.en.md)

Run both suites in Unity Test Runner. See [build instructions](../../../Tools/README.en.md) for command-line examples.

- [EditMode](EditMode) exercises all six courses, clocks, frame-rate independence, gate and barrier crossings, crew timing, story taps, cup points, ghost encoding and finish replays. Scrubbing preserves standings, and recordings end when the local boat crosses the line. Room checks cover seats, deduplicated jumps, stale packets, timeouts, snapshots and listener disposal.
- [Bearing checks](EditMode/BearingChecks.cs) cover left and right behind the player, distance units, brief obstructions, grouping and layout across screen sizes. [Sightline checks](EditMode/SightlineChecks.cs) cover walls, bridge openings and filtering of small structures.
- [Discovery checks](EditMode/DiscoveryChecks.cs) cover broadcast addresses, packet filtering, deduplication, expiry and changing room codes. They use loopback sockets to check that full, racing and closed rooms leave the list and that rooms reappear when a seat opens.
- [PlayMode](PlayMode) loads the actual scene. It exercises cameras, mouse and touch drag direction, close-ups, the cockpit, pause, four presets, audio channels, story progression, pausing a finish replay, camera changes and returning to the results. A graphics device is required. Batch runs use temporary game preferences. Cancelling a pending join should release its seat. With `-batchmode`, two additional loopback tests also exercise a real pointer click to join a listed course and verify the presence or absence of announcements for visible, invite-only and closed rooms.

To regenerate the [marker samples](../../../Media/Bearings.png), set `TIDEBREAK_SAMPLE_HUD` to an unused PNG path in your working directory and run EditMode tests with graphics enabled. The test draws only the instrument mesh. Unset the variable afterwards.

[Airframe checks](EditMode/AirframeChecks.cs) inspect both levels of detail, all six liveries, the canopy, movable parts and digit meshes. They cover normals, triangle area, hull bounds, intake symmetry and vertex budgets. Play Mode also scans static scenery vertices inside the racing channel on all six courses. Review the `COAST` entries in the log and check visibility at racing speed.

## Course events in 1.4.0

Verification for 1.4.0 excludes game launches and Play Mode. The hardware and multi-process steps below are for follow-up checks. Results from earlier versions apply only to those builds.

- [HUD checks](EditMode/VenueHudChecks.cs) cover portrait, landscape and touch controls. To generate the [indicator sheet](../../../Media/Venues.png), set `TIDEBREAK_SAMPLE_VENUES` to an unused PNG path, run EditMode with graphics enabled, then unset the variable. It uses course chart backgrounds and sample progress.
- [Paired trials](EditMode/CourseChallengeChecks.cs) cover the [event rules](../Runtime/Core/CourseChallenge.cs) for split boosts, interrupted glides, lit-side crossings, rainbow height and consecutive lights. The same site should award another stamp on lap two, up to eight per race. Compare progress along the course, energy and finish times with identical input and events on and off.
- [Scenery checks](EditMode/VenueArtChecks.cs) inspect mesh budgets, light path height, the lit bank at Harbour Works and pad placement at Neon Circuit.
- [Room checks](EditMode/RoomChecks.cs) cover host settings, the starting course, missing legacy fields, guest progress, rematch resets and invalid snapshots.
- On hardware, check that the chart shows each course's best single-race count and that autopilot leaves it unchanged. Hide markers on a guest and verify that the host rules and other boats' progress stay intact.

## Multiple native players

Build a desktop player. From the project root, start separate player processes over loopback and compare finish order, times, links and final simulation tick across every participant. Choose new log directories.

```sh
python Tools/room_test.py Builds/Windows/Tidebreak.exe --discover --course 0 --logs Builds/FindVs
python Tools/room_test.py Builds/Windows/Tidebreak.exe --discover --relay --course 5 --logs Builds/FindTeam
python Tools/room_test.py Builds/Windows/Tidebreak.exe --seats 6 --course 3 --heats 2 --logs Builds/CheckVs
python Tools/room_test.py Builds/Windows/Tidebreak.exe --relay --course 5 --logs Builds/CheckTeam
```

The first two commands use `--discover` to find the host through UDP announcements before joining. This option requires two players. The last two use direct invitations for a six-player rematch and a co-op race. Courses are numbered 0 through 5 for `--course`. For macOS, substitute `Builds/macOS/Tidebreak.app` as the first argument.

Loopback uses unicast. Check subnet broadcasts, client isolation and operating system permissions on separate devices.

## Hardware checks before distribution

Cycle through all four cameras on wide and narrow screens. Check left and right for boats approaching from behind. Enable full F3 stats and touch controls to check for overlap. Switch between SMART, ALL and OFF with several boats on one side and check the count and visible boat labels. In co-op, compare the straight-line range to a teammate across a bend with the gap along the course.

1. Select adapters on the same subnet on two devices. Check that a visible room appears automatically, stays unique after a refresh and opens when clicked. On another device, check that it disappears when full, racing or closed. After an unexpected host exit, the entry should expire in about 3.2 seconds.
2. Check that an invite-only room stays off the list. Join by invitation from a desktop player and a browser. Finish versus, team and rematch sessions. Check that a disconnected pilot returns the room to the lobby.
3. On HDR-capable Windows and Mac devices, toggle game HDR. Check status, white text, glints on the water and fallback to SDR. Use F3 to monitor performance.
4. On Intel and Apple silicon Macs, extract the full package and test first launch, audio, Metal rendering, local-network permission and browser joining. Cross-building and inspecting the bundle do not verify launch.
