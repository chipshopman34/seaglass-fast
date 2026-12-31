# Changelog

## Seaglass Fast 0.9.9 · 31 December 2026

This Windows prerelease collects the changes since public version 0.9.3. **Beer RR and Neural Rendering start off**, including in all six city presets. Fresh installs use native 1440p with frame generation off. Upgrading keeps saved choices.

### Rendering and loading

- Group wake requests for command recording workers. Reuse unchanged vertex bindings and stencil state, and skip repeated interface lookups during draw submission.
- Batch CPU visibility checks on supported game builds and prioritize recording work needed by the next frame.
- Reuse ray tracing scratch space and limit temporary buffers while decoding large textures. Prefer recently active workers for background callbacks.
- Limit waits on optional shader variants to 8 ms per frame when a usable base pipeline exists. Required shaders still finish before use.
- Release unused GPU tiles sooner near the memory target. The separate low-memory graphics setting remains optional.

### Lighting and image quality

- Use the shadow tile average when a detailed visibility entry is missing. Include both halves of a full-resolution tile.
- Select reflection coordinates per ray on mixed surfaces. Check texture lifetimes and use depth information to distinguish mirrors from the main view when available.
- Read a single source pixel when preparing full-resolution SDR input for optional Neural Rendering. Retain the previous sampling path for HDR or different source and model sizes.
- Add an optional RTX 50 workaround for crashes when glass breaks. It skips one effect and may change how damaged windshields look.

### Launcher and controls

- Add a reversible **PS5 Pro 1440p** graphics preset. It uses nine overrides on a Series X base. Switching back restores previous values.
- Keep F10 changes in sync with the launcher.
- Enable **Exit Game** in the main pause menu on supported copies of build 1.0.2.1 when its compatibility checks pass. Save before confirming.
- Build the renderer in `Fast099-v1` and keep the existing save, profile and cache folders. Previously compiled pipelines may need to rebuild.

### City flight

The local 0.9.9 build averaged **43.46 FPS** against **42.28 FPS** on 0.9.8 at native 1440p. The 1% low fell from 33.99 to 32.10 FPS with one 76 ms frame. Neural Rendering was on for both runs. Beer RR and frame generation were off. Both runs had elevated background load. This is one timed pass per version, with no direct comparison to 0.9.3.

[Chart and conditions](docs/benchmarks-099.md) · [Per-second results](docs/city-099.csv) · [Credits](NOTICE.md)

## Seaglass Fast 0.9.3 · 29 December 2026

Seaglass 0.9.3 adds a Beer RR filter for distant lights, a fix for gaps between near and distant trees, and two loading options. You can also save a local stutter report after a session. Average FPS stayed within 1% of 0.9.2 in both city tests.

### Changes

- Added a filter for isolated bright lights before Beer RR and adjusted how High and Ultra tree detail transition to distant trees.
- Reduced temporary caching during startup on eligible PCs. Repeat loads can now read ahead using the previous session’s file access pattern.
- Added an optional local frame report that groups long frames and lists nearby GPU, pipeline and memory activity.
- Added optional filtering for rain motion at 2× frame generation. The experimental foliage depth pass also has its own switch. Both start off.
- The managed installer builds in `Fast093-v1`. Upgrades keep the existing profile, saves and cache. The previous renderer folder stays in place.

[City benchmark](docs/benchmarks-093.md) · [Individual runs](docs/city-093.csv)

## Seaglass Fast 0.9.2 · 29 December 2026

This prerelease follows public version 0.9.0. Fresh installs still start at native 1440p with frame generation, Neural Rendering and Beer RR off.

[View the 1440p comparison with 0.9.0](docs/benchmarks-092.md) and [the eight timed passes](docs/city-092.csv). Average FPS was effectively unchanged in both modes.

### Graphics

