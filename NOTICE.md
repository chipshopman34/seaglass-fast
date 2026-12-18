# Seaglass Fast source notices

Modified on 18 December 2026 for the Seaglass Fast community build.

The Seaglass launcher, setup scripts, timing examples and original changes are offered under the GNU General Public License, version 3 or later. See [LICENSE](LICENSE). Existing source remains subject to its applicable notices. The software is provided without warranty.

## Renderer history

- [VODKA 0.7.7](https://github.com/skuza-oss/vodka/tree/6a4f304a73eb96a7ba3504a956ec93f4d6527614), by skuza and contributors, is the base of the source patch. Its declared license is GPL-3.0-or-later. See the [upstream credits](https://github.com/skuza-oss/vodka/blob/6a4f304a73eb96a7ba3504a956ec93f4d6527614/README.md#license-and-credits) for the full history and third-party notices. The local installation retains the upstream README, changes and license.
- Parts of the renderer changes trace through the local Stride 0.1 work based on VODKA 0.7.6, revision `0f331e0875b1fec4acfb663a098a4d4bd7bc0fdc`. They include adaptations of Larp More Better 0.7.0-experimental, revision `862f596cfdfa64e048322106a8caba3ae2083d05` (GPL-3.0-or-later), in areas including drawing, frames, ray tracing and pipeline management. Earlier work includes larp-frontier by CuddlyBlanket at `3355eda`, larp by CNF and contributors, and VIctory by Marvisak and contributors.
- [seaglass.patch](engine/seaglass.patch) modifies the upstream renderer across 42 files. Changes include worker scheduling, pacing, resource binding, graphics settings, the overlay, pipeline processing and shader translation. [Shadows.ps1](engine/Shadows.ps1) adapts verified shader inputs locally. The source change set and the scripts needed to apply it are included in this distribution.

## External components

The launcher does not grant rights to any game, SDK, vendor library, external software, logo or trademark. Obtain authorized copies and observe the terms of each publisher. This project is independent of the upstream projects, game publishers, platform owners and hardware vendors.

Retain the applicable notices and record your own changes and dates when sharing modified source. If you distribute a compiled renderer separately, provide complete corresponding source for that exact build, including the underlying source, modifications, shader sources and build scripts, in accordance with its licenses.
