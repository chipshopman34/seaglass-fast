# Seaglass Fast

[Download the 0.8.1 tester ZIP](https://github.com/chipshopman34/seaglass-fast/releases/download/v0.8.1/Seaglass-Fast-Testers.zip) · [Release notes and source](https://github.com/chipshopman34/seaglass-fast/releases/tag/v0.8.1)

**Seaglass Fast is a Windows launcher and custom renderer focused on smooth frame pacing at native 1440p.** It changes how CPU threads divide rendering work, how the GPU gets its resources and how shaders compile. Setup builds 15 custom shadow shader variants on your PC. You can watch frame times with **F9** and tune graphics with **F10**.

Seaglass builds on [VODKA 0.8.1](https://github.com/skuza-oss/vodka/tree/da4549a766325faecbd58d7c0b830b1614d2b44b) by skuza and contributors. You can inspect the [renderer changes](engine/seaglass.patch), [shadow shader changes](engine/Shadows.ps1) and [full credits](NOTICE.md). You need your own compatible, authorized installation of the game.

## What's new in 0.8.1

- **F9** cycles through a compact FPS meter, detailed performance counters and the hidden state. The compact view shows frame time, 1% lows and a live graph when samples are available. With frame generation active it also identifies the real frame rate.
- **F10** opens a new settings menu with a sidebar, grouped controls and an explanation of the selected setting. New profiles start with the F9 meter at 75% scale. Change it in **Display**. Existing size choices are preserved.
- The renderer includes a local-light shadow correction, adaptive buffering for voices that repeatedly run short of audio, and changes to streaming and GPU memory handling. Please report any remaining crackle or blocky shadows with your GPU, the scene and the lighting conditions.

**Upgrading from v0.1.0** — Extract the new ZIP into a fresh folder. Open the new Seaglass.exe and choose **Use Fast** if you previously selected another renderer. Automatic setup builds 0.8.1 in its own folder. The launcher retains your game path, profile, saves and cache directories. The first launch can prepare new shaders. Keep the old folder until you have tested the update.

### City driving test

On an RTX 5080, the new Seaglass development build averaged **4.2% more FPS** than the previous Fast build. Frames taking more than 50 ms dropped from 20 to 9.

| Two runs per build | Previous Fast | Fast 0.8.1 test |
| --- | ---: | ---: |
| Average FPS | 46.4 | 48.3 |
| 1% low FPS | 21.4 | 22.9 |
| 99th percentile frame time | 42.5 ms | 39.8 ms |

Both Seaglass builds followed the same 172-second city route twice with warm caches, native 2560×1440, DLAA, hardware ray tracing, full textures and frame generation off. These results cover one PC and one route. Performance varies by hardware and scene.

## First launch

1. Extract the tester ZIP to a local folder and open **Seaglass.exe**. If you have the source ZIP, build the launcher first using the instructions below.
2. Click **Choose folder** and select the folder containing `game_scarlett_master.exe` and the game archives. You can also use **Choose EXE**. **Check files** checks the selection without starting the game.
3. Keep **Seaglass Fast / Automatic setup** selected. Choose **Series X** or **Series S** in the sidebar. To change the graphics settings, open **Graphics**.
4. Click **Play** and review the setup prompt. Approve any tools you want installed. Setup compiles Fast, fetches the graphics libraries and prepares shaders. Leave both windows open. The game starts after successful preparation. **Prepare shaders** runs the same preparation and stops before gameplay.

Use 64-bit Windows 10 or 11 with .NET Framework 4.8, Windows PowerShell, curl, a modern x86-64-v3 CPU and a compatible DirectX 12 GPU. First setup needs internet, several GB of storage and time to compile. It may take tens of minutes. If tools are missing, setup offers to install them through WinGet and Rustup. Microsoft tools can require administrator approval or a restart. If prompted to restart, reopen Seaglass and click Play after rebooting.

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

- Graphics selections in the launcher take precedence on the next launch. Other settings in the local INI are preserved. A changed INI is backed up as `settings.ini.previous`.
- **Saved games** works with the launcher's own save folder. Use **Import saves** to copy a trusted, compatible save tree from another installation. The existing tree is moved aside before replacement and kept for recovery. To switch back, import the previous folder.
- Save transfers accept only the supported account, slot and version layout on a local drive. They reject linked files, junctions, overlapping locations, malformed trees and oversized backups. Limits are 512 MiB and 4,096 entries. Structural checks cannot verify in-game progress.
- The first run prepares shaders locally. The launcher does not import compiled caches from other machines. An external renderer may also maintain its own logs and files.

## What setup does

- Seaglass checks for Microsoft Visual Studio 2022 C++ Build Tools, a Windows SDK with DXC and the Rustup toolchain `1.98.1-x86_64-pc-windows-msvc`. On computers without WinGet, use Visual Studio Installer with the Desktop development with C++ workload and [Rustup](https://rustup.rs/). Install that toolchain with rustfmt and Clippy.
- Setup downloads VODKA 0.8.1 source at the revision in [Source.ps1](engine/Source.ps1) and checks the archive digest. It verifies the source patch and original and resulting file identifiers, then builds the modified renderer with locked Cargo dependencies. It compiles the replacement shader pack locally, including 15 Fast shadow variants. The compiler and CPU target can affect the output. This release uses x86-64-v3 for compatibility.
- The checked upstream runtime installer downloads Direct3D 12 Agility SDK, SDL3, DLSS, Streamline including Reflex, Ray Reconstruction, FSR and XeSS files from their publishers. Their own license terms apply. These downloads are separate from the ZIP. No game files, compiled renderer, game caches, mod menus or vendor DLLs are bundled.
- The managed installation lives in `%LOCALAPPDATA%\SeaglassLauncher\Fast081-v1\renderer`. Subsequent launches reuse it. If a runtime is missing or empty, Play requests setup again. If a download fails, correct the connection and retry. A checksum mismatch stops setup. If setup reports a failed local renderer check, close the game, rename only the indicated renderer or prepared folder to a new backup name and click Play again. Keep your data and cache folders. A detected GPU or driver change triggers shader preparation. Use the reviewed version of the source and build scripts together.
- To use a different compatible renderer, select **Browse** next to Renderer. Choose only trusted files. **Use Fast** returns to the managed installation. The launcher requests that mods be disabled. External installations may have their own settings and behavior.

## Build from source

In a short local folder, review the source, then run these PowerShell commands from the repository root.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Build.ps1 -Test
.\out\Seaglass.exe
```

The launcher builds offline with the C# compiler included in the Windows .NET Framework. The launcher tests use synthetic files and never start the game. If your organization manages PowerShell, follow its policy. The launcher embeds the setup scripts and source patch. Keep the patch bytes unchanged when checking out the repository.

To build and install just the renderer with the prerequisites already installed, run `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\engine\Setup.ps1`. This uses the same managed folder. The [timing examples](timing/README.md) are separate Rust exercises for developers.

## License

Read [NOTICE.md](NOTICE.md) for the source history, changes and third-party credits. See the [GNU GPL](LICENSE) for redistribution terms. Include the complete corresponding sources and build scripts with any build you share. Review each dependency separately before redistributing it. Only explicitly listed source files are tracked by default.
