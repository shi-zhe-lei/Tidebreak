# Tidebreak 1.13.0 graphics guide

[简体中文](Graphics.md) · [Pilot guide](Play.en.md)

In **Settings → Advanced**, select a name or press **I / gamepad Y**. The guide describes the visual change, when to use it and its approximate performance cost. Left and right change the level and update the explanation. Up and down browse adjacent entries. Back returns to the same row. Check **F3** for measured performance.

- Low, Medium, High, Ultra and Cinema supply defaults. Yellow dots mark choices that carry across all five presets. **Reset all** returns all 63 controls (62 on Android) across eight groups to the current preset. The original 13 settings from 1.7 and all 60 from 1.8.0 still load.
- Start with Medium or High. Keep the native HUD and try reducing reflections, volume clouds or shadows first. Cinema increases the render scale and enables additional screen effects for the hangar, close views and replays. Motion blur, depth of field and lightning still require explicit selection.
- Race simulation runs at 120 Hz. Weather, visual waves, wear and camera effects leave LAN rules, ghost data and replay trajectories unchanged. Droplets and exposure use short histories, so seeking may change their appearance.

## Android rendering and contact feedback

On first launch, memory, core count, graphics capabilities and total pixels select Low, Medium or High. All five presets remain selectable. Automatic 3D budgets are approximately 0.82, 1.15, 1.65, 2.30 and 3.20 megapixels with a 45% scale floor. The HUD defaults to native resolution. The first three presets leave the mirror camera off by default. Low starts with a 30 FPS limit.

Choose standard scaling or FSR 1 and Off, 2× or 4× MSAA, FXAA or SMAA. Advanced help explains device fallbacks. The Android render profile omits desktop frame generation, DLSS, MetalFX and display HDR output.

Boat contact leaves gate and final-lap messages visible. A graze throws up spray. After a hard strike, look toward the affected side of the stern in Chase view to see the smoke disperse. Contact feedback, hull damage and smoke are always active, even with old settings and phone backups. Reduced motion still softens smoke.

## Lighting, shadows and reflections

| Control | Behaviour |
| --- | --- |
| Bounce light | Approximate directional sun or moon, sky fill and light from the sea. Boats, bridges and buildings cast directional shadows on water and geometry. |
| Shadow maps | 1024, 2048 or 4096 atlas, one to four cascades and ranges of 30, 50, 80, 95, 145, 160, 200, 280, 300, 400 or 600 metres. PCF filters edges. Direct3D PCSS estimates blockers with eight samples and varies the filter radius. Other APIs use PCF. Thin rails and cascade boundaries may shimmer. |
| Contact, occlusion and indirect light | Reconstruct visible geometry from depth and trace short contact rays. Low and medium use SSAO. High estimates the horizon in eight directions with three radii, a simplified alternative to full GTAO. Screen GI samples neighbouring colours to approximate one bounce. |
| Reflections and probes | The planar camera is capped at 480, 832 or 1280 pixels wide and refreshes every one to four frames. Local cube probes use 64, 128 or 256 pixel faces, update one face at a time and swap after all six are complete. Without texture copy support, shading falls back to sky and sea colours. |
| Screen rays | March 9, 15 or 24 steps with three binary refinements, biased towards horizontal wet surfaces. Edges, distant or missed rays retain the existing reflection. Without a material buffer a deck may look wet. Offscreen objects rely on mirrors and probes. |

Routes are assembled at runtime and weather changes continuously. There are no baked lightmaps, separate diffuse probe grid or full scene dynamic GI. The custom URP materials have no real-time hardware ray tracing passes for reflections, shadows, occlusion, GI or denoising. An HDRP port would require new water, material and multi-camera implementations. The F9 still renderer is independent.

### Shadow coverage

Each entry gives the live range in metres, atlas width in pixels and cascade count. Distance is measured from the camera to the surface receiving the shadow. A crane outside the frame can shade water in front of a boat.

| Platform | Low | Medium | High | Ultra | Cinema |
|---|---|---|---|---|---|
| Windows | Off | 80 / 1024 / 2 | 160 / 2048 / 3 | 280 / 4096 / 4 | 400 / 4096 / 4 |
| Mac | Off | Off | 80 / 1024 / 2 | 160 / 2048 / 3 | 280 / 4096 / 4 |
| Web | Off | Off | Off | 50 / 1024 / 2 | 95 / 2048 / 3 |

