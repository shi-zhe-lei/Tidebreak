# Tidebreak Unity project

[中文](README.md) · [Home](../../README.en.md) · [Build](../../Tools/README.en.md) · [Tests](Tests/README.en.md)

Open [Regatta.unity](Regatta.unity). The scene stores one `Regatta` root and a camera. Press Play to build the selected coast, boats, water, audio and instruments at runtime.

## From input to the finish line

1. [Helm](Runtime/Interface/Helm.cs) maps mouse, touch, controller and keyboard input to steering, throttle, brake, boost and jump. [Regatta](Runtime/Regatta.cs) coordinates play. [Commands](Runtime/Commands.cs) handles navigation and settings.
2. [Course](Runtime/Core/Course.cs) resamples a closed spline by distance. Rules use distance along the course, lateral offset and height above the water. [Race](Runtime/Core/Race.cs) runs at 120 Hz and resolves gates, collisions, drafting, crew links and places.
3. [RegattaRun](Runtime/Core/RegattaRun.cs) buffers jump presses across display frames and owns the countdown and feedback. It uses the simulation clock for results. Cup points post once per venue. [Replay](Runtime/Core/Replay.cs) stores the fastest local time trial.
4. [Art](Runtime/Art) maps course positions into the 3D world. Reflections, spray, boats and coastlines manage their own rendering resources. [Resources](Resources) contains shaders, a bilingual glyph atlas and audio clips.
5. [Interface](Runtime/Interface) draws the menus and instruments and handles hit testing. Settings persist locally. F3 measures rendered frames independently of the simulation clock. Opening a menu pauses solo races. Online heats keep running.

## Finish replay

[FinishReplay](Runtime/Core/FinishReplay.cs) keeps recent poses for the whole field in a fixed-size circular buffer. Solo races and hosts sample at 60 Hz. Guests record snapshots with the host's tick numbers. The buffer seals at the local crossing. Playback interpolates independent boats. Seeking and changing the camera never change the official results or send additional messages.

## Craft and coasts

[Airframe](Runtime/Art/Airframe.cs) builds the hull from curved sections with a [cockpit](Runtime/Art/Cockpit.cs), [wings](Runtime/Art/Wing.cs), [water intakes and keel](Runtime/Art/Keel.cs) and [waterjets](Runtime/Art/JetDrive.cs). The local [FlightRig](Runtime/Art/FlightRig.cs) caches shells by livery. Time and race inputs drive the impellers, pilot, instruments and trim surfaces. Cockpit view hides the pilot's head. Opponents and ghosts use the same sections with fewer details and moving parts. Cosmetic choices do not affect collision tests.

[Atlas](Runtime/Interface/Atlas.cs) draws real course splines, distances and mark counts. Courses 1–3 form the Classic Cup and 4–6 form the Voyage Cup. A cup cycles through its group starting at the selected stop. Each long course has named sectors and a dedicated soundtrack. [Port](Runtime/Art/Port.cs), [Gorge](Runtime/Art/Gorge.cs) and [City](Runtime/Art/City.cs) build the scenery. [Transit](Runtime/Art/Transit.cs) moves vehicles along routes. Static scenery uses spatial batches. Changing course releases the previous coast's meshes and materials.

## Six Seconds

[Story](Runtime/Core/Story.cs) defines a yellow-sail passage on each classic course. Release throttle and boost close to the water for about a second. [Radio](Runtime/Radio.cs) lowers the ambience to reveal a sound. A transcript at the pier also lets the story continue when you miss the cue. The ending saves relative tap times in milliseconds. It never accesses a microphone.

## Local multiplayer

- [Connection](Runtime/Connection.cs) coordinates rooms, invitations and rematches. After the native host selects an adapter, [Harbour](Runtime/Net/Harbour.cs) serves an allowlist of Web files and `/sync`.
- Guests report the number of courses they support. A legacy guest without that field can race on the first three courses. New venues return a version message before assigning a seat. Snapshot bounds follow the actual lap length, lap count and number of marks. Include the second lap and finish in long-course tests.
- [Room](Runtime/Net/Room.cs) processes input on Unity's main thread. Heat and packet sequence numbers filter stale input. Jump events have their own sequence. Only the host determines finish times, ranking and crew links.
- [Follower](Runtime/Net/Follower.cs) receives snapshots. A sustained disconnection returns the crew to the lobby. LAN events never overwrite solo records.
- When changing the wire format, update `Wire.Version` and the host and client tests, then rebuild desktop and Web players. Use a trusted shared IPv4 subnet.

## Extending the game

Define course length, encounters and rules in [Core](Runtime/Core) and [tests](Tests/README.en.md) before changing [Raceway](Runtime/Art/Raceway.cs) and [Coast](Runtime/Art/Coast.cs). Run [letters.py](../../Tools/letters.py) after adding new Chinese glyphs. Commit generated assets together with their `.meta` files.
