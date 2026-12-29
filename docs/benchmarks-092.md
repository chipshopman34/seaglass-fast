# Seaglass Fast 0.9.2 · City flyover

![Average FPS and 1% lows over the city route](city-092.png)

| Preset | Build | Avg FPS | 1% low | Day | Night | Frames over 50 ms |
|:--|:--|--:|--:|--:|--:|--:|
| Native | 0.9.0 | 41.12 | 32.31 | 41.03 | 41.21 | 1 |
| Native | 0.9.2 | 41.13 | 33.53 | 41.30 | 40.97 | 0 |
| Ultra Quality | 0.9.0 | 52.58 | 40.61 | 52.84 | 52.32 | 0 |
| Ultra Quality | 0.9.2 | 52.42 | 40.30 | 52.48 | 52.37 | 0 |

[Download the eight individual runs as CSV](city-092.csv)

## What changed

Average FPS was within 0.4% of 0.9.0 in both modes. Traffic and run-to-run variation were large enough that these results do not establish a speedup. Native 1% lows went from 32.31 to 33.53 FPS. A single 122 ms frame in the second 0.9.0 Native pass contributed to that difference.

## How we tested

- GeForce RTX 5080, driver 621.47, Ryzen 7 7800X3D, 32 GB RAM. Both versions ran locally on the same PC with warmed caches.
- Native renders at 2560 × 1440. DLSS Ultra Quality renders at 1968 × 1104 and outputs 2560 × 1440. Both use Beer RR preset F, hardware ray tracing, Series X, full textures and 100% draw distance.
- Frame generation, Frame Warp, Neural Rendering, Reflex, motion blur, depth of field and heat haze were off. The frame limit was 120 FPS. The older build used six recording workers and the newer build used eight.
- The 60-second route switches from noon to 22:00 at the halfway point. The recorder requests sunny weather at the start and again at the switch. We checked route positions, time, weather and background load, and reversed the run order for each preset. Screenshot passes are excluded.
- We kept the first two passes per build and mode that matched the sunny weather code at 0, 15, 30 and 45 seconds. Eight other timed passes changed to a different code by 45 seconds and were excluded. All eight scored runs had the same other code at the finish. Weather could still vary between checkpoints.
- Average FPS comes from recorded frame submission intervals. The 1% low is 1000 divided by the mean duration in milliseconds of the slowest 1% of frames in each pass. The table averages the two passes for each row and totals the number of frames exceeding 50 ms.
- The 0.9.2 water motion option was on. Streetlight shadow waits, the optional road filter, measured exposure and smaller flares were off. The city route does not isolate those effects. A short flyover cannot establish long-session stability or predict performance elsewhere. Traffic differs slightly between passes.

The benchmark used local test builds. The downloadable launcher rebuilds the renderer on your PC. Its default profile has Beer RR off. For a similar run, select the matching City profile, check the worker count and leave frame generation off.