- **Far Shadows** and **Mirror Shade** default on from High on Windows and Ultra on Mac. Web defaults both off. Live shadows are required. Mirror Shade also needs planar reflections. Hardware must support blending into a single-channel 32-bit float texture. If unavailable, live shadows continue alone.
- **Shadow Cache** stores fixed coast geometry in 16 tiles. The main view reaches up to 480, 620, 780, 960 or 1,000 m in ascending preset order, subject to fog, geometry visibility and the live range. The mirror shares static depth up to 820 m. Boats and moving blades only cast live shadows. A mirror does not render its own cascade atlas.
- Windows Cinema uses a 3072-square static map (36 MiB). Mac caps it at 2048 and Web at 1024. Turning off caching redraws a smaller chart on demand. Disabling both consumers releases it.
- **Blend Shadows** softens adjacent cascades and extends the transition into distant shadows. Windows Cinema places its nominal splits at 25, 80, 180 and 400 m. A single blend avoids darkening overlaps twice. Thin distant rails may lose detail as the map resolution falls.

## Water, spray and lens droplets

- The wind field uses a seeded Phillips spectrum, course winds and sea state. A CPU two-dimensional inverse FFT produces slopes, height and curvature. A 20 m tile uses 32², 32² or 64² samples at up to 24, 36 or 48 Hz. The original race waves remain when disabled.
- Shore foam adds broken surf around static rocks, docks and ice walls. Transmission lightens nearby water. Turning both off releases the shoreline texture. It follows mean sea level and has no effect on tides or boat physics.
- Ripples, procedural caustics, crest and shore foam, transmission and refraction have separate controls. Desktop refraction traces the transmitted direction through the actual opaque colour and depth, with distance-dependent absorption. Windows, droplets and objects outside the image cannot be recovered from this buffer. Web uses a procedural approximation.
- The local wave equation runs at 30 steps per second on a 64², 96² or 128² grid following the player. Nearby hulls and landings inject disturbances into the same grid. Medium and High sample the banks for approximate reflections. Small posts can be missed. This is a local surface solver without full three-dimensional fluid simulation.
- Wake, mist, splash and side spray are independent. GPU spray uses a reusable mesh and 15 emitter poses to compute trajectories in the vertex shader. CPU code tracks contact and builds foam ribbons. Rival spray can cross the lens. Lens wetness estimates rain, speed, boost and landing impacts without per-droplet collision tests.

## Hull, materials and wet surfaces

- **Hull detail** controls close-up fittings and the mesh transition on rival boats. The local craft has moving pushrods, thrust collars and inspection parts. Rods and collars appear within about 17 metres at medium and 24 metres at high. Rivals transition between two meshes based on distance and field of view.
- **PBR finish** blends the [hull paint](Assets/Tidebreak/Resources/Lacquer.shader) with physically based highlights at close range. Atlases supply colour, normals, roughness, metallic and occlusion data. The shader combines a GGX distribution with a Fresnel approximation and fades fine detail between 15 and 38 metres. Base paint and simple reflections remain when disabled.
- **Wet surface** responds to speed, height above water and landing impact. Medium and high add close-up beads. **Glass drops** controls canopy droplets separately, with a clearer central view from the cockpit. Impacts can trigger local scuffs, shallow dents, peripheral cracks and short smoke plumes. These visual effects leave collision shapes, handling and timing unchanged. Water film and fractures use texture and procedural approximations.

## Sky, weather and wind

Under **SKY → WEATHER**, choose OFF, AUTO, SUN, CLOUD, RAIN, HEAVY, FOG, THUNDER, STORM or AURORA. Each course cycles through four fronts in AUTO, holding for 32 seconds and blending into the next for 13. [Wind direction and drift](Assets/Tidebreak/Runtime/Art/Atmosphere.cs) drive clouds, nearby rain and surface ripples together. The waves used by race physics stay unchanged.

| Sky controls | Implementation and limits |
| --- | --- |
| Volume cloud, cloud shade | View rays take 5, 8 or 12 steps through a layer from 110 to 186 metres. Height-dependent 2D noise forms the volume. The mirror camera uses at most 5 steps. Cloud shade uses 1, 2 or 3 samples towards the main light. |
| Scattering | The sky and halo approximate Rayleigh wavelength dependence and a forward scattering phase function for Mie scattering. |
| Light shafts, fog | Each takes 2, 4 or 6 steps up to the visible surface, with a maximum integration length of 270 metres. Shafts account for clouds and also sample the directional shadow map when real-time shadows are on. |
| Rainfall, lightning | The three tiers submit 600, 1,360 or 2,640 streaks. Weather and scene depth determine visibility. THUNDER and STORM can produce localized flashes. Lightning defaults to off and reduced motion suppresses it. The hangar hides nearby rain and flashes. |

