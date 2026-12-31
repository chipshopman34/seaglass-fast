# Seaglass Fast source notices

Modified from 19 to 31 December 2026 for the Seaglass Fast community build.

The Seaglass launcher, setup scripts, timing examples and original changes are offered under the GNU General Public License, version 3 or later. See [LICENSE](LICENSE). Existing source remains subject to its applicable notices. The software is provided without warranty.

## Seaglass Fast 0.9.9, 31 December 2026

Seaglass contributors adapted the work below on 30 and 31 December 2026, following the public 0.9.3 release. The [renderer patch](engine/seaglass.patch) targets the same [VODKA 0.9.1 source revision](https://git.gtahub.st/ClemEsBot1/vodka-continued/src/commit/b97d1a94dc5a3dd8f063efb51b03c734fbf9af59) by skuza and contributors. Earlier notices and the authors' original copyrights continue to apply.

### Graphics and command recording

- [Tequila 1.0.0](https://github.com/recompdev/tequila/releases/tag/v1.0.0) by recompdev, Xmarc and contributors, GPL-3.0-or-later. Seaglass adapted the Classic renderer's worker wake accounting, ray tracing scratch planning, geometry indexing, shader wait limits, histogram and lighting work. The [Neural Rendering encoder](https://github.com/recompdev/tequila/blob/v1.0.0/crates/larp-gpu/src/dlss/nr/shader.hlsl) informed the single source read used when the SDR image and model have the same dimensions. [MagdalenaBaie's contribution](https://github.com/recompdev/tequila/pull/392) informed callback scheduling and storage reuse. See [Tequila's upstream credits](https://github.com/recompdev/tequila/blob/v1.0.0/ATTRIBUTION.md).
- [Larp More Better](https://github.com/larp-more-better/larp-more-better/commit/8e9044a022072158ce0f7ff0b7ecd2151727cf10) and Tequila, GPL-3.0-or-later. The pause menu exit command draws on LMB 0.9.1's `native_pause` and script events. The background release of completed GPU submissions draws on LMB 0.6.3's `completion_reaper.rs`.
- SavageCore and the [EngineHook 3.3 contributors](https://git.gtahub.st/SavageCore/EngineHook/releases/tag/3.3), revision `0cbed3c879ae`, GPL-3.0-or-later. The CPU visibility routines adapt `batch_list_fill`, `occlusion_raster` and the associated site tables. EngineHook credits Larp More Better for the sixteen-sample occlusion approach. EngineHook's recording priorities and binding cache also informed Seaglass. The optional PS5 Pro graphics profile uses the differences between the Series X and PS5 Pro columns of [EngineHook's profile table](https://git.gtahub.st/SavageCore/EngineHook/src/commit/d20f72b5db71021bd06d26a671716975557bd8e2/crates/enginehook-settings/src/profiles_table.rs). See [EngineHook's notices](https://git.gtahub.st/SavageCore/EngineHook/src/commit/d20f72b5db71021bd06d26a671716975557bd8e2/NOTICE).
- lixonik's VODKA Continued proposals [#982](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/982) and [#985](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/985) informed vertex and stencil state reuse and command list submission.

### Streaming, shadows and reflections

- The BCPack strip decoder adapts [leoH967's VodkaReborn](https://github.com/leoH967/VodkaReborn/tree/77be9e05e2aa3c7d65cad78033734c59eebbf79d/crates/larp-formats/src/bcpack) and jaxe's work in VGLALALA/vodka-rdna at `5564fcdb`, GPL-3.0-or-later. Synthetic test streams and reference results are credited to wish131400 (LarpCity #1855) via [SergeAx](https://github.com/SergeAx/vodka/blob/f099b08011fc508d6c58969e36fb8616b28046ce/crates/larp-formats/src/bcpack.rs#L50-L62).
- [WingVIn 0.1.21](https://git.gtahub.st/wingvindev/WingVIn-Download/releases/tag/0.1.21) and [VIctory Bogdy 3.4](https://victorybogdy.xyz/git/victory-bogdy/victory-bogdy/releases/tag/v3.4.0) informed memory pressure controls and texture streaming.
- The local light shaders use [EngineHook's fallback visibility idea](https://git.gtahub.st/SavageCore/EngineHook/commit/5d3fec2b7a8dda261a1db96d9ae6e2093413d716) and [Anachronic's full-tile shadow tests](https://git.gtahub.st/LITH/anachronic/src/tag/v1.0.4/game/crates/fidelity-shader/tests/local_shadow_reductions.rs). The reflection changes draw on [Anachronic 1.0.4](https://git.gtahub.st/LITH/anachronic/src/tag/v1.0.4/game/crates/larp-shader/src/emit/sites/table/08e50a381bf0a55d.rs), which credits ZakME and Pina Colada's work in Larp More Better #459.
- Thanks to TrustNo1, Zenka and the Darner contributors for the references on [geometry input reuse](https://git.gtahub.st/TrustNo1/Darner/pulls/1364), [Ray Reconstruction input lifetimes](https://git.gtahub.st/TrustNo1/Darner/commit/fdfb78aaa351fa39962f83850fea6b89679ccfdc) and [matching mirror and main views](https://git.gtahub.st/TrustNo1/Darner/commit/badc8740c1806a3507acb2b7bef0d5e07097dd33). DKSus17's [Suspect 3.2.0](https://github.com/DKSus17/Suspect/releases/tag/v3.2.0) identified the affected glass shader via ka1qux's Clancy revision `905af51`.

The local city comparison used [VIrage 1.0.0](https://github.com/VIrage-bench/VIrage/releases/tag/v1.0.0) with the EngineHook city route. The benchmark runtime, game data and user profiles are separate from this source distribution.

## Seaglass Fast 0.9.3, 29 December 2026

Thanks to wingvindev and the WingVIn and PengVIn contributors. The following references are from [WingVIn](https://oak.radicle.garden/raw/rad:z3LpR11DDTA6XyYrPfBAXGt4DGCho/12f49f4577ebb15386f9021e3c7775c4697507d4/README.md), [0.1.19](https://oak.radicle.garden/raw/rad:z3LpR11DDTA6XyYrPfBAXGt4DGCho/12f49f4577ebb15386f9021e3c7775c4697507d4/packaging/wingvin-version.txt), revision 12f49f4577ebb15386f9021e3c7775c4697507d4. The project identifies its workspace license as GPL-3.0-or-later. Seaglass adapts these ideas to its Windows D3D12 renderer, streaming system and launcher.

- [Startup caching](https://oak.radicle.garden/raw/rad:z3LpR11DDTA6XyYrPfBAXGt4DGCho/12f49f4577ebb15386f9021e3c7775c4697507d4/crates/pengvin-hle/src/modules/dstorage/blocks.rs)
- [Load prediction](https://oak.radicle.garden/raw/rad:z3LpR11DDTA6XyYrPfBAXGt4DGCho/12f49f4577ebb15386f9021e3c7775c4697507d4/crates/pengvin-hle/src/modules/dstorage/ahead.rs)
- [Isolated highlights](https://oak.radicle.garden/raw/rad:z3LpR11DDTA6XyYrPfBAXGt4DGCho/12f49f4577ebb15386f9021e3c7775c4697507d4/crates/pengvin-gpu/src/external/steady.comp)
- [Distant trees](https://oak.radicle.garden/raw/rad:z3LpR11DDTA6XyYrPfBAXGt4DGCho/12f49f4577ebb15386f9021e3c7775c4697507d4/crates/pengvin-game/src/tree_handoff.rs)
- [Foliage](https://oak.radicle.garden/raw/rad:z3LpR11DDTA6XyYrPfBAXGt4DGCho/12f49f4577ebb15386f9021e3c7775c4697507d4/crates/pengvin-gpu/src/d3d12x/list/leaves.rs)
- [Rain motion vectors](https://oak.radicle.garden/raw/rad:z3LpR11DDTA6XyYrPfBAXGt4DGCho/12f49f4577ebb15386f9021e3c7775c4697507d4/crates/pengvin-vk/src/vk/dlssg/rain.comp)
- [Hitch grouping](https://oak.radicle.garden/raw/rad:z3LpR11DDTA6XyYrPfBAXGt4DGCho/12f49f4577ebb15386f9021e3c7775c4697507d4/apps/pengvin/src/diagnostics/perf/incidents.rs)
- [Local reports](https://oak.radicle.garden/raw/rad:z3LpR11DDTA6XyYrPfBAXGt4DGCho/12f49f4577ebb15386f9021e3c7775c4697507d4/apps/pengvin/src/gui/saved_report.rs)

The Windows implementation uses Seaglass’s existing Direct3D 12 path. Distant tree handling also credits Mandy and KittenSX via WingVIn. The setup adapts these changes as source patches. The ZIP does not contain a Vulkan driver, game files or proprietary runtime DLLs.

## Seaglass Fast 0.9.2, 29 December 2026

This prerelease builds on Seaglass Fast 0.9.0 and the same [VODKA 0.9.1 revision](https://git.gtahub.st/ClemEsBot1/vodka-continued/src/commit/b97d1a94dc5a3dd8f063efb51b03c734fbf9af59) by skuza and contributors. The [renderer patch](engine/seaglass.patch) contains the modified sources, shader code and tests. The [changelog](CHANGELOG.md) covers the launcher, renderer and setup changes. Earlier credits below continue to apply.

### Rendering and frame timing

- **Frame pacing.** Seaglass extends the adaptive controller from MiB119’s VODKA proposal #2566 (`a310a04f`). The Reflex timing changes adapt `FlipWaits` from [Tequila 0.8.2](https://github.com/recompdev/tequila/releases/tag/v0.8.2) and `follow_cap` from [Mandy 2.2.4](https://git.getmandy.ch/Mandy/Mandy/releases/tag/v2.2.4).
- **Ray tracing.** Small geometry queries draw on Ibn_razzi’s work in [VODKA Continued #340](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/340). The lamp structure address and sun shadow restart changes adapt DKSuspect’s work in [Suspect Native 3.1.1](https://github.com/DKSus17/Suspect/releases/tag/v3.1.1) (`f4a069e3` and `8c40eb0d`).
- **Water and startup.** Recompdev and the [Tequila 0.8.2 contributors](https://github.com/recompdev/tequila/releases/tag/v0.8.2) informed the Beer RR water guides, additional driving shader pairs and optional retention of graphics pipelines. The water path also builds on the Beer and Larp More Better work credited below.

### Lighting and shaders

The following changes were adapted on 29 December 2026 under [GPL-3.0-or-later](LICENSE).

- **Lamp shadows and fog.** Recompdev’s Tequila changes supply the [ordering of indirect lamp shadow reads](https://github.com/recompdev/tequila/commit/a73389094c1e7e597573f4b230195f368c80e57f) and [shared fog depth synchronization](https://github.com/recompdev/tequila/commit/1f8eb01c3a72523350b1613217eaa5e50dfae336).
- **Vehicle shadow recovery.** The optional road filter adapts foliage history from [808squigg’s Fidelity Hustler 10](https://git.gtahub.st/808squigg/Fidelity/commit/09f0495d8590100f7bd96014f6d6ba9e0dd4751c), after TrustNo1, pixzl and Volteone/Darner. The check for contact shadows uses [recompdev’s Tequila probe change](https://github.com/recompdev/tequila/commit/097534cbed5bb26648cbcac9b324bef2202b4c6e). The [earlier filter credits](#vehicle-shadow-recovery) still apply.
- **DLSS exposure.** OreoFR and the Mandy contributors supplied the [exposure shader](https://git.getmandy.ch/Mandy/Mandy/commit/58435e150cc17b2c8e5987953f5e52452855e618), [brightness measurement](https://git.getmandy.ch/Mandy/Mandy/commit/df8f94dca76eb056b06afdea41f18068b79cc169) and [preset selection](https://git.getmandy.ch/Mandy/Mandy/commit/762249e28cace3a27c781b1f074482639c69f8bb). Seaglass limits this option to DLSS Super Resolution model K with ray reconstruction off.
- **Lens flares.** The optional resolution adjustment adapts [Ememas07’s Tequila change](https://github.com/recompdev/tequila/commit/34b3c5cc402f21846fdb72992622c19e0f27037e), which credits Larp More Better, neon-flamingo and wbkepler’s issue #129.

### Other work reviewed

[Darner #1351](https://git.gtahub.st/TrustNo1/Darner/pulls/1351) informed the review of worker scheduling and parallel compute. This release omits the experimental parallel compute path. Darner’s native timing estimator, texture relocation and parked-object visibility logic, and the full NVIDIA op98 path from [VODKA Continued #737](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/737) depend on other renderer infrastructure and are outside this release.

## Seaglass Fast 0.9.0, 28 December 2026

This release combines the 0.8.9, 0.8.10 and tuned 0.8.11 development changes. It uses the same base revision as 0.8.8. [The source patch](engine/seaglass.patch) includes the Seaglass changes, shader sources and resource declarations. [Setup](engine/Setup.ps1) and [assembly](engine/Assemble.ps1) describe how they build. The launcher, profiles, graphics and memory options, fallback selection, tests and benchmark viewer were adapted for this release. The [Series X Emulator credits](https://sxe.dev/credits) helped identify public sources. No SXE executable, private source or game files are included.

### Renderer and launcher

- [VODKA 0.9.2](https://git.gtahub.st/github/git.vodka.build--skuza--vodka/src/tag/v0.9.2), skuza and contributors, GPL-3.0-or-later, commit 330ec3044bb28214297d22537148ecd81efd78fd. Adapted GPU readback ordering from lighterme, cache-key exclusions from hombagay and frame pacing fixes from the project. Existing Beer RR and pacing behavior form the baseline.
- [Tequila 0.6.0](https://github.com/recompdev/tequila/tree/520ac57d5ec55722de9ceaccda0db359754f1b65), recompdev, Xmarc and contributors, GPL-3.0-or-later. Adapted [early preparation](https://github.com/recompdev/tequila/commit/67353c8be6af71efff92c4572a1ffe37e84da340), [memory guards](https://github.com/recompdev/tequila/commit/ce0db682cecd3070b0c2cb9fcbe1af734f48cfc9), [DLSS cleanup](https://github.com/recompdev/tequila/commit/0bda4d6d1adb24c01e96b1ed43a47ebd3173bccf), [controller taps](https://github.com/recompdev/tequila/commit/191058da37eb5721f3d8dffc5788e8f36d4e8628), host memory and target cleanup ideas. The startup wait guard also draws on Larp More Better 0.8.1 via Tequila. The [source patch](engine/seaglass.patch) includes the shadow filter pair. See the licensing notes below. Its fixed sampling pattern draws on the approach credited to ALapaque.
- [Hustler d137](https://git.gtahub.st/skodar/CoinTosser/src/commit/c2a7493bc471996c3a926fd34eea5a1103a47e24/crates/hustler-pc/src/render), CoinTosser and contributors, GPL-3.0-or-later. Seaglass implements ordered binding packets and a fenced texture upload queue on its existing renderer. These implementations differ from the original projects.
- [VODKA Continued](https://git.gtahub.st/ClemEsBot1/vodka-continued/releases/tag/vodka-continued-1.1.2), Ibn_razzi and contributors. Adapted [completed batch storage reuse](https://git.gtahub.st/ClemEsBot1/vodka-continued/commit/75200ab0410e7c9606a2837695a4f9083417a2da) and [priority work selection](https://git.gtahub.st/ClemEsBot1/vodka-continued/commit/f6038753dbdf8fcef5865aba84006b28053afac9). The menu and mouse changes draw on VODKA 0.9.2.
- [AMER 6.1.1](https://github.com/MorizBrasco/amer/commit/8d746e06459affb600699cc373793682771b0465), Moriz Brasco and contributors, GPL-3.0-or-later. Adapted selective preventive heap cleanup for the Seaglass allocator.
- [Fidelity Hustler 9 HF1](https://git.gtahub.st/808squigg/Fidelity/commit/c1687b41e9ed0f91963acc1aea29ce48e61b9c3d), 808squigg and contributors, GPL-3.0-or-later. The optional [road filter](engine/seaglass.patch) builds using [Assemble.ps1](engine/Assemble.ps1).
- [Tequila ray bin offsets](https://github.com/recompdev/tequila/blob/520ac57d5ec55722de9ceaccda0db359754f1b65/shaders/replace/ray_bin_offsets.hlsli), Xmarc and contributors, GPL-3.0-or-later. The optional pair is included with its [source](engine/seaglass.patch). The Seaglass loader checks the pair, device policy, and required bindings. Seaglass also adapts the lifetime of batched ray-tracing copy ranges to its own command list implementation.
- GPU memory sharing adapts lazyjew's [VODKA Continued proposal 602](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/602) at da95af41. The Seaglass option keeps the existing streaming, texture, ray tracing and frame-generation budgets.
- Sun shadow filtering adapts [relaymlg's Darner proposal 1283](https://git.gtahub.st/TrustNo1/Darner/pulls/1283) at 312967f6 and [recompdev's Tequila 0.7.2](https://github.com/recompdev/tequila/releases/tag/v0.7.2). See the additional shader credits below.
- Road lighting adapts [Fidelity Hustler 9](https://git.gtahub.st/808squigg/Fidelity/releases/tag/hustler-9) and the indirect-light work in [Darner 1273](https://git.gtahub.st/TrustNo1/Darner/pulls/1273). See the [source patch](engine/seaglass.patch) for the short and extended variants.
- Beer RR glass adapts Bruno Magalhães's [Larp More Better 1176](https://github.com/larp-more-better/larp-more-better/pull/1176) at 0e80b9f4, on top of existing glass guides related to [1139](https://github.com/larp-more-better/larp-more-better/pull/1139). It uses the local renderer's camera data, jitter correction and validation. The active reconstruction check adapts [trustno1-coder's change](https://git.gtahub.st/TrustNo1/Darner/commit/34c7029e33edd129b578af0bc3146af97695ad1c).
- Optional background memory checks adapt [Sinkleberg's VODKA Continued 554](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/554) at dffaea5e and [Ibn-batutta's prerequisite](https://git.gtahub.st/ClemEsBot1/vodka-continued/commit/7f51f334e77b465be43d59be58ceca4d6d76f07c).
- The bounded save flush adapts [Sinkleberg's VODKA Continued 515](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/515) at 579b3cff5e. That patch also credits iTwiixZ for VGLALALA/vodka-rdna 42a9b9f7.
- Sinkleberg and Coroq, streaming lookups from [VODKA Continued proposal 491](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/491), adapted at revision 53a8328ac43ee68bca50c92c56cb129bab8fbcbf.
- [Polka](https://github.com/polka-port/polka/tree/v1.1.8-native), including [GASBO-web's draw changes](https://github.com/polka-port/polka/pull/5), [tomk134's driving programs](https://github.com/polka-port/polka/commit/f5e19e8be249a0f09270045032b3b96e99447a38), [pipeline preparation](https://github.com/polka-port/polka/blob/v1.1.8-native/native/crates/darner-pc/src/render/ahead.rs) and [reflection filtering](https://github.com/polka-port/polka/blob/v1.1.8-native/native/crates/darner-pc/shaders/rr_own.hlsl).
- Polka and Tequila, [fog and histogram shaders](https://github.com/polka-port/polka/tree/v1.1.8-native/native/shaders/replace). The patch includes the HLSL and resource declarations.
- 808squigg, HissingCat, Volteone and Beer-XOF, [Fidelity Hustler 8 Hotfix 3](https://git.gtahub.st/808squigg/Fidelity/commit/258c7ab3214a9ad296095163c9b7758a109f9bd3). The adapted shader and helper are in the source patch.

### Sun shadow shader

`ab5455fc6abb804f.compute.hlsl` and its compiled form are distributed under [GPL-3.0-or-later](LICENSE). The file was adapted for Seaglass on 27 December 2026.

- [relaymlg, Darner #1283](https://git.gtahub.st/TrustNo1/Darner/pulls/1283) contributed the [single-angle shadow filter and coloured-caster path](https://git.gtahub.st/TrustNo1/Darner/src/commit/312967f63bf211273238085f724fbcbdb87ecc6f/native/crates/darner-pc/shaders/programs/ab5455fc6abb804f.compute.hlsl). See [Darner's credits](https://git.gtahub.st/TrustNo1/Darner/src/commit/312967f63bf211273238085f724fbcbdb87ecc6f/NOTICE.md).
- [Tequila 0.7.2 by recompdev](https://github.com/recompdev/tequila/releases/tag/v0.7.2) contributed the original coloured-caster shader.
- jstBRA ([LarpCity #5603](https://github.com/larpcity/larp/pull/5603)) and ly05010419 ([VODKA #939](https://github.com/skuza-oss/vodka/pull/939)) contributed the structured cascade shader `191ecaed66eea3b1`. Its view helpers and the VODKA `view_heap_layout.hlsli` are used here.
- [fablinoo and the kelvaroq contributors](https://github.com/fablinoo/kelvaroq) contributed the wide lighting tile format, brought into VODKA by [challi1337, #3916](https://github.com/skuza-oss/vodka/pull/3916).

### Steady sun filters

The two compute shaders and their compiled forms are licensed under [GPL-3.0-or-later](LICENSE). Seaglass modified them on 27 December 2026.

- Recompdev, Xmarc and the [Tequila v0.6.0 contributors](https://github.com/recompdev/tequila/releases/tag/v0.6.0) supplied the opposite-angle and quarter-turn filter. [Recompdev's commit ba9b1267](https://github.com/recompdev/tequila/commit/ba9b1267efee80c95993c49ef706272a9965116f) has parent `93939cf881561876ca21972a560c821a759d6fdf`. The two programs were taken from release revision `520ac57d5ec55722de9ceaccda0db359754f1b65` and matched that commit's [opaque](https://github.com/recompdev/tequila/blob/520ac57d5ec55722de9ceaccda0db359754f1b65/shaders/replace/191ecaed66eea3b1.compute.hlsl) and [tinted](https://github.com/recompdev/tequila/blob/520ac57d5ec55722de9ceaccda0db359754f1b65/shaders/replace/ab5455fc6abb804f.compute.hlsl) source files.
- jstBRA (LarpCity #5603) and ly05010419 ([VODKA #939](https://github.com/skuza-oss/vodka/pull/939)) contributed the structured cascade program `191ecaed66eea3b1`. Its VODKA descriptor lists, shifts and heap layout remain in use.
- [fablinoo and the kelvaroq contributors](https://github.com/fablinoo/kelvaroq) contributed the wide lighting tile format, brought into VODKA by [challi1337, #3916](https://github.com/skuza-oss/vodka/pull/3916).
- The tinted program `ab5455fc6abb804f` builds on Seaglass 0.8.10's adaptation of [relaymlg, Darner #1283](https://git.gtahub.st/TrustNo1/Darner/pulls/1283), [revision 312967f6](https://git.gtahub.st/TrustNo1/Darner/src/commit/312967f63bf211273238085f724fbcbdb87ecc6f/native/crates/darner-pc/shaders/programs/ab5455fc6abb804f.compute.hlsl), itself derived from [Tequila 0.7.2](https://github.com/recompdev/tequila/releases/tag/v0.7.2).
- SeriesXEmulator 1.2.0's credits identified these two passes and attributed the fixed half-size neighbours to ALapaque (LarpCity #2259, `61a76f6`). Seaglass implements that idea independently with four adjacent half-resolution texels, clamped to the active area and the two views. The original LarpCity patch was unavailable for comparison.

### Road lighting and history

GPL-3.0-or-later. Seaglass adaptation dated 27 December 2026.

- [808squigg, Fidelity Hustler 9](https://git.gtahub.st/808squigg/Fidelity/commit/bbc8af0e57f3c4d1b99b44a26b9274626cdf8c3b) supplied the foreground coverage and local light checks. The previous Seaglass port used [Hustler 8 Hotfix 3](https://git.gtahub.st/808squigg/Fidelity/commit/258c7ab3214a9ad296095163c9b7758a109f9bd3).
- [trustno1-coder, Darner](https://git.gtahub.st/TrustNo1/Darner/commit/ee8dfeb7d8b2621399c588c3e45b6469bed3a18e) adapted pixzl’s current-frame fill for newly exposed ground. The [preceding fix](https://git.gtahub.st/TrustNo1/Darner/commit/a495e066b7de711480d057247dc1dcb27b35743d) confines old neighbouring light to leaves. Darner also credits VictorGabb and OZeT for diagnosing the outline. The short version adapts that fill and limits a bright sample against the rest of the footprint.
- The full shader retains the original notices for Volteone/Darner, HissingCat, Beer-XOF, luoshengjin, dariusnv, sanleesam, KrakeKrip, LarpCeption, hako and VI-M. Its steady history already covers the long-filter settings described in [nandakoin’s Darner #1273](https://git.gtahub.st/TrustNo1/Darner/pulls/1273). Both approaches target the same pass.

### Vehicle shadow recovery

GPL-3.0-or-later. See the project LICENSE. Seaglass adaptation dated 28 December 2026.

- [808squigg, Fidelity Hustler 9 Hotfix 1](https://git.gtahub.st/808squigg/Fidelity/commit/c1687b41e9ed0f91963acc1aea29ce48e61b9c3d) supplied the contact, motion and plane tests. The Seaglass adaptation retains promoted descriptors, packed SRV biases and bit-preserving reads from float views.
- [Fidelity Hustler 9](https://git.gtahub.st/808squigg/Fidelity/commit/bbc8af0e57f3c4d1b99b44a26b9274626cdf8c3b) and [Hustler 8 Hotfix 3](https://git.gtahub.st/808squigg/Fidelity/commit/258c7ab3214a9ad296095163c9b7758a109f9bd3) provided the preceding history and surface tests.
- The shader source retains credits for Volteone, Darner, HissingCat, Beer-XOF, luoshengjin, dariusnv, sanleesam, KrakeKrip, LarpCeption, hako and VI-M.

### Benchmark material

The city flight used VIrage 0.7.2 for camera timing and submission measurements. The comparison images are captures from separate local test sessions. Trademarks, artwork and third-party game content belong to their respective owners. The code license does not grant rights to the underlying game or its artwork. The release includes no game archives or player data.

## Seaglass Fast 0.8.8, 26 December 2026

The base remains VODKA 0.9.1 by skuza and contributors. Setup verifies the archive of [the original revision mirrored by VODKA Continued](https://git.gtahub.st/ClemEsBot1/vodka-continued/src/commit/b97d1a94dc5a3dd8f063efb51b03c734fbf9af59) before applying the [renderer patch](engine/seaglass.patch). The [upstream README](https://git.gtahub.st/ClemEsBot1/vodka-continued/src/commit/b97d1a94dc5a3dd8f063efb51b03c734fbf9af59/README.md) contains additional credits.

The renderer adapts the following proposals from [VODKA Continued](https://git.gtahub.st/ClemEsBot1/vodka-continued). Seaglass retains its packed shadow format, checks shadow samples against the screen boundaries and preserves the headlight changes described below.

| Contributor | Changes adapted |
| --- | --- |
| Sinkleberg | [Lamp shadow sampling](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/360), [foliage history](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/368), [descriptor synchronization](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/369) and [frame generation timing](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/353). |
| sanjxz54 | [Logging changes in reflection status](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/349). |
| Ibn_razzi | [Texture uploads](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/348), [pending texture references](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/337), [readbacks](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/334), [barrier storage](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/339), [barrier submission](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/333), [resource cleanup](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/335) and [controller prompts](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/296). |

The experimental separate HUD layer for DLSS frame generation adapts the approach of the [Larp More Better 0.9.1 team](https://github.com/larp-more-better/larp-more-better/commit/8e9044a022072158ce0f7ff0b7ecd2151727cf10).

During testing, Seaglass reverted Sinkleberg’s [per-view reflection checks](https://git.gtahub.st/ClemEsBot1/vodka-continued/pulls/354) after they rejected valid reflection inputs. This release uses the 0.8.7 approach to sharing ray data between the main camera and mirrors.

### Changes carried forward from 0.8.6 and 0.8.7

These changes from the 25–26 December development builds first appear together in public version 0.8.8.

- Seaglass adapted frame presentation from VODKA 0.9.2 and changes to pipeline readiness and reflection inputs from [VODKA Continued](https://git.gtahub.st/ClemEsBot1/vodka-continued) 1.0.2. Worker limits, GPU submission, streaming and pipeline caching draw on [VODKA Continued 1.1.2 Beta 2](https://git.gtahub.st/ClemEsBot1/vodka-continued/src/commit/63dccf172eea2038e796ba428eec29cb594705a9) by ClemEsBot1, Ibn_razzi and other contributors. This includes work credited to Baphomet on Darner #1180.
- [Larp More Better 0.9.0 (Moonshot)](https://git.gtahub.st/larp-more-better/larp-more-better/src/commit/8f4174a289bdd4fb2d58dfbc92d0ca387393f826) contributed local shadow isolation from VODKA #3392, Beer RR history and sampling changes, streaming and memory management. Earlier adaptations include [Larp More Better 0.8.0](https://git.gtahub.st/larp-more-better/larp-more-better) (revision `b72e757d06fc753f4b14d074ceba1b18c1233a79`, engine `4f79012`) and the Beer RR changes in [proposal #826](https://github.com/larp-more-better/larp-more-better/pull/826).
- [Fidelity](https://git.gtahub.st/808squigg/Fidelity/releases) by 808squigg and collaborators inspired the headlight fix. The reflection masks draw on ZerefDragnee1l’s LarpCity #1558. Seaglass keeps the game and glass masks when adjusting brightness rejection for Beer RR.
- [Karma 0.9.3](https://git.gtahub.st/itsKARMA/vodka-karma/releases/tag/v0.9.3) contributed the streaming cache policy and informed the optional extended queue. Seaglass added hardware and resource pressure checks. The frame batch pool key comes from [Hustler](https://git.gtahub.st/skodar/CoinTosser/commit/9defafee4e0b46765a5570410f801e10ba3e9fa3).

## Changes on 23 December 2026

- Seaglass 0.8.5 adopted VODKA 0.9.1 by skuza and contributors. Links to the original proposal numbers below identify the source of each change even if the original host is unavailable.
- Seaglass adapted the [glass guide correction](https://git.vodka.build/skuza/vodka/pulls/63), [memory trimming changes](https://git.vodka.build/skuza/vodka/pulls/64) and [descriptor and ray tracing optimizations](https://git.vodka.build/skuza/vodka/pulls/79) from VODKA contributors.
- [Larp More Better](https://github.com/larp-more-better/larp-more-better/pull/554) contributed the reflection highlight changes. This release uses the upstream raw reflection implementation.
- [Leila v2.2.0](https://github.com/tshadofr/Leila/releases/tag/v2.2.0), by tshadofr and contributors, inspired the active worker limit during gameplay.
- Seaglass retains its scheduling, overlays and custom shadow variants. Setup compiles the shaders locally. This release also updates launcher settings migration and the optional verified VISE runtime.

## Renderer history

- [VODKA 0.8.1](https://github.com/skuza-oss/vodka/tree/da4549a766325faecbd58d7c0b830b1614d2b44b), by skuza and contributors, was the base for Seaglass 0.8.3. Its declared license is GPL-3.0-or-later. See the [upstream credits](https://github.com/skuza-oss/vodka/blob/da4549a766325faecbd58d7c0b830b1614d2b44b/README.md#license-and-credits) for the full history and third-party notices. The local installation retains the upstream README, changes and license.
- Parts of the renderer changes trace through the local Stride 0.1 work based on VODKA 0.7.6, revision `0f331e0875b1fec4acfb663a098a4d4bd7bc0fdc`. They include adaptations of Larp More Better 0.7.0-experimental, revision `862f596cfdfa64e048322106a8caba3ae2083d05` (GPL-3.0-or-later), in areas including drawing, frames, ray tracing and pipeline management. Earlier work includes larp-frontier by CuddlyBlanket at `3355eda`, larp by CNF and contributors, and VIctory by Marvisak and contributors.
- The local-light visibility correction adapts [life2015's work](https://github.com/life2015/vodka/commit/6106c04b) under GPL-3.0-or-later, proposed in [VODKA PR 3847](https://github.com/skuza-oss/vodka/pull/3847). The adaptive audio changes draw on [bmarcnhii1-max's proposal](https://github.com/skuza-oss/vodka/pull/3195).
- [VIctory Suspect 1.0.1](https://git.victorybogdy.com/victory-bogdy/victory-suspect/releases/tag/v1.0.1) inspired request aging and a DLSS history reset after extended pauses. [Clancy 1.10 by ka1qux](https://github.com/ka1qux/clancy-larp/releases/tag/v1.10.0) inspired the video memory hint for lower-memory discrete GPUs.
- [seaglass.patch](engine/seaglass.patch) modifies the upstream renderer. Changes include worker scheduling, pacing, resource binding, graphics settings, the overlay, pipeline processing and shader translation. [Shadows.ps1](engine/Shadows.ps1) adapts verified shader inputs locally. The source change set and the scripts needed to apply it are included in this distribution.

## Renderer changes on 20 December 2026

Seaglass adapted selected changes from these VODKA proposals under GPL-3.0-or-later.

| Proposal | Author | Revision | Changes used |
| --- | --- | --- | --- |
| [#4699](https://github.com/skuza-oss/vodka/pull/4699) | LOLQQ1 | [8c2b5348](https://github.com/skuza-oss/vodka/commit/8c2b534820088d920f2cb19c3e1bbe254a2dccc3) | Workers reclaim decoded DirectStorage cache entries when system memory runs low. |
| [#4644](https://github.com/skuza-oss/vodka/pull/4644) | fl4rion | [fac464a8](https://github.com/skuza-oss/vodka/commit/fac464a816c5f0da5e27c6343725c4f473c7fafa) | Shader scans read smaller files first. |
| [#4686](https://github.com/skuza-oss/vodka/pull/4686) | justlacia | [84138363](https://github.com/skuza-oss/vodka/commit/84138363f30510514aa1d203d4934914efccea21) | Pipeline history retains the first key in files with a UTF-8 byte order mark. |
| [#4727](https://github.com/skuza-oss/vodka/pull/4727) | HungrySharkNet | [b609afc7](https://github.com/skuza-oss/vodka/commit/b609afc750d8d15a09a90167eefc48ca185e72ff) | Selected descriptor table, scratch allocation and shadow refresh changes. |
| [#4638](https://github.com/skuza-oss/vodka/pull/4638) | JD-Espinoza | [b054069f](https://github.com/skuza-oss/vodka/commit/b054069f75155b9ffc7d4d53f4bc95497a5f0942) | Optional worker priority, video memory budget and depth tile isolation changes. |

[Suspect 1.1.0 by DKSus17](https://github.com/DKSus17/Suspect/tree/b66f50b7f60c37f06ab61646af91c108e878a0b5) inspired an independently written option to skip empty graphics draws and the use of VODKA's existing option to defer command list closes.

[VIctory Bogdy 3.0.0 by ByBogdy and contributors](https://git.victorybogdy.com/victory-bogdy/victory-bogdy/src/commit/d9710a55f9a2fb10ceeef79118f6c38c938db45c/crates/bogdy-gpu/src/host/listfence.rs) inspired a review of resource retirement. Seaglass independently implemented reuse of queue storage when releasing completed GPU resources.

## Raw reflections added on 21 December 2026

The experimental Beer RR option adapts [freyandere’s VODKA reference port #5090](https://github.com/skuza-oss/vodka/pull/5090) through [86f7a709](https://github.com/skuza-oss/vodka/commit/86f7a709811858a93e05dbf65a1b37c6853f618b). Credit goes to **Beer** for the raw reflection design in Beer 0.13.2, and to **Larp More Better** and contributors for the renderer modules and shader translation in [v0.8.1](https://git.gtahub.st/larp-more-better/larp-more-better/releases/tag/v0.8.1) ([source](https://git.gtahub.st/larp-more-better/larp-more-better/archive/v0.8.1.zip), GPL-3.0-or-later). Seaglass adapts that work to its own pipeline binding, render queue, launcher and preparation settings. The graphics trace capture, surface guides, indirect dispatch handling and GPU frame constants also adapt LMB 0.8.1. Seaglass associates guides with the current frame and skips unmatched inputs. The shader pack retains the ordinary material replacement for launches without Beer RR.

## Gameplay options added on 21 December 2026

The Seaglass single-player traffic and police script, launch controls and simulation tests are part of this source distribution. The launcher can download the [VISE 0.9.8 Windows runtime](https://github.com/letilav0/VISE/releases/tag/v0.9.8) by letilav0 and contributors on request. Only the files needed to run the Luau script and their licenses are selected. No VISE or Luau binaries are in this release. The runtime keeps the VISE and Luau license notices in its licenses directory.

References include [Kerosene’s traffic research](https://kerosene.gg/research/world/population-and-traffic/), [driving notes](https://kerosene.gg/research/vehicles/auto-drive/) and the provisional [witness](https://github.com/ragetools/vi-natives/blob/main/natives/LAW/_SuppressWitnessReportsForPed.md) and [law reaction](https://github.com/ragetools/vi-natives/blob/main/natives/LAW/_SuppressLawReactionsToPed.md) names from vi-natives. Seaglass is an independent project.

## External components

The launcher does not grant rights to any game, SDK, vendor library, external software, logo or trademark. Obtain authorized copies and observe the terms of each publisher. This project is independent of the upstream projects, game publishers, platform owners and hardware vendors.

Retain the applicable notices and record your own changes and dates when sharing modified source. If you distribute a compiled renderer separately, provide complete corresponding source for that exact build, including the underlying source, modifications, shader sources and build scripts, in accordance with its licenses.
