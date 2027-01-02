# TIDEBREAK · 破潮

[中文](Play.md) · [LAN](#invite-a-friend) · [Advanced graphics](#advanced-graphics) · [MetalFX on Mac](#metalfx-and-frame-generation-on-mac) · [F3](#read-the-performance-overlay)

## Android app

**Android revision 7 (r7)** by solo developer **Gary_6Stones** uses game version **1.13.0** and APK version code `10130007`. Install `Tidebreak-Android-arm64.apk` and turn the device to landscape. The launcher icon has room for different masks. The game starts without a Unity splash logo. Scenery fills the display around camera cutouts while text, gauges, buttons and touch targets stay inside the safe area.

Start with [Touch controls](#touch-controls). **Settings → Display** shows the graphics API, resolution, refresh rate, frame limit and telemetry controls. Backgrounding pauses solo play. In a LAN session, leave the room before switching apps.

On the same LAN, scan for rooms or tap the field to paste an invitation. Android hosts share a short `host:port/code` address with native players. For browser play or desktop phone preview, use a web invitation from a desktop. Use a trusted LAN because room traffic is plain HTTP.

Boat contact leaves gate and final-lap messages visible. A graze throws up spray. After a hard strike, look toward the affected side of the stern in Chase view to see the smoke disperse. Contact feedback, hull damage and smoke are always active, even with old settings and phone backups. Reduced motion still softens smoke.

## First race

Extract the whole archive. Run `Tidebreak.exe` on Windows or open `Tidebreak.app` on macOS. Keep the adjacent `Web` folder so your friends can join a hosted room in a browser. No account is required.

For offline play, open `Tidebreak-Offline.html` in a WebGL 2 browser. Click the game to activate audio. If the browser restricts local files, use the desktop edition or open a LAN invitation from a nearby host.

To change the language, open the gear icon, select the third tab **驾驶**, then toggle its first row **语言**. Click **START RACE**. The boat cruises automatically. Steer through blue gates to collect energy. Boost with Shift and jump as the barrier warning changes to **SPACE**.

**Read the gauges**　On every platform, speed and energy appear at the top center. The bar on the right fills from bottom to top over the entire race. Each tick marks a lap boundary. In a two-lap race you reach the midpoint at the end of lap one. In Story, watch for the yellow sail marker to know when to ease off.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Steer | A / D or left / right | Left stick |
| Accelerate / brake | W / S or up / down | Right / left trigger |
| Boost | Hold Shift | Right shoulder or west face button |
| Jump | Space | South face button |
| Change camera | C | North face button |
| Solo autopilot | P | Left shoulder |
| Show or hide ghost | G | Toggle in event selection |
| Pause / back | Esc | Menu or east face button |

Use the mouse for menus, or move a gamepad pointer with the left stick and select with the south button. Press V to toggle sound. F3 cycles through the telemetry views. Use Fn if your computer maps function keys to system shortcuts.

## Touch controls

Phones and tablets start in **AUTO GAS**. Your boat accelerates after the countdown and you control the steering.

1. Hold your left thumb below the instruments on the left half of the screen. Drag sideways a little to correct your line or farther to turn sharply. Lift to centre the steering. Swiping up with that thumb will not trigger a jump.
2. Hold the large **BOOST** button at the lower right. To slow down, hold **BRAKE** just inside it. Braking takes priority over boost. Release to accelerate again.
3. Tap **JUMP** above the boost button to clear a barrier. To keep boosting as you jump, hold boost, slide up to jump without lifting, then slide back to boost.

Choose another layout under **Settings → Pilot → Touch layout**.

- **BUTTONS** gives you two steering arrows on the left and four buttons on the right for gas, brake, boost and jump. Hold an arrow to steer, slide across to change direction or swipe up to jump. Hold gas to accelerate and release to cruise.
- **SLIDER** puts speed on a single control on the right. Hold the middle for gas, push up to boost, pull down to brake and release to cruise. Drag outside the slider to steer and swipe up to jump.

### Menu and race shortcuts

- **Select a course** by tapping the route map. Use its arrows to cycle through courses. In the hangar, drag the boat to rotate it, tap a part for a closer look and tap a colour to preview a livery.
- **Change settings** using the side menu. It moves to the top in narrow windows. Extra options have page arrows. In Advanced, tap a name for an explanation, the left or right half of a value to step through levels, or a switch to toggle it.
- **Change view or pause**　Tap the white boat with the blue arrow at the top right to change views while steering with another finger. Tap the two bars beside it to pause. Pausing stops solo races. LAN races continue.
- **Join or watch** by tapping a room row or choosing the spectator option. Select the boat and camera independently. In a paired phone browser, tap and release the close icon beside the connection status to disconnect during a race. Steering swipes do not disconnect.

## More ways to race

- Select the event at the lower left to switch between a single race, a three-stop cup and a time trial. Use the arrows at the lower right to change course. Choose Master under Rival Skill for the next race. Master pilots cut inside and aim for gate centers to recharge. Follow their wakes and boost out of bends to pass. Time trials and Story stay solo. To restore a phone backup containing Master, use builds that support the new level on both devices.
- Jump for gold gates. Slipstream behind a rival to recharge. The new spray and wakes in 1.6.4 leave handling and slipstream charging unchanged. Assisted and LAN runs do not set personal records.
- **Story** has three one-lap trips. At the yellow sails, release boost. In Auto Gas, hold **BRAKE** to ease off and listen, then release it. With manual controls, release the throttle. You can continue even if you miss the sound. In the ending, tap out six seconds of rhythm or leave the time quiet. Only tap timings are saved locally.
- In **Hangar**, use Left / Right for the six equally matched liveries. In 1.6.3, the large boat number at the top left looks sharper with your existing graphics and HDR settings. Up / Down or Tab selects the hull, canopy, wings or jets. The near side follows your drag. Holding pauses automatic rotation. Close-ups stay in place when you let go.
- Press **C** in a race for chase, bow, wide and cockpit views. The digital speedometer reads km/h. The yoke, arms and gauges respond to your inputs.

## Ghosts

Select the event name at the lower left of the title screen, choose a race and toggle **GHOST**. The switch is also in the pause menu and under **SETTINGS → PILOT → GHOST**. Press **G** in event selection, during a race or while paused.

| Solo event | Default | Recording |
| --- | --- | --- |
| Time Trial | On | Fastest valid time trial on that course, including recordings from older versions |
| Quick Race and Tour Cup | On | Both events share one switch and the fastest valid race recording for each course |

On every platform, Quick Race and Tour Cup ghosts start on for new profiles and the first upgrade of an older profile. The game remembers later changes. Time Trial keeps its own setting, including an earlier choice to turn ghosts off.

In all three solo events, a cyan **DEMO** boat shows turns, gates and jumps until you have a valid recording for that course and event. You can follow it offline.

Finish a valid race steering the boat yourself to record your own line, even if you take longer than the demo. Auto Gas counts. Autopilot disqualifies the run. Only a faster valid run replaces it. Recording continues with the ghost hidden, and any faster personal best from an older version stays intact.

The countdown shows **MY GHOST** or **DEMO** and the recorded finish time. Once the race begins, the display compares your time with the ghost's at **the same distance along the course**. For example, if you reach a bend on lap two in 90 seconds and the ghost took 91 seconds to get there, you are one second ahead. When the ghost marker is above yours on the right-hand bar, the ghost is ahead. The results show your final gap. **GHOST SAVED** confirms a new recording.

The ghost fades when boats overlap. It cannot collide, provide a slipstream, take a place or earn cup points. Story mode, LAN races and finish replays leave ghosts out.

## Bearings

In quick races, cups and LAN races, edge markers appear when another boat is off screen, too far away to see clearly or hidden behind shoreline structures or other boats. Each marker shows an arrow and distance. Rival markers turn from white to orange within 15 m. Solo rivals show a name. LAN labels show pilot names, shortened when space is tight. With seat numbers, P2 is the pilot in slot 2 and AI3 is a bot in slot 3. The cyan **ALLY** label identifies your partner.

Imagine your boat at the centre, with the camera facing up the screen. The arrow points towards the other boat across the water. The number shows the straight-line distance between the boats in metres or kilometres. Two boats across a bend can be close together yet far apart along the course. Follow the channel through turns. In co-op, **COURSE GAP** compares your progress along the course.

During a race, open **SETTINGS → PILOT → BEARINGS** to switch modes.

- **SMART** (default) prioritises the nearest rival on each of the four screen edges. `+2` means two more rivals in that direction. Your partner gets a separate marker.
- **ALL** gives each boat that needs a marker its own arrow.
- **OFF** hides edge markers. Regular on-screen labels and co-op calls remain.

Visibility checks sample static scenery, so thin structures and spray may go undetected. Bearings stay hidden during countdowns, story mode, time trials and replays. They skip ghosts and boats that have finished. All edge markers disappear when you cross the finish line.

## Choose a course

Press **Tab** or the right shoulder button at the title screen, or click the chart at the lower right. Select a postcard or use the arrows and Enter. Esc goes back. A cup starts at the chosen course and cycles through all three in its group, two laps apiece.

| Cup | Courses and lap distances | Total |
| --- | --- | ---: |
| Classic | Azure Keys 3.254 km, Ember Strait 5.348 km, Polar Sound 6.136 km | 29.476 km |
| Voyage | Harbour Works 6.404 km, Jade Falls 8.982 km, Neon Circuit 11.368 km | 53.508 km |

All six courses support quick races, time trials, versus and co-op. On phones and tablets in landscape, the map stays below the position, team links or distance readout in all three control layouts. In landscape, the minimap shows the sector and distance left in the lap on every course except Azure Keys. Story mode keeps its three stops and moves the yellow sails with the routes.

- **Ember Strait** has 28 marks per lap. Chain gates through Basalt Cut and the sweeping bend at Lava Falls. Line up with the Sun Ring as you leave the S-bend. The ramp comes just beyond the arch.
- **Polar Sound** has 34 marks per lap. Reverse direction after the observatory. Hold a steady course over the turquoise water inside the Ice Vault. Clear the barrier after the second skylight. Watch the yellow arrows on the outside of the short turns along the ice shelf.

From 1.9.0, both courses keep new records and personal ghosts separately. Older data stays on the device. Enable ghosts to follow a newly recorded reference boat until your first qualifying run. Collected stamps carry over.

In 1.10.0, decorations above each finish range from white sails in Azure Keys to light bars in Neon Circuit. Follow the yellow arrows into bends and look for the chequered beam at the finish. Shore foam, lights and water wheels have no effect on speed or scoring.

## Course events

**SETTINGS → PILOT → COURSE EVENTS** is on by default. Collect stamps in quick races, time trials, both cups and LAN races. Azure Keys and story mode have no course events.

| Course | Event | How to earn a stamp |
| --- | --- | --- |
| Ember Strait | SUN RUN | Boost for a total of 24 m in one orange zone. You can release boost between bursts. |
| Polar Sound | STILL ICE | Glide steadily for 36 consecutive metres in the turquoise zone. Stay below 0.5 m above the water and keep sideways speed at or below 6 m/s. An impact or loss of control resets the streak. |
| Harbour Works | PILOT LIGHTS | Follow the yellow lights. Cross the end line at least 1 m to the lit side of the channel centre. |
| Jade Falls | RAINBOW | Take the ramp and stay at least 1.6 m above the water as you cross the rainbow. |
| Neon Circuit | LIGHT CHAIN | Hit two consecutive lights out of three. If you miss the first, aim for the second and third. Keep the boat within 5 m of the light's centre line as you cross. |

Each of the four sites awards one stamp per lap, up to eight over two laps. Stamps have no effect on standings, times or energy. Boost still uses energy as usual. Press **Tab** to see your best single-race count on each course. Runs with autopilot or with course events turned off at the results screen do not update your best.

In LAN play, the host's setting at room creation applies to every heat, including rematches. You can hide the prompts and course markers locally. The lobby will show **HIDDEN HERE**.

## Share or watch a race

**Sharing from a computer**　Use 1.13.0 on a trusted LAN shared with the audience.

1. Open the share option in the pause menu during a solo race or in the LAN lobby. A desktop host or a desktop guest can share. Press **F8** during a race to open sharing directly. Opening it pauses solo racing. Network racing continues.
2. Select the adapter on the audience's network and press **START SHARING**. Share the QR code or the full URL with its port and six digits after `/?watch=`. Racing, mobile solo and spectating have separate links. If you see **THIS DEVICE**, switch adapters.
3. Close the panel and resume driving. Reopen it and press **STOP SHARING** to end the feed. Leaving the room or returning home also stops it. The service uses plain HTTP. Anyone on the same subnet with the link can watch. Use a trusted LAN and keep the port off the public internet.

**Watching**　On a phone, scan the code or open the full URL in the browser. A second computer can open the URL directly or choose **LAN PLAY → SPECTATE**, paste the link and press **WATCH**. If sharing is desktop-only, restore the matching `Web` folder on the sharing computer and restart sharing. Watch before the start, during a race or even with all seats taken. A viewer has no driving or race controls.

| Action | Screen | Keyboard |
| --- | --- | --- |
| Switch boats | Arrows by the boat number | ← → |
| Switch cameras | Arrows by the camera name | ↑ ↓ or C |
| Follow the leader | FOLLOW FIRST | Tab |
| Leave the view | Top right × | Esc |

When you switch boats, the speed, energy and race progress gauges follow the boat you select. Choose chase, cockpit, waterline, aerial, look back or director. Director cuts between cameras. Follow first selects the leading boat still racing. Enable both to follow the action automatically. Switching boats manually disables leader tracking. Single-boat races offer camera switching only.

**After crossing the line**　If other LAN pilots are still racing, select **WATCH RACE** or press Enter. Exit the view to return to your boat with your seat and time intact.

The viewing device draws the scene from race data. Each viewer controls their own camera. Browser viewing needs WebGL 2 and depends on local graphics performance. Mobile solo retains its separate low-bandwidth preview of the phone's game screen.

## Mobile solo and live preview

1. Connect the computer and phone to the same trusted LAN. On the computer, choose **LAN PLAY → MOBILE SOLO**, select the network adapter facing the phone and press **START SHARING**. Allow access on your trusted private network if prompted.
2. Scan the code or type the full address in the phone browser, including the port and `/?m`. Once the main menu appears, play solo without pairing. You can stop sharing and keep playing in that tab. Restart sharing and check the address before reloading or reopening.
3. Keep sharing to manage settings or preview gameplay. On the phone menu, select **CONNECT TO PC → AGREE & PAIR**. Check that the six digits match before selecting **PAIR** on the computer. Only one phone can pair at a time.
4. After pairing, change quality, camera or mute on the computer, or choose **RESTORE** for a full settings backup. From 1.12.1, the phone applies and syncs these settings automatically without another prompt. To save current settings, choose one of three PC slots and press **SAVE**. Replacing a different backup still requires confirmation on the computer. Backups exclude names, results and ghosts.
5. Select **SHOW PREVIEW** to receive the game image at up to 4 frames per second with a 480-pixel maximum long edge. Other apps, the camera and audio are never captured. Sending pauses in the background. Disconnect from the phone at any time and keep playing.

Unpaired play uses the fewest desktop resources. Pairing exchanges settings and live preview adds work on both devices. The service uses plain HTTP. Devices on the subnet can download the game. Keep it off the public internet.

### Preview on iPhone and iPad

Reopen the current sharing URL in Safari after updating the PC. Existing tabs keep their original game code. Tap the game for sound. The canvas and controls follow the visible area during rotation and browser toolbar changes. After pairing, press **SHOW PREVIEW** on the computer. Only gameplay is sent.

- If the PC is waiting, keep the phone awake with the game tab visible. Uploads retry automatically. To switch phones, disconnect the first one on either side, then pair the new phone and compare codes.
- If the browser releases the graphics context, use the reload prompt. Reloading ends the current race and requires a fresh pairing.
- A phone can keep playing after the PC ends the link or stops serving. Leaving a stream updates the viewer count. Closing a room notifies its racers. Use 1.13.0 at both ends.
- Prefer the in-game exit controls. A tab close also attempts to notify the other side. Backgrounding pauses image uploads. A prolonged suspension, forced quit or lost network can still require a timeout. Older spectators are not counted.

## Invite a friend

Open **LAN PLAY** on Windows, Mac or Android. Connect to the same trusted network. Check the main menu version or **Settings → About**. Version 1.13.0 uses protocol v6. Racing, spectating and pairing require the same full game version on both devices. If a room shows **Mismatch**, update both devices. On a phone, close old browser tabs and scan again.

### Choose a LAN name

Before you host or join, select **LAN NAME / EDIT** at the upper right of the LAN menu, host page or join page, or press **F2**. Enter your name, check the preview and select **SAVE**. Enter saves and Esc cancels. Use up to 16 characters including common Chinese characters, letters and digits. Spaces, underscores, hyphens, dots, apostrophes and middle dots are allowed. P1–P6 and AI1–AI6 are reserved. Replace any characters the game cannot display.

Choose **CLEAR → SAVE** to return to a seat number next time you race. All platforms default to P1–P6.

The game saves your name on this device. Browsers remember it per site. Other racers and invited viewers can see it. Names follow pilots when seats move. Duplicate names carry seat numbers. Room broadcasts, invitation links and phone settings backups omit names.

### Host or join

Choose **HOST A ROOM** or **JOIN A ROOM** by tapping a role or using the arrow keys and Enter. Go back to change your choice.

- **HOST A ROOM** — First pick a course on the home screen. Use the arrows on the host page to select the right adapter. **THIS DEVICE** is for testing on one computer. The default **VISIBLE ON LAN** lets anyone on the same subnet find and join your room. Switch to **INVITE ONLY** to keep it off the list. Choose **VERSUS** or **TEAM PAIRS** to create the room. A visible room starts broadcasting only after creation.
- **JOIN A ROOM** — Automatic discovery starts on this page. Use the arrows to switch adapters. Check the course, mode and slots under **NEARBY ROOMS** and click a row to join. Use the six-digit code to distinguish similar rooms and the page arrows for longer lists. Full rooms and races in progress disappear from the list.

**Joining by invitation** starts with the host selecting **COPY** in the lobby and sharing the full URL or short Android address. Open **LAN PLAY → JOIN A ROOM**. On desktop, paste with Ctrl+V or ⌘V. On Android, tap the input field to paste. Select **JOIN**.

**In a browser**, open the full invitation URL from a desktop host whose lobby shows **Browser ready**. On the first visit, pick a name or keep the seat number, then choose **JOIN A ROOM**. Once the browser has saved your choice for that site, later invitations can connect directly. Closing the room ends the invitation.

**If the list is empty**, check that both adapters are on the same subnet, the room is visible and a seat is open. Click the refresh icon next to the adapter address. If the network blocks broadcasts, try the invitation URL. If it blocks all traffic between devices, switch to a trusted network that allows peer connections. LAN races use plain HTTP. Do not forward ports.

### Set up the grid

The host stays in P1. Click an open slot to add a bot or a bot to remove it and make room for a friend. To move a guest, select their slot and click the destination. Click the same slot again to cancel. **CLEAR AI** keeps all human pilots in place. The host sets one level for every bot. Choose Rookie, Sport, Expert or Master. Master also applies to AI partners, all-AI teams and relay stand-ins. The setting is locked during a race. Earlier 1.13.0 clients display Expert for Master while the host drives the boats at the selected level.

- **VERSUS** accepts 2–6 boats. First across the line after two laps wins.
- **TEAM PAIRS** allows up to three crews. Each column A, B or C holds a pair. Leave unused columns empty. **PAIR UP** adds a bot to each crew missing a partner. Once all crews have partners, **FILL WITH AI** adds pairs of bots to empty columns.

To race a friend with one AI partner each, move P2 to slot 3 in column B and select **PAIR UP**. To race together against two AI pairs, stay in column A and select **FILL WITH AI**. A host can also race with bots alone.

### Links and results

The grid locks when the host selects **START**. The race continues while menus are open. Both partners must cross the same gate on the same lap within four seconds to earn one link and regain energy. Each crew has its own link count. The lobby shows the target, which ranges from 6 to 16 links by course.

With one crew, meet the target and finish both laps. With several crews, those that reach the target rank first, in order of their second boat's finish time. Other crews rank by links, then by the same team time. Exact ties go in A, B, C order.

### If a teammate disconnects

In **TEAM PAIRS**, the host's AI takes over an unfinished boat when its guest pilot leaves during a race or the host receives no messages from them for **16 seconds**. The boat continues from its current position with the same partner and link count. Boats that have already finished keep their names and times.

The host can choose **REMATCH** to keep substitutes. To let a friend return, choose **EDIT CREWS** to free substitute slots in the lobby. Bots added by the host stay on the grid. In Versus, a guest leaving mid-race still sends the group back to the lobby. Closing the host room ends the connection.

## Your last six seconds

Select **Replay** or press R on a race results screen. Space pauses and resumes. Click the bottom timeline or use the arrow keys to seek. The gauges show speed, energy and race progress recorded at that instant. C changes between cinematic and chase views. Esc returns to the results. LAN replays end at your own crossing. Starting the next heat replaces this in-memory clip.

## Picture and performance

On desktop, press **F11** or use the fullscreen icon on the home screen or **FULLSCREEN** in settings. Borderless fullscreen uses the current desktop resolution of the display containing the window. Toggle again on the same display to restore the previous window size where possible. System shortcuts still work. Alt+Enter and Option+Return no longer confirm menu actions.

Switch among five quality levels in the home or pause settings. The desktop frame cap follows the display containing the game window. A 165 Hz screen sets a 165 FPS ceiling. Moving the window or changing the display rate updates the cap. Disable V-sync to select a lower rate. A saved limit above the current refresh rate is clamped. Actual performance depends on hardware and quality. Web builds follow the browser's refresh schedule.

HDR on Windows and Mac requires a compatible display, system settings and graphics configuration. The game leaves system HDR settings unchanged. With HDR active, adjust peak brightness for highlights on water and paper white for text and ordinary white surfaces. Automatic values show the effective tone mapping parameters. When the reported peak falls below paper white, the game uses a conservative preset. You can also match the display manually. Browsers use SDR.

### Advanced graphics

In 1.13.0, choose **LOW, MEDIUM, HIGH, ULTRA or CINEMA**. Open the fourth tab, **ADVANCED**, in **SETTINGS** or cycle to it with **Tab**. Tap a group name and the arrows next to a value. On a keyboard, press `[` or `]` to switch groups, **↑ ↓** to select a setting and **← →** to adjust it. Confirm advances one step.

Click a setting name or press **I** or **Y** on a controller to see what it does. Inside the guide, use **← →** to change the value and **↑ ↓** or **Previous / Next** to browse. Use Back to return.

Yellow dots mark your choices. They carry over between presets. **RESET ALL** clears manual choices across all eight groups while keeping the current preset. The game still reads the 13 switches from 1.7.0 and all 60 settings from 1.8.0.

| Group | Controls |
| --- | --- |
| Display | Anti-alias, upscaling, render scale, native HUD, dynamic scale, scale target, reflections, mirror rate, frame gen |
| Light | Bounce light, shadow map, cascades, shadow range, penumbra, contact, far shadows, shadow cache, mirror shade, blend shadows |
| Ocean | Ripples, caustics, transmission, refraction, whitecaps, shore foam, FFT waves, local waves |
| Spray | Wake, mist, splash, side spray, GPU spray, lens drops, glass drops, wet surface |
| Craft | Hull detail, PBR finish, heat haze, motion blur, focus, lens flare |
| Sky | High clouds, weather, volume cloud, cloud shade, scattering, light shafts, fog, rainfall, lightning, adaptation |
| Lens | Bloom, film LUT, tonemap, fringe, grain, vignette, distortion, sharpen |
| Scene | Occlusion, screen GI, screen rays, probes |

**For longer shadows**, start with High on Windows or Ultra on Mac. Increase Shadow Range for moving boats. Enable Far Shadows for fixed scenery. Keep Shadow Cache on for sharp results with fewer redraws. With the cache off, the game draws a smaller map each frame. To stop both paths, turn off Far Shadows and Mirror Shade. Your original range and manual overrides carry over. [Preset distances](Graphics.en.md#shadow-coverage)

**For a wet race**, select RAIN, HEAVY, THUNDER or STORM in **SKY → WEATHER** and adjust nearby drops under **SKY → RAINFALL**. SUN, CLOUD, FOG, AURORA and OFF are also available. AUTO eases between fronts for each course. Wind moves rain and surface ripples without changing handling. Lightning has its own toggle. Reduced motion suppresses flashes. The hangar keeps nearby rain and lightning off.

**For steadier frame times**, update the mirror every other frame, then try reducing volume clouds or screen reflections. Dynamic scale defaults to on for Mac and Web and is optional on Windows. Set a target of 30, 45, 60, 90 or 120 FPS, or follow the active cap. AUTO aims for 60 FPS. With a 120 Hz screen and a 90 FPS limit, following the cap targets 90 FPS. All targets respect the cap. The window keeps its size.

**For crisp gauges**, keep native HUD enabled and check the scale with **F3**. FSR 1 enlarges the current frame. STP also uses information from earlier frames. Temporal upscaling handles anti-aliasing. If the device or plug-in lacks support, check the panel for a fallback to standard scaling or a lighter anti-aliasing mode. Browsers use **HIGHLIGHTS** in place of bloom and approximate shallow water and refraction. See [graphics support](Graphics.en.md) for details.

### MetalFX and frame generation on Mac

Open **SETTINGS → ADVANCED → DISPLAY**. **UPSCALING** and **FRAME GEN** are separate controls. Both upscalers require macOS 13 or later. Frame generation requires macOS 26 or later. The game checks the hardware and plug-in for each feature, so the OS version alone does not guarantee support.

| Combination | Upscaling | Frame gen | Anti-aliasing |
| --- | --- | --- | --- |
| Spatial upscaling alone | MFX S | Off | Your choice |
| Temporal upscaling | MFX T | Paused | Handled by the temporal scaler |
| Frame generation alone | Off | On | Your choice |
| Spatial upscaling with frame generation | MFX S | On | Your choice |

**Spatial upscaling** enlarges the current image. Keep MSAA, FXAA, SMAA, TAA or SSAA, or turn anti-aliasing off. Try SMAA to keep GPU costs down. SSAA draws extra pixels first. See [how render scale works](Graphics.en.md#metalfx-and-render-scale).

**Temporal upscaling** uses motion and earlier frames to steady distant rails. For sustained low FPS on a dense display, try **Medium** with **MFX Output → Auto**, then Low. Select 100% for full reconstruction. This option shares your Render Scale selection. [Compare output sizes](Graphics.en.md#metalfx-and-render-scale). Switching back to spatial upscaling restores your saved anti-aliasing and frame generation preferences. Try spatial scaling with SMAA if spray leaves trails through tight turns.

**Frame generation** defaults to off and can add one frame of input delay. On desktop, check the cap on the right of **F3 → HZ / CAP**. It must be at least 60 FPS. Keep the window in focus and start a race or play a replay. Menus, pausing and switching away suspend interpolation. Replays hide the F3 overlay, so check the status during a race first.

If an `M` code appears, switch away and back to retry the scaler, or toggle frame generation off and on. Select the affected option’s name to copy diagnostics. [Troubleshooting steps](Graphics.en.md#metalfx-startup)

While MetalFX is in use, the game suspends dynamic resolution and draws the HUD separately at the output resolution. Image quality and performance on Mac hardware still need verification.

### Hangar stills

In the desktop hangar, frame the boat and press **F9** to take a still. You can keep rotating the boat while it renders. Press **F9** again to cancel. Completed PNGs go to `Hangar` inside the game’s persistent data directory. Photos preserve the current aspect ratio with a 1,280-pixel long edge and 12 samples per pixel. The CPU traces light across the hull, moving parts, cockpit and glass. The sea and sky use the current course palette. The menu, coastline and some fine surface textures stay out of the photo.

### Read the performance overlay

During a race, press **F3** until the detailed overlay appears. Settings show your saved choices. The overlay shows what the game is running.

| Readout | Meaning |
| --- | --- |
| `AA / UPSCALE` | `MFX S + 4x MSAA` means spatial scaling with four-sample MSAA. The percentage after `MFX T` gives the reconstruction width relative to the screen. If only an AA mode appears, check the note under Upscaling. |
| **BASE / SUBMIT** | When frame generation is active, BASE counts rendered scenes per second. SUBMIT includes intermediate frames. The system and display determine how many reach the screen. |
| **FG WAITING / FG UNAVAILABLE** | For WAITING, check that you are racing with the window in focus. For UNAVAILABLE, select FRAME GEN to check device, upscaler and frame cap requirements. |
| `SCREEN` / `RENDER` | Output dimensions and the scene’s render scale and preset. For native rendering, select 100%, disable dynamic scaling and upscaling, and avoid SSAA. |
| `HZ / CAP` | Desktop refresh rate and effective frame cap. Switching fullscreen modes keeps your preset. |
| `URP / DISPLAY` | Internal rendering and actual game output. `HDR / SDR` means an HDR scene with SDR output. Windows also reports OS colour mode and bit depth. |
| `FRAME / P99` | Average frame time and the time within which about 99% of frames finish. Lower is better. Times are in milliseconds. Unavailable hardware timings appear as `--`. |

- On the detailed panel, look for the renderer beside FPS or, with frame generation selected, next to the graphics API name. If Windows reports HDR but the game outputs SDR on a dual-GPU PC, try the high-performance GPU and check the renderer and output again with F3.
- The graph covers about 1.3 seconds from left to right. Each bar shows the slowest frame completed in a 25 ms interval. On desktop, the lime line marks the time budget for the selected cap. An orange bar took more than 1.5 times that budget.
