# From source to a portable build

[中文](README.md) · [Home](../README.en.md) · [Test matrix](../Assets/Tidebreak/Tests/README.en.md)

## Build Android ARM64

Use a desktop Player with graphics enabled to simulate a camera cutout on either side of a landscape phone. Capture both at the same resolution in separate directories.

```powershell
& .\Builds\Windows\Tidebreak.exe -batchmode -screen-fullscreen 0 -screen-width 2670 -screen-height 1200 -tidetouch phone -tideinset left -tidecapture captures/phone-left -logFile Builds/PhoneLeft.log | Out-Host
& .\Builds\Windows\Tidebreak.exe -batchmode -screen-fullscreen 0 -screen-width 2670 -screen-height 1200 -tidetouch phone -tideinset right -tidecapture captures/phone-right -logFile Builds/PhoneRight.log | Out-Host
```

When the log shows `TIDEBREAK_TOUCH Complete`, compare menus, name entry and the `race` (Auto Gas), `buttons` (Buttons) and `classic` (Slider) views. Backgrounds should extend edge to edge while controls and tap targets stay clear of the cutout. Compare `map-sector`, `map-fps` and `map-detail` at Harbour Works. Check that the position, map, sector and FPS panel remain legible in the upper left. For a tablet, omit `-tideinset` and its value and use `-screen-width 1280 -screen-height 960 -tidecapture captures/tablet -tidetouch tablet`. Verify rotation, cutout clearance and multitouch on the target device.

Android version codes multiply the game release code by ten and append one APK revision digit. Release 1.13.0 revision 7 uses `10130007`. The activity requests `sensorLandscape`. The `renderOutsideSafeArea` option allows backgrounds to extend beyond the safe area. Vulkan pre-rotation is disabled so the compositor handles rotation. The HUD emits clip space directly and honors pre-rotated targets when Unity requests them. Touch and safe areas stay in screen coordinates.

Set `AAPT` to the full path of `aapt` in the Android SDK build tools. Run `python Tools/android.py --check <apk> --aapt <path-to-aapt>` to also verify orientation and launcher icons. The icon check covers the sailboat foreground, sea background, monochrome sails for themed icons and the 66 dp safe circle. Look for `Launcher OK`.

Install the editor's Android Build Support, SDK 36, NDK and JDK. Set `UNITY` to the editor executable. Run from the repository root with a new sibling directory. Only the copy switches platforms. Staging excludes desktop GPU packages, the Mac plug-in and the MetalFX input shader.

```powershell
python Tools/android.py --stage ../TidebreakAndroid
$env:TIDEBREAK_OUTPUT = (Join-Path (Resolve-Path ..) 'Tidebreak-Android-arm64.apk')
& $env:UNITY -batchmode -nographics -quit -buildTarget Android -projectPath (Resolve-Path ../TidebreakAndroid) -executeMethod Tidebreak.Tools.Pipeline.BuildAndroid -logFile android-build.log | Out-Host
if ($LASTEXITCODE) { throw 'Android build failed' }
python Tools/android.py --check $env:TIDEBREAK_OUTPUT --aapt $env:AAPT
Remove-Item Env:TIDEBREAK_OUTPUT
```

[android.py](android.py) checks APK CRCs, ABI, managed metadata and LAN release. Use the SDK tools `apksigner verify --verbose`, `zipalign -c -P 16 4` and `aapt dump badging` for signature, alignment and device requirements. Confirm `versionCode='10130007'` in the `badging` output. The default signing key is for local installation. Configure a release key before distribution. Pass `--android <apk>` to [package.py](package.py) to include the APK in the output and checksum list.

Add `-tidemaster 1` to a Windows capture command to check the event menu, cup selection, sprint, first cup race and a local relay room. Add `-tidetouch phone` or `-tidetouch tablet` to simulate touch layouts. Look for `TIDEBREAK_MASTER Complete` in the log.

