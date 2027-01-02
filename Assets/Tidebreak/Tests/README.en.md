# Verifying Tidebreak

[中文](README.md) · [Project](../README.en.md) · [Tools](../../../Tools/README.en.md)

Run both suites in Unity Test Runner. See [build instructions](../../../Tools/README.en.md) for command-line examples.

- [EditMode](EditMode) exercises all six courses, clocks, frame-rate independence, gate and barrier crossings, crew timing, story taps, cup points, ghost encoding and finish replays. Scrubbing preserves standings, and recordings end when the local boat crosses the line. Room checks cover seats, deduplicated jumps, stale packets, timeouts, snapshots and listener disposal.
- [Bearing checks](EditMode/BearingChecks.cs) cover left and right behind the player, distance units, brief obstructions, grouping and layout across screen sizes. [Sightline checks](EditMode/SightlineChecks.cs) cover walls, bridge openings and filtering of small structures.
- [Discovery checks](EditMode/DiscoveryChecks.cs) cover broadcast addresses, packet filtering, deduplication, expiry and changing room codes. They use loopback sockets to check that full, racing and closed rooms leave the list and that rooms reappear when a seat opens.
- [PlayMode](PlayMode) loads the actual scene. It exercises cameras, mouse and touch drag direction, close-ups, the cockpit, pause, graphics presets, audio channels, story progression, pausing a finish replay, camera changes and returning to the results. A graphics device is required. Batch runs use temporary game preferences. Cancelling a pending join should release its seat. With `-batchmode`, two additional loopback tests also exercise a real pointer click to join a listed course and verify the presence or absence of announcements for visible, invite-only and closed rooms.

To regenerate the [marker samples](../../../Media/Bearings.png), set `TIDEBREAK_SAMPLE_HUD` to an unused PNG path in your working directory and run EditMode tests with graphics enabled. The test draws only the instrument mesh. Unset the variable afterwards.

[Airframe checks](EditMode/AirframeChecks.cs) inspect both levels of detail, all six liveries, the canopy, movable parts and digit meshes. They cover normals, triangle area, hull bounds, intake symmetry and vertex budgets. Play Mode also scans static scenery vertices inside the racing channel on all six courses. Review the `COAST` entries in the log and check visibility at racing speed.

## Verification for 1.13.0

### Revision 7 Landscape touch minimap

[Dashboard tests](EditMode/DriveScreenChecks.cs) draw all six courses in both languages on narrow phone, left and right cutout, and tablet layouts. They check clearance from the position, steering keys and FPS panel, then verify steering and guide placement for a high drag. [Bearing tests](EditMode/BearingChecks.cs) check that all five rival tags clear the map and FPS panel. On a device, corner in all three layouts and hold the position to check standings.

### Revision 6 Master difficulty

[Race tests](EditMode/TeamRaceChecks.cs) hold the human on the brake and compare field means and fastest times for five Expert and five Master boats over two laps of each course. The Master mean must improve by at least 3% per course and the fastest Master must beat the fastest Expert. A second race replays Master inputs in a human seat and checks position, speed, height and charge at every tick. Mixed and all-bot relay pairs must synchronize.

[Room](EditMode/TeamRoomChecks.cs), [spectator](EditMode/WatchNetworkChecks.cs) and [phone profile](EditMode/MobileProfileChecks.cs) tests cover the new level, legacy field and invalid data. Check both ends of the selector, solo, cup and a full relay lobby in a built Player.

### Revision 5 checklist

- **Touch view switch**　Check the bow and orbit arrow to the left of Pause on phones and tablets. Tap it once while steering. The view should change once and the original finger should keep control of steering.

- **Race HUD**　Run two laps on Windows, macOS, Android and the web. Check speed and energy at the top center. The right-hand bar should rise to the midpoint after lap one and reach the top at the finish. Compare the ghost marker when ahead and behind, then check the yellow sail in Story. Rotate a phone both ways and check for overlap with cutouts and touch controls.
- **Spectating and replay**　Switch between boats at different speeds and distances. Check that speed, energy and progress follow the selection. Pause the final six-second replay and seek in both directions on the bottom timeline. Compare all three readings with the same moments in the race. The right-hand scale should still span the full race.

