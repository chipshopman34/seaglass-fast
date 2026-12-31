# Seaglass Fast 0.9.9 · Native 1440p city flight

**0.9.9 averaged 43.46 FPS, up from 42.28 on the local 0.9.8 build.** The 1% low fell from 33.99 to 32.10 FPS. A single 76 ms frame in the new build accounted for much of the drop. The next longest was 31.21 ms.

![City flight comparing 0.9.8 and 0.9.9, with their averages, 1% lows, worst frames and one-second FPS traces](city-099.png)

| Measurement | 0.9.8 | 0.9.9 |
| --- | ---: | ---: |
| Average rendered FPS | 42.28 | 43.46 |
| 1% low FPS | 33.99 | 32.10 |
| Median frame | 23.59 ms | 22.83 ms |
| 99th percentile frame | 28.70 ms | 28.48 ms |
| Longest frame | 31.10 ms | 76.16 ms |
| Frames over 25 ms | 23.4% | 16.1% |
| Frames over 50 ms | 0 | 1 |
| Timed frames | 2,537 | 2,608 |
| Background CPU load | 14.2% | 13.6% |
| GPU contention | 6.05% | 5.06% |

## What the numbers cover

- These are local development builds. The previous GitHub release was **0.9.3**. The comparison measures the final step from **0.9.8** to **0.9.9** only.
- An RTX 5080 ran the same VIrage city flight in clear weather at 15:00. Each version had a warm-up followed by one timed minute. 0.9.8 ran first. Both runs passed the camera and settings checks. Both flagged background activity. A single pair of runs cannot establish a repeatable gain.
- Both used **Neural Rendering on** at full resolution, Series X, 2560 × 1440 borderless, DLAA 100%, full textures, six recording workers and hardware ray tracing. Beer RR, frame generation, VSync and the frame cap were off. Both runs used separate data folders and the same recorded pipeline cache. The mod menu was disabled. The benchmark tool is separate from the public launcher.
- Fresh installs leave **Neural Rendering off**. The test PC already had the optional NVIDIA runtime. The public launcher also respects saved worker counts and selects settings based on hardware.
- The [per-second CSV](city-099.csv) groups frame intervals by when each frame began. Overall FPS divides the frame count by total time. The 1% low uses the mean duration of the slowest 1% of frames, rounding the count down. VIrage rounds up and reports 34.02 and 32.20 FPS respectively. The 76 ms frame is included in all results.

## What changed between the two runs

0.9.9 avoids waking additional command recording workers for jobs already covered by a wake request. At full resolution in SDR, the Neural Rendering encoder also reads a source pixel once instead of reading it four times.

An isolated GPU check covered all 16,777,216 possible 8-bit RGB inputs and produced byte-identical encoder output. Median time for that step fell from 43.648 to 28.480 microseconds on the test GPU. That saves about 0.015 ms per dispatch. This check covers the input conversion only. It cannot establish the visual quality or cost of the full Neural Rendering model.

[Changes since 0.9.3](../CHANGELOG.md) · [Install and graphics settings](../README.md)
