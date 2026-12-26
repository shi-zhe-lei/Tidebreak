# TIDEBREAK · 破潮

[中文](README.md) · [Pilot guide](Play.en.md) · [Unity project](Assets/Tidebreak/README.en.md) · [Build and package](Tools/README.en.md)

![A hydrofoil on the Azure Keys title screen](Media/Dock.png)

Six seconds are missing from the first island race tape. The timekeeper sends a note.

> Don't fix it. Go listen at the cape.

Tidebreak is an independent hydrofoil racer. Catch a gate just above the waves, charge your jets in a rival's wake, or ease off at the yellow sails to hear an island conversation.

## Choose a route

| Event | Goal |
| --- | --- |
| Quick race | Beat five computer-controlled rivals over two laps |
| Tour cup | Begin at your chosen coast and score points over three races |
| Time trial | Chase a ghost of your fastest unassisted run |
| Six Seconds | Three single-lap trips. Missing a sound never blocks the story. Leave a rhythm at the end if you like |
| LAN versus | Race 2–6 human pilots, ranked by crossing time |
| Team up | Go through the same gate within four seconds of each other to earn a link. Finish both laps and reach the crew target |

Press **R** at the results to relive your final six seconds from the air, waterline and finish line. Freeze with Space, step a quarter of a second with the arrow keys and switch to chase view with C.

<p>
  <img src="Media/Ember.png" width="49%" alt="A jump in Ember Strait">
  <img src="Media/Polar.png" width="49%" alt="The northern lights over Polar Sound">
  <br>
  <img src="Media/Hangar.png" width="49%" alt="Inspecting the Bluefin livery in the hangar">
  <img src="Media/Replay.png" width="49%" alt="The final instant of a finish replay">
</p>

## First race

Open the repository root in Unity Hub with **Unity 6000.6.3f1** and let the package manager resolve dependencies. Open [Regatta](Assets/Tidebreak/Regatta.unity) and press Play. For English, open settings, select the third tab **驾驶** and toggle the first row **语言**. See the [pilot guide](Play.en.md) for packaged builds.

Steer with A and D, accelerate with W and brake with S. Hold Shift to boost and press Space to jump. C cycles through three camera positions. P switches on solo autopilot. Assisted runs do not set personal records.

F3 cycles the performance overlay. Four presets change render scale, reflection size, sampling and spray density. Physics advances at 120 Hz regardless of graphics choices. The desktop frame cap follows the refresh rate of the display containing the window. Lower caps and V-sync are available. Windows and Mac players check [HDR output](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/post-processing/hdr-output.html) availability. Browsers use SDR.

## Platforms

| Target | Features and limits |
| --- | --- |
| Windows x64 | Direct3D 12 with a Direct3D 11 fallback. Host and join LAN rooms |
| macOS 12 or later | Metal. Universal Intel x64 and Apple silicon. Host and join LAN rooms. Public distribution still requires developer signing and notarization |
| WebGL 2 | Offline play in a desktop browser. Join through the full invitation URL supplied by a desktop host. The browser controls refresh |

LAN rooms use plain HTTP bound to the selected IPv4 adapter. The host owns the simulation. Clients submit controls. Hosting selects the first free TCP port from 37691 through 37700. Play on a trusted common subnet and do not forward ports. Closing the room shuts down the listener.

## Distribution and assets

The repository contains the Unity project, assets, tests, production scripts and bilingual documentation. Keep exports outside the repository or in the ignored `Builds/` directory. To create desktop packages with browser joining, include a Web export as described in [building and packaging](Tools/README.en.md).

Procedural geometry builds the courses, boats and spray. The music and effects come from [score.py](Tools/score.py). Lettering is derived from Barlow, Barlow Condensed and Noto Sans SC. See [Barlow](ThirdParty/Barlow-OFL.txt) and [Noto Sans SC](ThirdParty/NotoSansSC-OFL.txt). All required assets are checked in.
