# Tidebreak Unity project

[中文](README.md) · [Home](../../README.en.md) · [Build](../../Tools/README.en.md) · [Tests](Tests/README.en.md)

Open [Regatta.unity](Regatta.unity). The scene stores one `Regatta` root and a camera. Press Play to build the selected coast, boats, water, audio and instruments at runtime.

## From input to the finish line

1. [Helm](Runtime/Interface/Helm.cs) maps mouse, touch, controller and keyboard input to steering, throttle, brake, boost and jump. [Regatta](Runtime/Regatta.cs) coordinates play. [Commands](Runtime/Commands.cs) handles navigation and settings.
2. [Course](Runtime/Core/Course.cs) resamples a closed spline by distance. Rules use distance along the course, lateral offset and height above the water. [Race](Runtime/Core/Race.cs) runs at 120 Hz and resolves gates, collisions, drafting, crew links and places.
3. [RegattaRun](Runtime/Core/RegattaRun.cs) buffers jump presses across display frames and owns the countdown and feedback. It uses the simulation clock for results. Cup points post once per venue. [Replay](Runtime/Core/Replay.cs) encodes and interpolates solo recordings.
4. [Art](Runtime/Art) maps course positions into the 3D world. Reflections, spray, boats and coastlines manage their own rendering resources. [Resources](Resources) contains shaders, a bilingual glyph atlas and audio clips.
5. [Interface](Runtime/Interface) draws the menus and instruments and handles hit testing. Settings persist locally. F3 measures rendered frames independently of the simulation clock. Opening a menu pauses solo races. Online heats keep running.

## Solo ghosts

[GhostRecords](Runtime/Core/GhostRecords.cs) tracks the best time and fastest usable recording separately for each course. Time Trial keeps the existing `tb.ghost.v1.` keys. Quick Race and Tour Cup share `tb.ghost.race.v1.`. The course id completes each recording key. An additional `.time` suffix stores the exact finish. When reading legacy data, the loader tries the existing personal best if the time fits the recording. An older profile with a time but no usable recording can save a new line on the next unassisted finish while keeping a faster historical time. Hiding the ghost leaves recording enabled.

