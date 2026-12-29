# Seaglass Fast 0.9.3 compared with 0.9.2

**Average FPS was slightly lower with all the new switches on.** Native dropped by 0.26 FPS and Ultra Quality by 0.33 FPS. Native 1% lows rose by 0.50 FPS and Ultra Quality 1% lows fell by 0.35 FPS. No accepted pass had a frame interval over 50 ms.

| Render mode | 0.9.2 FPS | 0.9.3 FPS | 0.9.2 1% low | 0.9.3 1% low |
|---|---:|---:|---:|---:|
| Native | 40.88 | 40.62 | 33.95 | 34.45 |
| Ultra Quality | 51.90 | 51.57 | 39.19 | 38.84 |

![Average city frame rates by second and frame-time statistics for both presets](city-093.png)

[Download individual pass data](city-093.csv) · [Previous comparison](benchmarks-092.md)

## Setup

Three matched 60-second flights per version and preset on an RTX 5080 and Ryzen 7 7800X3D. Both used Series X, full textures, 100% draw distance, hardware ray tracing and Beer RR F. Frame generation, Neural Rendering and Reflex were off. Output was 2560 × 1440. Native rendered at that resolution and DLSS Ultra Quality rendered at 1968 × 1104.

The day-to-night change occurs halfway through the flight. Motion blur, heat haze and depth of field were off. The frame limit was 120 FPS. Both builds used warm shader caches. The test excluded personal mods, frame capture and startup. Renderer sources match the public patch. Local gameplay performance may differ with other settings, traffic, weather, hardware or mods.

## How to read the comparison

The original 0.9.3 test had all seven switches enabled, including the experimental foliage pass and local timing reports. The rain option had no effect with frame generation off. Fresh installations leave the foliage pass, 2× rain filter, local reporting and Beer RR off. The table measures the full set of changes under the stated settings.

The recorder measured DirectX presentation intervals. The 1% low is 1000 divided by the mean duration in milliseconds of the slowest 1% of intervals, rounding the count up. We averaged each metric over the three passes with equal weight. The worst frame in the plot is the longest single interval. Each preset uses its own vertical scale.

Nine additional attempts missed the requested weather at the 45-second checkpoint. Those flights were excluded consistently across both versions. Comparing only the daylight portions or including matching weather transitions left the overall conclusion unchanged.

## Why the foliage pass is optional

A shorter follow-up compared the first 40 seconds with and without the extra draw pass at identical quality. In the first complete round, Native went from 40.79 FPS with the pass to 41.12 without it. Ultra Quality went from 52.08 to 52.33. This small sample does not establish a performance win. The follow-up ended early, and the extra pass stays off by default. Tree and leaf detail remain enabled.

## Limits

The city footage had different traffic on each run, so the comparisons cannot establish a fix for all headlight flicker. The filter used its fallback brightness threshold on this setup. The rain shader was checked separately using the Windows software renderer. This comparison included no live frame generation or extended driving test. Archive read hits alone do not prove a faster load.
