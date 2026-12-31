# Seaglass Fast 0.9.9

**Windows prerelease** &nbsp;·&nbsp; [**Download the launcher**](https://github.com/chipshopman34/seaglass-fast/releases/download/v0.9.9/Seaglass-Fast-Testers.zip) &nbsp;·&nbsp; [Release notes](https://github.com/chipshopman34/seaglass-fast/releases/tag/v0.9.9) &nbsp;·&nbsp; [Changelog](CHANGELOG.md) &nbsp;·&nbsp; [Credits](NOTICE.md)

Seaglass Fast is a Windows launcher and renderer based on VODKA. Supply your own compatible game installation. Use **F9** for performance and **F10** for graphics settings.

**Native 1440p by default.** Fresh installs start with Beer Ray Reconstruction, Neural Rendering and frame generation off. Existing profiles keep your choices. The initial FPS limit and console profile depend on the GPU.

0.9.9 reduces repeated work when recording draw calls and decoding textures. It also updates lamp shadows, reflections and the optional Neural Rendering encoder. You can try the **PS5 Pro 1440p** graphics preset or stay on Series X. [See the changes since 0.9.3](CHANGELOG.md).

[![RTX 5080 city flight with Neural Rendering on. Average FPS rose from 42.28 to 43.46 while the 1% low fell from 33.99 to 32.10.](docs/city-099.png)](docs/benchmarks-099.md)

One timed flight per local build, with **NR on** and elevated background activity on both runs. The comparison is against the local 0.9.8 build. [Settings, limitations and data](docs/benchmarks-099.md)

## Install or update

1. Close the game and launcher. Extract **Seaglass-Fast-Testers.zip** to a new local folder. Open **Seaglass.exe** and check that it shows **0.9.9**.
2. Select your own compatible game folder or choose the executable. **Check files** verifies the selection without starting the game.
3. Choose **Use Fast**, then select **Series X** or **Series S**. **Graphics** controls quality and the FPS cap. **Gameplay** has two optional switches.
4. Leave **Neural Rendering** off for first setup. Press **Play** and review the prompt. Keep setup open while it compiles the renderer, obtains the graphics libraries and prepares shaders. **Prepare shaders** runs preparation without starting the game.

**Upgrading from 0.9.3 or an earlier public release?** Seaglass keeps your saves, current profile and local cache in `%LOCALAPPDATA%\SeaglassLauncher`. Setup builds the new renderer in `Fast099-v1`. Some shaders may need to rebuild. A custom renderer stays selected until you choose **Use Fast**.

If you have saves in a separate installation, use **Saved games → Import saves** and select that installation’s `saves` folder. Keep the originals until you verify your progress.

You need your own authorized game installation, 64-bit Windows 10 or 11, .NET Framework 4.8, Windows PowerShell, curl, an x86-64-v3 CPU and a compatible DirectX 12 GPU. First setup needs internet, several GB of space and time to compile. It can take tens of minutes. Setup offers to install missing tools. If Windows requests a restart, reopen Seaglass and press **Play** after rebooting.

## New in 0.9.9

- **Graphics → PS5 Pro 1440p** selects Series X with nine changes to motion blur, lighting, shadows and ray tracing. It requests uncapped, borderless native DLAA on a compatible GPU. Switching away restores earlier overrides. Restart to apply lighting changes.
- The main pause menu can now show **Exit Game** on supported build 1.0.2.1. Save before confirming. The option stays hidden if the renderer cannot verify the menu and exit handler.
- For fresh settings, choose a preset first, then turn on Beer RR or Neural Rendering separately if you want them. The optional switches for these features only apply once you enable the feature itself.

Open **Play → 0.9.9 options** with **Use Fast** selected. Each switch applies on the next launch. Changing picture presets leaves these switches alone.

| Option | Default | What it does |
|---|---|---|
| Free unused GPU memory sooner | On | Use smaller allocations and release unused tiles sooner when less than 128 MiB remains below the memory target. |
| Prefer recently active workers | On | Give background callbacks to workers already awake or recently idle. |
| Limit waits for optional shader variants | On | Allow up to 8 ms per frame for optional variants when a usable base pipeline is available. |
| RTX 50 broken-glass workaround | Off | Skip one damaged-glass effect if breaking windows causes a crash. Windshields can look different. |
| Limit caching during startup | On | On systems with more than six fast cores and at least 14 GiB of dedicated VRAM, skip storing decoded zlib blocks until the world appears. Then restore the usual cache. |
| Read ahead on repeat loads | On | Read up to 256 MiB of previously requested data in the background. The worker stops under memory pressure or when its time runs out. |
| Stabilize distant lights | On | With Beer RR enabled, reduce isolated bright peaks before reconstruction. Turn it off if distant lamps look too dim. |
| Close gaps in distant trees | On | Align the switch from tree meshes to distant images at High and Ultra tree detail. This is separate from the DLSS quality setting. |
| Test a foliage depth pass | Off | Draw selected leaf silhouettes first to skip some hidden pixels. The extra draws did not show a clear speed benefit on the test PC. |
| Filter rain motion at 2× | Off | Filter isolated streaks in motion and depth inputs for supported 2× frame generation. This leaves frame generation itself unchanged. |
| Group stutters into a local report | Off | Save a renderer log and a timing summary when you exit. Open **Open last frame report** to see groups of long frames, including separate startup labels where available. |

The report groups frames of at least 32 ms. Its counters can help investigate a hitch but cannot prove what caused it. Reports stay on your PC. Review the summary before sharing and keep the raw log private because it may contain local paths.

## New in 0.9.2

The renderer changes how it schedules capped frames, prepares ray tracing and streams textures. If you change **Ray-traced sun shadows** in F10, restart the game to apply the setting.

Choose **Use Fast** on the Play page, then open **Graphics → Seaglass Fast options → More experiments**. The four switches added in 0.9.2 apply the next time you launch. They stay on this PC when you change or export a graphics profile.

| Option | Default | What it changes |
| --- | --- | --- |
| Wait for streetlight shadows | Off | Waits for lamp data before tracing selected shadows. Try it if streetlights flicker. The wait can add time to a frame. |
| Track moving water with Beer RR | On | Uses depth and visibility to track reflections on water. Takes effect only when you enable Beer RR and water reflections. |
| Reduce oversized lens flares | Off | Uses smaller night flares at high resolutions. |
| Measure exposure for DLSS K | Off | Measures scene brightness for DLSS Super Resolution model K in automatic exposure mode. Requires **Ray reconstruction → Off**. |

The existing **Reduce road light trails** option now uses a revised vehicle shadow filter. It requires **Road lighting recovery** and takes precedence over **Extended lighting history**.

**0.9.2 development note** — Windows crashed with a bugcheck during local testing of an experimental parallel compute path. The cause remains unknown. That path remains excluded.

## City profiles

Select **Use Fast → Graphics → City profiles**. All six optional profiles leave **Beer RR and Neural Rendering off**. They select Series X, 1440p output, full textures, 100% draw distance and hardware ray tracing. Heat haze, motion blur and depth of field are off. **Native** renders at 2560 × 1440. **Ultra Quality** renders at 1968 × 1104 and uses DLSS to reconstruct 1440p. You can adjust the selections before saving.

- **Native** or **Ultra Quality** keep frame generation off. These two profiles have a 120 FPS limit.
- **Native · 30 × 2** targets a 30 FPS base with 2× frame generation and NR off.
- **Native · uncapped × 2** and **Ultra · uncapped × 2** leave the base rate uncapped.
- **Ultra · 30 × 2** targets a 30 FPS base with 2× frame generation and NR off.

The city profiles require compatible NVIDIA hardware. For other GPUs, start with the regular defaults or choose **GPU suggestion**. Preserve your current profile with **Export profile** before experimenting.

### Archived city comparison · 0.9.0

[Day and night images and test settings](docs/benchmarks.md) &nbsp;·&nbsp; [Measurements (CSV)](docs/city-results.csv) &nbsp;·&nbsp; [Download the interactive comparison](https://github.com/chipshopman34/seaglass-fast/releases/download/v0.9.0/Seaglass-0.9.0-City-Comparison.zip)

These measurements and images come from the tuned 0.8.11 candidate for **0.9.0**. Extract the optional ZIP and open **Compare.html** to compare any two profiles across 12 full-resolution captures.

### Neural Rendering

NR is optional and separate from Beer Ray Reconstruction and frame generation. **Complete first setup with NR off.** On a compatible RTX 50 system, supply a compatible, publisher-signed NVIDIA `nvngx_dlssnr.dll` in `%LOCALAPPDATA%\SeaglassLauncher\Fast099-v1\renderer\dlss` before turning on **Neural rendering** in Graphics. The launcher checks for the file. The renderer and driver determine whether it can run.

Manually turning NR on for a fresh city profile requests one NR pass at 100%, preset A, Natural, strength 80%, detail 100%, local tone 0% and automatic skin detail. The public ZIP and automatic setup omit the NR DLL. Leave NR off if it is unavailable.

## Gameplay

The two switches are independent. Both start off. Select either or both and click **Play**. Changes take effect at the next launch and stay on this PC.

| Setting | What it changes |
| --- | --- |
| **Calmer traffic** | Nearby civilian drivers heading your way drive less aggressively. Cars closing in from behind can ease off for 1.25 seconds. Traffic density stays the same. |
| **Police grace period** | While you’re unarmed, a low-speed collision or new witness signal can delay reports and police reactions for 2.5 seconds. The next window can begin after 8 seconds. Existing wanted stars stay intact. |

Both features pause during detected missions and wanted activity. They’re experimental. The game’s signals can misclassify incidents. Traffic can still collide, and driver behavior can persist until vehicles leave the area.

Use **Seaglass Fast** and single-player game build **1.0.2.1**. The first launch with either option on downloads the [VISE 0.9.8](https://github.com/letilav0/VISE/releases/tag/v0.9.8) Windows bundle from GitHub. Seaglass verifies the archive and selected files before use, then runs the [script](src/FreeRoam.luau) from a separate local folder. The menu, example scripts and input plugins are excluded. Turn both switches off to use the standard renderer without this dependency. Shader preparation and custom renderers never receive the optional script.

## Beer RR reflections

On an NVIDIA RTX GPU, select **Use Fast** and open **Graphics → Image reconstruction**. Choose **DLSS** as the upscaler, then choose a **Ray reconstruction** mode.

| Mode | What it does |
| --- | --- |
| **Off** | Keeps the regular reflection path. |
| **Standard** | Uses the existing DLSS Ray Reconstruction path. |
| **Beer RR (experimental)** | Sends raw reflection data to DLSS. Look for less noise on chrome, polished cars and wet roads. |

Choose **Native** to keep the selected render resolution. This option does not change your FPS limit, resolution or frame generation. Choose a preset first, then set the reflection mode. Restart through the launcher to switch. Existing profiles keep their old setting.

Beer RR targets game build **1.0.2.1**. The first launch can compile additional shaders. For glass, water and reflective surfaces, the renderer uses extra information where the scene provides it. The launcher offers separate controls for glass and water reflections. If shimmer persists, please report the location, time of day and GPU driver. You can compare the same scene with Standard after restarting. In the F10 menu, look for **Raw reflections**.

### 4K output with DLSS Quality

For 4K output from approximately 1440p on a compatible RTX card, choose **Resolution → 3840 × 2160**, **Upscaler → DLSS** and **Render mode → Quality**. For the optional reflection setup, select **Beer RR** and turn **Frame generation** off. Native 1440p remains available. A 1440p monitor still displays 1440p. Rendering a larger output can cost extra GPU time and memory.

## Renderer changes

Seaglass uses [VODKA 0.9.1](https://git.gtahub.st/ClemEsBot1/vodka-continued/src/commit/b97d1a94dc5a3dd8f063efb51b03c734fbf9af59) by skuza and contributors as its base. See the [renderer patch](engine/seaglass.patch), [15 shadow shader variants](engine/Shadows.ps1) and [full credits](NOTICE.md).

- The renderer batches CPU work, reuses resource tables and recycles queue storage as the GPU finishes work.
- When system RAM runs low, background workers release cached decompressed data. In-flight reads keep their buffers. Disk activity can increase while memory stays low.
- Offline scanning handles small files first. Pipeline history keeps the first entry in UTF-8 files with a byte order mark.
- On **Graphics**, the first four renderer options start on. **Manage limited GPU memory** starts off. Settings persist separately from graphics presets.

| Control | What to watch |
| --- | --- |
| Prioritize delayed rendering work | Raises worker priority during stalls. Listen for audio glitches and watch frame times in long sessions. |
| Defer command list closing | Shifts CPU work between threads. Check whether slow frames become less frequent. |
| Reuse ray tracing size queries | Caches matching driver queries. Disable it if you see rendering errors or instability. |
| Skip empty draws | Avoids setup for certain zero-work draws. Stays inactive with frame generation selected. |
| Manage limited GPU memory | Intended for reported GPU budgets of 10–12 GiB. Can reduce distant detail under pressure and increase depth buffer memory use. Leave off when comparing image quality. |

### Seaglass Fast options

Choose **Use Fast** and open **Graphics → Seaglass Fast options**. Changes apply on your next launch. These switches are unavailable for a custom renderer.

| Option | Default | When to use it |
| --- | --- | --- |
| Stabilize headlights with Beer RR | On | Reduces flicker from bright lamps. Try turning it off if moving lights leave trails. |
| Protect local shadows | On | Keeps road and wall shadows when another view clears the same shadow map. |
| Smooth lamp shadows | On | Smooths shadow edges during camera movement. Turn it off to use the previous filter. |
| Separate HUD for DLSS frame generation | Off | Experimental on supported SDR frames. Enable DLSS frame generation separately and hide F9 and F10 to test. |
| Ray Reconstruction preset E | Off | Requests preset E when Ray Reconstruction is active. Leave off for the default preset. |
| Extended GPU queue | Off | Tests a longer queue when GPU memory allows. It can cost more memory and increase input latency. |

Under **Startup and rendering**, these options start enabled for compatible systems. They apply on the next launch.

| Option | Purpose |
| --- | --- |
| RTX 50 shader tuning | Uses the tuned set for preparation and play on detected RTX 50 cards. Disable this to compare against the standard path. |
| Road lighting recovery | Refreshes lighting when cars uncover pavement. |
| Reuse tiled texture memory | Reclaims free texture blocks as areas stream in. |
| Stabilize glass reflections | Uses recent glass information with Beer RR. |
| Optimize sun shadows | Selects the sun filtering path on supported NVIDIA drivers. Unknown drivers and affected releases keep the fallback. |
| Prepare ray tracing early | Starts selected ray tracing passes while loading. |
| Prepare DLSS and Beer RR early | Prepares compatible upscaler features when memory permits. |
| Continue if pipeline loading stalls | Allows startup to continue after four minutes without a new completion. Background work can still cause a wait. |
| Batch rendering commands | Groups adjacent binding commands while preserving draw order. |

Under **More experiments**, only **Track moving water with Beer RR** starts checked. See the [0.9.2 controls](#new-in-092) above. Other options include alternate road lighting, sun shadow, fog and exposure shaders, extra memory checks, controller tap handling and ray batching. Change one option at a time so you can identify a regression. The optional switches can change memory use, startup time or image quality.

## Pipeline loading

The **Play** page has two optional settings. Both start off and stay on this PC when you change or export a graphics preset.

- **Preload all known pipelines** runs full shader and pipeline preparation before the first launch for the selected console. It reuses compatible cache entries. Each time the game starts, the renderer also loads the pipeline combinations recorded on this PC. This takes longer and uses more RAM. If you see low memory warnings, leave it off. The renderer can defer work under memory pressure, and new scenes can still introduce new combinations.
- **Show pipeline progress only at startup** hides the loading banner during gameplay. It leaves the amount of work and memory warnings unchanged.

Click **Play** to save and launch. To run just the offline pass, select **Prepare shaders**. A successful full pass also covers balanced preparation for that console. Changing the GPU, driver, renderer or game executable can require a new pass. Keep the existing cache. For a manually selected renderer, full preload requires support for the 0.9.1 preparation command and output.

## Graphics

The GPU suggestion favors Series S for integrated adapters, unknown hardware or less than 11 GiB of reported dedicated memory. You can change this yourself. Applying a preset also changes the console selection. Your saved choice persists across restarts.

| Preset | Console | Output | Rendering | FPS limit | Frame generation |
| --- | --- | --- | --- | --- | --- |
| 1440p Fast | Series X | 2560 × 1440 | DLSS native | 120 | Off |
| 1440p + 2× | Series X | 2560 × 1440 | DLSS native | 144 | DLSS 2× |
| GPU suggestion | Depends on adapter | 1080p or 1440p | Hardware-dependent | 30, 40 or 60 | Off |

The FPS limit is a setting. Actual performance depends on your hardware, renderer and scene. The Fast profiles request hardware ray tracing, full textures, rain, dynamic weather and fixed scheduling.

The PS5 Pro preset selects six render workers. Other new profiles and presets use eight render workers if your PC has at least 16 logical processors and a discrete RTX 50 GPU with at least 16 GiB of reported video memory (rounded to the nearest GiB). Other systems start with six. Saved and imported profiles keep their worker count.

Leave Neural Rendering and Frame Warp off for automatic setup. You can supply the optional NR runtime after setup. Frame Warp requires a separately configured renderer. A renderer may ignore options it does not support.

## Where files go

The launcher's own state lives in `%LOCALAPPDATA%\SeaglassLauncher`. Paths stay in `paths.txt`. Only the settings in a `.sgprofile` are shared by **Export profile**. An import changes the editor until you save or play.

- The launcher reads in-game picture settings when it opens. Save or play to apply your changes. Other settings in the local INI are preserved. A changed INI is backed up as `settings.ini.previous`.
- **Saved games** works with the launcher's own save folder. Use **Import saves** to copy a trusted, compatible save tree from another installation. The existing tree is moved aside before replacement and kept for recovery. To switch back, import the previous folder.
- Save transfers accept only the supported account, slot and version layout on a local drive. They reject linked files, junctions, overlapping locations, malformed trees and oversized backups. Limits are 512 MiB and 4,096 entries. Structural checks cannot verify in-game progress.
- The first run prepares shaders locally. The launcher does not import compiled caches from other machines. An external renderer may also maintain its own logs and files.

## What setup does

- Seaglass checks for Microsoft Visual Studio 2022 C++ Build Tools, a Windows SDK with DXC and the Rustup toolchain `1.98.1-x86_64-pc-windows-msvc`. On computers without WinGet, use Visual Studio Installer with the Desktop development with C++ workload and [Rustup](https://rustup.rs/). Install that toolchain with rustfmt and Clippy.
- Setup downloads VODKA 0.9.1 source from the VODKA Continued mirror on git.gtahub.st at the revision in [Source.ps1](engine/Source.ps1) and checks the archive digest. It verifies the source patch and original and resulting file identifiers, then builds the modified renderer with locked Cargo dependencies. It compiles the lamp filter before building the renderer and builds the shader pack locally, including 15 Fast shadow variants. The compiler and CPU target can affect the output. The release targets x86-64-v3. Additional shader sources and declarations are part of the patch. [Assemble.ps1](engine/Assemble.ps1) builds the road, sun, reflection, fog and exposure selections locally.
- The checked upstream runtime installer downloads Direct3D 12 Agility SDK, SDL3, DLSS, Streamline including Reflex, Ray Reconstruction, FSR and XeSS files from their publishers. Their own license terms apply. These downloads are separate from the ZIP. No game files, compiled renderer, game caches, mod menus or vendor DLLs are bundled.
- The managed renderer lives in `%LOCALAPPDATA%\SeaglassLauncher\Fast099-v1\renderer` with build ID `seaglass-fast-099-v1`. Subsequent launches reuse it. If a runtime is missing or empty, Play requests setup again. If a download fails, correct the connection and retry. A checksum mismatch stops setup. If setup reports a failed local renderer check, close the game, rename only the indicated renderer or prepared folder to a new backup name and click Play again. Keep your data and cache folders. A detected GPU or driver change triggers shader preparation. Use the reviewed version of the source and build scripts together.
- To use a different compatible renderer, select **Browse** next to Renderer. Choose only trusted files. **Use Fast** returns to the managed installation. The Gameplay switches are inactive with custom renderers. External installations may load their own components.

## Build from source

In a short local folder, review the source, then run these PowerShell commands from the repository root.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Build.ps1 -Test
.\out\Seaglass.exe
```

The launcher builds offline with the C# compiler included in the Windows .NET Framework. The launcher tests use synthetic files and never start the game. If your organization manages PowerShell, follow its policy. The launcher embeds the setup scripts and source patch. Keep the patch bytes unchanged when checking out the repository.

To build and install just the renderer with the prerequisites already installed, run `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\engine\Setup.ps1`. This uses the same managed folder. The [timing examples](timing/README.md) are separate Rust exercises for developers.

The optional Luau tests use a mock game, including independent Traffic and Police checks, mission guards, cooldowns and failure recovery. Install the Luau command-line interpreter, then run this from the repository root.

~~~powershell
.\tests\TestGameplay.ps1 -Luau C:\Tools\Luau\luau.exe
~~~

For the offline installation test, set the environment variable `SEAGLASS_TEST_VISE_ZIP` to the official VISE 0.9.8 Windows runner ZIP before running the build with `-Test`. The tests verify the archive, simulate all four switch combinations and check that a second launch can reuse the runtime. They do not execute the game or downloaded components.

## License

Read [NOTICE.md](NOTICE.md) for the source history, changes and third-party credits. See the [GNU GPL](LICENSE) for redistribution terms. Include the complete corresponding sources and build scripts with any build you share. Review each dependency separately before redistributing it. The repository tracks an explicit list of source and documentation files. The [archived benchmark images](docs/benchmarks.md) accompany the 0.9.0 measurements. The original game and third-party material remain the property of their respective owners.
