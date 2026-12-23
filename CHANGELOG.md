# Changelog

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
