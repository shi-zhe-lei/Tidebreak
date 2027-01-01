# Tidebreak 1.8.3 · MetalFX plug-in

[简体中文](README.md) · [Build and package](../README.en.md)

The [native plug-in](TideMetal.mm) uses Unity's Metal interface to access the current command buffer. It checks support for MetalFX spatial scaling, temporal scaling and frame interpolation independently. The [game bridge](../../Assets/Tidebreak/Runtime/Art/MetalBridge.cs) loads it only in the standalone Mac player. If the framework, class or device support is missing, the affected feature falls back.

## Inputs and combinations

- On compatible Macs running macOS 13 or later, select **MetalFX Spatial Upscaling** (`Upscale=6`) or **MetalFX Temporal Upscaling** (`Upscale=7`). Both take a scene image at two thirds of the output width and height. The HUD is drawn separately.
- Spatial scaling processes only the current image and keeps independent anti-aliasing. With SSAA the scene renders at 1.5 times the input dimensions, close to native output size, then downsamples to two thirds before reaching the plug-in. Temporal scaling uses history, depth and motion vectors, takes over anti-aliasing and pauses interpolation.
- Frame interpolation (`FrameGeneration=1`) needs a compatible Mac running macOS 26 or later, upscaling level 0 or 6 and an effective cap of at least 60 FPS. It runs during races or moving replays with the window focused and keeps independent anti-aliasing. F3 distinguishes base and submitted rates. See the [hardware checklist](../../Assets/Tidebreak/Tests/README.en.md).

## Build locally

Run from the repository root with Python 3.10 or later. Windows needs Unity 6000.6.3f1 with WebGL Build Support and the editor's bundled Burst LLVM 21. Clang emits intermediate code for Darwin LLD to cross-link without an Apple SDK. On macOS, install Unity and the Xcode command-line tools that provide `xcrun`.

```sh
python Tools/MetalFX/build.py -o Assets/Plugins/macOS/TideMetal.dylib
python Tools/MetalFX/build.py --verify Assets/Plugins/macOS/TideMetal.dylib
```

For a custom Unity installation, set `--unity` or `UNITY_EDITOR_PATH` to the editor path. Run the commands in the root of the project used for the Mac build. If compiling in a different checkout, copy the verified library to `Assets/Plugins/macOS/` in the build project and keep the name `TideMetal.dylib`.

[BuildMac](../../Assets/Tidebreak/Editor/Pipeline.cs) configures the library for the macOS standalone player with `AnyCPU`, disables editor loading and requests preloading at graphics initialization. A build without the library retains other scalers. Keep the binary and generated import settings local.

## Temporal workload

- Version 1.8.3 separates the temporal output size from the window. Auto uses the [preset limits](../../Graphics.en.md#metalfx-and-render-scale). Choosing 100% restores native output. Motion conversion uses the reconstruction dimensions. Unrelated quality changes reset history while retaining compatible presentation resources.
- Colour, depth and motion share one blit encoder if any of them need staging. The optional output copy still follows reconstruction. The first successful encode logs `TIDEBREAK_METALFX_TEMPORAL` with input and output sizes, per-input copy flags, `inputEncoders` and `outputCopy`. Compatible inputs are used directly.
- Once history and encoding are valid, skip the redundant full-size backup. First frames, camera cuts, missing inputs and rejected submissions still use a standard upscale. A late failure may retain the last valid image until fallback. SDR can target the final surface directly when URP permits. HDR retains the display transform.

## Failures and retries

Version 1.8.2 checks each Unity texture against the active effect’s requirements. A size, format, device or sample count mismatch reports the relevant stage. If usage flags are insufficient or the output needs private storage, the plug-in allocates a matching private texture and blits on Unity’s current command buffer. Compatible surfaces take the direct path. Temporary surfaces are reused until the presentation changes or resizes.

`TBMetalFault` reports the first failed stage per feature. Spatial, interpolation and temporal use bits 1, 2 and 32 respectively. On explicit reselection, `TBMetalRetry` clears only that fault and rejects stale callbacks. A missing command buffer leaves the fallback image on screen. Three consecutive misses report M02. Missing depth or motion data gets a grace period of three rendered frames.

| Code | Check |
| --- | --- |
| M01–M04, M19 | Device, command buffer, payload, frame parameters or texture device mismatch |
| M05–M09 | Input, output, previous colour, depth or motion texture |
| M10–M11 | Descriptor configuration or effect creation |
| M12–M15 | Allocation or copy of input and output staging textures |
| M16–M18 | Parameter binding, encoding or render callback exception |
| M50–M57 | Unity scene, resolve, colour, previous, midpoint, depth, motion or conversion shader |
| M58–M63 | Depth, motion or capture missing, payload preparation, enqueue or texture pointer failure |

**Copy Diagnostics** in the [effect guide](../../Assets/Tidebreak/Runtime/Interface/EffectGuide.cs) appears only for a failed feature. `TBMetalDetails` tries to read the current feature’s first native warning from memory. On contention, the report still includes the OS, GPU, resolution, settings and code. It does not read the log file. Log markers are `TIDEBREAK_METALFX` and `TIDEBREAK_METALFX_FAULT`.

## Verification scope

`--verify` checks both architectures, 11 exports, system library dependencies and the ad-hoc signature's code pages. You can also run it on the same library under `.app/Contents/PlugIns/` after building. Distribution signing and notarization are separate steps. Mac hardware verification is pending. Test loading, spatial and temporal scaling, interpolation and fallback. Check edges, motion vectors and frame pacing during fast turns. A Windows cross-build cannot verify those runtime behaviours.
