# Tidebreak Unity project

[中文](README.md) · [Home](../../README.en.md) · [Build](../../Tools/README.en.md) · [Tests](Tests/README.en.md)

Open [Regatta.unity](Regatta.unity). The scene stores one `Regatta` root and a camera. Press Play to build the selected coast, boats, water, audio and instruments at runtime.

## Master driving

[Master](Runtime/Core/MasterPilot.cs) reads the track curvature, next feature, boat state and nearby traffic before each physics step. It sends the same steering, throttle, jump and boost inputs as a player. Seats vary their turn-in and boost reserves. [Physics](Runtime/Core/Race.cs) uses the human engine multiplier, collision rules and energy costs. [Relay](Runtime/Core/TeamRace.cs) keeps its existing partner pacing and gate timing.

The host drives every bot. [Rooms](Runtime/Net/Room.cs) and [spectator frames](Runtime/Net/WatchSnapshot.cs) keep the v6 base skill range. Master uses Expert plus an optional `master` flag. Receivers reject inconsistent pairs and changes during a heat.

## Android and LAN releases

[Touch detection](Runtime/Interface/TouchMetrics.cs) reads Android window dimensions in density-independent pixels. The [browser bridge](Runtime/MobilePreview.jslib) reports touch support and viewport size, including desktop-mode iPads. A short edge of 600 selects tablet sizing. Resizing rechecks the layout. [Menus](Runtime/Interface/TouchMenus.cs) and [driving controls](Runtime/Interface/TouchDrive.cs) share safe-area coordinates. Direct hits take priority over nearby empty space around small targets. Adjacent controls can opt into exact bounds.

[AndroidExport](Editor/AndroidExport.cs) builds an ARM64 IL2CPP Player with the mobile pipeline, landscape orientation, frame pacing and medium managed stripping. [Manifest processing](Editor/AndroidManifest.cs) adds LAN permissions. [Mobile defaults](Runtime/Art/AndroidGraphics.cs) leave the simulation clock unchanged. The two impact IDs remain reserved for old saves and are excluded from menu traversal and phone overrides.

Android revision 7 of 1.13.0 (`versionCode 10130007`) renders scenery and backgrounds across the entire display, including the camera cutout area. [Canvas2D](Runtime/Interface/Canvas2D.cs) keeps buttons, instruments and touch targets in the same safe area as the phone rotates between landscape orientations. The [touch minimap](Runtime/Interface/Instruments.cs) sits below the position in landscape. The FPS panel follows it. Bearing tags and the steering guide avoid both while steering still uses the initial touch point.

**Gary_6Stones** is the solo developer. At normal Windows startup, [LegacyPrefs](Runtime/Interface/LegacyPrefs.cs) imports missing settings, phone backups, personal records and ghost runs from the previous publisher's local profile. It leaves the source and existing new values intact. Editor and batch sessions skip migration.

[Room](Runtime/Net/Room.cs) defines `Wire.Release` for the build and LAN. Discovery, joining, spectating and phone pairing check the full release. Spectator snapshot v2 and race state carry impact direction and timing so smoke can be reconstructed at the right age.

## From input to the finish line

1. [Helm](Runtime/Interface/Helm.cs) maps mouse, touch, controller and keyboard input to steering, throttle, brake, boost and jump. [Regatta](Runtime/Regatta.cs) coordinates play. [Commands](Runtime/Commands.cs) handles navigation and settings.
2. [Course](Runtime/Core/Course.cs) resamples a closed spline by distance. Rules use distance along the course, lateral offset and height above the water. [Race](Runtime/Core/Race.cs) runs at 120 Hz and resolves gates, collisions, drafting, crew links and places.
3. [RegattaRun](Runtime/Core/RegattaRun.cs) buffers jump presses across display frames and owns the countdown and feedback. It uses the simulation clock for results. Cup points post once per venue. [Replay](Runtime/Core/Replay.cs) encodes and interpolates solo recordings.
4. [Art](Runtime/Art) maps course positions into the 3D world. Reflections, spray, boats and coastlines manage their own rendering resources. [Resources](Resources) contains shaders, a bilingual glyph atlas and audio clips.
5. [Interface](Runtime/Interface) draws the menus and instruments and handles hit testing. Settings persist locally. F3 measures rendered frames independently of the simulation clock. Opening a menu pauses solo races. Online heats keep running.