- Choose **Use Fast → Graphics → Seaglass Fast options → More experiments** for [four new controls](README.md#new-in-092). Water tracking starts checked and only runs with Beer RR and water reflections. The streetlight shadow wait, smaller flares and measured exposure for DLSS K are opt-in. Measured exposure requires ray reconstruction off.
- **Reduce road light trails** uses a revised vehicle shadow filter with new checks for foliage and indirect light. It remains optional.
- Correct the ray tracing address used for lamp shadows. Changes to **Ray-traced sun shadows** take effect after a restart. The fog shader waits for shared depth values before reading them.

### Renderer and startup

- Adaptive frame pacing starts enabled for FPS limits up to 120. With Reflex enabled and the game consistently reaching its cap, the renderer can wait before sampling input.
- New profiles and presets use eight render workers on RTX 50 systems with at least 16 GiB of reported video memory and 16 logical processors. Other systems start with six. Saved and imported profiles retain their worker count.
- Prefer quick builds for the top-level ray tracing structure, keep small geometry queries in local storage and reuse decoder scratch space for consecutive matching inputs.
- Combine duplicate buffer requests, release discarded textures outside a shared lock and skip cleanup when enough space is free. Startup now recognizes eleven more driving shader pairs within the existing preparation budget.

Windows reported a bugcheck during local development. The cause remains unknown. The experimental parallel compute path tested at the time was removed from this prerelease.

### Upgrade

Extract the new launcher in a fresh folder and choose **Use Fast**. Setup builds the renderer under `%LOCALAPPDATA%\SeaglassLauncher\Fast092-v1`. Saves, profiles and the local cache stay in place. Some shaders may need to rebuild. See [installation instructions](README.md#install-or-update) and [source credits](NOTICE.md).

## Seaglass Fast 0.9.0 · 28 December 2026

This pre-release combines the 0.8.9, 0.8.10 and tuned 0.8.11 development builds. The previous public version was 0.8.8 Hotfix 1.

### Start here

- New profiles open at native 1440p with frame generation, Neural Rendering and Beer RR off. Existing settings, saves and compatible cache entries stay in place.
- Choose **Graphics → City profiles** for six tested combinations of DLSS Native, Ultra Quality, 30 FPS or uncapped 2× generation, and optional NR. Only the last preset requests NR. A compatible RTX 50 GPU and a separate NVIDIA NR runtime are required for that preset.
- See [the day and night comparisons](docs/benchmarks.md) for all measurements, internal resolutions, five-second samples and test limitations.

### Renderer and startup

- Use the selected RTX 50 shader settings for both preparation and play. The renderer checks the adapter, wave size and applicable shader programs. Other GPU families keep the standard path.
- Batch consecutive binding commands in their original order and reuse completed work buffers. Synchronize GPU writes before readback.
- Prepare selected ray tracing passes and DLSS features during loading when memory permits. Fall back to preparing them on demand if the actual frame size differs.
- Continue past the startup screen after four minutes without a new pipeline completion. Background preparation continues. Drawing can still wait for a required pipeline.
- Reuse tiled texture memory, bound preventive cleanup and keep compatible pipeline entries. A shader variant, renderer or driver change may require fresh preparation.
- Improve streaming lookups, rendering queue selection, short input handling and diagnostics for stack overflows. Some performance controls remain experimental.

### Lighting and picture quality

- Recover road lighting behind moving vehicles, stabilize glass with Beer RR and add guarded sun shadow filtering on compatible drivers.
- Keep the fallback shader for affected NVIDIA drivers. Check the original shader and its variant before using the optional steady sun filters.
- Keep the previous headlight, local shadow and lamp filtering controls. Try the optional long lighting history, moving sun filter, vehicle shadow recovery or alternate fog and exposure shaders individually in **More experiments**.

### Upgrade

Extract the new launcher into its own folder and choose **Use Fast**. Setup builds the updated renderer under `%LOCALAPPDATA%\SeaglassLauncher\Fast090-v1`. The user data and shader cache remain outside that folder. Existing custom renderer selections stay intact. The optional traffic and police settings remain independent and off on fresh installs.

### Test conditions

The six timed runs used the tuned 0.8.11 candidate on one RTX 5080 and Ryzen 7 7800X3D with driver 621.47. They exclude loading. Application submissions include generated frames and cannot confirm the display rate. The native version comparison used a separate set of runs with heat haze enabled. See [measurements and limitations](docs/benchmarks.md).

## Seaglass Fast 0.8.8 Hotfix 1

### What changed

- Fixed DirectX 12 texture transitions used by Ray Reconstruction and sharpening. Mixing two ways of tracking the same textures caused graphics errors.
- On RTX 50 series GPUs running Windows, the renderer now waits for pending uploads before it changes the memory mapping for textures and geometry.
- If DirectX rejects a command list, the log now includes the queue, list ID and available pipeline details.

### How to update

1. Close the game and launcher. Download **Seaglass-Fast-Testers.zip** again and extract it to a new folder.
2. Open **Seaglass.exe** and check that the title says **0.8.8 Hotfix 1**. Choose **Use Fast** and press **Play**.
3. Allow setup to build the updated renderer once. Keep your existing saves, settings and cache. Setup checks the cache and may prepare missing shaders. A manually selected external renderer stays selected until you choose **Use Fast**.

### Testing

On an RTX 5080, the texture transition and tile mapping errors seen in the original diagnostic run cleared during testing. The final build opened the in-game phone at native 1440p with Beer RR on and frame generation off. Other DirectX validation errors remain. The original garage crash was intermittent, so this test cannot confirm that every occurrence is fixed.

If you still see an exit code, include the code, GPU, driver and what you were doing. Check the last lines of the session's stderr.log and remove personal paths before sharing.

## Seaglass Fast 0.8.8

This pre-release brings the lighting, streaming and launcher changes since 0.8.5 together. It includes a fix for the full-screen shimmer seen in early 0.8.8 testing with Beer RR.

### Reflections and lighting

- **Beer RR** uses the reflection handling from 0.8.7. An early 0.8.8 build could reject valid reflection data, reset the image repeatedly and eventually switch Beer RR off. The fix keeps the existing fallback for genuine failures.
- **Headlights and taillights** keep more detail from the previous frame when brightness changes. Thin foliage uses less of that history to reduce trails.
- **Local shadows** on walls and roads are protected when another view clears the same shadow map. A new filter smooths lamp shadow edges as you move the camera.

### Loading and frame pacing

- Completed pipelines become available to the game sooner. Background compilation during play still defaults to two workers.
- Texture streaming reuses more buffers, avoids duplicate uploads and releases idle memory under pressure. Interrupted reads can retry.
- The renderer skips redundant waits and updates texture bindings more safely while new scenery loads. Automatic worker counts respect the CPU cores assigned to the process.

### New controls

Choose **Use Fast** and open **Graphics → Seaglass Fast options**. Headlight stabilization, local shadow protection and smooth lamp shadows start on. Ray Reconstruction preset E, the extended GPU queue and the separate HUD for DLSS frame generation start off. The HUD experiment requires supported SDR frames. Hide F9 and F10 to try it.

### Install or update

1. Download **Seaglass-Fast-Testers.zip**, extract it to a new folder and open **Seaglass.exe**.
2. Select your own game files, choose **Use Fast** and press **Play**. Setup now downloads the same verified VODKA 0.9.1 source revision from the VODKA Continued mirror.
3. Keep your existing Seaglass data and cache folders. Public builds share saves and settings. The new renderer builds separately and may need to prepare some shaders again.

For Beer RR on a compatible RTX card, choose **Graphics → Image reconstruction → DLSS → Beer RR**. Choose **Native** for native resolution. Frame generation is optional.

### Test notes

In a short local test at native 2560 × 1440 with frame generation off, Beer RR stayed active for just over three minutes, past the point where it had switched off before. Some individual reflection inputs were still missed. Please report any remaining shimmer with your GPU, driver, location in the game and reflection settings.

No game files, personal saves, shader caches or vendor libraries are bundled.

## Seaglass Fast 0.8.5

This pre-release updates the renderer and launcher together. The main changes since 0.8.3 affect driving, reflections and background shader work.

### What changed

- **Driving** — Real-time streaming requests now keep their order while urgent reads get priority. This targets late texture detail as you drive into a new area.
- **Pipeline loading** — Bulk loading can still use the full worker pool. During play, the default limit drops to two active background pipeline workers to leave CPU time for the game. New scenes can still trigger compilation.
- **Lighting** — Updated Beer RR handles bright highlights and glass reflections. The shader pack includes fixes for dark patches under local lights and patterns on roads under headlights. It keeps the 15 Seaglass shadow variants.
- **Rendering** — Batched shader work, fewer temporary allocations and revised memory cleanup reduce work on busy frames.
- **Settings** — The launcher reads in-game picture changes on the next launch and understands older Beer RR settings. The renderer now builds from VODKA 0.9.1 on its new source host.
- **Free roam** — Optional traffic and police settings use the verified VISE 0.9.8 script runtime. Both start off. The public launcher leaves the full mod menu out.

### Try 4K output on RTX

In **Graphics**, choose **3840 × 2160**, **DLSS** and **Quality**. This targets roughly 2560 × 1440 internally. For the reflection setup, choose **Beer RR** and leave **Frame generation** off. These are optional choices. Higher output resolution and Beer RR may increase GPU time and VRAM use.

### Install or update

1. Download **Seaglass-Fast-Testers.zip**, extract it to a new folder and run **Seaglass.exe**.
2. Select your own game files, choose **Use Fast**, then press **Play**.
3. Allow time for the first build and shader preparation. Keep your existing Seaglass data and cache folders. The public launcher reuses compatible entries.

No game files, personal saves or prebuilt shader caches are included. This pre-release has no new benchmark results. Please report your GPU, driver, resolution and render mode with any issues.
