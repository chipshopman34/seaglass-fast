# Changelog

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