All platforms share the [race HUD](Runtime/Interface/Instruments.cs). Speed and energy sit at the top center. The right-hand bar plots cumulative distance over all laps from bottom to top. Lap boundaries, story sails and the ghost use the same scale. Spectators see the selected boat’s readings. The final six-second replay uses recorded readings at the playhead, with clip time on the bottom timeline. The LAN protocol is unchanged.

Touch defaults to **AUTO GAS**. Drag horizontally on the left half to steer and use the right thumb for brake, boost and jump. Release the brake to accelerate again. Under **Settings → Pilot → Touch Layout**, **BUTTONS** gives you steering arrows on the left and a throttle you can slide to other actions on the right.

**SLIDER** keeps the [gestures introduced in 1.6.5](Runtime/Interface/TouchDrive.cs). The top, middle and bottom of the right slider select boost, normal throttle and braking. Drag outside it to steer and swipe up to jump. Both thumbs can work together.

## Window and rendering

In 1.6.3, the large boat number at the top left of the [hangar](Runtime/Interface/Panels.cs) uses dedicated glyphs (`face 3`). The [overlay shader](Resources/Overlay.shader) reads these digits from the red channel and regular text from the alpha channel of the same atlas in a single batch. Number placement and spacing, the F3 panel, HDR and render scale are unchanged.

[DesktopWindow](Runtime/Interface/DesktopWindow.cs) handles fullscreen requests from F11, the home screen and settings. Borderless fullscreen uses the desktop pixel dimensions of the current display. The game corrects size mismatches after system shortcuts and restores the previous window size on the same display where possible. The [WebGL canvas](../../Tools/web.html) resizes automatically with a device pixel ratio cap of 1.5.

[Horizon](Runtime/Art/Horizon.cs) sizes planar reflections to the actual window. The five presets in 1.8.0 start at 70%, 87%, 100%, 115% and 125%. Manual scaling, adaptive limits, supersampling or upscaling can change the effective scale.

### Advanced graphics in 1.8.3

The [fourth tab](Runtime/Interface/AdvancedPanel.cs) organizes 63 choices (62 on Android) under Display, Light, Ocean, Spray, Craft, Sky, Lens and Scene. Up and down select an entry, left and right adjust it, and `[` or `]` changes groups. [GraphicsOptions](Runtime/Interface/GraphicsOptions.cs) keeps the 13 legacy bits from 1.7.0 and checks `GraphicsLevels` first. Zero follows the platform preset, one explicitly selects level zero and subsequent values store the selected level plus one. Append new IDs before `Effect.Count` and update limits, defaults, categories and both sets of labels together. RESET ALL clears the entire array and both legacy masks.

[CoastalShadows](Runtime/Art/CoastalShadows.cs) receives immutable meshes from Coast before the course furniture is added. Projected bounds select offscreen casters. A four-by-four ring in light space refreshes entering rows and columns on movement, and invalidates on scene, light, size or ownership changes. [The caster](Resources/ShoreShadow.shader) records the point nearest the sun. [The receiver](Shaders/CoastalShadows.hlsl) filters comparisons on the receiver plane, clamps live taps to each slice and blends the two sources once.

Effect IDs 61–64 append far shadows, caching, mirror shadows and blending. Range IDs 0–3 retain their meanings. [Mobile profiles](Runtime/Interface/MobileProfile.cs) still read M1 and only write M2 when an extended range or new override requires it. Older clients cannot import M2.

All 60 IDs from 1.8.0 stay in place. Only the menu placement of `Sky` and `Weather` changes, moving them to the Sky group. `Effect.FrameGeneration` is appended at index 60 and defaults to off. An explicit on choice stores `GraphicsLevels[60] = 2`. `Effect.Upscale` levels 6 and 7 select MetalFX spatial and temporal upscaling. They store 7 and 8 respectively in `GraphicsLevels[13]`.

