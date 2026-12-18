// SPDX-License-Identifier: GPL-3.0-or-later
//! Seaglass timing policies. The host owns the clock, work queues and waits.
//! All timestamps are elapsed since one monotonic origin. No OS calls or I/O.

#![forbid(unsafe_code)]

use std::time::Duration;

/// One display clock, with a bounded correction after a missed deadline.
#[derive(Default)]
pub struct Cadence {
    next: Option<(u32, Duration)>,
}

impl Cadence {
    /// Forget the prior deadline on display reconfiguration, a nonblocking
    /// poll, interrupted presentation or a change of time origin.
    pub fn reset(&mut self) {
        self.next = None;
    }

    /// Call only for a successful, blocking display wait. Pass the delay
    /// already planned by the host. None leaves that plan in force.
    pub fn delay(
        &mut self,
        now: Duration,
        fps: u32,
        host_period: Duration,
        planned: Duration,
        timeout: Duration,
    ) -> Option<Duration> {
        let saved = self.next.take();
        match (fps, host_period.as_nanos()) {
            (40, 25_000_000) | (60, 16_667_000) => {}
            _ => return None,
        }
        let deadline = match saved {
            Some((rate, t)) if rate == fps => t,
            _ => now.checked_add(planned)?,
        };
        let pause = deadline.saturating_sub(now);
        if pause > timeout {
            return None;
        }
        // Keep the old grid for small errors. After a long gap, move the
        // grid forward instead of squeezing several frames into one period.
        let floor = now.checked_add(host_period - Duration::from_micros(400))?;
        self.next = Some((fps, floor.max(deadline.checked_add(host_period)?)));
        Some(pause)
    }
}

/// Apply only to future work. Existing submissions stay in their original order.
#[derive(Debug, PartialEq, Eq, Clone, Copy)]
pub enum Route {
    Pool,
    Inline,
}

#[derive(Clone, Copy, Default)]
pub struct Sample {
    pub draws: u32,
    pub waiting_for_pool: Duration,
    pub unrelated_wait: Duration,
    pub loading: bool,
}

#[derive(Clone, Copy)]
pub enum Threshold {
    Ms20,
    Ms50,
}

#[derive(Clone, Copy, Default)]
struct Batch {
    count: u8,
    blocked: u8,
    workload: u64,
    total_us: u64,
    cost_us: u64,
}

impl Batch {
    fn record(&mut self, frame_us: u64, budget: u64, sample: Sample) {
        self.count += 1;
        self.workload += u64::from(sample.draws);
        self.total_us += frame_us;
        self.cost_us += frame_us + (frame_us.clamp(budget, 3 * budget) - budget);
        let threshold = (budget * 3 / 10).max((frame_us + 2) / 3);
        if frame_us >= budget && sample.waiting_for_pool >= Duration::from_micros(threshold) {
            self.blocked += 1;
        }
    }

    fn mean(self) -> u64 {
        self.cost_us / u64::from(self.count)
    }

    fn beats(self, reference: Batch) -> bool {
        self.workload.abs_diff(reference.workload) * 5 <= reference.workload
            && 100 * self.total_us <= 103 * reference.total_us
            && 100 * self.mean() < 95 * reference.mean()
    }
}

enum State {
    Collect,
    Measure(Batch, Duration),
    Keep(Route, Duration),
}

/// Optional comparison of pool and inline execution in similarly busy scenes.
pub struct WorkerPolicy {
    threshold_us: u64,
    previous: Option<Duration>,
    state: State,
    batch: Batch,
}

impl WorkerPolicy {
    pub fn new(threshold: Threshold) -> Self {
        Self {
            threshold_us: match threshold {
                Threshold::Ms20 => 20_000,
                Threshold::Ms50 => 50_000,
            },
            previous: None,
            state: State::Collect,
            batch: Batch::default(),
        }
    }

    fn decide(&mut self, now: Duration, route: Route) -> Route {
        let seconds = match route {
            Route::Pool => 20,
            Route::Inline => 60,
        };
        self.batch = Batch::default();
        self.state = State::Keep(route, now.saturating_add(Duration::from_secs(seconds)));
        route
    }

