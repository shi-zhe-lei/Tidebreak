# Tidebreak 1.8.1 · MetalFX plug-in

[简体中文](README.md) · [Build and package](../README.en.md)

The [native plug-in](TideMetal.mm) uses Unity's Metal interface to access the current command buffer. It checks support for MetalFX spatial scaling, temporal scaling and frame interpolation independently. The [game bridge](../../Assets/Tidebreak/Runtime/Art/MetalBridge.cs) loads it only in the standalone Mac player. If the framework, class or device support is missing, the affected feature falls back.

## Inputs and combinations

- On compatible Macs running macOS 13 or later, select **MetalFX Spatial Upscaling** (`Upscale=6`) or **MetalFX Temporal Upscaling** (`Upscale=7`). Both take a scene image at two thirds of the output width and height. The HUD is drawn separately.
- Spatial scaling processes only the current image and keeps independent anti-aliasing. With SSAA the scene renders at 1.5 times the input dimensions, close to native output size, then downsamples to two thirds before reaching the plug-in. Temporal scaling uses history, depth and motion vectors, takes over anti-aliasing and pauses interpolation.
- Frame interpolation (`FrameGeneration=1`) needs a compatible Mac running macOS 26 or later, upscaling level 0 or 6 and an effective cap of at least 60 FPS. It runs during races or moving replays with the window focused and keeps independent anti-aliasing. F3 distinguishes base and submitted rates. See the [hardware checklist](../../Assets/Tidebreak/Tests/README.en.md).

## Build locally

Run from the repository root with Python 3.10 or later. Windows needs Unity 6000.6.3f1 with WebGL Build Support and the editor's bundled Burst LLVM 21. Clang emits intermediate code for Darwin LLD to cross-link without an Apple SDK. On macOS, install Unity and the Xcode command-line tools that provide `xcrun`.

```sh
python Tools/MetalFX/build.py -o Builds/Native/TideMetal.dylib
python Tools/MetalFX/build.py --verify Builds/Native/TideMetal.dylib
```

`-o` also accepts an absolute path. For a custom Unity installation, set `--unity` or `UNITY_EDITOR_PATH` to the editor path. Copy the verified library to `Assets/Plugins/macOS/` in the Mac build's project copy. [Configure the plug-in](https://docs.unity3d.com/6000.6/Documentation/Manual/plug-in-inspector.html) for macOS standalone only, covering Intel x64 and Apple silicon. Keep the file name `TideMetal.dylib` to match the game's `TideMetal` import. Keep the binary local.

## Verification scope

`--verify` checks both architectures, eight exports, system library dependencies and the ad-hoc signature's code pages. You can also run it on the same library under `.app/Contents/PlugIns/` after building. Distribution signing and notarization are separate steps. Mac hardware verification is pending. Test loading, spatial and temporal scaling, interpolation and fallback. Check edges, motion vectors and frame pacing during fast turns. A Windows cross-build cannot verify those runtime behaviours.
