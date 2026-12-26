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

## Six Seconds

[Story](Runtime/Core/Story.cs) defines a yellow-sail passage on each course. Release throttle and boost close to the water for about a second. [Radio](Runtime/Radio.cs) lowers the ambience to reveal a sound. A transcript at the pier also lets the story continue when you miss the cue. The ending saves relative tap times in milliseconds. It never accesses a microphone.

## Local multiplayer

- [Connection](Runtime/Connection.cs) coordinates rooms, invitations and rematches. After the native host selects an adapter, [Harbour](Runtime/Net/Harbour.cs) serves an allowlist of Web files and `/sync`.
- [Room](Runtime/Net/Room.cs) processes input on Unity's main thread. Heat and packet sequence numbers filter stale input. Jump events have their own sequence. Only the host determines finish times, ranking and crew links.
- [Follower](Runtime/Net/Follower.cs) receives snapshots. A sustained disconnection returns the crew to the lobby. LAN events never overwrite solo records.
- When changing the wire format, update `Wire.Version` and the host and client tests, then rebuild desktop and Web players. Use a trusted shared IPv4 subnet.

## Extending the game

Define course length, encounters and rules in [Core](Runtime/Core) and [tests](Tests/README.en.md) before changing [Raceway](Runtime/Art/Raceway.cs) and [Coast](Runtime/Art/Coast.cs). Run [letters.py](../../Tools/letters.py) after adding new Chinese glyphs. Commit generated assets together with their `.meta` files.
