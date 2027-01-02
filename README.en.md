# TIDEBREAK · 破潮

[中文](README.md) · [Pilot guide](Play.en.md) · [Graphics guide](Graphics.en.md) · [Test results](Assets/Tidebreak/Tests/README.en.md#shadow-checks) · [Unity project](Assets/Tidebreak/README.en.md) · [Build and package](Tools/README.en.md)

![A hydrofoil on the Azure Keys title screen](Media/Dock.png)

Six seconds are missing from the first island race tape. The timekeeper sends a note.

> Don't fix it. Go listen at the cape.

Tidebreak is a hydrofoil racer by solo developer **Gary_6Stones**. Catch a gate just above the waves, charge your jets in a rival's wake, or slow down at the yellow sails to hear an island conversation.

On phones and tablets in landscape, the minimap sits below your position or team links, leaving room for your steering thumb. All platforms show **speed and energy** at the top center. The **race progress** bar on the right rises from start to finish across all laps. When spectating, the gauges follow the selected boat. In the final six-second replay, use the bottom timeline to review the recorded readings.

**Master rivals**　Select the event name at the lower left of Home, choose a race or cup and move Rival Skill one step past Expert. LAN hosts can also select Master for opponents and teammates. These boats take inside lines, use slipstreams and time jumps and gate approaches. All three previous levels and the default remain available.

## Native Android in 1.13.0

**Android revision 7 (r7)** keeps game version **1.13.0** and uses APK version code `10130007`. Install `Tidebreak-Android-arm64.apk` for offline play on an ARM64 device running Android 8.0 or later with Vulkan or OpenGL ES 3.1. It can update an older APK signed with the same key.

Extra padding protects the launcher icon on circular and rounded masks. The game starts without a Unity splash logo. In either landscape orientation, scenery extends around camera cutouts while menus, instruments and touch targets stay inside the safe area.

Phones and tablets default to **AUTO GAS**. Drag on the left to steer and use your right thumb to boost, brake and jump. See [Touch controls](Play.en.md#touch-controls) for boost jumps and the two other layouts. In a browser, reopen the link from the updated desktop game.

Boat contact leaves gate and final-lap messages visible. A graze throws up spray. After a hard strike, look toward the affected side of the stern in Chase view to see the smoke disperse. Contact feedback, hull damage and smoke are always active, even with old settings and phone backups. Reduced motion still softens smoke.

Release 1.13.0 uses LAN protocol v6. Select the main menu version or open **Settings → About**. Racing, watching and pairing require the same full release number. If a room shows a version mismatch, update both devices. Reopen the invitation from the updated desktop host in a browser.

## Long shadows across six courses

At Harbour Works the low sun stretches the crane shadows across the water. Cinema keeps live shadows out to 400 m on Windows. Fixed scenery can cast shadows up to 1,000 m away. In **Settings → Advanced → Light**, tune distant shadows, the cache, shading in reflections and transition smoothing independently. [Graphics guide](Graphics.en.md#shadow-coverage)

## Mobile connections and preview in 1.12.1

On iPhone and iPad, the game and touch targets follow the toolbar, safe area and orientation. Reopen the sharing URL after updating the computer so the phone loads the new pairing flow. See the [preview guide](Play.en.md#preview-on-iphone-and-ipad).

After both devices agree to pair, the computer can adjust quality, camera and mute or restore a backup directly. Gameplay preview has a separate switch. Closing a room, ending a broadcast and disconnecting a phone now notify the other side. A completed result and its replay stay available after the host leaves.

## Multi-camera spectating in 1.12.0

Use **F8** to start sharing a desktop race, or invite viewers from the lobby. Solo drivers, hosts and other desktop entrants can share. On the same LAN, scan the viewing code on a phone or paste the full link into the spectator page under LAN on another computer.

Join mid-race even with all seats filled. Pick a boat and one of six cameras, or combine automatic cuts with leader tracking. Early finishers can stay in the room and watch the other crews finish. See the [spectator guide](Play.en.md#share-or-watch-a-race).

## Mobile solo in 1.11.0

Choose **LAN PLAY → MOBILE SOLO → START SHARING** on Windows or Mac. Scan the code on a phone on the same network and race in the browser. The computer suspends 3D rendering and audio. Once the phone reaches the main menu, you can stop sharing.

Pair to manage up to three backups of phone settings or watch the race. From 1.12.1, once both sides agree to pair, the phone automatically applies and syncs full restores and changes to quality, camera or mute. You can disconnect on the phone at any time. Preview starts off and shows just the game at up to 4 frames per second. [Connection steps and privacy](Play.en.md#mobile-solo-and-live-preview)

## Six courses, two cups

**1.10.0 updates the scenery and charts for all six courses.** Surf traces rocks, ice walls and quays. Each finish has a distinct skyline. Routes, gates, challenges and collisions are unchanged from 1.9.0. Keep racing your personal ghosts and times.

The last two stops of the Classic Cup changed in 1.9.0. Chain gates at Ember Strait and save a burst for the Sun Ring straight. At Polar Sound, look for two skylights in the ice cave. Set up for the left turn after the second one. Both routes have fresh record tables. Older times and personal ghosts stay on the device. The other four courses, stamp collections and story progress carry over.

Press **Tab** or click the [chart](Assets/Tidebreak/Resources/Coasts.png) at the lower right of the title screen to compare views, routes and marks. Choose a course, then select the cup event at the lower left. Two laps per stop bring the Classic Cup to 29.476 km and the Voyage Cup to 53.508 km.

| Cup | Course | Lap | Along the way |
| --- | --- | ---: | --- |
| Classic | Azure Keys | 3.254 km | A blue bell tower, hillside houses, fishing boats and sea bridges |
| Classic | Ember Strait | 5.348 km | Lava channels, a rotating solar arch and geothermal derricks |
| Classic | Polar Sound | 6.136 km | A research pier, seal colonies, a skylit ice vault and a winding ice shelf |
| Voyage | Harbour Works | 6.404 km | Pilot radar, a lifted tug in a floating dry dock and freighters |
| Voyage | Jade Falls | 8.982 km | Bamboo water wheels, hillside terraces, cascades and cable cars |
| Voyage | Neon Circuit | 11.368 km | Lantern markets, a sail-roof theatre, elevated trains and four light arcades |

<p>
  <img src="Media/Docks.png" width="49%" alt="Launching between two freighters">
  <img src="Media/Jade.png" width="49%" alt="Rounding the cliffs on the way to the falls">
  <br>
  <img src="Media/Neon.png" width="49%" alt="The observation wheel at the Neon Circuit start">
  <img src="Media/Arcade.png" width="49%" alt="An aerial gate in the light arcade">
</p>

## Fine-tune the graphics

**1.8.3 · Graphics on Mac**　Open **SETTINGS → ADVANCED → DISPLAY**. Select a setting name for an explanation. Run a familiar course and try one change at a time.

| Goal | Try this first |
| --- | --- |
| Improve performance on a high-resolution display | Choose **MFX S** with **SMAA**. You can also keep your preferred anti-aliasing mode or turn it off. |
| Low FPS with temporal scaling | Start with **Medium** and **MFX Output → Auto**. The HUD stays at screen resolution. [Compare sizes](Graphics.en.md#metalfx-and-render-scale) |
| Reduce shimmer on distant rails and lights | Choose **MFX T**. Temporal scaling handles anti-aliasing and pauses frame generation. Switching back to spatial scaling restores your choices. |
| Smooth motion through tight turns | Turn on **FRAME GEN** with upscaling set to **OFF** or **MFX S**. Controls may feel one frame slower. |

Both upscalers require macOS 13 or later. Frame generation requires macOS 26 or later and defaults to off. The game checks device support for each feature separately. Press **F3** during a race to see the active combination. [Frame generation and telemetry](Play.en.md#metalfx-and-frame-generation-on-mac) · [Test coverage](Assets/Tidebreak/Tests/README.en.md#183-verification-results)

If MetalFX fails, 1.8.3 displays a reason and an `M` code below the selected option. Switch away and back to retry. You can keep racing with standard scaling. [Troubleshoot MetalFX](Graphics.en.md#metalfx-startup)

**All platforms** offer LOW, MEDIUM, HIGH, ULTRA and CINEMA presets with [choices in eight groups](Play.en.md#advanced-graphics). Try heavy rain at Jade Falls, keep shore foam and cloud shadows, then lower rainfall near the camera for a clearer view of the next gate.

Use `[` or `]` to change groups, **↑ ↓** to select a setting and **← →** to adjust it. Yellow dots mark manual choices that survive preset changes. **RESET ALL** clears them across every group. The game still reads the 13 switches from 1.7.0.

Click a setting name or press **I** or **Y** on a controller to see what it does. Inside the guide, use **← →** to change the value and **↑ ↓** or **Previous / Next** to browse. Use Back to return.

Dynamic resolution defaults to on for Mac and Web. Windows players can enable it manually. Press **F3** to check the GPU model, render scale and frame times. See [rendering features and platform support](Graphics.en.md) for device-specific alternatives.

## Touch controls

With **AUTO GAS**, hold and drag below the instruments on the left to steer. Make short drags for small corrections and longer ones for tight turns. Hold the large boost button on the right and slide up to jump without interrupting boost. Hold the brake closer to the centre to slow down. Release to accelerate again.

Under **Settings → Pilot → Touch layout**, choose **BUTTONS** for two steering arrows and four action buttons, or **SLIDER** to control speed on the right while dragging to steer and swiping up to jump on the left.

## Spray and wakes

Version 1.6.4 removes the bright straight streaks along the hull. As the boat banks, spray builds on the side that dips deeper. Takeoff leaves a gap in the wake while the foam behind you follows the curve of the turn, rises with the waves and breaks apart.

## Solo ghosts

Quick Race and Tour Cup share a [ghost](Play.en.md#ghosts) switch on all platforms. It starts on for new profiles and the first upgrade of an older profile. The game remembers later changes. Time Trial has a separate setting and stays off if you previously disabled it. Press **G** in event selection, during a solo race or while paused.

Follow the cyan demo boat until you finish a valid run of your own. Auto Gas counts when you steer the boat yourself. Ghosts pass through other boats, take no place in the results and stay hidden in Story, LAN races and finish replays.

[See the ghost switch in the race selector](Media/Ghost.png)

## Course events

Version 1.4.0 adds five optional [course events](Play.en.md#course-events). Boost into the sunset at Ember Strait, hold steady at Polar Sound and follow the lights at Harbour Works. Catch the rainbow in mid-air at Jade Falls or hit two consecutive lights at Neon Circuit.

Four sites per lap offer up to eight stamps in a race. Press **Tab** to check your best single race on each course. Azure Keys and story mode stay unchanged. To turn events off, open **SETTINGS → PILOT → COURSE EVENTS**. Your best counts stay saved while hidden.

![Five event sites with suggested lines](Media/Guide.en.png)

[View the bilingual HUD samples](Media/Venues.png). Each diagram uses the first event site on its course. The dashed line suggests one way through.

## Inside the hangar

In the desktop hangar, frame the boat and press **F9** to take a still. You can keep rotating the boat while it renders. Press **F9** again to cancel. Completed PNGs go to `Hangar` inside the game’s persistent data directory.

In 1.6.3, the large boat number in the upper left of the hangar has sharper curves and diagonals on high-resolution displays. No changes to your graphics settings are needed.

Drag with a finger or mouse. The near side of the hull follows your movement. Use **Up / Down** or **Tab** to inspect the hull, cockpit, wings and jets. Six liveries share three tail profiles and identical handling. Press **C** during a race to take the pilot's seat and watch the yoke, speed readout and energy gauges respond.

<p>
  <img src="Media/Cockpit.png" width="49%" alt="Peregrine canopy and pilot">
  <img src="Media/Wing.png" width="49%" alt="Deck vents, race numbers and service hatches">
  <br>
  <img src="Media/Jets.png" width="49%" alt="Counter-rotating impellers and split trim surfaces">
  <img src="Media/Bridge.png" width="49%" alt="Neon Circuit from the cockpit">
</p>

[Export six animated GLBs and a standalone gallery](Tools/README.en.md#models-and-offline-gallery) to inspect the keel, remove the canopy or switch on the wireframe.

## Choose an event

| Event | Goal |
| --- | --- |
| Quick race | Beat five computer-controlled rivals over two laps |
| Classic or Voyage Cup | Begin at your chosen coast and score points over three races |
| Time trial | Beat your best two-lap time with an optional ghost for practice |
| Six Seconds | Three single-lap trips. Missing a sound never blocks the story. Leave a rhythm at the end if you like |
| LAN versus | Race 2–6 boats, including optional AI rivals. First across the line wins |
| Team pairs | Race in 1–3 pairs. Cross the same gate within four seconds of your partner to earn a link |

Version 1.3.0 adds [bearings](Play.en.md#bearings). Edge markers show the direction and straight-line distance to rivals or teammates who are off screen, too far away to see clearly or hidden behind shoreline structures or other boats. Choose **SMART**, **ALL** or **OFF** under **SETTINGS → PILOT → BEARINGS**.

![Example markers for a group, a close rival and a teammate](Media/Bearings.png)

These samples show different situations. On the left, KAITO is 38 m ahead with four more boats in that direction. The orange arrow shows P5 just 8.4 m away to starboard and slightly ahead.

Press **R** at the results to relive your final six seconds from the air, waterline and finish line. Freeze with Space, step a quarter of a second with the arrow keys and switch to chase view with C.

<p>
  <img src="Media/Hangar.png" width="49%" alt="Inspecting the Bluefin livery in the hangar">
  <img src="Media/Replay.png" width="49%" alt="The final instant of a finish replay">
</p>

## First race

Open the repository root in Unity Hub with **Unity 6000.6.3f1** and let the package manager resolve dependencies. Open [Regatta](Assets/Tidebreak/Regatta.unity) and press Play. For English, open settings, select the third tab **驾驶** and toggle the first row **语言**. See the [pilot guide](Play.en.md) for packaged builds.

Steer with A and D, accelerate with W and brake with S. Hold Shift to boost and press Space to jump. C cycles through chase, bow, wide and cockpit views. P switches on solo autopilot. Assisted runs do not set personal records.

Since 1.6.1, desktop players can press **F11** or use the fullscreen control on the home screen or in settings. Borderless fullscreen uses the current desktop resolution of the display containing the window. Exiting on the same display restores the previous window size where possible.

The detailed **F3** overlay shows output dimensions under `SCREEN` and the internal render scale under `RENDER`. Five presets change render scale, reflection size, sampling and spray density. Physics advances at 120 Hz regardless of graphics choices. The desktop frame cap follows the refresh rate of the display containing the window. Lower caps and V-sync are available. Windows and Mac players check [HDR output](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/post-processing/hdr-output.html) availability. Browsers use SDR.

## Platforms

| Target | Features and limits |
| --- | --- |
| Windows x64 | Direct3D 12 with a Direct3D 11 fallback. Host and join LAN rooms |
| macOS 12 or later | Metal. Universal Intel x64 and Apple silicon. Host and join LAN rooms. Public distribution still requires developer signing and notarization |
| Android 8.0 or later | ARM64. Play offline, host, join or spectate. Android hosts share short addresses |
| WebGL 2 | Offline play in a desktop browser. Join through the full invitation URL supplied by a desktop host. The browser controls refresh |

## Host or join a room

Open **LAN PLAY** on Windows, Mac or Android. Tap **HOST A ROOM** or **JOIN A ROOM**, or use the arrow keys and press Enter.

![LAN menu offering Host a Room and Join a Room](Media/Lan.png)

- **HOST A ROOM** — Pick a course on the home screen first. Choose an adapter and visibility, then select **VERSUS** or **TEAM PAIRS** to create the room. A **VISIBLE ON LAN** room starts broadcasting only after creation. Choose **INVITE ONLY** to keep it off the list.
- **JOIN A ROOM** — Automatic discovery starts on this page. Choose your adapter, then select a room under **NEARBY ROOMS** or paste the host's full invitation URL.

Before hosting or joining, tap **LAN NAME / EDIT** at the upper right or press **F2**. Save up to 16 characters. Other players and spectators can see the name. Leave it blank to use a seat number on any platform. The first time you open a race invitation from a desktop in a browser, choose your name and select **JOIN A ROOM**.

![Team pairs lobby with a column for each of crews A, B and C](Media/Crews.png)

The host can click an open slot to add a bot or click a bot to remove it. Each column in **TEAM PAIRS** holds two partners. Team up with a friend to reach the link target, or each take an AI partner and race a third pair of bots. Full rooms and races in progress disappear from the list. See the [multiplayer guide](Play.en.md#invite-a-friend).

In **TEAM PAIRS**, the host's AI takes over an unfinished boat when a guest leaves or the host receives no messages from them for 16 seconds. The boat stays with its partner and keeps its links. **REMATCH** retains substitutes. **EDIT CREWS** frees their slots. Versus rules are unchanged.

Use a trusted IPv4 subnet and do not forward ports. Room announcements use UDP broadcasts on port 37690. Races use plain HTTP. The host runs the simulation and clients submit controls. The host listens on the selected address using the first available TCP port from 37691 through 37700. Closing the room stops the listener.

## Distribution and assets

The repository contains the Unity project, assets, tests, production scripts and bilingual documentation. Keep exports outside the repository or in the ignored `Builds/` directory. To create desktop packages with browser joining, include a Web export as described in [building and packaging](Tools/README.en.md).

Procedural geometry builds the courses, boats and spray. The music and effects come from [score.py](Tools/score.py). Lettering is derived from Barlow, Barlow Condensed and Noto Sans SC. See [Barlow](ThirdParty/Barlow-OFL.txt) and [Noto Sans SC](ThirdParty/NotoSansSC-OFL.txt). All required assets are checked in.