Append `-tideimpact 1` to the Windows capture command to inspect approach, contact, reduced motion and smoke clearance. Use `-tideabout 1` for the version shortcut, both About languages and mismatch screen. Check the individual developer credit **Gary_6Stones**. For the [upgrade check](../Assets/Tidebreak/Tests/README.en.md#revision-5-checklist), launch normally on a Windows test account with existing saves. Batch mode skips migration.

## Environment

Install **Unity 6000.6.3f1** with the required Windows, Mac (Mono) and Web build support in Unity Hub. Open the repository root. The package manifest and lock file describe dependencies. Let the Package Manager complete its first restore. All game assets are already in the project.

Run these commands from the repository root. Replace `Unity` with the path to the editor for this version. Create a `Builds` directory first. Wait for each step to finish and check its exit code and log. Use one editor process per project.

## Build the MetalFX plug-in for Mac

For the 1.8.3 workload comparison on a supported Mac, keep the same course, weather and window size. Run the player with `-tideprofile 1 -tidecap 60 -tidefx Upscale=7,Scale=0,FrameGeneration=0` for Medium Auto, then use `Scale=1` for full-size reconstruction. Check the [first-frame log](MetalFX/README.en.md#temporal-workload) and F3. Compare frame times and sustained FPS on the same device.

For a Mac build with MetalFX in 1.8.3, run these commands at the project root before `BuildMac`. Point `UNITY_EDITOR_PATH` to the matching Unity editor or pass `--unity` and its path to the first command. Windows needs this Unity version’s WebGL support and Burst LLVM 21. macOS needs the Xcode command-line tools.

```sh
python Tools/MetalFX/build.py --output Assets/Plugins/macOS/TideMetal.dylib
python Tools/MetalFX/build.py --verify Assets/Plugins/macOS/TideMetal.dylib
```

The [builder](MetalFX/build.py) produces a local arm64 and x86_64 library. `--verify` checks the file only. If the library is missing, [BuildMac](../Assets/Tidebreak/Editor/Pipeline.cs) logs a warning and retains standard scaling. Distribution signing and notarization are separate from the plug-in’s ad hoc signature. Compatible devices require macOS 13 or later for [spatial or temporal scaling](MetalFX/README.en.md) and macOS 26 or later for frame generation. Hardware validation on Mac is pending.

## Test and build

The commands below use two Unity job workers. PlayMode requires a graphics device. The LAN test script starts one process per human slot and requests 480×270 and one job worker per process, with below-normal priority on Windows. The host simulates the bots. Two processes can cover a six-boat grid for routine checks.

```sh
Unity -batchmode -job-worker-count 2 -nographics -projectPath . -runTests -testPlatform EditMode -testResults Builds/EditMode.xml -logFile Builds/EditMode.log
Unity -batchmode -job-worker-count 2 -projectPath . -runTests -testPlatform PlayMode -testResults Builds/PlayMode.xml -logFile Builds/PlayMode.log
Unity -batchmode -job-worker-count 2 -nographics -projectPath . -buildTarget Win64 -executeMethod Tidebreak.Tools.Pipeline.Build -quit -logFile Builds/Windows.log
Unity -batchmode -job-worker-count 2 -nographics -projectPath . -buildTarget OSXUniversal -executeMethod Tidebreak.Tools.Pipeline.BuildMac -quit -logFile Builds/Mac.log
Unity -batchmode -job-worker-count 2 -nographics -projectPath . -buildTarget WebGL -executeMethod Tidebreak.Tools.Pipeline.BuildWeb -quit -logFile Builds/Web.log
```

[Pipeline.cs](../Assets/Tidebreak/Editor/Pipeline.cs) sets up the scene and URP profiles. The default output paths are `Builds/Windows/Tidebreak.exe`, `Builds/macOS/Tidebreak.app` and `Builds/Web`. Set the `TIDEBREAK_OUTPUT` environment variable to override the destination for one export. You can also switch to the target platform and use the editor's Tidebreak menu.

The Mac build includes Intel and Apple silicon code. The postprocessor adds a local-network purpose message and refreshes the local signature. Packaging checks architectures, resource hashes and the main executable's permissions. For public distribution, sign with a developer identity and notarize the build. See [Unity's macOS distribution guide](https://docs.unity3d.com/2022.2/Documentation/Manual/macos-building-notarization.html).

## Package desktop and Web players

Use Python 3.10 or later. Point `--out` at a new or empty directory. Either desktop target may be omitted. The uncompressed Web build provides the browser client served by desktop hosts.

```sh
python Tools/package.py --windows Builds/Windows --mac Builds/macOS/Tidebreak.app --web Builds/Web --out Builds/Release
```

The output includes an offline page, selected desktop ZIPs, an optional APK, player guides, font licences and `SHA256SUMS.txt`. Keep `Web` next to the executable or `.app`. Build all four targets from one release. Release 1.13.0 uses LAN protocol v6. Select the main menu version or open **Settings → About**. Racing, watching and pairing require the same full release number. If a room shows a version mismatch, update both devices. Reopen the invitation from the updated desktop host in a browser.

This [loopback example](../Assets/Tidebreak/Tests/README.en.md) starts two desktop processes to check two heats with three crews.

```sh
python Tools/room_test.py Builds/Windows/Tidebreak.exe --seats 6 --bots 4 --relay --heats 2 --logs Builds/CheckCrews
```

`--seats` counts all 2–6 boats. `--bots` defaults to zero and fills slots after the human pilots. Keep at least one human host. `--relay` requires 2, 4 or 6 boats. The default uses a direct invitation. Add `--discover` to join by UDP announcement, which requires exactly two human slots.

The [relay departure test](relay_drop_test.py) launches a host and a guest who stays in a six-boat relay. Check that AI takes over a departing player's seat after a deliberate exit and again after a silent timeout. Use a new log directory for each run.

```powershell
python Tools/relay_drop_test.py Builds/Windows/Tidebreak.exe --logs Builds/RelayLeave
python Tools/relay_drop_test.py Builds/Windows/Tidebreak.exe --logs Builds/RelayTimeout --timeout
```

To wrap only the Web export, run the following command.

```sh
python Tools/web.py Builds/Web Builds/Windows/Web --offline Builds/Tidebreak-Offline.html
```

## Check graphics and capture a preview

In 1.8.3, `-batchmode -tidegraphics 1` checks the 61 controls and reset behavior. Offscreen tests bypass the MetalFX presentation path. On a compatible Mac, launch the desktop player with `-tideprofile 2 -tidecap 60 -tidefx Upscale=6,FrameGeneration=1` and keep its window focused. Try `-tidefx Upscale=6,Antialias=7,FrameGeneration=1` for spatial scaling with SSAA and interpolation. With `-tidefx Upscale=7,FrameGeneration=1`, temporal upscaling should take over anti-aliasing and pause interpolation. Use `-tidefx Upscale=0,FrameGeneration=1` to check frame generation alone. These arguments request settings. Follow the [hardware checklist](../Assets/Tidebreak/Tests/README.en.md) to check capability logs and F3 and record base and submitted rates separately.

Omit `-batchmode` for desktop Mac checks. `-tidecap` sets a target for this run only. Interpolation still checks the game's effective cap. Read device support from `TIDEBREAK_METALFX`. In `TIDEBREAK_PRESENT`, check `mode`, `fg`, `baseSample` and `submitted` for the active mode, interpolation, sampled base FPS and submitted FPS. `TIDEBREAK_PROFILE_UNAVAILABLE` means the run lacked a valid desktop capture. Exclude it from display measurements.

Presets 0–4 map to LOW, MEDIUM, HIGH, ULTRA and CINEMA. Run CINEMA first, then override individual settings with `-tidefx`. Separate [Effect names](../Assets/Tidebreak/Runtime/Interface/GraphicsOptions.cs) with commas. The second run below sets wet surfaces to high and heat haze to low. Benchmarks default to a fixed scale. Add `Adaptive=1` to test dynamic scaling. The offscreen `-tideseconds` range is 12 to 120 seconds. Check the settings hints and the F3 overlay. Record GPU model, graphics API, internal scale, target FPS and effective modes. See [graphics support](../Graphics.en.md) for platform differences.

```sh
Builds/Windows/Tidebreak.exe -batchmode -tidebench 4 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Cinema.log
Builds/Windows/Tidebreak.exe -batchmode -tidebench 4 -tidefx "Wet=3,Heat=1" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Wet.log
```

Use `Builds/Windows/Tidebreak.exe -batchmode -tidephoto 1 -logFile Builds/Photo.log` for a desktop photo check. This writes an image with a 384-pixel long edge and two samples per pixel. Look for `TIDEBREAK_PHOTO verified`. Check full-size capture with `-tidephoto full` and cancellation separately with F9.

You can [render offscreen previews of several courses and advanced settings](../Assets/Tidebreak/Tests/README.en.md). Set `TIDEBREAK_SAMPLE_GRAPHICS` to a full PNG output path, run EditMode with graphics enabled and unset it afterwards. To compare fixed scales, select **RESET ALL**, turn off dynamic resolution and record `SCREEN` and `RENDER` in the detailed F3 overlay.

Starting with 1.6.5, you can [export a touch control preview](../Assets/Tidebreak/Tests/README.en.md) in the editor. Auto Gas is now the default. Drag horizontally on the left and use brake, boost and jump on the right. To check the original 1.6.5 vertical control, choose **Settings → Pilot → Touch Layout → Slider**. Check steering and jumping together on a multitouch device in all three layouts.

In 1.6.4, [export wake samples](../Assets/Tidebreak/Tests/README.en.md) in the editor to compare spray in consecutive frames and inspect a turn and two boats at night.

These examples require a graphics device. `-tidecapture` renders each screen to a PNG. `-tidebench` takes a preset from 0 to 4, warms up the renderer and times about 12 seconds with a GPU readback every fourth frame. This measures offscreen rendering. Screen refresh, compositing and presentation latency need separate measurements.

```sh
Builds/Windows/Tidebreak.exe -batchmode -tidecapture Builds/Views -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -logFile Builds/Views.log
Builds/Windows/Tidebreak.exe -batchmode -tidecapture Builds/Water -tidewater 1 -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -logFile Builds/Water.log
Builds/Windows/Tidebreak.exe -batchmode -tidebench 2 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Bench.log
Builds/Windows/Tidebreak.exe -tideprofile hdr -logFile Builds/Display.log
```

The water test simulates a long menu visit, an in-place 90-degree turn and sustained drags in all six venues. Offscreen benchmarks temporarily bypass the normal display cap. The last command uses a desktop window to report refresh, frame cap, HDR support, output state and pixel format. It toggles in-game HDR twice when available, leaving game preferences and system display settings untouched. Append `-force-d3d11` or `-force-d3d12` to test either Windows backend. On multi-GPU machines, [Unity’s `-force-device-index` option](https://docs.unity3d.com/6000.0/Documentation/Manual/PlayerCommandLineArguments.html) selects a rendering device for this run. Verify the model and active output in the log. Adapter order varies by machine. The OS reading uses [DisplayConfigGetDeviceInfo](https://learn.microsoft.com/en-us/windows/desktop/api/winuser/nf-winuser-displayconfiggetdeviceinfo) and shows `--` when unavailable.

For a 30-second, 60 FPS gameplay clip, choose a fresh capture directory. Raw 1080p frames need about 11.2 GB of free space. Mixing and encoding require NumPy and FFmpeg with H.264 and AAC encoders.

```sh
Builds/Windows/Tidebreak.exe -batchmode -tidefilm Builds/Film -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Film.log
python Tools/preview.py Builds/Film Builds/Gameplay.mp4
```

Use a fresh directory and filename per recording. Choose `-tideextras 1` for a 14-second hangar and finish reel, `-tideextras 2` for 30 seconds of Voyage Cup racing or `-tideextras 3` for 14 seconds of model details and cockpit driving. The mixer reads the captured cue track.

Run two graphics-enabled desktop batch players over loopback. Supply an executable or Mac app and a new log folder. Keep the matching sibling `Web` folder. Use `--course 0` through `5` to select a course. Omit `--portrait` for landscape.

```sh
python Tools/watch_test.py "Build/Tidebreak.exe" --logs Logs/watch-ice --course 2 --portrait
```

The host fills all five spare team slots with bots. A viewer on a separate port checks the six cameras, boat selection, leader tracking and exit. Keep captures and logs local because the sharing screen includes the test link.

For a desktop build, append `-tideshare 8` to a screenshot command. Keep `-batchmode`, a graphics device and the matching sibling `Web` folder. The server listens on loopback for eight seconds for download checks, then a simulated phone exercises pairing, settings, preview and race resumption. Look for `TIDEBREAK_SHARE Complete`. From the repository root, run `node Tools/mobile_preview_test.cjs` with Node.js 18 or newer for canvas, cancellation and background tests. Check real phone scanning and browser compatibility separately.

Check layout, encoding retries and departure handling in Node.js. The last command requires Linux with WebGL 2 and WebKitGTK MiniBrowser. Supply the local executable. The loopback fixture validates actual same-origin headers, landscape and portrait JPEGs and a departure message. Test Apple devices separately.

```sh
node Tools/webkit_test.cjs
node Tools/mobile_preview_test.cjs
node Tools/leave_test.cjs
xvfb-run -a python3 Tools/webkit_frames.py /path/to/MiniBrowser
```

For the 1.13.0 [phone pairing](../Play.en.md#mobile-solo-and-live-preview) check, verify that both sides agree before exchanging settings. On the computer, change quality, camera and mute individually, then restore a full backup. Check that the phone automatically applies and syncs the results without further prompts. Test the preview switch separately and disconnect from the phone. Solo play should continue.

Append `-tidecraft 1` to a screenshot command to inspect all six liveries, details and four driving cameras. Use `-tidevista 1` for the Voyage Cup or `-tidevista classic` for the revised Ember Strait and Polar Sound. Use `-tidevista all` to capture all six races from grid to finish replay. The check fails on a collision or unfinished race. Choose `-tidecourse 0` through `-tidecourse 5` for the initial venue or the benchmark. Run `-tidecapture Builds/Cards -tidecards 1` at a 2:1 aspect ratio to regenerate six HUD-free postcards. Use `-tidecards survey` instead to include four extra views per venue for checking waterlines and silhouettes. Check `Coasts.png` for stray countdowns or instruments, then copy changed 512 × 256 tiles to the matching atlas under Resources, keeping the full 1024 × 768 resolution with mipmaps enabled and power-of-two resampling disabled.

## Models and offline gallery

Use Python with NumPy. This PowerShell example assumes `$Unity` points to the editor executable and the working directory is the project root. Use fresh output paths.

```powershell
$env:TIDEBREAK_MODELS = Join-Path $PWD 'Builds/RigSamples'
& $Unity -batchmode -job-worker-count 2 -nographics -projectPath . -buildTarget Win64 -executeMethod Tidebreak.ModelExport.Dump -quit -logFile Builds/Rigs.log
python Tools/models.py Builds/RigSamples Builds/Models
python Tools/showroom.py Builds/Models Builds/Tidebreak-Showroom.html
python Tools/check_models.py Builds/Models Builds/Tidebreak-Showroom.html
```

Wait for the editor to exit and check for six `TIDEBREAK_MODEL` entries before running Python. [ModelExport](../Assets/Tidebreak/Runtime/Art/ModelExport.cs) samples the actual shell, cockpit and moving parts. [models.py](models.py) exports glTF 2.0 in metres, with +Y up and the bow along −Z. Each file contains a looping steering check and counter-rotating impellers. Standard materials approximate the game shaders. Instruments stay at idle. Live input, water reflections and telemetry belong to the game.

[showroom.py](showroom.py) compresses all six GLBs into the [gallery template](showroom.html). Open the generated HTML in a browser with WebGL 2 and DecompressionStream. Use Left / Right or 1–6 for liveries, Up / Down for details, drag to orbit, scroll or pinch to zoom and double-click to reset. Toggle the canopy, animation or wireframe. It works offline without a server. [check_models.py](check_models.py) checks index bounds, degenerate triangles, normals, loop continuity, impeller direction and trim symmetry. It also compares each embedded payload to the corresponding GLB byte for byte.

## Optional asset regeneration

| Tool | Requirements and output |
| --- | --- |
| [score.py](score.py) | NumPy for seven music tracks, ambience, motor and cue WAVs |
| [field.py](field.py) | NumPy and Pillow for the tileable water texture |
| [emblem.py](emblem.py) | Pillow for the application icon |
| [laminate.py](laminate.py) | Python standard library to generate `Laminate.png`, `LaminateDetail.png`, `LaminateMask.png`, `SprayFilm.png` |
| [letters.py](letters.py) | Pillow for `Letters.png` and `Metrics.bytes` generated from runtime text |

Pass three TTF paths to `python Tools/letters.py` in this order. Use [Barlow Bold](https://github.com/google/fonts/tree/main/ofl/barlow), [Barlow Condensed ExtraBold Italic](https://github.com/google/fonts/tree/main/ofl/barlowcondensed), [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc) (variable font). See [ThirdParty](../ThirdParty) for font licences.

In 1.6.3, the 2048 × 2048 `Letters.png` atlas keeps regular glyphs in the alpha channel and stores the hangar digits 0–9 in the red channel. Both sets of italic digits use Barlow Condensed ExtraBold Italic at 120 pixels per em for standard text and 800 pixels per em for the large hangar number. Regenerate `Metrics.bytes` alongside the atlas to include the hangar digits as `face 3`.