    /// Call once per real frame, including loading frames. The first call
    /// establishes a baseline. Duplicate timestamps interrupt a comparison.
    pub fn observe(&mut self, now: Duration, sample: Sample) -> Route {
        use Route::*;
        let Some(prior) = self.previous.replace(now) else {
            return Pool;
        };
        if now < prior {
            self.batch = Batch::default();
            self.state = State::Collect;
            return Pool;
        }
        if let State::Keep(route, end) = self.state {
            if now < end {
                return route;
            }
            self.state = State::Collect;
        }

        let dt = (now - prior).as_micros();
        if sample.loading || sample.draws < 500 || dt == 0 || dt >= 500_000 {
            self.batch = Batch::default();
            return match self.state {
                State::Measure(..) => self.decide(now, Pool),
                _ => Pool,
            };
        }
        let us = dt as u64;
        let external = sample.unrelated_wait
            >= Duration::from_micros((self.threshold_us * 3 / 10).max(us / 3));
        match self.state {
            State::Keep(..) => unreachable!(),
            State::Collect => {
                if external {
                    self.batch = Batch::default();
                    return Pool;
                }
                self.batch.record(us, self.threshold_us, sample);
                if self.batch.count == 32 {
                    let reference = std::mem::take(&mut self.batch);
                    if reference.blocked >= 3 {
                        self.state = State::Measure(reference, now);
                        return Inline;
                    }
                }
                Pool
            }
            State::Measure(reference, start) => {
                let elapsed = now - start;
                if elapsed >= Duration::from_secs(3) {
                    return self.decide(now, Pool);
                }
                if external || elapsed < Duration::from_millis(180) {
                    return Inline;
                }
                self.batch.record(us, self.threshold_us, sample);
                if self.batch.count >= 8 && 2 * self.batch.mean() > 3 * reference.mean() {
                    return self.decide(now, Pool);
                }
                if self.batch.count < 32 {
                    return Inline;
                }
                let winner = if self.batch.beats(reference) {
                    Inline
                } else {
                    Pool
                };
                self.decide(now, winner)
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use Duration as D;
    use Route::*;

    fn ms(n: u64) -> D {
        D::from_millis(n)
    }

    #[test]
    fn small_errors_keep_grid_large_errors_set_minimum_spacing() {
        for (rate, step) in [(40, ms(25)), (60, D::from_micros(16_667))] {
            let mut c = Cadence::default();
            assert_eq!(c.delay(ms(0), rate, step, ms(5), ms(50)), Some(ms(5)));
            let slip = D::from_micros(200);
            assert_eq!(
                c.delay(ms(5) + step + slip, rate, step, ms(5), ms(50)),
                Some(ms(0))
            );
            assert_eq!(
                c.delay(ms(5) + step * 2 - ms(2), rate, step, ms(5), ms(50)),
                Some(ms(2))
            );
            assert_eq!(c.delay(ms(900), rate, step, ms(5), ms(50)), Some(ms(0)));
            assert_eq!(
                c.delay(ms(901), rate, step, ms(5), ms(50)),
                Some(step - D::from_micros(1400))
            );
        }
    }

    #[test]
    fn timeout_and_rate_changes_discard_history() {
        let mut c = Cadence::default();
        assert_eq!(c.delay(ms(0), 40, ms(25), ms(0), ms(50)), Some(ms(0)));
        assert_eq!(c.delay(ms(1), 40, ms(25), ms(1), ms(10)), None);
        assert_eq!(c.delay(ms(2), 40, ms(25), ms(4), ms(10)), Some(ms(4)));
        assert_eq!(
            c.delay(ms(3), 60, D::from_micros(16_667), ms(2), ms(10)),
            Some(ms(2))
        );
        assert_eq!(c.delay(ms(4), 60, ms(25), ms(0), ms(10)), None);
        assert_eq!(c.delay(ms(5), 120, ms(8), ms(0), ms(10)), None);
        assert_eq!(c.delay(D::MAX, 40, ms(25), ms(1), ms(10)), None);
    }

    fn scene(wait_ms: u64) -> Sample {
        Sample {
            draws: 6000,
            waiting_for_pool: ms(wait_ms),
            ..Sample::default()
        }
    }

    fn collect(limit: Threshold, blocked: u64, extra: u64) -> (WorkerPolicy, Route) {
        let mut p = WorkerPolicy::new(limit);
        let mut decision = p.observe(ms(0), scene(0));
        for n in 1..=32 {
            assert_eq!(decision, Pool);
            let mut s = scene(if n <= blocked { 12 } else { 0 });
            s.unrelated_wait = ms(extra);
            decision = p.observe(ms(n * 24), s);
        }
        (p, decision)
    }

    #[test]
    fn requires_repeated_and_attributable_stalls() {
        assert_eq!(collect(Threshold::Ms20, 2, 0).1, Pool);
        assert_eq!(collect(Threshold::Ms20, 3, 0).1, Inline);
        assert_eq!(collect(Threshold::Ms50, 32, 0).1, Pool);
        assert_eq!(collect(Threshold::Ms20, 32, 15).1, Pool);
    }

    #[test]
    fn prefer_faster_only_at_similar_load_then_recheck() {
        for (draws, expected) in [(6100, Inline), (4600, Pool)] {
            let (mut p, _) = collect(Threshold::Ms20, 5, 0);
            let s = Sample { draws, ..scene(0) };
            for i in 1..=40 {
                assert_eq!(p.observe(ms(768 + i * 18), s), Inline);
            }
            assert_eq!(p.observe(ms(768 + 41 * 18), s), expected);
            assert_eq!(p.observe(ms(62_000), s), Pool);
        }
    }

    #[test]
    fn cancel_comparison_on_restart_loading_or_other_wait_timeout() {
        for (elapsed, loading) in [(31, true), (600, false)] {
            let (mut p, _) = collect(Threshold::Ms20, 4, 0);
            assert_eq!(
                p.observe(
                    ms(768 + elapsed),
                    Sample {
                        loading,
                        ..scene(0)
                    }
                ),
                Pool
            );
        }
        let (mut p, _) = collect(Threshold::Ms20, 4, 0);
        let busy = Sample {
            unrelated_wait: ms(100),
            ..scene(0)
        };
        for i in 1..30 {
            assert_eq!(p.observe(ms(768 + 100 * i), busy), Inline);
        }
        assert_eq!(p.observe(ms(3768), busy), Pool);
        let (mut p, _) = collect(Threshold::Ms20, 4, 0);
        assert_eq!(p.observe(ms(200), scene(0)), Pool);
    }

    #[test]
    fn reject_regression_after_eight_settled_frames() {
        let (mut p, _) = collect(Threshold::Ms20, 3, 0);
        for i in 1..11 {
            assert_eq!(p.observe(ms(768 + i * 52), scene(0)), Inline);
        }
        assert_eq!(p.observe(ms(768 + 11 * 52), scene(0)), Pool);
        for i in 1..=64 {
            assert_eq!(p.observe(ms(1340 + i * 25), scene(15)), Pool);
        }
    }
}
