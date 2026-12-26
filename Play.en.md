# TIDEBREAK · 破潮

[中文](Play.md)

## First race

Extract the whole archive. Run `Tidebreak.exe` on Windows or open `Tidebreak.app` on macOS. Keep the adjacent `Web` folder so your friends can join a hosted room in a browser. No account is required.

For offline play, open `Tidebreak-Offline.html` in a WebGL 2 browser. Click the game to activate audio. If the browser restricts local files, use the desktop edition or open a LAN invitation from a nearby host.

To change the language, open the gear icon, select the third tab **驾驶**, then toggle its first row **语言**. Click **START RACE**. The boat cruises automatically. Steer through blue gates to collect energy. Boost with Shift and jump as the barrier warning changes to **SPACE**.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Steer | A / D or left / right | Left stick |
| Accelerate / brake | W / S or up / down | Right / left trigger |
| Boost | Hold Shift | Right shoulder or west face button |
| Jump | Space | South face button |
| Change camera | C | North face button |
| Solo autopilot | P | Left shoulder |
| Pause / back | Esc | Menu or east face button |

Use the mouse for menus, or move a gamepad pointer with the left stick and select with the south button. Touch controls appear when using a touch screen. Press V to toggle sound. F3 cycles through the telemetry views. Use Fn if your computer maps function keys to system shortcuts.

## More ways to race

- Select the event at the lower left to switch between a single race, a three-stop cup and a time trial. Use the arrows at the lower right to change course. Rival skill takes effect next race.
- Jump for gold gates. Slipstream behind a rival to recharge. Time trial keeps a ghost of your fastest local run. Assisted and LAN runs do not set personal records.
- **Story** has three one-lap trips. Release the throttle and boost at the yellow sails. You can continue even if you miss the sound. In the ending, tap out six seconds of rhythm or leave the time quiet. Only tap timings are saved locally.
- In **Hangar**, use Left / Right for the six equally matched liveries. Up / Down or Tab selects the hull, canopy, wings or jets. The near side follows your drag. Holding pauses automatic rotation. Close-ups stay in place when you let go.
- Press **C** in a race for chase, bow, wide and cockpit views. The digital speedometer reads km/h. The yoke, arms and gauges respond to your inputs.

## Choose a course

Press **Tab** or the right shoulder button at the title screen, or click the chart at the lower right. Select a postcard or use the arrows and Enter. Esc goes back. A cup starts at the chosen course and cycles through all three in its group, two laps apiece.

| Cup | Courses and lap distances | Total |
| --- | --- | ---: |
| Classic | Azure Keys 3.254 km, Ember Strait 4.351 km, Polar Sound 5.291 km | 25.792 km |
| Voyage | Harbour Works 6.404 km, Jade Falls 8.982 km, Neon Circuit 11.368 km | 53.508 km |

All three long courses support quick races, time trials, versus and co-op. The minimap shows the current sector and distance left in the lap. Story mode keeps its original three stops.

## Invite a friend

Use matching versions when possible. Version 1.0 guests can join the classic courses. To race at a Voyage venue, upgrade or open the host's web invitation.

1. Connect to the same LAN. On a desktop, pick a course, open **LAN PLAY** and choose the correct network adapter. **THIS DEVICE** only supports local tests.
2. Choose **VERSUS** or **TEAM UP**, then copy the invitation to a friend. If prompted, allow local network access only on a trusted network.
3. Guests open the full URL in a browser. Alternatively, paste it with Ctrl+V or ⌘V in the desktop LAN menu and select **JOIN**.
4. The host starts the race. Versus supports 2–6 people. In co-op, both players must cross the same gate within four seconds to earn a link. Reach the link target and finish both laps. Opening a menu keeps a network race running.
5. LAN play uses plain HTTP. Keep invitations private and do not forward any ports. If joining fails, check that both devices share a subnet, the network allows peer traffic, and the room is still open. Closing the host ends the invitation.

## Your last six seconds

Select **Replay** or press R on a race results screen. Space pauses and resumes. Click the timeline or use the arrow keys to seek. C changes between cinematic and chase views. Esc returns to the results. LAN replays end at your own crossing. Starting the next heat replaces this in-memory clip.

## Picture and performance

Switch among four quality levels in the home or pause settings. The desktop frame cap follows the display containing the game window. A 165 Hz screen sets a 165 FPS ceiling. Moving the window or changing the display rate updates the cap. Disable V-sync to select a lower rate. A saved limit above the current refresh rate is clamped. Actual performance depends on hardware and quality. Web builds follow the browser's refresh schedule.

HDR on Windows and Mac requires a compatible display, system settings and graphics configuration. The game leaves system HDR settings unchanged. With HDR active, adjust peak brightness for highlights on water and paper white for text and ordinary white surfaces. Automatic values show the effective tone mapping parameters. When the reported peak falls below paper white, the game uses a conservative preset. You can also match the display manually. Browsers use SDR.

The full F3 overlay shows refresh and target frame rate under `HZ / CAP` and internal rendering and final display output under `URP / DISPLAY`. Windows adds the OS color mode and bits per channel. Further metrics include FPS, average and P99 frame times, resolution, render scale and API. Unavailable hardware timings appear as `--`.

- The label beside FPS identifies the renderer. If Windows reports HDR but the game outputs SDR on a dual-GPU PC, try the high-performance GPU and check the renderer and output again with F3.
- The graph covers about 1.3 seconds from left to right. Each bar shows the slowest frame completed in a 25 ms interval. On desktop, the lime line marks the time budget for the selected cap. An orange bar took more than 1.5 times that budget.
