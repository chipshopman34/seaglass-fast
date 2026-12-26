# Seaglass Fast 0.8.8 Hotfix 1

Seaglass Fast is a Windows launcher and custom renderer focused on smooth frame pacing at native 1440p. **F9** shows performance. **F10** opens in-game graphics settings.

[Download the Windows launcher](https://github.com/chipshopman34/seaglass-fast/releases/download/v0.8.8/Seaglass-Fast-Testers.zip) · [Release notes](https://github.com/chipshopman34/seaglass-fast/releases/tag/v0.8.8) · [Credits](NOTICE.md)

**Already on 0.8.8?** Download the updated ZIP above. Open **0.8.8 Hotfix 1** and choose **Use Fast** to rebuild the renderer once. This addresses DirectX errors involving reflections, sharpening and memory mapping. Keep your saves and shader cache.

[Changes since 0.8.5](CHANGELOG.md) include a Beer RR shimmer fix, steadier headlights, smoother lamp shadows and quicker access to finished pipelines.

## Install or update

1. Extract **Seaglass-Fast-Testers.zip** to a new local folder. Open **Seaglass.exe**.
2. Select your own compatible game folder or choose the executable. **Check files** verifies the selection without starting the game.
3. Choose **Use Fast**, then select **Series X** or **Series S**. **Graphics** controls quality and the FPS cap. **Gameplay** has two optional switches.
4. Press **Play** and review the prompt. Keep setup open while it compiles the renderer, obtains the graphics libraries and prepares shaders. **Prepare shaders** runs preparation without starting the game.

Upgrading from public v0.8.1, v0.8.3, v0.8.5 or the original v0.8.8 keeps your saves, current profile and local cache in `%LOCALAPPDATA%\SeaglassLauncher`. The updated renderer gets its own folder. Incompatible shader entries may rebuild. If you have saves in a separate installation, use **Saved games → Import saves** and select that installation’s `saves` folder. Keep the originals until you verify your progress.

You need your own authorized game installation, 64-bit Windows 10 or 11, .NET Framework 4.8, Windows PowerShell, curl, an x86-64-v3 CPU and a compatible DirectX 12 GPU. First setup needs internet, several GB of space and time to compile. It can take tens of minutes. Setup offers to install missing tools. If Windows requests a restart, reopen Seaglass and press **Play** after rebooting.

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

Beer RR targets game build **1.0.2.1**. The first launch can compile additional shaders. For glass, water and reflective surfaces, the renderer uses extra information where the scene provides it. This build restores the 0.8.7 handling of reflection inputs after an early 0.8.8 regression. If shimmer persists, please report the location, time of day and GPU driver. You can compare the same scene with Standard after restarting. In the F10 menu, look for **Raw reflections**.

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

The FPS limit is a setting. Actual performance depends on your hardware, renderer and scene. The Fast profiles request hardware ray tracing, full textures, rain and dynamic weather, six render workers and fixed scheduling. Leave Neural Rendering and Frame Warp off for automatic setup. They require a separate installation with compatible additional libraries. A renderer may ignore options it does not support.

## Where files go

The launcher's own state lives in `%LOCALAPPDATA%\SeaglassLauncher`. Paths stay in `paths.txt`. Only the settings in a `.sgprofile` are shared by **Export profile**. An import changes the editor until you save or play.

- The launcher reads in-game picture settings when it opens. Save or play to apply your changes. Other settings in the local INI are preserved. A changed INI is backed up as `settings.ini.previous`.
- **Saved games** works with the launcher's own save folder. Use **Import saves** to copy a trusted, compatible save tree from another installation. The existing tree is moved aside before replacement and kept for recovery. To switch back, import the previous folder.
- Save transfers accept only the supported account, slot and version layout on a local drive. They reject linked files, junctions, overlapping locations, malformed trees and oversized backups. Limits are 512 MiB and 4,096 entries. Structural checks cannot verify in-game progress.
- The first run prepares shaders locally. The launcher does not import compiled caches from other machines. An external renderer may also maintain its own logs and files.

## What setup does

- Seaglass checks for Microsoft Visual Studio 2022 C++ Build Tools, a Windows SDK with DXC and the Rustup toolchain `1.98.1-x86_64-pc-windows-msvc`. On computers without WinGet, use Visual Studio Installer with the Desktop development with C++ workload and [Rustup](https://rustup.rs/). Install that toolchain with rustfmt and Clippy.
- Setup downloads VODKA 0.9.1 source from the VODKA Continued mirror on git.gtahub.st at the revision in [Source.ps1](engine/Source.ps1) and checks the archive digest. It verifies the source patch and original and resulting file identifiers, then builds the modified renderer with locked Cargo dependencies. It compiles the lamp filter before building the renderer and builds the shader pack locally, including 15 Fast shadow variants. The compiler and CPU target can affect the output. This release uses x86-64-v3 for compatibility.
- The checked upstream runtime installer downloads Direct3D 12 Agility SDK, SDL3, DLSS, Streamline including Reflex, Ray Reconstruction, FSR and XeSS files from their publishers. Their own license terms apply. These downloads are separate from the ZIP. No game files, compiled renderer, game caches, mod menus or vendor DLLs are bundled.
- The managed installation lives in `%LOCALAPPDATA%\SeaglassLauncher\Fast088-v2\renderer`. Subsequent launches reuse it. If a runtime is missing or empty, Play requests setup again. If a download fails, correct the connection and retry. A checksum mismatch stops setup. If setup reports a failed local renderer check, close the game, rename only the indicated renderer or prepared folder to a new backup name and click Play again. Keep your data and cache folders. A detected GPU or driver change triggers shader preparation. Use the reviewed version of the source and build scripts together.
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

Read [NOTICE.md](NOTICE.md) for the source history, changes and third-party credits. See the [GNU GPL](LICENSE) for redistribution terms. Include the complete corresponding sources and build scripts with any build you share. Review each dependency separately before redistributing it. Only explicitly listed source files are tracked by default.