- **Camera cutouts and controls**　Repeat the [desktop capture](../../../Tools/README.en.md#build-android-arm64) at one resolution with `-tidetouch phone -tideinset left` and `-tidetouch phone -tideinset right`. Choose separate output folders. Compare with the [safe-area checks](EditMode/DriveScreenChecks.cs). Backgrounds should reach every edge while menu buttons, driving keys and touch targets move with the insets. On a phone, rotate between landscape orientations and tap near the cutout.
- **Three layouts**　Start with a new profile and one without a saved layout. In Auto Gas, drag across the left half while using brake, boost and jump on the right. Releasing the brake should restore throttle. Switch to Buttons and Slider under **Settings → Pilot → Touch Layout**. Check that old touches release and the choice survives a restart.
- **Ghosts and prior saves**　On each platform, check that new and upgraded profiles show Quick Race and Tour Cup ghosts by default. Turn them off and confirm the shared choice persists while Time Trial retains its previous preference. Launch normally on a Windows test account with prior saves. Verify that missing settings, phone backups, records and ghost runs appear under **Gary_6Stones** and existing values in both profiles stay intact. Editor and batch launches skip the import.
- **Names and substitutes**　Press **F2** or tap the LAN name, save and reopen. Check local persistence and seat swaps for players with identical names. Use the [relay tests](EditMode/TeamRoomChecks.cs) for countdown timeouts, one of two guests leaving, departures after crossing, substitute finishes and replay. Also run the [multi-process checks](#multiple-native-players).

### Earlier builds

**Touch revision**　Unity 6000.6.3f1 on Windows passed 632 EditMode and 47 PlayMode tests. The [layout checks](EditMode/TouchMenuChecks.cs) draw 19 screens for each of seven phone, tablet and narrow-window sizes. They check mesh bounds, adjacent targets, hangar selection and replay seeking. The [scene test](PlayMode/FlowChecks.cs) injects touch events to open the hangar, select a colour, start a race, then change view and pause while holding the throttle. Separate tests cover settings, crews, pairing, spectators and short taps.

Set `TIDEBREAK_TOUCH_SAMPLES` to an output directory and run EditMode with graphics enabled to save comparisons. Desktop captures and simulated touches cannot confirm physical rotation, thumb comfort or mobile browser compositing. Device checks remain for both Android landscape orientations, cutout insets, mobile browser taps and iPad split view.

**Android landscape revision**　584 EditMode tests passed on Windows. Four new layout cases cover 2400 × 1080 with cutouts on either side, 1920 × 1080 and 2048 × 1536. They check the settings circle in the rendered mesh and hits on Settings and Start Race. All 46 PlayMode tests also passed. The final APK requests `sensorLandscape` and the build log confirms Vulkan pre-rotation is disabled. The first APK failed the new orientation check and the revised one passed. Physical rotation and display output on the affected phone remain unverified.

Unity 6000.6.3f1 on Windows passed all 580 [EditMode](EditMode) and 46 [PlayMode](PlayMode) tests. Coverage includes all five Android presets, settings migration, touch safe areas, room versions, phone pairing and spectating. See [SprayImpactChecks](EditMode/SprayImpactChecks.cs) for impact coverage.

- The Windows Player on an RTX 3070 Laptop showed contact without an impact message. Both boats emitted smoke, including with reduced motion. The smoke cleared. Checks covered 63 adjustable controls in eight groups, reset across five presets and the About panel.
- The 40.6 MiB ARM64 APK passed v2 signature, alignment, manifest, IL2CPP architecture, CRC and release checks. Font atlas bytes and reference ghost data matched. The APK omits the MetalFX input shader and desktop GPU plug-ins. Shared Unity render structures still contain DLSS field names.
- Two separate Windows builds completed a race over loopback. A probe with the same protocol but another release received a version error. The matching release succeeded. Finish order and times agreed.

No Android device was connected. Launch, display cutouts, keyboard input, suspend and resume, cross-device discovery and frame rate still need device tests. No Mac hardware was available. Browser checks covered scripts and payloads without rendering on a mobile browser.

## Shadow checks

Windows, Unity 6000.6.3f1, GeForce RTX 3070 Laptop, Direct3D 12. All 545 EditMode and 46 PlayMode tests passed. The standalone player saved 72 views at 1280 × 720, including the 608 m approach to the Harbour Works bridge and the exit. Enabling distant shadows changed 136,880 pixels in the elevated view. Enabling shading in reflections changed 28,879 pixels at the east pier. Repeating a stationary frame changed zero pixels beyond the tolerance. The graphics check visited 65 controls in eight groups, cycled all five presets and confirmed reset.

[Tile and preset checks](EditMode/CoastShadowChecks.cs) cover negative addresses, offscreen stacks, near splits, hardware fallback and the two independent consumers of coast depth. [Graphics settings](EditMode/GraphicsOptionsChecks.cs) and [mobile backups](EditMode/MobileProfileChecks.cs) check saved IDs and the new overrides.

Run this on a Windows player with a graphics device. Use the same resolution, course time and camera poses for `basin`, `wide`, `loading`, `yard`, `bridge`, `tanks` and `stacks`. Compare `far-wide` with `near-only-wide` for distant receivers and `mirror-east` with `no-mirror-east` for reflections.

```powershell
.\Tidebreak.exe -batchmode -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -tidecapture "$env:TEMP\TideShadows" -tideshadows 1 -logFile "$env:TEMP\TideShadows.log"
```

[The player check](../Runtime/ShadowViews.cs) captures all six courses at fixed times, cycles the presets, requests 600 m, disables caching, isolates the mirror and checks texture release. Another 240 moving views include the bridge, bends and camera cuts. The log counts pixels with a change of more than two levels in any RGB channel for a repeated view and the two switch pairs. Look for `TIDEBREAK_SHADOW Complete`. Mac and Web visuals still need device testing.

## 1.12.1 verification results

All 529 EditMode and 46 PlayMode tests passed with Unity 6000.6.3f1 on Windows. Coverage includes orderly departures, stale joins, viewer counts, connection expiry, paired settings sync and rejecting malformed settings.

- Two final Windows players recorded identical times and order at the same simulation tick. After the host closed the room, the guest opened the replay, returned to the results and went home.
- The Windows `-tideshare` fixture received landscape and portrait JPEGs from a simulated phone. It queued quality, camera and mute changes, checked the acknowledgements and restored a full profile. Phone departure, fresh pairing and notification of a PC shutdown passed.
- The [WebKit fixture](../../../Tools/webkit_frames.py) received eight distinct WebGL JPEGs and a departure under Linux WebKitGTK 2.52.6. An empty `referrer` reproduced `Origin: null` on this engine. Keeping the default referrer with `strict-origin` passed the listener's origin checks.
- WebKitGTK with a simulated iPhone user agent loaded Unity WebGL. A separate temporary test build sent 24 different JPEGs from the menu and a six-boat race, plus a departure, to a simulated PC. That browser run preceded the switch to automatic settings. The Windows and Unity tests above covered the new pairing flow. Three Node tests covered viewport handling, encoder fallback, cancellation and departures.
- All network checks used loopback. Physical iPhone, iPad, Mac, cross-device Wi-Fi, Apple audio output, lock-screen recovery and forced termination remain unverified.

## 1.12.0 verification results

All 523 EditMode and 44 PlayMode checks passed in Unity 6000.6.3f1 on Windows. Coverage includes viewing codes, isolated listeners, rematches, solo pause, early finishers, spectator layouts and all six cameras.

- The [two-player harness](../../../Tools/watch_test.py) exercised the final Windows build in landscape on course 0 and portrait on course 2. A viewer watched a full six-seat team room through the lobby and start, switched boats and cameras, followed the leader and exited. A separate three-process run on course 4 added viewers before and after the start. The host kept all five bots and its seat.
- All 1,369 modules including the quiet zone matched an independent QR implementation in the 1440 × 900 capture. Headless Chrome on Windows loaded the WebGL player against a local fixture replaying recorded course 2 samples. The player transitioned from waiting to six boats and sent all 85 POSTs to the read-only spectator endpoint.
- Regression checks covered discovery and a two-player finish, simulated mobile solo pairing and preview. Windows, macOS Universal and WebGL built successfully. Both archives passed content and CRC checks. Mac architecture and web resources were inspected.
- Network checks used local loopback. Portrait captures used Windows. Separate Wi-Fi devices, physical phones, actual QR scanning and Mac execution remain unverified.

## 1.11.0 verification results

Windows, Unity 6000.6.3f1. All 496 EditMode and 41 PlayMode tests passed.

- [Serving](EditMode/SoloServerChecks.cs) and [phone link](EditMode/PhoneChecks.cs) tests cover transfers, pairing, expiry, disconnect, image upload and approval or rejection of individual changes. [Profile tests](EditMode/MobileProfileChecks.cs) cover three isolated slots, legacy options, invalid data and progress preservation. [Panel tests](EditMode/MobilePanelChecks.cs) cover multiple screen sizes.
- The Windows player ran `-tideshare 21` at 1440 × 900. All five downloads over loopback matched the exported SHA-256 hashes, totaling 79,081,526 bytes. An independent reference matched all 1,089 QR modules including the quiet zone. A simulated phone paired, sent a JPEG, approved quality, declined mute and disconnected. The PC resumed a six-boat race. Existing two-player LAN discovery and racing also passed on loopback.
- The waiting page recorded 253 updates in 21 seconds with zero mirror width. Before downloads, the process used about 0.156 CPU seconds over 12 seconds, about 0.08% of total capacity on this 16-thread PC, with a 637 MiB working set. This short batch run keeps scene assets in memory. GPU power, preview load and sustained resource use were not measured.
- The [Web preview test](../../../Tools/mobile_preview_test.cjs) uses a mock canvas for dimensions, size limits, concurrency, timeouts, backgrounding and stale callbacks. A separate WebGL race driver used the production capture function in headless Chromium on Windows. A simulated server paired, requested mute, verified approval and received 31 distinct 480 × 267 JPEGs before disconnect. A separate loopback replay sent all 31 to the Windows player’s service module. Dimensions and hashes matched.
- Windows, Mac and Web builds succeeded. Physical phones, Mac runtime and cross-device Wi-Fi remain untested.

## 1.10.0 verification results

Windows, Unity 6000.6.3f1, GeForce RTX 3070 Laptop GPU. All 468 EditMode and 40 PlayMode checks passed.

- [Course checks](EditMode/CourseChecks.cs) cover two landmarks per venue, shoreline coverage and overlapping waterlines. Samples verify a clear centre every 3 m and lateral clearance every 2 m at heights of 1, 4, 7 and 10 m. PlayMode found zero static vertices inside the channel with course events enabled. Batches below count scene meshes in that test. Frame draw calls vary with visibility.
- [Graphics checks](EditMode/GraphicsChecks.cs) rendered previews and verified mask lifetime with either shore foam or transmission enabled and with both off. The `-tidecards survey` run captured six chart tiles and 24 detail views. Import checks enforce a 1024 × 768 atlas to prevent resampling into a square. The Windows player captured 139 images with `-tidevista all`, including 107 positions along the courses. Assisted six-boat races finished both laps without impacts. Muted fast-forward capture logged virtual audio channel warnings. Normal-speed audio was outside the scope of this test.
- Offscreen Windows sample from 1.9.0 to the revised scenery build, 1920 × 1080, High, 100% scale, 4× MSAA, 832 px mirror, adaptive scaling off. Each run warmed up for 96 frames and sampled the opening 12 seconds with a readback every four frames. One run per version per venue, including synchronization waits. Separate GPU timings were unavailable. These samples cannot predict full-race performance, display FPS or results on Macs and phones.

| Course | Mesh batches | Two laps (s) | Mean frame (ms) | P99 (ms) |
| --- | ---: | ---: | ---: | ---: |
| Azure Keys | 69 | 78.519 | 3.209 → 2.999 | 8.342 → 7.469 |
| Ember Strait | 104 | 129.474 | 3.255 → 3.249 | 7.391 → 7.859 |
| Polar Sound | 86 | 147.213 | 3.142 → 3.185 | 7.272 → 7.970 |
| Harbour Works | 170 | 154.334 | 3.103 → 3.385 | 7.333 → 7.871 |
| Jade Falls | 213 | 216.506 | 3.152 → 3.465 | 7.576 → 9.515 |
| Neon Circuit | 267 | 275.478 | 3.132 → 3.428 | 7.476 → 7.958 |

Average frame time increased by about 0.28 to 0.31 ms on the three Voyage courses. Jade Falls had the largest P99 increase and warrants a repeat on target hardware.

## 1.9.0 verification results

All 462 EditMode and 40 PlayMode tests passed on Windows with Unity 6000.6.3f1 and a GeForce RTX 3070 Laptop GPU.

| Rebuilt course | Lap | Marks per lap | Scoring gates over two laps | Assisted time | Reference time |
| --- | ---: | ---: | ---: | ---: | ---: |
| Ember Strait | 5,348 m | 28 | 40 | 129.474 s | 152.88 s |
| Polar Sound | 6,136 m | 34 | 48 | 147.213 s | 174.73 s |

- [Course tests](EditMode/CourseChecks.cs) check cross-channel occlusion every 2 m at heights of 1, 4, 7 and 10 m, plus spacing between recharge gates, optional zones and subsequent marks. With events enabled, [scene checks](PlayMode/FlowChecks.cs) found no static scenery intrusions on any course. Ember and Polar generated 98 and 77 scenery batches respectively.
- The Windows player ran `-tidevista classic` and captured the bilingual chart, hangar, 42 course positions, results and replays. Assisted six-boat races completed both laps with every scoring gate, no impacts and eight stamps each. Reference recordings use unboosted time trials. The other four courses retained their tile pixels and reference data.
- [Record tests](EditMode/GhostRecordChecks.cs) preserve previous records while isolating new results. [Discovery](EditMode/DiscoveryChecks.cs) and [room checks](EditMode/RoomChecks.cs) reject v4 announcements, join requests and stale snapshots.
- Windows six-boat benchmarks sampled 12 seconds near the start at 1920 × 1080, High, 100% scale and 4× MSAA. Offscreen mean / P99 frame times were 3.498 / 9.031 ms on Ember and 3.247 / 7.832 ms on Polar. No separate GPU samples were available. The measurements exclude later sectors, display presentation and Mac.
- Two independent Windows players on loopback used room discovery and four bots. One Ember versus match passed. A Polar relay guest timed out during a concurrent Web build. After the build, both a fresh match and a rematch agreed on standings, times, final ticks and all three crew link counts. The initial timeout remains unexplained. No multi-machine LAN test was run.
- All three builds succeeded. Checks covered packaged reference recordings and fonts, desktop archives and offline Web payloads. Mac checks covered the cross-build, both architectures, ad hoc signatures and plug-in exports. Mac frame rates and cross-device play in a mobile browser remain untested.

## 1.8.3 verification results

Windows, Unity 6000.6.3f1 and a GeForce RTX 3070 Laptop GPU. All 448 EditMode and 40 PlayMode tests passed.

- [Temporal sizing](EditMode/MetalChecks.cs) covers both 4K orientations, 1080p, manual percentages, Auto limits and backup eligibility. At 4K on Medium Auto the reconstruction target is about 2231 × 1255. This reduces pixel count by about 66%. Frame rate improvement remains unmeasured.
- [Presentation tests](PlayMode/PresentationChecks.cs) cover four UV origin combinations and alternate SDR and HDR paths while displaying a four-colour image. Pixel reads at all four corners check coverage and orientation at 192 × 108 and 288 × 162. Offscreen targets do not verify physical HDR output.
- The Windows player exercised 61 settings and five presets. Requesting either MetalFX mode in a six-boat race used standard scaling and preserved 4× MSAA. The cross-built Mac app passed architecture, 11-export, embedded binary and ad-hoc signature checks.
- Sustained FPS, frame pacing, GPU load and image quality on Mac hardware remain unverified. Use the [comparison steps](../../../Tools/README.en.md) for Medium Auto and full-size output at the same display resolution, frame cap and course. Record F3’s `RENDER`, `AA / UPSCALE`, mean and P99 frame times.

## 1.8.2 verification results

- Windows, Unity 6000.6.3f1 and a GeForce RTX 3070 Laptop GPU. All 437 EditMode and 33 PlayMode tests passed. The Windows player exercised 61 settings across seven groups, five presets and reset.
- [Preference checks](EditMode/MetalChecks.cs) inject distinct faults, check that explicit retries only clear the selected feature and confirm per-feature reports. [Guide tests](EditMode/GraphicsChecks.cs) check the diagnostic button in Chinese landscape and English portrait layouts. They check the intent without writing to the OS clipboard.
- [Presentation tests](PlayMode/PresentationChecks.cs) reject a spatial, temporal or interpolation request, read back real colour and require a fresh serial and history reset on the next attempt. These tests use a Windows GPU to exercise the game’s fallback path.
- The final Mac app was cross-built on Windows. Checked Intel and Apple silicon slices, 11 plug-in exports, ad-hoc signatures and the embedded binary. Recovery on the affected Mac, visual quality, actual frame rate, interpolation latency and clipboard output still need hardware testing. Distribution signing and notarization are pending.

On a Mac, select spatial and temporal upscaling separately and verify each mode in F3. If either fails, open its guide, copy diagnostics, switch away and back and record the code and retry outcome. Watch for stale frames across fullscreen and resolution changes. [Fault stages](../../../Tools/MetalFX/README.en.md)

## 1.8.1 verification results

These results cover game revision `0f29636` on Windows with Unity 6000.6.3f1 and a GeForce RTX 3070 Laptop GPU.

| Check | Verified scope |
| --- | --- |
| Unity tests | All 436 Edit Mode and 30 Play Mode tests passed. [Interface tests](EditMode/MetalChecks.cs) cover parameter layout, capability checks and fallback. [Presentation tests](PlayMode/PresentationChecks.cs) use a colour marker to verify intermediate frame order and read back motion for a stationary surface and a moving hull. |
| Windows player | Completed the game flow, visited all 61 settings across seven groups, switched five presets and reset overrides. Both MetalFX requests with frame generation on the neon city course fell back to standard scaling with 4× MSAA. |
| Universal Mac player | Cross-built on Windows. Checked arm64 and x86_64, plug-in preloading, eight exports, ad-hoc signature pages and app resources. Developer signing and notarization are pending. |
| Web and packages | WebGL built successfully. Checked fonts on all three platforms, offline and LAN web payloads and both desktop archives. The template simulation covered six initial pixel densities and 84 resize or fullscreen events. |

**Hardware checks pending**　The colour marker verifies the game's submission order. No Mac was available to run Apple’s scaling or interpolation algorithms or assess image quality, HDR, frame rate and input latency. Hidden Windows runs produced no valid desktop screenshot. Offscreen results cannot establish displayed FPS. The web template simulation did not load the game. Mobile browsers and cross-device LAN were outside this run.

## Graphics and platform checks for 1.8.1

Use this checklist for the five presets and 61 settings. The following section retains the original 1.7.0 scope of four presets and 13 switches.

- Run the [compatibility tests](EditMode/GraphicsOptionsChecks.cs). Load a 60-entry profile from 1.8.0 and check pins for upscaling, high clouds, weather and sharpen. Frame generation should default to off. The last Display row has only FRAME GEN. Its empty space must not activate another setting. High clouds and weather should lead the Sky group.
- Run `-batchmode -tidegraphics 1` on a desktop player with graphics enabled. Look for `TIDEBREAK_GRAPHICS toggles=61 groups=7 presets=5 reset=ok`. On Windows, Web and a Mac without the plug-in, request MetalFX and check the fallback note, FG UNAVAILABLE in F3 and the saved selections after reopening settings.
- **Mac hardware checks pending.** Use a [build with the plug-in](../../../Tools/README.en.md). Record model, OS version and the `spatial`, `temporal` and `interpolation` values in `TIDEBREAK_METALFX` logs. Try spatial scaling and frame generation separately and together, then try temporal scaling. Check scale, native HUD and spray edges. Look for stale images after resizing or a camera cut. Record F3 base and submitted rates separately. Measure display rate and input delay independently.
- Try MSAA, FXAA, SMAA, TAA and SSAA with spatial scaling and frame generation and check F3’s `AA / UPSCALE` row. With spatial scaling and SSAA, verify the scene renders at 1.5 times the scaler input dimensions and downsamples to two thirds of each output dimension. Switch to temporal scaling and verify `MFX T` takes over anti-aliasing and pauses interpolation. Switch back and check the restored choices and `MFX S` combination.
- On a supported Mac, focus the window with an effective cap of at least 60 FPS. Check interpolation during races and moving replays. Pause, enter menus or switch focus and check that interpolation stops. Lower the cap below 60 or switch to FSR 1, then restore compatible settings and check both the guidance and recovery.
- Open **SETTINGS → ADVANCED**. Use `[` and `]` to visit all seven groups, up and down to move and left and right to wrap both ends of each range. Repeat with pointer and touch. Click a setting name or press **I** or **Y** on a controller to see what it does. Inside the guide, use **← →** to change the value and **↑ ↓** or **Previous / Next** to browse. Use Back to return. Verify pins and legacy saves across presets. Select **RESET ALL**, reopen the panel and check every group.
- Dynamic scale should default to off on Windows and on for Mac and Web. Fix the output size. Record GPU model, effective scale and frame time with F3. Check native HUD edges, MSAA fallback, FSR 1, STP and unsupported-mode hints against [platform support](../../../Graphics.en.md).
- Compare SSAO and simplified horizon occlusion under a bridge and beside a quay. Turn until a reflected object leaves the screen and inspect SSR and SSGI edges. Check that the probe publishes a complete six-face sweep and drops the old coast on course changes.
- [Atmosphere and probe tests](EditMode/AtmosphereChecks.cs) cover transitions, wind direction, lightning, rain vertex limits and probe orientation. On hardware, check thunderstorms, storms, reduced motion, suppressed hangar rain, cloud shadows and wind-driven ripples. The hull and water should occlude nearby drops.
- Follow the [build guide](../../../Tools/README.en.md) to compare `-tidebench 4` with a second run adding `-tidefx Wet=3,Wear=1`. Record offscreen measurements separately from physical display results.
- [Hangar photo tests](EditMode/HangarPhotoChecks.cs) check dimensions, a missing craft and PNG scanline order. Use `-tidephoto 1` for a small capture, then check orientation, glass, paint and cancellation at full size with F9.

## Advanced graphics in 1.7.0

Run the desktop player with `-batchmode -tidegraphics 1 -tidecapture <output-directory>` to toggle individual effects, cycle all four presets, restore defaults and capture a race frame. The check uses temporary settings and leaves saved preferences intact.

[Graphics option checks](EditMode/GraphicsOptionsChecks.cs) cover platform defaults, older saves, preset changes, keyboard navigation and how dynamic resolution drops and recovers. [Graphics checks](EditMode/GraphicsChecks.cs) verify shader imports and hit areas in advanced settings.

Run EditMode with graphics enabled. Set `TIDEBREAK_SAMPLE_GRAPHICS` to a full PNG output path for offscreen previews of all six courses and advanced settings. Optionally set `TIDEBREAK_SAMPLE_BOAT` to a different PNG path for [matching views of the craft, engine and duct](EditMode/BoatFinishChecks.cs). Unset the variables afterwards.

- Exercise all 13 switches in **SETTINGS → ADVANCED** using clicks and arrow keys with confirm. Change presets, check the yellow dots and saved choices, then select **USE PRESET** and verify every setting.
- On the same course, toggle water clarity, sea foam and reflections separately. Inspect the shore and water near the hull. [Airframe checks](EditMode/AirframeChecks.cs) cover distance thresholds and reuse of close-up parts.
- On each target device, compare `SCREEN`, `RENDER` and frame times in F3 and check HUD legibility as the scale changes. Measure Mac performance on Mac hardware.

## Touch controls in 1.6.5

These gestures are the original 1.6.5 controls. Select **Settings → Pilot → Touch Layout → Slider** before running the following checks.

[Gesture and layout checks](EditMode/TouchDriveChecks.cs) cover finger ownership, slider zones, steering and jump gestures. [Simulated touchscreen checks](EditMode/TouchInputChecks.cs) use an isolated input device to test simultaneous contacts, quick swipes and cancellation.

To export landscape and portrait previews in both languages, set `TIDEBREAK_SAMPLE_TOUCH` to a full PNG output path and run the [touch HUD checks](EditMode/TouchDeckChecks.cs) in EditMode with graphics enabled. Unset it afterwards.

On a multitouch device, press the top, middle and bottom of the right slider directly. Start in the middle, push up to boost, pull down to brake, return to the middle for normal throttle and release to cruise. Drag a second finger horizontally outside the slider to vary the steering angle. Swipe up mid-turn and check that each swipe triggers only one jump. Move the finger down or lift and press again before the next upward swipe.

## Spray and wakes in 1.6.4

[Path checks](EditMode/WakePathChecks.cs) cover sampling at different frame rates, pausing, banking, takeoff and replay seeks. To export [scene samples](EditMode/WakeSceneChecks.cs), set `TIDEBREAK_SAMPLE_WAKE` to a full local PNG file path and run EditMode tests with graphics enabled. Unset the variable afterwards. The requested file shows a straight run. The `.next.png`, `.turn.png` and `.night.png` variants show the next frame, a turn and two boats at night. These are offscreen editor renders. Verify the running game separately.

## Hangar numbers in 1.6.3

[Number checks](EditMode/GarageNumberChecks.cs) target all six liveries, light and dark backgrounds, small screens, 2560 × 1600 and 4K. To compare old and new digits, set `TIDEBREAK_SAMPLE_DIGITS` to a PNG output path and run EditMode tests with graphics enabled. Unset the variable afterwards. View the rendered crop at 100% to see the digits at their 2560 × 1600 display size.

## LAN menu in 1.6.2

[Menu checks](EditMode/LanMenuChecks.cs) cover the host and join choices. [Flow checks](PlayMode/FlowChecks.cs) verify back navigation and the role choice on re-entry. To export the [role selection preview](../../../Media/Lan.png), set `TIDEBREAK_SAMPLE_LAN` to the target PNG path before running the EditMode check with graphics enabled. Clear the variable afterwards.

For a manual check, select each role with the arrow keys, press Enter and go back from each page. Only the join page should list nearby rooms and accept pasted URLs. Open a full invitation URL in a browser. The first visit should prompt for a nickname. Reopen the invitation after saving a valid choice and check that it connects automatically.

## Fullscreen in 1.6.1

EditMode covers [fullscreen sizing and window restoration](EditMode/FullscreenChecks.cs) and [reflection limits when resizing at a fixed aspect ratio](EditMode/ReflectionSizeChecks.cs). Use the following check on a desktop player.

On a 1920 × 1080 desktop, resize the window to about 800 × 600. Choose **HIGH**, turn off dynamic resolution, return to the home screen and open the detailed F3 overlay. Press F11 and let the display settle. Check that `SCREEN` reads 1920 × 1080, `RENDER` stays at 100% and the ring around the help icon remains circular. Press F11 again on the same display and check that the previous window size returns.

## Team pairs in 1.6.0

- [Room tests](EditMode/TeamRoomChecks.cs) cover filling incomplete pairs, adding AI crews, routing controls after a seat swap, replacing a disconnected pilot, taking three-crew snapshots, rematches and returning to the lobby. They include an empty middle column and a swap between two human pilots. A loopback HTTP test lets a guest join, move to team B, steer, receive the standings and return to the lobby.
- [Race tests](EditMode/TeamRaceChecks.cs) check independent four-second windows for each crew and lap, rewards within a pair, qualification, tie breaking and the pace and finish of mixed and AI pairs.
- [Bearing checks](EditMode/BearingChecks.cs) use each of the six slots as the local boat and check that four closer rivals on the same edge leave the partner visible as a separate marker. Leaving B open must preserve the original slots for C.
- [Lobby checks](EditMode/CrewLobbyChecks.cs) cover all 243 valid rosters and simulate two mixed crews and an AI pair on each of the six courses. They can export the [lobby preview](../../../Media/Crews.png) and results screen. Set `TIDEBREAK_SAMPLE_CREWS` to an output path such as `Crews.png` before running the EditMode check with graphics enabled. The test also writes `Crews.results.png` alongside it. Clear the variable afterwards. These images check the interface. Joining from another device and input on hardware need separate verification.

## Solo ghosts in 1.5.0

[HUD checks](EditMode/GhostHudChecks.cs) exercise the gap in portrait and landscape, event and pause switches, the eighth pilot setting and the hidden state. Set `TIDEBREAK_SAMPLE_GHOST` to an unused PNG path and run EditMode with graphics enabled to export the [race selector sample](../../../Media/Ghost.png) over a course chart still. Unset the variable afterwards.

[Recording checks](EditMode/GhostRecordChecks.cs) use an in-memory profile to cover default settings, legacy time trials, recordings shared by Quick Race and Tour Cup, separate courses, recovery of missing or damaged recordings and the fractional last sample. Unfinished, assisted, story and LAN runs must leave solo recordings intact.

[Reference ghost checks](EditMode/ReferenceGhostChecks.cs) drive two time-trial laps on each of the six courses. The model uses full throttle, steers through gates and jumps without activating boost. Tests check completion, collisions, pace, progress across laps, encoding and loading. They also reject mismatched courses, invalid times and damaged data. [Visual checks](EditMode/GhostVisualChecks.cs) cover eligible modes, countdowns, finish, interpolation between frames, overlapping boats across the lap line, visibility in chase and bow views and the material's opacity control.

To regenerate the demo recordings, follow these steps.

1. Choose an existing temporary directory outside the repository. Set `TIDEBREAK_EXPORT_GHOST` for the editor process to the absolute path of an unused file there, such as `ReferenceGhost.bytes`. The test writes to that path.
2. Run EditMode as shown in the [build instructions](../../../Tools/README.en.md), including `ReferenceGhostChecks`. The export pass reads back the temporary file directly. Check the results and all six `REFERENCE_GHOST` log entries.
3. When the tests pass, copy the file into `Assets/Tidebreak/Resources/ReferenceGhost.bytes` in the repository, preserving the existing `.meta`. Unset the variable and run EditMode again in a fresh batch editor process to verify loading from the game resource.

The 1.5.0 check did not launch the new player or run Play Mode tests. In-race fading, controller input and on-device storage still need hardware checks. Cycle through Quick Race, Tour Cup and Time Trial to check the two independent settings and confirm that using autopilot leaves the previous recording intact.

## Course events in 1.4.0

Verification for 1.4.0 excludes game launches and Play Mode. The hardware and multi-process steps below are for follow-up checks. Results from earlier versions apply only to those builds.

- [HUD checks](EditMode/VenueHudChecks.cs) cover portrait, landscape and touch controls. To generate the [indicator sheet](../../../Media/Venues.png), set `TIDEBREAK_SAMPLE_VENUES` to an unused PNG path, run EditMode with graphics enabled, then unset the variable. It uses course chart backgrounds and sample progress.
- [Paired trials](EditMode/CourseChallengeChecks.cs) cover the [event rules](../Runtime/Core/CourseChallenge.cs) for split boosts, interrupted glides, lit-side crossings, rainbow height and consecutive lights. The same site should award another stamp on lap two, up to eight per race. Compare progress along the course, energy and finish times with identical input and events on and off.
- [Scenery checks](EditMode/VenueArtChecks.cs) inspect mesh budgets, light path height, the lit bank at Harbour Works and pad placement at Neon Circuit.
- [Room checks](EditMode/RoomChecks.cs) cover host settings, the starting course, guest progress, rematch resets and invalid snapshots.
- On hardware, check that the chart shows each course's best single-race count and that autopilot leaves it unchanged. Hide markers on a guest and verify that the host rules and other boats' progress stay intact.

## Multiple native players

These commands launch desktop players. After building, run them from the project root with fresh log directories. The script starts a loopback room and one native process per human slot. The host simulates bots. Each heat compares the roster, individual finish order and times, crew link counts and final simulation tick. Pair tests require every crew to reach the course target.

```sh
python Tools/room_test.py Builds/Windows/Tidebreak.exe --discover --course 0 --logs Builds/FindVs
python Tools/room_test.py Builds/Windows/Tidebreak.exe --discover --relay --course 5 --logs Builds/FindTeam
python Tools/room_test.py Builds/Windows/Tidebreak.exe --seats 6 --course 3 --heats 2 --logs Builds/CheckVs
python Tools/room_test.py Builds/Windows/Tidebreak.exe --seats 6 --bots 4 --relay --heats 2 --course 5 --logs Builds/CheckTeam
```

`--seats` counts all 2–6 boats. `--bots` defaults to zero and fills slots after the human pilots, leaving at least one human host. `--relay` requires 2, 4 or 6 boats. `--discover` uses UDP announcements and requires exactly two human slots. Omit it to use an invitation URL. The last command runs just two processes for two heats with one human pair and two AI pairs. Courses are numbered 0 through 5 for `--course`. For macOS, substitute `Builds/macOS/Tidebreak.app` as the first argument.

The [relay departure check](../../../Tools/relay_drop_test.py) uses two native processes, two simulated network entrants and two initial AI boats. Test a deliberate exit first and a silent connection loss with `--timeout`. Check rejection of stale commands, AI takeover in place, all six finish times and order, team links and the final tick.

```sh
python Tools/relay_drop_test.py Builds/Windows/Tidebreak.exe --logs Builds/RelayLeave
python Tools/relay_drop_test.py Builds/Windows/Tidebreak.exe --logs Builds/RelayTimeout --timeout
```

Loopback uses unicast. Check subnet broadcasts, client isolation and operating system permissions on separate devices.

## Hardware checks before distribution

Cycle through all four cameras on wide and narrow screens. Check left and right for boats approaching from behind. Enable full F3 stats and cycle through all three touch layouts to check for overlap. Switch between SMART, ALL and OFF with several boats on one side and check the count and visible boat labels. In co-op, compare the straight-line range to a teammate across a bend with the gap along the course.

1. On two desktops, choose **HOST A ROOM** and **JOIN A ROOM** respectively and select adapters on the same subnet. Check that no new listing appears during host setup. Create a visible room and check that it appears automatically, stays unique after a refresh and opens when clicked. Verify that it disappears when full, racing or closed. After an unexpected host exit, the entry should expire in about 3.2 seconds.
2. Check that an invite-only room stays off the list. Test a matching desktop build and the host's web page separately, with one guest at a time. Move the guest to C and pair up, leaving B open. Check slot labels on instruments, results and replays, plus the cyan partner marker on both maps. Rematch with the same grid, then edit crews and fill B with bots. Check standings for three crews. Disconnect a guest and verify AI control and uninterrupted crew links. Rematch with the substitute, then edit crews to free that slot. Check the host closure notice separately.
3. On HDR-capable Windows and Mac devices, toggle game HDR. Check status, white text, glints on the water and fallback to SDR. Use F3 to monitor performance.
4. On Intel and Apple silicon Macs, extract the full package and test first launch, audio, Metal rendering, local-network permission and browser joining. Cross-building and inspecting the bundle do not verify launch.
