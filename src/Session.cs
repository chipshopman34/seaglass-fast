// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Seaglass
{
    internal sealed class Session
    {
        internal readonly string Root, Data, SavesPath, Cache, Settings, Preset;
        internal string Engine = "", Game = "";
        internal Profile Options = new Profile();
        Profile loadedPicture;
        // Local startup preferences survive preset changes without altering shared profiles.
        internal bool PreloadAll, StartupBannerOnly;
        internal bool DemandHigh = true, DeferredClose = true, ReuseRtSizes = true, SkipEmpty = true, TightVram, ExtendedQueue;
        internal bool LampStability = true, ProtectShadows = true, SmoothLamps = true, SeparateHud, RrPresetE;
        internal bool Traffic, Police;
        internal bool FreeRoam { get { return Automatic && (Traffic || Police); } }
        internal string GameplayFolder { get { return Path.Combine(InstallerRoot,"FreeRoam"); } }
        string StartupFile { get { return Path.Combine(Root, "startup.ini"); } }

        internal Session(string root)
        {
            Root = Path.GetFullPath(root);
            Data = Path.Combine(Root, "data");
            Cache = Path.Combine(Root, "cache");
            string title = Path.Combine(Data, "7952987A");
            Settings = Path.Combine(title, "settings.ini");
            SavesPath = Path.Combine(title, "saves");
            Preset = Path.Combine(Root, "active.sgprofile");
        }
        internal void Load(Gpu gpu)
        {
            var startup = File.Exists(StartupFile) && new FileInfo(StartupFile).Length < 4096
                ? File.ReadAllLines(StartupFile) : new string[0];
            LampStability = !startup.Contains("lamp_stability=off");
            RrPresetE = startup.Contains("rr_preset_e=on");
            SmoothLamps = !startup.Contains("smooth_lamps=off");
            SeparateHud = startup.Contains("separate_hud=on");
            ProtectShadows = !startup.Contains("protect_shadows=off");
            PreloadAll = startup.Contains("preload_all=on");
            StartupBannerOnly = startup.Contains("startup_banner_only=on");
            DemandHigh = !startup.Contains("demand_high=off");
            DeferredClose = !startup.Contains("defer_close=off");
            ReuseRtSizes = !startup.Contains("reuse_rt_sizes=off");
            SkipEmpty = !startup.Contains("skip_empty=off");
            TightVram = startup.Contains("tight_vram=on");
            ExtendedQueue = startup.Contains("extended_queue=on");
            Traffic = startup.Contains("traffic=on");
            Police = startup.Contains("police=on");
            Options = File.Exists(Preset) ? Profile.Read(Preset) : Profile.Suggested(gpu);
            // Previous versions wrote settings.ini only on Play. Honor a newer saved preset on upgrade.
            if (startup.Contains("picture_sync=on") || !File.Exists(Preset) || File.GetLastWriteTimeUtc(Settings) >= File.GetLastWriteTimeUtc(Preset))
                RefreshPicture();
            else loadedPicture = null;
            string file = Path.Combine(Root, "paths.txt");
            if (!File.Exists(file) || new FileInfo(file).Length > 65536) return;
            var rows = File.ReadAllLines(file);
            if (rows.Length == 2) {
                Engine = rows[0];
                Game = rows[1];
                // Migrate only the previous managed target. Keep custom installations as selected.
                foreach (var old in new[] { "Fast077-v1", "Fast081-v1", "Fast083-v1", "Fast084-v1", "Fast085-v1", "Fast088-v1" }) {
                    var previous = Path.Combine(Root, old, "renderer", "vodka.exe");
                    if (String.Equals(Engine, previous, StringComparison.OrdinalIgnoreCase)) Engine = "";
                }
            }
        }
        internal void RefreshPicture()
        {
            if (File.Exists(Settings)) Options.ReadPicture(File.ReadAllText(Settings));
            loadedPicture = Profile.Parse(Options.Serialize());
        }
        internal void SelectPreset(Profile profile)
        {
            Options = profile;
            loadedPicture = null;
        }
        internal static void Write(string file, string contents)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, contents, new UTF8Encoding(false));
            if (File.Exists(file)) File.Replace(temp, file, null);
            else File.Move(temp, file);
        }
        internal void Save()
        {
            if ((Engine + Game).IndexOfAny(new[]{'\n','\r'}) >= 0)
                throw new InvalidDataException("A path contains a line break.");
            Options.Check();
            InstallSettings();
            Write(Path.Combine(Root, "paths.txt"), Engine + "\n" + Game + "\n");
            Write(Preset, Options.Serialize());
            Write(StartupFile, "picture_sync=on\npreload_all=" + (PreloadAll ? "on" : "off") +
                "\nstartup_banner_only=" + (StartupBannerOnly ? "on" : "off") +
                "\ndemand_high=" + (DemandHigh ? "on" : "off") +
                "\ndefer_close=" + (DeferredClose ? "on" : "off") +
                "\nreuse_rt_sizes=" + (ReuseRtSizes ? "on" : "off") +
                "\nskip_empty=" + (SkipEmpty ? "on" : "off") +
                "\ntraffic=" + (Traffic ? "on" : "off") +
                "\npolice=" + (Police ? "on" : "off") +
                "\ntight_vram=" + (TightVram ? "on" : "off") +
                "\nlamp_stability=" + (LampStability ? "on" : "off") +
                "\nrr_preset_e=" + (RrPresetE ? "on" : "off") +
                "\nsmooth_lamps=" + (SmoothLamps ? "on" : "off") +
                "\nseparate_hud=" + (SeparateHud ? "on" : "off") +
                "\nprotect_shadows=" + (ProtectShadows ? "on" : "off") +
                "\nextended_queue=" + (ExtendedQueue ? "on" : "off") + "\n");
        }
        internal void InstallSettings()
        {
            var old = File.Exists(Settings) ? File.ReadAllText(Settings) : "";
            string next = Options.Picture(old, old.Length == 0 ? null : loadedPicture);
            if (old.Length > 0 && next != old) Write(Settings + ".previous", old);
            if (next != old) Write(Settings, next);
            loadedPicture = Profile.Parse(Options.Serialize());
            Directory.CreateDirectory(Cache);
        }
        static void Required(string folder, params string[] names)
        {
            foreach (var name in names) {
                var info = new FileInfo(Path.Combine(folder, name));
                if (!info.Exists || info.Length < 1)
                    throw new FileNotFoundException("Missing or empty file in the selected installation: " + name);
            }
        }
        static string LocalExe(string file, string label)
        {
            if (!Regex.IsMatch(file, @"^[A-Za-z]:\\") || file.IndexOfAny(Path.GetInvalidPathChars()) >= 0
                || file.Substring(2).Contains(":") || !file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Select a local " + label + " executable.");
            string full = Path.GetFullPath(file);
            if (new DriveInfo(Path.GetPathRoot(full)).DriveType == DriveType.Network)
                throw new InvalidDataException("Choose a local drive.");
            if (!File.Exists(full) || new FileInfo(full).Length == 0)
                throw new FileNotFoundException("Cannot find the selected " + label + " executable.");
            return full;
        }
        internal string InstallerRoot { get { return Path.Combine(Root, "Fast088-v2"); } }
        internal string Managed { get { return Path.Combine(InstallerRoot,"renderer","vodka.exe"); } }
        internal bool Automatic { get { return Engine == "" || String.Equals(Engine,Managed,StringComparison.OrdinalIgnoreCase); } }
        internal string GameIn(string directory)
        {
            string file = Path.Combine(directory, "game_scarlett_master.exe");
            if (!File.Exists(file)) throw new FileNotFoundException("Choose the folder containing game_scarlett_master.exe, or select the executable instead.");
            return file;
        }
        internal void CheckGame()
        {
            var full = LocalExe(Game,"game");
            Required(Path.GetDirectoryName(full), "appdata0.rpf", "common.rpf", "data.rpf", "levels.rpf");
        }
        internal ProcessStartInfo Plan(bool prepare)
        {
            var p = Options;
            p.Check();
            if (p.BeerRR && !Automatic)
                throw new InvalidOperationException("Select Use Fast to use Beer RR.");
            string engine = LocalExe(Engine, "renderer"), title = LocalExe(Game, "game");
            if (engine.StartsWith(GameplayFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Choose Use Fast for the managed renderer and change free roam options on the Gameplay tab.");
            if (String.Equals(engine, title, StringComparison.OrdinalIgnoreCase) ||
                String.Equals(engine, System.Reflection.Assembly.GetExecutingAssembly().Location, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Select a separate compatible renderer executable.");
            string bin = Path.GetDirectoryName(engine), game = Path.GetDirectoryName(title);
            CheckGame();
            Required(bin, "SDL3.dll", @"D3D12\D3D12Core.dll");
            if (!Directory.Exists(Path.Combine(bin,"shader-replace")))
                throw new DirectoryNotFoundException("The selected renderer is missing its shader-replace folder.");
            bool gen = p["frame_generation"] != "off";
            bool nvidia = p["upscaler"] == "dlss" || (gen && p["frame_generator"] == "dlss") || p["reflex"] != "off";
            if (p["upscaler"] == "dlss") Required(bin, @"dlss\nvngx_dlss.dll");
            if (nvidia) Required(bin, @"streamline\sl.interposer.dll");
            if (gen && p["frame_generator"] == "dlss") Required(bin, @"streamline\nvngx_dlssg.dll", @"streamline\sl.dlss_g.dll");
            if (p["neural_rendering"] == "on") Required(bin, @"dlss\nvngx_dlssnr.dll");
            if (p["frame_warp"] == "on") Required(bin, @"dlss\nvngx_latewarp.dll");
            if (p["ray_reconstruction"] != "off") Required(bin, @"dlss\nvngx_dlssd.dll");

            // Windows paths cannot contain a quote. Do not pass a final backslash before a quote.
            string folder = game.EndsWith("\\") ? game + "." : game;
            var start = new ProcessStartInfo {
                FileName = engine, WorkingDirectory = bin, UseShellExecute = false,
                Arguments = prepare ? "prepare-shaders \"" + folder + "\" --prepare-mode " +
                        (PreloadAll ? "full" : "balanced") + " --console " + p["console"]
                    : "run \"" + title + "\" --execute --console " + p["console"] + " -- -skipToIIS"
            };
            var env = start.EnvironmentVariables;
            foreach (string key in env.Keys.Cast<string>().ToArray())
                if (Regex.IsMatch(key, @"^(LARP|VODKA|SEAGLASS)_", RegexOptions.IgnoreCase))
                    env.Remove(key);
            env["LARP_GAME_DIR"] = game;
            env["LARP_DATA_DIR"] = Data;
            env["LARP_CACHE_DIR"] = Cache;
            env["LARP_SHADER_REPLACE"] = Path.Combine(bin, "shader-replace");
            foreach (var api in new[] { "dlss", "xess", "fsr" })
                env["LARP_" + api.ToUpperInvariant() + "_PATH"] = Path.Combine(bin, api);
            env["LARP_STREAMLINE_DIR"] = Path.Combine(bin, nvidia ? "streamline" : "dlss");
            env["LARP_MNK_BINDINGS"] = Path.Combine(Data, "bindings.ini");
            env["LARP_RESOLUTION"] = p["resolution"];
            env["LARP_RT"] = "hardware";
            if (Automatic) {
                env["LARP_DSTORAGE_STORE_ZLIB"] = "0";
                env["LARP_DSTORAGE_ZLIB_RECLAIM"] = "1";
                env["LARP_ANISO_16"] = "1";
                env["LARP_RR_WATER"] = "1";
                // Leave default values unset to preserve the renderer's cache environment.
                if (!SmoothLamps) env["LARP_SHADOW_SMOOTHING"] = "0";
                if (SeparateHud && nvidia) env["LARP_FG_UI_ALPHA"] = "1";
                if (!ProtectShadows) env["LARP_LOCAL_SHADOW_ISOLATION"] = "0";
                if (RrPresetE && p["ray_reconstruction"] != "off") env["LARP_RR_PRESET"] = "e";
                if (p.BeerRR && !LampStability) env["LARP_DLSS_BIAS_MASK"] = "legacy";
                env["SEAGLASS_EXTENDED_QUEUE"] = ExtendedQueue ? "1" : "0";
                // Preparation and play must use the same material shader.
                env["LARP_RR_RAW"] = p.BeerRR ? "1" : "0";
            }
            if (p.BeerRR) {
                // Both are launch-only while Beer RR is active. A live switch
                // would send raw reflection data to the regular upscaler.
                env["LARP_UPSCALER"] = "dlss";
                env["LARP_RR"] = "1";
            }
            env["LARP_SUBRENDER_WORKERS"] = p["workers"];
            env["LARP_DEFER_LISTS"] = p["policy"] == "adaptive" ? "stride" : "1";
            env["SEAGLASS_SCHEDULER"] = "1";
            env["SEAGLASS_PACING"] = p["pacing"] == "on" ? "1" : "0";
            env["SEAGLASS_BIND_PLAN"] = p["bindings"] == "on" ? "1" : "0";
            if (p["weather_fix"] == "on") env["LARP_WEATHER_FIX"] = "1";
            if (!prepare) {
                if (DemandHigh) {
                    env["LARP_THIN_PRIORITY"] = "demand-high";
                    env["LARP_TITLE_PRIORITY_MAX"] = "1";
                }
                if (DeferredClose) env["LARP_DEFER_CLOSE"] = "1";
                if (ReuseRtSizes) env["LARP_RT_PREBUILD_MEMO"] = "1";
                if (SkipEmpty && !gen) env["SEAGLASS_SKIP_EMPTY_DRAWS"] = "1";
                if (TightVram) env["SEAGLASS_TIGHT_VRAM"] = "1";
            }
            if (PreloadAll) {
                // Replay the complete recorded list. Keep the renderer's RAM and commit limits.
                env["LARP_LAZY_PIPELINES"] = "0";
                env["LARP_PRELOAD_NO_DEPTH"] = "all";
                env["LARP_KEEP_GRAPHICS_PIPELINES"] = "all";
            } else {
                env["LARP_LAZY_PIPELINES"] = "1";
                env["LARP_LAZY_DRAWN_REPLAY"] = "1";
            }
            if (StartupBannerOnly) env["LARP_PIPELINE_BANNER"] = "startup";
            env["LARP_SHARPEN_RCAS_TILE"] = "1";
            env["VODKA_SCOPED_BARRIERS"] = "1";
            env["LARP_NO_MODS"] = "1";
            env["LARP_LOG"] = "info";
            env["LARP_HITCH_MS"] = "32";
            env["NO_COLOR"] = "1";
            return start;
        }
    }
}