Finite sampling gives coarser cloud edges and shadows at low settings. Check appearance, nearby rain density and frame times on each target device.

## Offline hangar stills

In a Windows or Mac desktop build, press **F9** in the hangar to freeze the current view and visible craft. Press it again to cancel. Completed PNGs appear in the `Hangar` folder inside the game's persistent data directory. The default long edge is 1,280 pixels at the current aspect ratio, with 12 samples per pixel.

The [CPU path tracer](Assets/Tidebreak/Runtime/Art/HangarPhoto.cs) builds a triangle bounding volume hierarchy in the background and traces up to four bounces. It models sun occlusion, diffuse bounce, painted and metallic reflections and thin glass transmission. The still uses vertex colours and material IDs, with an analytic ocean and sky. Coastline, interface, detailed real-time textures and screen post-processing are excluded. Two denoising steps use the first surface colour, normal, material and depth to preserve edges. Complex reflections can still show noise. This feature is unavailable in browsers.

The [small capture check](Tools/README.en.md) uses `-tidephoto 1` with a 384-pixel long edge and two samples per pixel. Use `-tidephoto full` to time the default resolution and sample count. Cancellation and Mac output still require separate checks.

## HDR and camera effects

F3 **URP / DISPLAY** distinguishes internal dynamic range from active display output. The operating system, adapter, current window and display all matter. Offscreen captures are SDR. Peak and paper white apply during HDR output, which still requires a display transform even with artistic tonemapping off. The native HUD draws after scene scaling and optics and uses the display gamut and paper white in HDR. Turning it off includes the UI in scene processing unless MetalFX is active. MetalFX always draws the HUD separately.

Optics include bloom, a generated colour lookup strip, Neutral or ACES mapping, motion blur, far depth of field, chromatic aberration, film grain, vignette, distortion and sharpening. Exposure meters 48, 96 or 192 samples and blends the previous frame's estimate. Solar flare checks projected sun visibility and depth. Reduced motion suppresses flare, motion blur and lightning. Jet heat samples the opaque scene. Inactive optional full-screen effects skip the corresponding passes.

## Resolution, hardware and performance

| Control | Selection and fallback |
| --- | --- |
| Anti-aliasing | MSAA 2×, 4× or 8× falls back to supported samples. FXAA is light and SMAA preserves more edge detail. TAA uses history and motion vectors. Fast transparent spray may leave trails. SSAA renders at 150%. |
| Upscaling | FSR 1 is spatial. STP, FSR 2, DLSS and native-resolution DLAA take over anti-aliasing. The last three use Windows Direct3D 12 engine plug-ins with feature detection. Unsupported combinations use ordinary scaling while retaining the preference. F3 shows the mode. |
| MetalFX Spatial Upscaling (MFX S) | Requires a compatible Mac, macOS 13 or later and the native plug-in. Enlarges the current frame. Supports frame generation and independent MSAA, FXAA, SMAA, TAA or SSAA. |
| MetalFX Temporal Upscaling (MFX T) | Requires a compatible Mac, macOS 13 or later and the native plug-in. Uses history, depth and motion vectors to reconstruct edges. It takes over anti-aliasing and pauses frame generation. Watch for trails behind spray on tight turns. |
| Frame generation | Off by default. Requires a compatible Mac, macOS 26 or later, the native plug-in and an effective cap of at least 60 FPS. Select OFF or MetalFX Spatial Upscaling. Interpolation runs during a race or a playing replay while the window has focus. It can add one frame of input delay. |
| Dynamic scale | Auto targets 60. Select 30, 45, 60, 90, 120 or follow the cap, bounded by the current monitor and frame limit. Sustained pressure lowers resolution and recovery is gradual. SSAA and fixed-size upscale modes pause adaptive scaling. |
| Mac | New profiles consider processor, reported graphics memory and pixel count. A pixel budget limits dense displays. High uses a lighter water grid, less frequent reflections and reduced shadow cost. Saved choices take precedence. The Universal build targets Apple silicon and Intel. No physical Mac was available. |
| Browser | Skips desktop post-processing, screen lighting, probes and vendor upscalers. Keeps basic lighting, lightweight highlights and available MSAA. Uses browser timing, SDR and touch input. |