In 1.8.3, [TemporalOutput](Runtime/Interface/GraphicsOptions.cs) computes reconstruction dimensions from the screen and preset. A manual MFX Output override shares `Effect.Scale` with Render Scale, so saves need no new fields. Colour, depth and motion use two thirds of the reconstruction width and height. Presentation and the HUD still fill the window. F3 reports scene and reconstruction widths separately relative to the window. [Compare presets](../../Graphics.en.md#metalfx-and-render-scale).

In 1.8.2, explicitly reselecting a MetalFX mode clears its own fault while preserving the other features’ status. Preset changes cannot trigger a retry loop. Temporal scaling and interpolation show real frames during brief gaps in depth or motion data and fall back after four consecutive misses. See the [plug-in notes](../../Tools/MetalFX/README.en.md) for stage codes.

[MetalBridge](Runtime/Art/MetalBridge.cs) loads `TideMetal` only in the standalone Mac player. It probes spatial scaling, temporal scaling and interpolation independently. Missing plug-ins and runtime failures disable unavailable features while retaining preferences. [MetalPresentation](Runtime/Art/MetalPresentation.cs) separates the HUD from the scene and alternates intermediate and rendered images in Unity’s presentation loop. Interpolation requires upscaling level 0 or 6, an effective cap of at least 60 FPS and an active race or moving replay in the focused window. F3 lists base and submitted rates separately. Testing on Mac hardware is pending.

Native HUD is on by default. Dynamic scale defaults to on for Mac and Web and is optional on Windows. `ResolutionBudget` considers the pixel budget and average frame time. It lowers the scale under sustained load and raises it gradually after four stable windows. AUTO targets 60 FPS or the active cap if lower. Manual targets include 30, 45, 60, 90, 120 and the effective frame cap. The cap bounds every target. SSAA, FSR 2, DLSS, DLAA, MetalFX upscaling and eligible frame generation suspend dynamic scaling.

The [native HUD](Runtime/Interface/InstrumentsPass.cs) draws after scene processing. HDR output uses paper white and the display gamut. MetalFX suspends dynamic scaling and draws the native HUD separately. Spatial scaling and interpolation preserve independent anti-aliasing. Both scalers take inputs at two thirds of each output dimension. Spatial scaling with SSAA renders at 1.5 times those dimensions before downsampling to the scaler input. Temporal scaling uses history, depth and motion vectors, takes over anti-aliasing and pauses interpolation while retaining preferences.

[Device selection](Runtime/Art/GraphicsSupport.cs) resolves stored preferences into effective modes. FSR 1 is a spatial upscaler. STP uses temporal data and takes over anti-aliasing. MSAA follows supported sample counts. Unavailable upscalers fall back to standard scaling. SSAO and the simplified horizon-based mode use screen depth. SSR and SSGI rely on visible samples and can miss offscreen or hidden objects. See [graphics support](../../Graphics.en.md) for platform status, driver requirements and fallbacks.

[Weather](Runtime/Art/Atmosphere.cs) cycles through four fronts per course, each holding for 32 seconds and blending into the next for 13. Wind direction and accumulated motion drive surface ripples, rain, clouds and cloud shade. Clouds use 5, 8 or 12 samples along the view ray. [Fog and shafts](Shaders/Atmosphere.hlsl) each take 2, 4 or 6 steps up to the visible surface. Shafts sample the directional shadow map when available. Lightning has a separate toggle and stays off in the hangar and with reduced motion.

[HarbourProbe](Runtime/Art/HarbourProbe.cs) captures one direction at a time and swaps cube textures only after the sixth face. It excludes the ocean and HUD, samples coarser mips for indirect light and fills the lower hemisphere with sea colour. Web and devices without cross-type texture copies use analytic sky and sea lighting. Disabling the probe releases its camera and textures.

[Close-up fittings](Runtime/Art/ServiceDetail.cs) share one cached mesh per livery. With hull detail enabled, duct frames, wing actuators and exhaust bands appear as the camera approaches and disappear as it moves away. Fine materials independently control the [hull finish](Resources/Lacquer.shader).

The [sea shader](Resources/Sea.shader) controls ripples and caustics, water clarity, sea foam and reflections independently. On desktop, water clarity, shore foam and refraction request the main camera depth texture. Refraction also requests the opaque scene colour. Crest foam alone does not request depth. Web builds approximate the shallows and boost highlights in materials to avoid a fullscreen bloom pass.

[Hangar stills](Runtime/Art/HangarPhoto.cs) freeze the current lens and visible `Lacquer` and `Glaze` meshes on the main thread. Workers build a bounding volume hierarchy, trace up to four CPU bounces and write an RGB8 PNG. The hull uses vertex colours and material IDs. Water and sky are analytic. Workers check for F9 cancellation within each sample pass.

## Solo ghosts

On every platform, new and upgraded profiles show ghosts by default in Quick Race and Tour Cup. Both share a [preference](Runtime/Interface/Preferences.cs) that remembers a later opt-out. Time Trial retains its existing independent setting.

[GhostRecords](Runtime/Core/GhostRecords.cs) tracks the best time and fastest usable recording separately for each course. Time Trial keeps the existing `tb.ghost.v1.` keys. Quick Race and Tour Cup share `tb.ghost.race.v1.`. Time and recording keys include the course ID. In 1.9.0, zero-based IDs 1 and 2 append `.r2` to isolate both records from the previous layouts. An additional `.time` suffix stores the exact finish. When reading legacy data, the loader tries the existing personal best if the time fits the recording. An older profile with a time but no usable recording can save a new line on the next unassisted finish while keeping a faster historical time. Hiding the ghost leaves recording enabled.

[RegattaRun](Runtime/Core/RegattaRun.cs) looks up the personal recording at race start. If it is missing or damaged, [ReferenceGhost](Runtime/Core/ReferenceGhost.cs) reads the selected course from `Resources/ReferenceGhost.bytes`. Each row holds the course id, lap length in metres, two-lap finish time and Base64 data, separated by `|`. [EditMode tests](Tests/README.en.md#solo-ghosts-in-150) pre-record the demo boats. At runtime, only the selected course is decoded. An invalid recording returns null and the race can proceed.

[Replay](Runtime/Core/Replay.cs) samples cumulative distance, lateral offset, height and steering at 10 Hz. Interpolation gives the position for a time. A binary search on cumulative distance finds the time at a given point, including on lap two. The last interval uses the exact finish. The [ghost display](Runtime/Interface/GhostHud.cs) subtracts the recorded time at the same distance from the player's elapsed time. Negative means ahead, positive means behind. [Flotilla](Runtime/Art/Flotilla.cs) controls its own [translucent material](Resources/Ghost.shader) based on the camera sightline and proximity to real boats. Ghosts stay out of the pilot array, collisions, drafting, bearings and standings. LAN races, story mode and finish replays skip ghost playback.

## Course events

[CourseChallenge](Runtime/Core/CourseChallenge.cs) defines event zones by distance along five courses. After each physics step, [Race](Runtime/Core/Race.cs) interpolates lateral position or height at crossings. Sun Run counts boosted distance, Still Ice requires a continuous glide, Pilot Lights and Rainbow check the end line, and Light Chain counts consecutive hits. [VenueArt](Runtime/Art/VenueArt.cs) uses the same zones for shore signals and water markers.

The low four bits of `Pilot.Stamps` represent lap one and the next four represent lap two. `ChallengeFill` tracks the current zone from 0 to 1. Neither value affects handling, energy or timing. Azure Keys and story mode skip events. [Preferences](Runtime/Interface/Preferences.cs) stores the best single-race count per course. An assisted run or a local opt-out at the finish leaves that record unchanged.

## Bearings

[Bearings](Runtime/Interface/Bearings.cs) takes the local boat as the origin and projects the camera's forward direction onto the horizontal plane to orient the arrows. Range is the straight-line distance between the boats in 3D. Smart mode groups rivals by screen edge and prioritises the nearest rival, with a count of the others. It keeps the current marker when distances nearly match to prevent flicker. Only the crew partner identified by `Race.IsAlly` gets a separate cyan marker. Co-op calls use cumulative progress along the course, so the two distances can differ sharply around bends.

[Sightline](Runtime/Art/Sightline.cs) groups large static triangles near the waterline as the coast is built. It rejects bounding boxes outside the sightline before testing the segment from the camera to the target against individual triangles. [Flotilla](Runtime/Art/Flotilla.cs) samples the canopy and the near side of the hull. Both points must be hidden by scenery or other hulls to count as blocked. Sampling can miss fine details and spray.

## Finish replay

[FinishReplay](Runtime/Core/FinishReplay.cs) keeps recent poses for the whole field in a fixed-size circular buffer. Solo races and hosts sample at 60 Hz. Guests record snapshots with the host's tick numbers. The buffer seals at the local crossing. Playback interpolates independent boats. Seeking and changing the camera never change the official results or send additional messages.

## Craft and coasts

In 1.6.4, [WakePath](Runtime/Art/WakePath.cs) records recent water contact for each boat at 48 Hz. Taking off interrupts the trail. Large replay seeks clear the path to avoid connecting distant points. Foam builds up again as playback resumes. [Wake](Runtime/Art/Wake.cs) adjusts foam to speed and immersion on each side. The [spray shader](Resources/Spray.shader) separates mist and droplets from engine glow. The remaining foam moves with the [water surface](Resources/Sea.shader) as it fades. The main menu, races and replays share this effect. The moored hangar, handling, slipstream charging and LAN rules are unchanged.

[Airframe](Runtime/Art/Airframe.cs) builds the hull from curved sections with a [cockpit](Runtime/Art/Cockpit.cs), [wings](Runtime/Art/Wing.cs), [water intakes and keel](Runtime/Art/Keel.cs) and [waterjets](Runtime/Art/JetDrive.cs). The local [FlightRig](Runtime/Art/FlightRig.cs) caches shells by livery. Time and race inputs drive the impellers, pilot, instruments and trim surfaces. Cockpit view hides the pilot's head. Opponents and ghosts use the same sections with fewer details and moving parts. Cosmetic choices do not affect collision tests.

[Atlas](Runtime/Interface/Atlas.cs) draws real course splines, distances and mark counts. Courses 1–3 form the Classic Cup and 4–6 form the Voyage Cup. A cup cycles through its group starting at the selected stop. Each long course has named sectors and a dedicated soundtrack. [Port](Runtime/Art/Port.cs), [Gorge](Runtime/Art/Gorge.cs) and [City](Runtime/Art/City.cs) build the scenery. [Transit](Runtime/Art/Transit.cs) moves vehicles along routes. Static scenery uses spatial batches. Changing course releases the previous coast's meshes and materials.

### Six waterfronts in 1.10.0

- LAN protocol v6 checks the release and course count before granting a seat. The host computes bot inputs, race timing and crew links.

[Shoreline](Runtime/Art/Shoreline.cs) extracts mean waterline segments from static geometry before mesh upload. Bounds reject dry, submerged and distant batches. Race furniture, moving craft and buoys are excluded. When shore foam or transmission is enabled, [Horizon](Runtime/Art/Horizon.cs) combines segments into a single R8 mask up to 1,536 pixels on the long edge. Changing scenes or disabling both effects releases it. Segments remain available for mid-race changes. The [water shader](Resources/Sea.shader) samples the mask in world space for shallow water and receding foam. Devices without R8 support retain the previous water path. This distance estimate is unsuitable for depth measurement or collision.

### Classic Cup redesign in 1.9.0

[Ember Strait](Runtime/Art/Ember.cs) places its pipe bridges, rotating Sun Ring and lava falls by lap fraction. [Polar Sound](Runtime/Art/Polar.cs) sweeps the ice vault around the course and locates its portals and skylights from three arch positions. Both reserve landmark footprints before scattering basalt columns, ice shelves and floes. The [surface shader](Resources/Surface.shader) uses world coordinates for continuous strata and a separate flow along the lava shelf. [Steam](Resources/Mist.shader) follows race time when scrubbing a replay.

The [course spline](Runtime/Core/Course.cs) drives the chart, timing lines, boat placement and cameras. The four [optional zones](Runtime/Core/CourseChallenge.cs) per lap begin 32 m after regular gates on both courses. Turning them off leaves the route unchanged. Landscape instruments display sector names by distance within the lap. A layout change requires a new reference recording and a review of record keys, protocol version and the two-lap link limits.

## Six Seconds

[Story](Runtime/Core/Story.cs) defines a yellow-sail passage on each classic course. Release throttle and boost close to the water for about a second. [Radio](Runtime/Radio.cs) lowers the ambience to reveal a sound. A transcript at the pier also lets the story continue when you miss the cue. The ending saves relative tap times in milliseconds. It never accesses a microphone.

## Ending a session and adapting the web player

[Departure](Runtime/Net/Departure.cs) sends one session-specific leave message for a phone, racer or spectator. The [page hook](Runtime/Departure.jslib) also tries on `pagehide`. Brief backgrounding suspends preview uploads. The server remembers recent departures to prevent a late request from reclaiming a seat or pairing.

- On shutdown the [listener](Runtime/Net/Harbour.cs) stops accepting input. Active connections can still receive a terminal reply for up to 1.25 seconds. A normal app quit allows up to 1.65 seconds without blocking the main thread. Timeouts still handle broken connections.
- Spectators use a compatible initial poll and enable a separate viewing identity only when the server advertises `presence`. The count excludes older anonymous clients.
- The [web template](../../Tools/web.html) sizes the game within the safe visible area. On touch Apple devices, the `?m` solo entry reserves a persistent WebGL drawing buffer at startup. This uses additional GPU memory. Encoding and uploading still require pairing and enabling preview. Uploads retain the same origin without sharing invitation queries.

## Multi-camera spectating

The [spectator lifecycle](Runtime/Spectating.cs) handles desktop broadcasts, independent viewers and post-finish viewing. External viewers have no racing seat. Camera choices stay separate from driving preferences and results.

- The [publisher](Runtime/Net/WatchServer.cs) reuses the LAN web assets with a separate port and code for read-only `/watch` requests. All viewers share one encoded sample, up to 20 times per second in motion and once per second without demand. Phase changes publish immediately.
- The [snapshot](Runtime/Net/WatchSnapshot.cs) identifies the heat, track layout and grid. The [receiver](Runtime/Net/WatchFeed.cs) validates each reply before applying it, keeps one request in flight, rebuilds on heat changes and stops extrapolation when stalled.
- [Cameras](Runtime/Art/SpectatorCamera.cs) run locally. The [panel](Runtime/Interface/WatchPanel.cs) covers waiting, landscape and portrait controls and standings. Early finishers reuse their race connection.

## Mobile solo

- [MobileShare](Runtime/MobileShare.cs) starts listening only after an explicit start. Exit restores audio, rendering, pacing and background behavior. The idle page holds the last frame and polls input at 12 Hz in focus or 2 Hz in the background. Scene assets stay in memory.
- [Harbour](Runtime/Net/Harbour.cs) binds one TCP port in 37691–37700 on the selected IPv4 adapter. It streams an index and four build files from the sibling `Web` directory without a race room, discovery or race sync. [LocalQr](Runtime/Interface/LocalQr.cs) generates the QR code locally.
- [PhonePeer](Runtime/Net/PhonePeer.cs) accepts only a local `/?m` entry point. Both devices must agree to pair before exchanging [settings](Runtime/Interface/MobileProfile.cs). [MobileChannel](Runtime/Net/MobileChannel.cs) holds one phone and expires after 15 seconds without a heartbeat. The computer has three backup slots. From 1.12.1, a paired phone automatically applies full restores or changes to quality, camera or mute and syncs the result. The phone can end the pairing at any time.
- [Preview](Runtime/MobilePreview.jslib) reads only the game canvas after pairing and activation. It allows one upload at a time, up to 4 frames per second, a 480-pixel long edge and 128 KiB per JPEG. The preview stays in memory and is released on disconnect. Use plain HTTP only on a trusted LAN.

## Local multiplayer

- [Connection](Runtime/Connection.cs) manages discovery, hosting, joining and rematches. Opening the desktop LAN menu first shows a role choice. Only **JOIN A ROOM** listens on UDP port 37690 for listings from the selected IPv4 subnet and accepts pasted URLs. Changing adapters restarts the listener. Leaving the page closes it. **HOST A ROOM** configures the room. Broadcasts begin only after creating a visible room. Both pages lead back to the role choice. The first browser visit to a racing invitation offers a name choice. A valid saved choice enables automatic joining.
- [Discovery](Runtime/Net/Discovery.cs) broadcasts the room code, port, course, mode, occupied slots and bot count on the selected subnet about every 0.8 seconds. Hosts withdraw listings when a room fills, starts a race or closes. Invite-only rooms stay silent. Guests listen passively, validate the protocol and fields, and build the join URL from the packet's source address. The list groups entries by address and port, holds up to 48 rooms and drops entries after 3.2 seconds without an update.
- [Harbour](Runtime/Net/Harbour.cs) serves an allowlist of Web files and `/sync` on the selected host address using the first free TCP port from 37691 through 37700. HTTP works independently of discovery, so guests can try an invitation URL if the network blocks broadcasts.
- LAN protocol v6 checks the release and course count before granting a seat. The host computes bot inputs, race timing and crew links.
- Select **LAN NAME** or press **F2** on the LAN, host or join screen before connecting. [LanNickname](Runtime/Core/LanNickname.cs) stores the choice on this device or browser origin. Save a blank name to use the seat number. The host binds [display names](Runtime/Core/PilotNames.cs) after the release check. Names follow pilots during swaps. The heat keeps its original roster. Discovery, invitations, phone backups and leave messages omit names.
- [Follower](Runtime/Net/Follower.cs) validates the grid, team counts and course bounds in each snapshot and rejects changes to seats or rules within a heat. A guest departure or timeout returns Versus players to the lobby. Rematches keep the grid and course event setting and reset progress. Guests receive stamps even with local markers hidden. LAN events never overwrite solo records.
- From the Relay countdown onward, if a guest leaves or stops responding for over 16 seconds, the host preserves the boat, crew and links. [AI](Runtime/Core/TeamRace.cs) takes over an unfinished boat in place. Race and spectator snapshots use `StandIn` and `standIn` respectively while keeping the original seat masks. Finished boats keep their times. A direct rematch retains substitutes. **EDIT CREWS** frees temporary slots and requires complete pairs before starting again. Closing the host room ends the session.
- After the finish, the host waits up to 1.5 seconds to generate a final response for each human guest before unlocking rematches and crew edits. The protocol has no separate acknowledgement of receipt.
- When changing the wire format, update the host and client tests. Increment `Wire.Version` for incompatible changes, then rebuild desktop and Web players. Use a trusted shared IPv4 subnet.

### Slots and crew links

The [lobby](Runtime/Interface/CrewLobby.cs) has six fixed slots, with the host in the first one. [SeatGrid](Runtime/Core/SeatGrid.cs) stores occupancy and bot status in the `Filled` and `Bots` masks. The simulation numbers occupied slots consecutively. The UI uses `Grid.Slot(id)` to recover the slot and `Grid.Team(id)` to recover the crew letter. Crew C keeps its letter even when column B is empty. The host may rearrange crews and add bots in the lobby. Filling incomplete pairs takes priority over adding full AI crews.

[TeamRace](Runtime/Core/TeamRace.cs) indexes `TeamLinks` by compact `TeamOf(id)` and uses `MateOf(id)` to find the other boat in the same pair. Each crew, lap and gate has a separate timer. Crossing times use fractional ticks. Both partners earn a link reward within the inclusive four-second window. Bots adjust their pace to their partner's progress. The target is `6 + 2 × Track.Id`. Qualified crews rank first, by the finish time of their second boat. Other crews rank by links, then team time. Original crew order breaks exact ties.

## Extending the game

Define course length, encounters and rules in [Core](Runtime/Core) and [tests](Tests/README.en.md) before changing [Raceway](Runtime/Art/Raceway.cs) and [Coast](Runtime/Art/Coast.cs). Run [letters.py](../../Tools/letters.py) after adding new Chinese glyphs. Commit generated assets together with their `.meta` files.
