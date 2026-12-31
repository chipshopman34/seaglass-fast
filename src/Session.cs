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
        // A preset clears loadedPicture, but keep the applied Pro state until its graphics overrides are restored.
        bool installedPro, fractionalTitleScale;
        internal bool VramGuard = true, WarmCallbacks = true, QuickVariants = true, GlassGuard;
        // Local startup preferences survive preset changes without altering shared profiles.
        internal bool PreloadAll, StartupBannerOnly;
        internal bool DemandHigh = true, DeferredClose = true, ReuseRtSizes = true, SkipEmpty = true, TightVram, ExtendedQueue;
        internal bool LampStability = true, ProtectShadows = true, SmoothLamps = true, SeparateHud, RrPresetE;
        internal bool SunSupported, Rtx50;
        internal bool TunedShaders = true;
        internal bool RoadLighting = true;
        internal bool TiledPool = true;
        internal bool StableGlass = true;
        internal bool SunShadows = true;
        internal bool RoadLong;
        internal bool FastStream;
        internal bool LoadAhead;
        internal bool SteadyLights;
        internal bool TreeHandoff;
        internal bool FoliageDepth;
        internal bool RainMotion;
        internal bool HitchReport;
        internal bool FastCompute;
        internal bool PagerChecks;
        internal bool RtAhead = true;
        internal bool UpscalerAhead = true;
        internal bool PrepareStall = true;
        internal bool PictureQueue;
        internal bool RootPackets = true;
        internal bool PcHeapsQuick;
        internal bool ResetLetGo;
        internal bool CleanPixels;
        internal bool SteadyShadows;
        internal bool PadTaps;
        internal bool LampFence, WaterMotion = true, LimitFlares, NightExposure;
        internal bool RayBins;
        internal bool RoadHf1;
        internal bool ThinHeadstart;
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
            SunSupported = gpu.CanUseSun;
            Rtx50 = gpu.Rtx50;
            TunedShaders = !startup.Contains("tuned_shaders=off");
            RoadLighting = !startup.Contains("road_lighting=off");
            TiledPool = !startup.Contains("tiled_pool=off");
            StableGlass = !startup.Contains("stable_glass=off");
            SunShadows = !startup.Contains("sun_shadows=off");
            RoadLong = startup.Contains("road_long=on");
            FastCompute = startup.Contains("fast_compute=on");
            PagerChecks = startup.Contains("pager_checks=on");
            RtAhead = !startup.Contains("rt_ahead=off");
            UpscalerAhead = !startup.Contains("upscaler_ahead=off");
            PrepareStall = !startup.Contains("prepare_stall=off");
            PictureQueue = startup.Contains("picture_queue=on");
            RootPackets = !startup.Contains("root_packets=off");
            PcHeapsQuick = startup.Contains("pc_heaps_quick=on");
            ResetLetGo = startup.Contains("reset_let_go=on");
            CleanPixels = startup.Contains("clean_pixels=on");
            SteadyShadows = startup.Contains("steady_shadows=on");
            PadTaps = startup.Contains("pad_taps=on");
            LampFence = startup.Contains("lamp_tile_fence=on");
            WaterMotion = !startup.Contains("rr_water_motion=off");
            LimitFlares = startup.Contains("limit_flares=on");
            NightExposure = startup.Contains("night_exposure=on");
            VramGuard = !startup.Contains("vram_guard=off");
            WarmCallbacks = !startup.Contains("warm_callbacks=off");
            QuickVariants = !startup.Contains("quick_variants=off");
            GlassGuard = startup.Contains("rtx50_glass_guard=on");
            FastStream = !startup.Contains("fast_stream=off");
            LoadAhead = !startup.Contains("load_ahead=off");
            SteadyLights = !startup.Contains("steady_lights=off");
            TreeHandoff = !startup.Contains("tree_handoff=off");
            FoliageDepth = startup.Contains("foliage_depth=on");
            RainMotion = startup.Contains("rain_motion=on");
            HitchReport = startup.Contains("hitch_report=on");
            RayBins = startup.Contains("ray_bins=on");
            RoadHf1 = startup.Contains("road_hf1=on");
            ThinHeadstart = startup.Contains("thin_headstart=on");
            Traffic = startup.Contains("traffic=on");
            Police = startup.Contains("police=on");
            Options = File.Exists(Preset) ? Profile.Read(Preset)
                : File.Exists(Settings) ? Profile.Suggested(gpu) : Profile.Native(gpu);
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
                // Migrate only known managed targets. Keep custom installations as selected.
                foreach (var old in new[] { "Fast077-v1", "Fast081-v1", "Fast083-v1", "Fast084-v1", "Fast085-v1", "Fast088-v1", "Fast088-v2", "Fast090-v1", "Fast092-v1", "Fast093-v1" }) {
                    var previous = Path.Combine(Root, old, "renderer", "vodka.exe");
                    if (String.Equals(Engine, previous, StringComparison.OrdinalIgnoreCase)) Engine = "";
                }
            }
        }
        internal void RefreshPicture()
        {
            string text = File.Exists(Settings) ? File.ReadAllText(Settings) : "";
            fractionalTitleScale = Options.ReadPicture(text, !File.Exists(Preset));
            installedPro = Options.IsPs5Pro;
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
            // A sibling file keeps atomic replacement on the same volume, even
            // when the destination name is a long shader key or profile name.
            string temp = Path.Combine(Path.GetDirectoryName(file), Path.GetRandomFileName());
            var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try {
                using (stream)
                using (var output = new StreamWriter(stream, new UTF8Encoding(false))) output.Write(contents);
                if (File.Exists(file)) File.Replace(temp, file, null);
                else File.Move(temp, file);
            } finally { if (File.Exists(temp)) File.Delete(temp); }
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
                "\ntuned_shaders=" + (TunedShaders ? "on" : "off") +
                "\nroad_lighting=" + (RoadLighting ? "on" : "off") +
                "\ntiled_pool=" + (TiledPool ? "on" : "off") +
                "\nstable_glass=" + (StableGlass ? "on" : "off") +
                "\nsun_shadows=" + (SunShadows ? "on" : "off") +
                "\nroad_long=" + (RoadLong ? "on" : "off") +
                "\nfast_compute=" + (FastCompute ? "on" : "off") +
                "\npager_checks=" + (PagerChecks ? "on" : "off") +
                "\nrt_ahead=" + (RtAhead ? "on" : "off") +
                "\nupscaler_ahead=" + (UpscalerAhead ? "on" : "off") +
                "\nprepare_stall=" + (PrepareStall ? "on" : "off") +
                "\npicture_queue=" + (PictureQueue ? "on" : "off") +
                "\nroot_packets=" + (RootPackets ? "on" : "off") +
                "\npc_heaps_quick=" + (PcHeapsQuick ? "on" : "off") +
                "\nreset_let_go=" + (ResetLetGo ? "on" : "off") +
                "\nclean_pixels=" + (CleanPixels ? "on" : "off") +
                "\nsteady_shadows=" + (SteadyShadows ? "on" : "off") +
                "\npad_taps=" + (PadTaps ? "on" : "off") +
                "\nlamp_tile_fence=" + (LampFence ? "on" : "off") +
                "\nrr_water_motion=" + (WaterMotion ? "on" : "off") +
                "\nlimit_flares=" + (LimitFlares ? "on" : "off") +
                "\nnight_exposure=" + (NightExposure ? "on" : "off") +
                "\nvram_guard=" + (VramGuard ? "on" : "off") +
                "\nwarm_callbacks=" + (WarmCallbacks ? "on" : "off") +
                "\nquick_variants=" + (QuickVariants ? "on" : "off") +
                "\nrtx50_glass_guard=" + (GlassGuard ? "on" : "off") +
                "\nfast_stream=" + (FastStream ? "on" : "off") +
                "\nload_ahead=" + (LoadAhead ? "on" : "off") +
                "\nsteady_lights=" + (SteadyLights ? "on" : "off") +
                "\ntree_handoff=" + (TreeHandoff ? "on" : "off") +
                "\nfoliage_depth=" + (FoliageDepth ? "on" : "off") +
                "\nrain_motion=" + (RainMotion ? "on" : "off") +
                "\nhitch_report=" + (HitchReport ? "on" : "off") +
                "\nray_bins=" + (RayBins ? "on" : "off") +
                "\nroad_hf1=" + (RoadHf1 ? "on" : "off") +
                "\nthin_headstart=" + (ThinHeadstart ? "on" : "off") +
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
            string source = old;
            if (old.Length > 0 && !Regex.IsMatch(old, @"(?im)^[ \t]*\[picture\][ \t]*\r?$"))
                source = "[picture]" + Environment.NewLine + old;
            bool seed = old.Length == 0 || loadedPicture == null;
            string next = Options.Picture(source, seed ? null : loadedPicture);
            bool pro = Options.IsPs5Pro;
            bool changeScale = seed || Options["upscaler_mode"] != loadedPicture["upscaler_mode"] ||
                               Options["upscaler"] != loadedPicture["upscaler"];
            if (Automatic) {
                bool updateRaw = seed || Options["ray_reconstruction"] != loadedPicture["ray_reconstruction"];
                next = Options.SyncRendererKeys(next, changeScale && Options["upscaler_mode"] == "native",
                                                updateRaw, true, pro && seed);
            }
            if (installedPro != pro || (pro && seed))
                next = ProGraphics.Apply(next, pro);
            if (old.Length > 0 && next != old) Write(Settings + ".previous", old);
            if (next != old) Write(Settings, next);
            if (changeScale) fractionalTitleScale = false;
            installedPro = pro;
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
        internal string InstallerRoot { get { return Path.Combine(Root, "Fast099-v1"); } }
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
        internal string VariantKey
        {
            get {
                if (!Automatic) return "external";
                return String.Join("/", new [] {
                    FastCompute ? "compute" : "base",
                    Options.IsPs5Pro ? "pro" : "console",
                    RoadLighting ? (RoadHf1 ? "hf1" : RoadLong ? "long" : "short") : "stock",
                    SunSupported && SunShadows ? (SteadyShadows ? "steady" : "sun") : "normal",
                    Options.BeerRR && SunSupported && RayBins ? "bins" : "standard",
                    Rtx50 && TunedShaders ? "50" : "general",
                    SmoothLamps ? "smooth" : "original", ProtectShadows ? "isolated" : "shared",
                    StableGlass && Options.BeerRR ? "glass" : "regular"
                });
            }
        }

        internal void CheckFeatures(Gpu gpu)
        {
            Options.Check();
            Options.CheckReflections(Automatic, gpu);
            if (!Automatic) return;
            if (Options["frame_warp"] == "on")
                throw new InvalidOperationException("Frame Warp requires a separately configured renderer.");
            if (Options["neural_rendering"] == "on") {
                if (!gpu.Rtx50 && gpu.Name != "Unknown GPU")
                    throw new InvalidOperationException("Neural Rendering in Seaglass Fast requires a compatible RTX 50 GPU. Select Off to continue.");
                string file = Path.Combine(Path.GetDirectoryName(Managed), @"dlss\nvngx_dlssnr.dll");
                if (!File.Exists(file) || new FileInfo(file).Length == 0)
                    throw new InvalidOperationException("Neural Rendering is optional. Leave it off for first setup. To enable it later, supply the compatible NVIDIA runtime at " + file);
            }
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
                        (PreloadAll ? "full" : "balanced") + " --console " + p.RendererConsole
                    : "run \"" + title + "\" --execute --console " + p.RendererConsole + " -- -skipToIIS"
            };
            var env = start.EnvironmentVariables;
            foreach (string key in env.Keys.Cast<string>().ToArray())
                if (Regex.IsMatch(key, @"^(LARP|VODKA|SEAGLASS|DARNER|VIRAGE|VICTORY|ENGINEHOOK|BENCHMARK|BENCHFLIGHT|KELVAROQ)_", RegexOptions.IgnoreCase))
                    env.Remove(key);
            if (Automatic) {
                env["LARP_CONSOLE"] = p.RendererConsole;
                env["LARP_EXIT_GAME"] = "1";
                env["SEAGLASS_TICK_GRACE"] = prepare ? "0" : "1";
                env["LARP_RT_PARALLEL"] = "1";
                env["LARP_HOST_BOUNDED_REAP"] = "1";
                env["SEAGLASS_VRAM_GUARD"] = VramGuard && !prepare ? "1" : "0";
                env["SEAGLASS_WARM_CALLBACKS"] = WarmCallbacks && !prepare ? "1" : "0";
                env["LARP_PIPELINE_WAIT_MS"] = QuickVariants && !prepare ? "8" : "500";
                env["SEAGLASS_RTX50_GLASS_GUARD"] = GlassGuard ? "1" : "0";
                if (p["resolution"] == "2560x1440" && p["upscaler_mode"] == "native" && !fractionalTitleScale) {
                    env["LARP_ASYNC_COMPUTE"] = "1";
                    env["SEAGLASS_ADAPTIVE_1440"] = "0";
                }
            }
            if (Automatic) env["SEAGLASS_FAST_STREAM"] = FastStream && !prepare ? "1" : "0";
            if (Automatic) env["SEAGLASS_LOAD_AHEAD"] = LoadAhead && !prepare ? "1" : "0";
            if (Automatic) env["SEAGLASS_STEADY_LIGHTS"] = SteadyLights && !prepare ? "1" : "0";
            if (Automatic) env["SEAGLASS_TREE_HANDOFF"] = TreeHandoff && !prepare ? "1" : "0";
            if (Automatic) env["SEAGLASS_FOLIAGE_DEPTH"] = FoliageDepth && !prepare ? "1" : "0";
            if (Automatic) env["SEAGLASS_RAIN_MOTION"] = RainMotion && !prepare ? "1" : "0";
            if (Automatic) env["SEAGLASS_HITCH_REPORT"] = HitchReport && !prepare ? "1" : "0";
            env["LARP_GAME_DIR"] = game;
            env["LARP_DATA_DIR"] = Data;
            env["LARP_CACHE_DIR"] = Cache;
            var shaders = Path.Combine(bin, Automatic && FastCompute ? "shader-compute" : "shader-replace");
            env["LARP_SHADER_REPLACE"] = shaders;
            foreach (var api in new[] { "dlss", "xess", "fsr" })
                env["LARP_" + api.ToUpperInvariant() + "_PATH"] = Path.Combine(bin, api);
            bool canSwitch = Automatic && File.Exists(Path.Combine(bin, @"streamline\sl.interposer.dll"));
            env["LARP_STREAMLINE_DIR"] = Path.Combine(bin, nvidia || canSwitch ? "streamline" : "dlss");
            env["LARP_MNK_BINDINGS"] = Path.Combine(Data, "bindings.ini");
            env["LARP_RESOLUTION"] = p["resolution"];
            env["LARP_RT"] = "hardware";
            if (Automatic) {
                if (FastCompute) {
                    Required(shaders, "34d88edf583f3778.compute.dxil", "34d88edf583f3778.compute.cbvs",
                        "34d88edf583f3778.compute.tsrvs", "34d88edf583f3778.compute.tuavs",
                        "fd46520032208bed.compute.dxil", "fd46520032208bed.compute.cbvs",
                        "fd46520032208bed.compute.srvs", "fd46520032208bed.compute.tsrvs",
                        "fd46520032208bed.compute.tuavs");
                }
                if (RoadLighting) {
                    env["SEAGLASS_ROAD_LIGHTING"] = "1";
                    if (RoadHf1) env["LARP_ROAD_HF1"] = "1";
                    else if (RoadLong) env["SEAGLASS_ROAD_LONG"] = "1";
                }
                if (SunShadows && SunSupported) {
                    Required(shaders, "ab5455fc6abb804f.compute.dxil");
                    env["SEAGLASS_SUN"] = "1";
                    if (SteadyShadows) env["SEAGLASS_STEADY_SHADOWS"] = "1";
                }
                if (TiledPool) env["SEAGLASS_TILED_POOL"] = "1";
                env["SEAGLASS_PAGER_0810"] = PagerChecks ? "1" : "0";
                if (p.BeerRR) env["LARP_RR_GLASS_MEMORY"] = StableGlass ? "1" : "0";
                if (RayBins && p.BeerRR && SunSupported) {
                    Required(Path.Combine(shaders, "ray-bins"), "2809db6c31de483d.compute.dxil", "9d1d228b02e56a96.compute.dxil");
                    env["SEAGLASS_RAY_BINS"] = "1";
                }
                if (SunSupported && SunShadows && SteadyShadows)
                    Required(Path.Combine(shaders, "steady"), "191ecaed66eea3b1.compute.dxil", "ab5455fc6abb804f.compute.dxil");
                if (Rtx50 && TunedShaders) {
                    // Same narrow profile for offline preparation and normal play.
                    env["LARP_CS_CUBE_FACE"] = "1";
                    env["LARP_JOIN_EDGES"] = "1";
                    env["LARP_NV_HEAP_DIAMOND"] = "tuned:230256e20bfd61ab,3c5edc2725a39f30,e82463dae16a79ee";
                    env["LARP_SHADER_PROFILES"] = "17af15c4015cb4b6=NoHoistRemat,230256e20bfd61ab=NoHoistRemat,3c5edc2725a39f30=NoHoistRemat,8bbcbda6008eaa37=NoHoistRemat,a53a7977fe762268=NoHoistRemat,a6a6702e5c2a8ba9=NoHoistRemat,df4b2c7798c14c90=NoHoistRemat,e82463dae16a79ee=NoHoistRemat";
                    env["LARP_COMPACT_GRAPHICS_DATA"] = "tuned:43e24028d4a1faef,792314eae4f7da77,7bdefdfde461f6e3,b0e293b1b8fa5a77,b37565055f2f7d3b,b7a81f5b96f4ca93,ba8d52f4ea1a1bac,fe660f2d6d57de76";
                }
                env["LARP_DSTORAGE_STORE_ZLIB"] = "0";
                env["LARP_DSTORAGE_ZLIB_RECLAIM"] = "1";
                env["LARP_ANISO_16"] = "1";
                env["LARP_RR_WATER"] = "1";
                env["LARP_LAMP_TILE_FENCE"] = LampFence ? "1" : "0";
                env["SEAGLASS_RR_WATER_MOTION"] = p.BeerRR && WaterMotion ? "1" : "0";
                env["SEAGLASS_LIMIT_FLARES"] = LimitFlares ? "1" : "0";
                env["SEAGLASS_NIGHT_EXPOSURE"] = NightExposure && p["upscaler"] == "dlss" && p["ray_reconstruction"] == "off" ? "1" : "0";
                // Leave default values unset to preserve the renderer's cache environment.
                if (!SmoothLamps) env["LARP_SHADOW_SMOOTHING"] = "0";
                if (SeparateHud && nvidia) env["LARP_FG_UI_ALPHA"] = "1";
                if (!ProtectShadows) env["LARP_LOCAL_SHADOW_ISOLATION"] = "0";
                if (RrPresetE && p["ray_reconstruction"] != "off") env["LARP_RR_PRESET"] = "e";
                if (p.BeerRR && !LampStability) env["LARP_DLSS_BIAS_MASK"] = "legacy";
                env["SEAGLASS_EXTENDED_QUEUE"] = ExtendedQueue ? "1" : "0";
                // Shader preparation has no F10 editor. Interactive play reads the same
                // choice from settings.ini so environment overrides cannot lock the UI.
                if (prepare) env["LARP_RR_RAW"] = p.BeerRR ? "1" : "0";
            }
            if (prepare && p.BeerRR) {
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
                if (Automatic) {
                    // Preserve the profile's worker count and scheduling policy.
                    // Keep the new recording and upload paths independent of frame generation.
                    env["LARP_SPARSE_BIND"] = "1";
                    env["LARP_RECORD_PRIORITY"] = "1";
                    env["LARP_THIN_BACKGROUND_MAX"] = "4";
                    env["LARP_THIN_BACKGROUND_PHASE"] = "1";
                    env["LARP_CARRIERS"] = "1";
                    env["LARP_SEND_AS_PREPARED"] = "0";
                    env["SEAGLASS_RANGE_BIND"] = "1";
                    env["SEAGLASS_VISIBILITY"] = "1";
                    env["SEAGLASS_SCHED"] = "1";
                    env["SEAGLASS_UPLOAD_LANES"] = "1";
                    if (RtAhead) env["SEAGLASS_RT_AHEAD"] = "1";
                    if (UpscalerAhead && p["upscaler"] == "dlss") env["SEAGLASS_UPSCALER_AHEAD"] = "1";
                    if (PrepareStall) env["SEAGLASS_PREPARE_STALL"] = "1";
                    if (PictureQueue) env["SEAGLASS_PICTURE_QUEUE"] = "1";
                    if (RootPackets) env["SEAGLASS_ROOT_PACKETS"] = "1";
                    if (PcHeapsQuick) env["SEAGLASS_PC_HEAPS_QUICK"] = "1";
                    if (ResetLetGo) env["SEAGLASS_RESET_LET_GO"] = "1";
                    if (CleanPixels && p["upscaler"] == "dlss") env["SEAGLASS_CLEAN_PIXELS"] = "1";
                    if (PadTaps) env["SEAGLASS_PAD_TAPS"] = "1";
                    if (ThinHeadstart) env["SEAGLASS_THIN_HEADSTART"] = "1";
                }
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
