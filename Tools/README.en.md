# From source to a portable build

[中文](README.md) · [Home](../README.en.md) · [Test matrix](../Assets/Tidebreak/Tests/README.en.md)

## Environment

Install **Unity 6000.6.3f1** with the required Windows, Mac (Mono) and Web build support in Unity Hub. Open the repository root. The package manifest and lock file describe dependencies. Let the Package Manager complete its first restore. All game assets are already in the project.

Run these commands from the repository root. Replace `Unity` with the path to the editor for this version. Create a `Builds` directory first. Wait for each step to finish and check its exit code and log. Use one editor process per project.

## Test and build

```sh
Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Builds/EditMode.xml -logFile Builds/EditMode.log
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Builds/PlayMode.xml -logFile Builds/PlayMode.log
Unity -batchmode -nographics -projectPath . -buildTarget Win64 -executeMethod Tidebreak.Tools.Pipeline.Build -quit -logFile Builds/Windows.log
Unity -batchmode -nographics -projectPath . -buildTarget OSXUniversal -executeMethod Tidebreak.Tools.Pipeline.BuildMac -quit -logFile Builds/Mac.log
Unity -batchmode -nographics -projectPath . -buildTarget WebGL -executeMethod Tidebreak.Tools.Pipeline.BuildWeb -quit -logFile Builds/Web.log
```

[Pipeline.cs](../Assets/Tidebreak/Editor/Pipeline.cs) sets up the scene and URP profiles. The default output paths are `Builds/Windows/Tidebreak.exe`, `Builds/macOS/Tidebreak.app` and `Builds/Web`. Set the `TIDEBREAK_OUTPUT` environment variable to override the destination for one export. You can also switch to the target platform and use the editor's Tidebreak menu.

The Mac build includes Intel and Apple silicon code. The postprocessor adds a local-network purpose message and refreshes the local signature. Packaging checks architectures, resource hashes and the main executable's permissions. For public distribution, sign with a developer identity and notarize the build. See [Unity's macOS distribution guide](https://docs.unity3d.com/2022.2/Documentation/Manual/macos-building-notarization.html).

## Package desktop and Web players

Use Python 3.10 or later. Point `--out` at a new or empty directory. Either desktop target may be omitted. The uncompressed Web build provides the browser client served by desktop hosts.

```sh
python Tools/package.py --windows Builds/Windows --mac Builds/macOS/Tidebreak.app --web Builds/Web --out Builds/Release
```

The output includes a single offline HTML file, a ZIP for each desktop target, the pilot guides, font licences and `SHA256SUMS.txt`. Windows also gets a ready-to-run folder. Keep `Web` next to the executable or `.app`. Verify multiplayer with the [multi-process test](../Assets/Tidebreak/Tests/README.en.md).

To wrap only the Web export, run the following command.

```sh
python Tools/web.py Builds/Web Builds/Windows/Web --offline Builds/Tidebreak-Offline.html
```

## Check graphics and capture a preview

These examples require a graphics device. `-tidecapture` renders each screen to a PNG. `-tidebench` takes a preset from 0 to 3, warms up the renderer and times about 12 seconds with a GPU readback every fourth frame. This measures offscreen rendering. Screen refresh, compositing and presentation latency need separate measurements.

```sh
Builds/Windows/Tidebreak.exe -batchmode -tidecapture Builds/Views -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -logFile Builds/Views.log
Builds/Windows/Tidebreak.exe -batchmode -tidecapture Builds/Water -tidewater 1 -screen-fullscreen 0 -screen-width 1440 -screen-height 900 -logFile Builds/Water.log
Builds/Windows/Tidebreak.exe -batchmode -tidebench 2 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Bench.log
Builds/Windows/Tidebreak.exe -tideprofile hdr -logFile Builds/Display.log
```

The water test simulates a long menu visit, an in-place 90-degree turn and sustained drags in all three venues. Offscreen benchmarks temporarily bypass the normal display cap. The last command uses a desktop window to report refresh, frame cap, HDR support, output state and pixel format. It toggles in-game HDR twice when available, leaving game preferences and system display settings untouched. Append `-force-d3d11` or `-force-d3d12` to test either Windows backend. On multi-GPU machines, [Unity’s `-force-device-index` option](https://docs.unity3d.com/6000.0/Documentation/Manual/PlayerCommandLineArguments.html) selects a rendering device for this run. Verify the model and active output in the log. Adapter order varies by machine. The OS reading uses [DisplayConfigGetDeviceInfo](https://learn.microsoft.com/en-us/windows/desktop/api/winuser/nf-winuser-displayconfiggetdeviceinfo) and shows `--` when unavailable.

For a 30-second, 60 FPS gameplay clip, choose a fresh capture directory. Raw 1080p frames need about 11.2 GB of free space. Mixing and encoding require NumPy and FFmpeg with H.264 and AAC encoders.

```sh
Builds/Windows/Tidebreak.exe -batchmode -tidefilm Builds/Film -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile Builds/Film.log
python Tools/preview.py Builds/Film Builds/Gameplay.mp4
```

Append `-tideextras 1` to the capture command for a 14-second look at the hangar and finish replay. Use a new directory and output filename. The mixer selects the soundtrack from the frame count.

## Optional asset regeneration

| Tool | Requirements and output |
| --- | --- |
| [score.py](score.py) | NumPy for four music tracks, ambience, motor and cue WAVs |
| [field.py](field.py) | NumPy and Pillow for the tileable water texture |
| [emblem.py](emblem.py) | Pillow for the application icon |
| [letters.py](letters.py) | Pillow for `Letters.png` and `Metrics.bytes` generated from runtime text |

Pass three TTF paths to `python Tools/letters.py` in this order. Use [Barlow Bold](https://github.com/google/fonts/tree/main/ofl/barlow), [Barlow Condensed ExtraBold Italic](https://github.com/google/fonts/tree/main/ofl/barlowcondensed), [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc) (variable font). See [ThirdParty](../ThirdParty) for font licences.