### MetalFX startup

Select upscaling or frame generation under **Display** and read the status below the controls. An unavailable feature cannot run on the current setup. An `M` code means the game attempted to start the effect. A failed scaler falls back to standard scaling. Failed interpolation leaves real frames on screen.

- Switch to a different upscaler and back to retry spatial or temporal scaling. Toggle frame generation off and on to retry interpolation. Your preferences are kept and you can stay in the game.
- If it fails again, note the mode, full code and macOS version. For example, `M59` indicates missing motion data. Open the effect guide by selecting the option name and choose **Copy Diagnostics**. This copies the OS, GPU, resolution, settings, error code and any available texture details to the clipboard. The game does not send this data. A screenshot of just the status line also works.
- During a race, check **F3 → AA / UPSCALE**. Spatial scaling shows `MFX S` with the anti-aliasing mode. Temporal scaling shows `MFX T`.

### MetalFX and render scale

**If frame rates stay low with temporal upscaling**, open **Settings → Advanced → Display**. Selecting **MFX T** changes the Render Scale control to **MFX Output**. Start with Medium and Auto. Auto selects a stable size from your preset and display dimensions to avoid rebuilding temporal history in the middle of a race.

| Preset | Approximate Auto output limit | Example at 3840 × 2160 |
| --- | ---: | ---: |
| Low | 2.07 MP | 1920 × 1080 |
| Medium | 2.80 MP | 2231 × 1255 |
| High | 4.10 MP | 2698 × 1518 |
| Ultra | 5.76 MP | 3200 × 1800 |
| Cinema | Native | 3840 × 2160 |

- Auto never exceeds the window size. Choose 67%, 75%, 85% or 100% to set the reconstruction width and height relative to the screen. 100% restores full-size output. A stored 115% runs at 100% in temporal mode. Render Scale and MFX Output use the same saved selection across modes.
- Lower settings can soften distant objects. On a dense display Auto can be lighter than 67%. Check the output dimensions under the selected control. The HUD stays at screen resolution.
- **F3 → AA / UPSCALE** shows the reconstructed width percentage after `MFX T`. The `RENDER` row gives the scene width percentage. The temporal input uses two thirds of each reconstructed dimension. At 2880 × 1800 and 75% output, MetalFX reconstructs 1440 × 900 to 2160 × 1350 before the image fills the screen.

| Selection | Scene dimensions | F3 scale |
| --- | ---: | ---: |
| MFX S with SMAA, or MFX T at 100% | 1920 × 1200 | 67% |
| MFX T at 75% | 1440 × 900 | 50% |
| MFX T on Auto, Medium | 1411 × 882 | 49% |
| MFX S with SSAA | 2880 × 1800, then reduced to 1920 × 1200 | 100% |
| Frame generation alone, without SSAA | 2880 × 1800 | 100% |
| Frame generation alone with SSAA | 4320 × 2700 | 150% |

These dimensions illustrate the rendering steps. They cannot predict a frame rate gain. MetalFX suspends dynamic resolution and draws the HUD separately at output resolution. The game remembers your manual choices when you switch modes. [Combinations and F3 status](Play.en.md#metalfx-and-frame-generation-on-mac).

The interpolator takes two scene images, depth and motion vectors. The game submits the intermediate frame and then the rendered frame on successive updates, respecting the frame cap. In F3, **BASE** counts rendered scenes and **SUBMIT** includes intermediate frames. Actual presentation rate, image quality and performance on Mac hardware still require measurement.

### Other performance features and limits

The game keeps SRP batching, merged venue geometry, distance culling, on-demand course creation and hull LOD. There is no baked course occlusion, wholesale GPU-driven rendering, instancing conversion, hardware tessellation or full asynchronous loading pipeline. Merged meshes already share submission costs. Additional buffers and subdivision require measured benefits. STP itself uses compute. FSR 3, XeSS and ray reconstruction are unavailable.

See [test instructions](Assets/Tidebreak/Tests/README.en.md). Batch results include offscreen rendering and periodic readback. They cannot predict presented desktop FPS. Missing GPU timings remain unavailable.
