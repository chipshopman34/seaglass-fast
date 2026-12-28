# Downtown at 1440p

[Day sheet](city-day.jpg) · [Night sheet](city-night.jpg) · [Full-resolution comparison](https://github.com/chipshopman34/seaglass-fast/releases/download/v0.9.0/Seaglass-0.9.0-City-Comparison.zip) · [Measurements](city-results.csv) · [Version comparison](native-builds.csv)

**One PC, one route, six profiles.** We tested the tuned 0.8.11 build that became 0.9.0. These measurements predate the final packaging and compatibility checks. Each profile gets one timed pass. The pictures come from separate passes so screenshot capture time stays out of the results.

**RTX 5080 · Ryzen 7 7800X3D · Driver 621.47 · 2560 × 1440 output**

| Profile | Base cap | DLSS FG | NR | Base FPS | 1% low | Submitted FPS |
| :-- | --: | --: | :--: | --: | --: | --: |
| 01 · Native | 120 | Off | Off | 40.95 | 34.69 | 40.95 |
| 02 · Ultra Quality | 120 | Off | Off | **51.95** | 39.98 | 51.95 |
| 03 · Native | 30 | 2× | Off | 30.00 | 29.18 | 60.02 |
| 04 · Native | Uncapped | 2× | Off | 35.48 | 25.34 | 70.97 |
| 05 · Ultra Quality¹ | Uncapped | 2× | Off | 43.13 | 28.80 | **84.84** |
| 06 · Ultra Quality | 30 | 2× | On | 30.00 | 28.81 | 60.01 |

Base FPS and 1% lows use game frames. Submitted FPS includes generated frames. The display trace lost events, so monitor delivery is unverified. ¹ Profile 05 regained focus during the run. Its base sample covers 57.92 seconds and its submitted rate covers the full route.

- **Highest game frame rate** was 51.95 FPS with Ultra Quality and frame generation off. This mode renders fewer pixels than Native.
- **Most consistent submissions** came from profiles 03 and 06. Both averaged 60.0 submitted FPS in every five-second window. They still run the game at a 30 FPS target. A five-second average can hide a short hitch.
- **Highest submission rate** was 84.84 FPS with Ultra Quality and uncapped 2×. Its 1% low was 28.80 base FPS.

## Compare the pictures

Select a sheet to enlarge it. The numbers represent run averages. The image time only identifies the camera position. For a draggable split view, extract the [comparison ZIP](https://github.com/chipshopman34/seaglass-fast/releases/download/v0.9.0/Seaglass-0.9.0-City-Comparison.zip) and open **Compare.html** next to its **frames** folder. Select any two profiles, switch between day and night, or open either original PNG. The viewer works offline.

[![Six profiles on the same daylight section of the route, with base FPS, 1% lows and submitted FPS](city-day.jpg)](city-day.jpg)

[![Six profiles on the same night section of the route, with base FPS, 1% lows and submitted FPS](city-night.jpg)](city-night.jpg)

The captures target seconds 20 and 47. Cars, reflections and temporal history vary from pass to pass. The camera can be a fraction of a frame ahead or behind. Each PNG shows a rendered frame before interpolation. Stills cannot show input lag, motion artifacts or pacing. Comparing 03 with 06 changes both the internal resolution and NR, so this test cannot isolate the cost of NR.

## Match the test

Open **Use Fast → Graphics → City profiles**. The six buttons follow the order in the table. The first button enables Beer RR. A fresh install starts with native rendering, Beer RR off, frame generation off and Neural Rendering off. Saved settings carry over on upgrade.

| Setting | Tested value |
| --- | --- |
| Output | Series X, borderless 2560 × 1440 |
| DLSS Native | 2560 × 1440 internal |
| DLSS Ultra Quality | 1968 × 1104 internal |
| Lighting | Hardware ray tracing, Beer Ray Reconstruction, raw reflections, default reconstruction preset |
| Detail | Full textures, 100% draw distance, RCAS 0.4 |
| Effects | Rain fix and dynamic weather enabled. Heat haze, motion blur, depth of field and vignettes off |
| Input and timing | Reflex and Frame Warp set to off in the profile. Six render workers and fixed scheduling |
| Renderer | RTX 50 shader tuning, short road lighting history, glass stabilization, compatible sun shadows, local shadow protection, smooth lamp shadows and early preparation |
| Optional features | No traffic or police changes. DLSS frame generation at 2× only for 03–06 |
| Neural Rendering | Only 06. One pass, 100% scale, preset A, Natural, 80% strength, 100% detail, 0% local tone, automatic skin detail |

The last profile needs a compatible NVIDIA NR runtime supplied separately. See [setup](../README.md#neural-rendering). A GPU suggestion, custom preset or F10 edit can change the conditions. Hardware, driver, location, cache state and background work all affect performance.

## How the numbers were collected

The VIrage 0.7.2 camera traveled 300 metres at 5 m/s in sunny weather, with 30 seconds at noon and 30 seconds at 22:00. The straight path ran from game coordinates (-765.245, -810.482, 15.82) to (-710.060, -515.601, 15.82). This is a flyover after preparation. It excludes loading and does not measure typical driving, combat or a cold shader cache.

- **Submitted FPS** uses the number of intervals between the first and last DXGI Present submissions divided by elapsed time. The [CSV](city-results.csv) also gives the submission count divided by five for each five-second interval.
- **Base FPS** uses individual submissions with FG off. At 2×, the renderer reported two submissions per game frame. We grouped events within 5 ms of the first event in each pair and used consecutive pair starts for base timing. An incomplete sequence at the start of profile 05 was excluded from its base sample.
- **1% low** is 1,000 divided by the average of the slowest 1% of base intervals in milliseconds, rounding the sample count up. **p99** measures the 99th percentile of base frame times. Lower times are better.
- **RR coverage** in the CSV is the renderer’s diagnostic for matching reflection inputs. The six runs reported 99.96%, 91.87%, 37.50%, 99.94%, 99.92% and 43.56% respectively. The capped runs deserve a closer look in motion. These counters alone cannot establish image quality or how often a monitor displayed a frame.

## Separate native version comparison

This comparison kept **heat haze on**. All three builds used native 1440p, hardware RT, Beer RR and no frame generation. The original and tuned 0.8.11 entries show the median of each metric across the listed runs.

| Build | Runs | Base FPS | 1% low |
| --- | ---: | ---: | ---: |
| 0.8.10 | 1 | 40.28 | 33.98 |
| 0.8.11 before tuning | 4 | 40.78 | 34.10 |
| 0.8.11 tuned for 0.9.0 | 3 | 41.41 | 35.52 |

The tuned median was **1.12 FPS higher** than the single 0.8.10 run, about 2.8%. Run counts differ and the older build has one sample, so this is a local observation. The [eight individual passes](native-builds.csv) include day and night results, worst frames and route deviation.

A separate Ultra Quality run with haze on and FG off averaged **51.48 FPS** with a **37.57 FPS** 1% low. The overlay was expanded for part of that trial. This limits what can be inferred about the cost of heat haze.

[Back to Seaglass Fast](../README.md)
