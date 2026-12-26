# Seaglass Fast source notices

Modified from 19 to 26 December 2026 for the Seaglass Fast community build.

The Seaglass launcher, setup scripts, timing examples and original changes are offered under the GNU General Public License, version 3 or later. See [LICENSE](LICENSE). Existing source remains subject to its applicable notices. The software is provided without warranty.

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
