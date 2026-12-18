<!-- SPDX-License-Identifier: GPL-3.0-or-later -->
# Seaglass timing policies

This optional Rust library lets an engine developer try two frame timing policies with synthetic samples or their own renderer. It uses only the standard library. The Windows launcher works without Rust. Building the launcher does not add either policy to an existing renderer.

### Run the checks

From the repository root in PowerShell with a current Rust toolchain installed, run

```powershell
New-Item -ItemType Directory -Force out | Out-Null
rustc --edition=2021 --test timing/lib.rs -o out/timing-tests.exe
.\out\timing-tests.exe
rustc --edition=2021 --crate-name seaglass_timing --crate-type=lib timing/lib.rs --out-dir out
```

The six synthetic tests check scheduling decisions and clock arithmetic. They require no GPU or game. They do not measure FPS.

### Bound recovery after a late frame

Keep one `Cadence::default()` per presentation clock. Use timestamps from a single monotonic origin. Call `delay` for a successful blocking presentation wait only, after the host has made its normal plan.

```rust
use seaglass_timing::Cadence;
use std::time::Duration;

let mut cadence = Cadence::default();
let period = Duration::from_millis(25);
let now = Duration::from_millis(500);
let planned = Duration::from_millis(4);
let timeout = Duration::from_millis(40);
let wait = cadence.delay(now, 40, period, planned, timeout).unwrap_or(planned);
assert_eq!(wait, planned);
```

The next call uses the saved deadline. A small miss stays on the same timeline. A larger miss shortens the following interval by at most 400 microseconds. The two supported clocks are 40 FPS at 25,000 microseconds and 60 FPS at 16,667 microseconds. A clock mismatch or a delay beyond the timeout returns `None` and clears history. Call `reset` on interrupted waits, polls or clock changes. The host still performs the actual wait and manages simulation timing.

### Test adaptive workers independently

The original Fast profile uses a fixed worker pool (`LARP_DEFER_LISTS=1`). Its optional adaptive controller requires a compatible engine with a separate scheduling mode. Setting `SEAGLASS_SCHEDULER` alone does not switch the profile to adaptive workers.

For an engine with ordered pool and inline submission paths, keep one `WorkerPolicy::new(Threshold::Ms20)` per queue. The more conservative `Ms50` threshold is also available. Call `observe` once per rendered frame. Supply the timestamp and a `Sample` with that frame's draw count, actual time blocked waiting for workers, time in unrelated waits and the loading flag. Use the returned `Route` for new recordings only. Preserve the order of pending submissions.

* Three worker-related stalls in 32 eligible frames start an inline trial. A stall must reach the threshold, with worker waits consuming at least one third of the frame and 30% of the threshold.
* After a 180 ms settling period, the trial compares 32 frames at similar load. Its score is mean frame time plus mean delay above the threshold, with each delay penalty capped at twice the threshold.
* Inline needs a score improvement above 5%, draw counts within 20%, and no more than a 3% increase in total time. The policy keeps a successful trial for 60 seconds or returns to the pool for 20 seconds. An interrupted or slow trial can end early.

A trial can itself affect frame times. Compare repeated runs of the same scenes after caches warm up. Track slow frames as well as mean frame time.

### Origin and license

This standalone implementation was written for Seaglass under GPL-3.0-or-later. See [LICENSE](../LICENSE). The policy designs originated in Stride and Seaglass experiments on VODKA 0.7.6 and continued on VODKA 0.7.7 by skuza and contributors. VODKA credits the larp CNF build and its contributors, and VIctory by Marvisak and contributors. This directory contains no upstream renderer, shaders or title code.