[RegattaRun](Runtime/Core/RegattaRun.cs) looks up the personal recording at race start. If it is missing or damaged, [ReferenceGhost](Runtime/Core/ReferenceGhost.cs) reads the selected course from `Resources/ReferenceGhost.bytes`. Each row holds the course id, lap length in metres, two-lap finish time and Base64 data, separated by `|`. [EditMode tests](Tests/README.en.md#solo-ghosts-in-150) pre-record the demo boats. At runtime, only the selected course is decoded. An invalid recording returns null and the race can proceed.

[Replay](Runtime/Core/Replay.cs) samples cumulative distance, lateral offset, height and steering at 10 Hz. Interpolation gives the position for a time. A binary search on cumulative distance finds the time at a given point, including on lap two. The last interval uses the exact finish. The [ghost display](Runtime/Interface/GhostHud.cs) subtracts the recorded time at the same distance from the player's elapsed time. Negative means ahead, positive means behind. [Flotilla](Runtime/Art/Flotilla.cs) controls its own [translucent material](Resources/Ghost.shader) based on the camera sightline and proximity to real boats. Ghosts stay out of the pilot array, collisions, drafting, bearings and standings. LAN races, story mode and finish replays skip ghost playback.

## Course events

[CourseChallenge](Runtime/Core/CourseChallenge.cs) defines event zones by distance along five courses. After each physics step, [Race](Runtime/Core/Race.cs) interpolates lateral position or height at crossings. Sun Run counts boosted distance, Still Ice requires a continuous glide, Pilot Lights and Rainbow check the end line, and Light Chain counts consecutive hits. [VenueArt](Runtime/Art/VenueArt.cs) uses the same zones for shore signals and water markers.

The low four bits of `Pilot.Stamps` represent lap one and the next four represent lap two. `ChallengeFill` tracks the current zone from 0 to 1. Neither value affects handling, energy or timing. Azure Keys and story mode skip events. [Preferences](Runtime/Interface/Preferences.cs) stores the best single-race count per course. An assisted run or a local opt-out at the finish leaves that record unchanged.

## Bearings

[Bearings](Runtime/Interface/Bearings.cs) takes the local boat as the origin and projects the camera's forward direction onto the horizontal plane to orient the arrows. Range is the straight-line distance between the boats in 3D. Smart mode groups markers by screen edge and prioritises the nearest boat, with a count of the others. It keeps the current marker when distances nearly match to prevent flicker. Co-op calls use cumulative progress along the course, so the two distances can differ sharply around bends.

[Sightline](Runtime/Art/Sightline.cs) groups large static triangles near the waterline as the coast is built. It rejects bounding boxes outside the sightline before testing the segment from the camera to the target against individual triangles. [Flotilla](Runtime/Art/Flotilla.cs) samples the canopy and the near side of the hull. Both points must be hidden by scenery or other hulls to count as blocked. Sampling can miss fine details and spray.

## Finish replay

[FinishReplay](Runtime/Core/FinishReplay.cs) keeps recent poses for the whole field in a fixed-size circular buffer. Solo races and hosts sample at 60 Hz. Guests record snapshots with the host's tick numbers. The buffer seals at the local crossing. Playback interpolates independent boats. Seeking and changing the camera never change the official results or send additional messages.

## Craft and coasts

[Airframe](Runtime/Art/Airframe.cs) builds the hull from curved sections with a [cockpit](Runtime/Art/Cockpit.cs), [wings](Runtime/Art/Wing.cs), [water intakes and keel](Runtime/Art/Keel.cs) and [waterjets](Runtime/Art/JetDrive.cs). The local [FlightRig](Runtime/Art/FlightRig.cs) caches shells by livery. Time and race inputs drive the impellers, pilot, instruments and trim surfaces. Cockpit view hides the pilot's head. Opponents and ghosts use the same sections with fewer details and moving parts. Cosmetic choices do not affect collision tests.

[Atlas](Runtime/Interface/Atlas.cs) draws real course splines, distances and mark counts. Courses 1–3 form the Classic Cup and 4–6 form the Voyage Cup. A cup cycles through its group starting at the selected stop. Each long course has named sectors and a dedicated soundtrack. [Port](Runtime/Art/Port.cs), [Gorge](Runtime/Art/Gorge.cs) and [City](Runtime/Art/City.cs) build the scenery. [Transit](Runtime/Art/Transit.cs) moves vehicles along routes. Static scenery uses spatial batches. Changing course releases the previous coast's meshes and materials.

## Six Seconds

[Story](Runtime/Core/Story.cs) defines a yellow-sail passage on each classic course. Release throttle and boost close to the water for about a second. [Radio](Runtime/Radio.cs) lowers the ambience to reveal a sound. A transcript at the pier also lets the story continue when you miss the cue. The ending saves relative tap times in milliseconds. It never accesses a microphone.

## Local multiplayer

- [Connection](Runtime/Connection.cs) coordinates discovery, hosting, joining and rematches. The desktop LAN menu listens on UDP port 37690 and accepts listings only from the selected IPv4 subnet. Switching adapters restarts the listener. Leaving the list closes it. Browsers join by invitation URL.
- [Discovery](Runtime/Net/Discovery.cs) broadcasts the room code, port, course, mode and seat count on the selected subnet about every 0.8 seconds. Hosts withdraw listings when a room fills, starts a race or closes. Invite-only rooms stay silent. Guests listen passively, validate the protocol and fields, and build the join URL from the packet's source address. The list groups entries by address and port, holds up to 48 rooms and drops entries after 3.2 seconds without an update.
- [Harbour](Runtime/Net/Harbour.cs) serves an allowlist of Web files and `/sync` on the selected host address using the first free TCP port from 37691 through 37700. HTTP works independently of discovery, so guests can try an invitation URL if the network blocks broadcasts.
- Guests report the number of courses they support. A legacy guest without that field can race on the first three courses. New venues return a version message before assigning a seat. Snapshot bounds follow the actual lap length, lap count and number of marks. Include the second lap and finish in long-course tests.
- [Room](Runtime/Net/Room.cs) processes input on Unity's main thread. Heat and packet sequence numbers filter stale input. Jump events have their own sequence. Only the host determines finish times, ranking and crew links.
- [Follower](Runtime/Net/Follower.cs) receives snapshots. A sustained disconnection returns the crew to the lobby. LAN events never overwrite solo records.
- The host locks the event setting at room creation. Rematches keep that setting and reset progress. The host computes stamps for every boat. Guests receive updates even with local markers hidden. Version 1.4.0 adds optional `Snapshot.challenges`, `Stamps` and `ChallengeFill` fields to protocol v3. An older host defaults to events off. Older guests ignore the new fields.
- When changing the wire format, update the host and client tests. Increment `Wire.Version` for incompatible changes, then rebuild desktop and Web players. Use a trusted shared IPv4 subnet.

## Extending the game

Define course length, encounters and rules in [Core](Runtime/Core) and [tests](Tests/README.en.md) before changing [Raceway](Runtime/Art/Raceway.cs) and [Coast](Runtime/Art/Coast.cs). Run [letters.py](../../Tools/letters.py) after adding new Chinese glyphs. Commit generated assets together with their `.meta` files.
