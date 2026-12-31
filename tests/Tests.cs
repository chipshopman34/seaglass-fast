// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Seaglass
{
    internal static class Tests
    {
        static int checks;
        static void Expect(bool yes, string label)
        {
            if (!yes) throw new Exception("Failed: " + label);
            checks++;
        }
        static void Reject(Action operation, string label)
        {
            try { operation(); }
            catch (IOException) { checks++; return; }
            catch (InvalidDataException) { checks++; return; }
            catch (InvalidOperationException) { checks++; return; }
            throw new Exception("Expected rejection: " + label);
        }
        static void Fixture(string root, params string[] files)
        {
            foreach (string file in files) Session.Write(Path.Combine(root, file), "test");
        }
        static void CheckDefaultPlan(Session state)
        {
            // A previous launcher's environment must not silently enable visual overrides.
            string[] keys = { "LARP_RR", "LARP_RR_RAW", "LARP_RR_RAW_TITLE", "LARP_NEURAL_RENDERING",
                "LARP_FRAME_GENERATION", "LARP_UPSCALER", "LARP_UPSCALER_SCALE", "DARNER_RR",
                "SEAGLASS_ADAPTIVE_1440", "SEAGLASS_VRS_DIAG" };
            var prior = keys.Select(k => Environment.GetEnvironmentVariable(k)).ToArray();
            try {
                foreach (string key in keys) Environment.SetEnvironmentVariable(key, "1");
                foreach (bool prepare in new[]{false,true}) {
                    var env = state.Plan(prepare).EnvironmentVariables;
                    foreach (string key in keys) {
                        string expected = (prepare && key == "LARP_RR_RAW") || key == "SEAGLASS_ADAPTIVE_1440" ? "0" : null;
                        Expect(env[key] == expected, "clean native plan ignores inherited " + key + " prepare=" + prepare);
                    }
                    Expect(env["LARP_RESOLUTION"] == "2560x1440", "native resolution");
                    Expect(env["SEAGLASS_VRAM_GUARD"] == (prepare ? "0" : "1") &&
                        env["SEAGLASS_WARM_CALLBACKS"] == (prepare ? "0" : "1") &&
                        env["LARP_PIPELINE_WAIT_MS"] == (prepare ? "500" : "8") &&
                        env["SEAGLASS_RTX50_GLASS_GUARD"] == "0", "startup defaults");
                    if (!prepare) Expect(env["LARP_CARRIERS"] == "1" && env["SEAGLASS_SCHED"] == "1",
                        "managed recording and scheduling");
                }
            } finally {
                for (int i=0; i<keys.Length; i++) Environment.SetEnvironmentVariable(keys[i],prior[i]);
            }
        }
        static void CheckPro(Session state, Gpu gpu)
        {
            var pro = Profile.Parse(Profile.Ps5Pro().Serialize());
            Expect(pro.IsPs5Pro && pro.RendererConsole == "series-x", "PS5 Pro uses the Series X base");
            Expect(pro["ray_reconstruction"] == "off" && pro["neural_rendering"] == "off" &&
                pro["frame_generation"] == "off" && pro["upscaler_mode"] == "native", "PS5 Pro graphics defaults");
            var previous = Profile.Native(gpu);
            Session.Write(state.Settings, "[picture]\nmotion_blur_scale = 0.5\n[untested]\nbvh_quality = high\n; user note\n");
            for (int i=0; i<2; i++) {
                state.SelectPreset(pro);
                state.Save();
                state.Load(gpu);
                var rows = File.ReadAllLines(state.Settings);
                foreach (string row in new[]{"motion_blur_scale = 1.5","bvh_quality = ultra","rt_local_shadows = high",
                    "scaling_mode = 1/1","raw_reflections = off","ray_reconstruction = off","neural_rendering = off"})
                    Expect(rows.Count(line => line == row) == 1, "apply PS5 Pro once " + row);
                Expect(state.Options.IsPs5Pro && state.Plan(false).Arguments.Contains("--console series-x ") &&
                    state.Plan(true).Arguments.EndsWith("--console series-x"), "PS5 Pro selection survives restart");
            }
            Session.Write(state.Settings, File.ReadAllText(state.Settings).Replace("motion_blur_scale = 1.5","motion_blur_scale = 0.75"));
            state.RefreshPicture();
            state.Save();
            Expect(File.ReadAllText(state.Settings).Contains("motion_blur_scale = 0.75"),"PS5 Pro keeps later F10 edits");
            state.SelectPreset(previous);
            state.Save();
            string restored = File.ReadAllText(state.Settings);
            Expect(restored.Contains("motion_blur_scale = 0.5") && restored.Contains("bvh_quality = high") &&
                restored.Contains("; user note") && !restored.Contains("rt_local_shadows = high"),
                "leaving PS5 Pro restores prior overrides");
        }
        static void CheckCity(string root)
        {
            var rtx = new Gpu("NVIDIA GeForce RTX 5080", 16, false, (16UL << 16) | 2147UL);
            var quiet = new Gpu("NVIDIA GeForce RTX 5080", 16, false, (16UL << 16) | 1692UL);
            Expect(rtx.CanUseSun && !quiet.CanUseSun && rtx.Rtx50, "NVIDIA driver policy");
            string workers = Environment.ProcessorCount >= 16 ? "8" : "6";
            Expect(Profile.UseEightWorkers(rtx,16) && !Profile.UseEightWorkers(rtx,15) &&
                !Profile.UseEightWorkers(new Gpu("RTX 5070",12,false),32) &&
                !Profile.UseEightWorkers(new Gpu("RTX 4080",16,false),32) &&
                !Profile.UseEightWorkers(new Gpu("RTX 5080",16,true),32), "eight worker hardware boundary");
            int n = 0;
            foreach (var gpu in new[]{rtx, quiet, new Gpu("NVIDIA RTX 3070",8,false),
                new Gpu("NVIDIA RTX 4070",12,false),new Gpu("AMD Radeon RX 6800",16,false),new Gpu("",0,false)}) {
                var fresh = new Session(Path.Combine(root,"Fresh" + n++));
                fresh.Load(gpu);
                fresh.CheckFeatures(gpu);
                fresh.Save();
                var p = fresh.Options;
                Expect(p["upscaler_mode"] == "native" && p["resolution"] == "2560x1440", "native first start " + n);
                Expect(p["frame_generation"] == "off" && p["neural_rendering"] == "off" &&
                    p["frame_warp"] == "off" && p["ray_reconstruction"] == "off", "optional effects start off " + n);
                Expect((p["upscaler"] == "dlss") == gpu.Rtx, "hardware upscaler " + n);
                Expect(p["workers"] == (gpu.Rtx50 ? workers : "6"), "worker suggestion " + n);
                var settings = File.ReadAllLines(fresh.Settings);
                foreach (string row in new[]{"scaling_mode = 1/1", "upscaler_mode = native", "draw_scale = 100%",
                    "ray_reconstruction = off", "raw_reflections = off", "neural_rendering = off", "frame_generation = off"})
                    Expect(settings.Count(line => line == row) == 1, "first run " + n + " writes " + row);
                var other = new Session(fresh.Root);
                other.Load(gpu);
                Expect(other.Options.Serialize() == p.Serialize(), "new profile round trip " + n);
                Expect(other.Rtx50 == gpu.Rtx50 && other.SunSupported == gpu.CanUseSun, "device checks " + n);
            }
            var home = Path.Combine(root,"City");
            var state = new Session(home);
            state.Load(rtx);
            var engine = Path.GetDirectoryName(state.Managed);
            var game = Path.Combine(root,"City game");
            Fixture(game,"game_scarlett_master.exe","appdata0.rpf","data.rpf","common.rpf","levels.rpf");
            state.Game = state.GameIn(game);
            state.Engine = state.Managed;
            Fixture(engine,"vodka.exe", @"shader-replace\ab5455fc6abb804f.compute.dxil");
            Fixture(engine,Bootstrap.Runtimes);
            Fixture(state.SavesPath,"progress");
            CheckDefaultPlan(state);
            state.VramGuard = state.WarmCallbacks = state.QuickVariants = false;
            state.GlassGuard = true;
            state.Save();
            state.Load(rtx);
            var customStartup = state.Plan(false).EnvironmentVariables;
            Expect(customStartup["SEAGLASS_VRAM_GUARD"] == "0" && customStartup["SEAGLASS_WARM_CALLBACKS"] == "0" &&
                customStartup["LARP_PIPELINE_WAIT_MS"] == "500" && customStartup["SEAGLASS_RTX50_GLASS_GUARD"] == "1",
                "startup overrides survive a restart");
            state.VramGuard = state.WarmCallbacks = state.QuickVariants = true;
            state.GlassGuard = false;
            CheckPro(state,rtx);
            var ui = new App(state,rtx);
            foreach (var button in new[]{"Fast","Double","Suggested"}) {
                ui.Find<Button>(button).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Expect(state.Options["workers"] == workers, "worker suggestion for " + button);
                Expect(state.Options["ray_reconstruction"] == "off" && state.Options["neural_rendering"] == "off",
                    button + " keeps RR and NR opt-in");
            }
            var modes = new[]{"native","ultra quality","native","native","ultra quality","ultra quality"};
            var limits = new[]{"120","120","30","uncapped","uncapped","30"};
            for (int i=0; i<6; i++) {
                ui.Find<Button>("City" + i).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var p = state.Options;
                Expect(p["upscaler_mode"] == modes[i] && p["frame_rate"] == limits[i], "city " + i);
                Expect(p["frame_generation"] == (i >= 2 ? "2x" : "off") &&
                    p["neural_rendering"] == "off" && p["ray_reconstruction"] == "off", "city effects " + i);
                state.CheckFeatures(rtx);
                state.Save();
                string picture = File.ReadAllText(state.Settings);
                Expect(picture.Contains("heat_haze = off") && picture.Contains("vignette = off") &&
                    picture.Contains("raw_reflections = off") && picture.Contains("ray_reconstruction = off") &&
                    picture.Contains("neural_rendering = off"), "common picture " + i);
                Expect(File.ReadAllText(Path.Combine(state.SavesPath,"progress")) == "test", "does not change saves " + i);
                foreach (var preparing in new[]{false,true}) {
                    var env = state.Plan(preparing).EnvironmentVariables;
                    Expect(env["LARP_SUBRENDER_WORKERS"] == workers, "city workers " + i);
                    Expect(env["LARP_LAMP_TILE_FENCE"] == "0" && env["SEAGLASS_RR_WATER_MOTION"] == "0" &&
                        env["SEAGLASS_LIMIT_FLARES"] == "0" && env["SEAGLASS_NIGHT_EXPOSURE"] == "0", "city defaults " + i);
                    Expect(env["LARP_RR_RAW"] == (preparing ? "0" : null) && env["LARP_RR"] == null &&
                        env["LARP_RR_GLASS_MEMORY"] == null && env["LARP_RT"] == "hardware" &&
                        env["SEAGLASS_SUN"] == "1", "lighting " + i);
                    Expect(env["LARP_CS_CUBE_FACE"] == "1" && env["LARP_JOIN_EDGES"] == "1" &&
                        env["LARP_NV_HEAP_DIAMOND"].StartsWith("tuned:") && env["LARP_SHADER_PROFILES"].Split(',').Length==8 &&
                        env["LARP_COMPACT_GRAPHICS_DATA"].Split(',').Length==8, "selected shaders " + i);
                    Expect(env["SEAGLASS_ROOT_PACKETS"] == (preparing ? null : "1") &&
                        env["SEAGLASS_RT_AHEAD"] == (preparing ? null : "1") &&
                        env["SEAGLASS_ROAD_LIGHTING"] == "1", "no play-only flags at preparation " + i);
                }
            }
            ui.View.Close();
            var optedIn = Profile.City(0,rtx);
            optedIn["neural_rendering"] = "on";
            state.SelectPreset(optedIn);
            Reject(()=>state.CheckFeatures(rtx),"missing NR");
            string nr = Path.Combine(engine,@"dlss\nvngx_dlssnr.dll");
            Session.Write(nr,"");
            Reject(()=>state.CheckFeatures(rtx),"empty NR");
            Session.Write(nr,"test");
            Reject(()=>state.CheckFeatures(new Gpu("RTX 3080",10,false)),"NR on unsupported adapter");
            state.CheckFeatures(rtx);
            state.Save();
            var text = File.ReadAllText(state.Settings);
            Expect(text.Contains("neural_rendering = on") && text.Contains("raw_reflections = off") &&
                text.Contains("ray_reconstruction = off"), "NR opt-in is independent of Beer RR");
            Expect(text.Contains("neural_rendering_passes = 1x") && text.Contains("neural_rendering_detail = 100%") &&
                text.Contains("neural_rendering_style = natural") && text.Contains("neural_rendering_strength = 80%"), "natural profile");
            Session.Write(state.Settings,text.Replace("80%","70%"));
            state.Load(rtx);
            state.Save();
            Expect(File.ReadAllText(state.Settings).Contains("neural_rendering_strength = 70%"),"keep later F10 edits");
            var fromMenu = File.ReadAllText(state.Settings)
                .Replace("neural_rendering = on","neural_rendering = off")
                .Replace("raw_reflections = off","raw_reflections = on")
                .Replace("ray_reconstruction = off","ray_reconstruction = on")
                .Replace("scaling_mode = 1/1", "scaling_mode = 3/4\nresolution = 3840x2160");
            Session.Write(state.Settings, fromMenu);
            state.RefreshPicture();
            Expect(state.Options.BeerRR && state.Options["neural_rendering"] == "off" &&
                state.Options["resolution"] == "2560x1440", "read F10 opt-in without replacing launcher resolution");
            state.Save();
            Expect(File.ReadAllText(state.Settings).Contains("scaling_mode = 3/4"), "keep manual F10 scaling");
            state.SelectPreset(Profile.Native(rtx));
            state.Save();
            string reset = File.ReadAllText(state.Settings);
            Expect(reset.Contains("scaling_mode = 1/1") && !reset.Contains("scaling_mode = 3/4") &&
                reset.Contains("raw_reflections = off") && reset.Contains("neural_rendering = off"),
                "native preset restores 1:1 with optional effects off");
            var last = state.Options;
            last.ReadPicture("[picture]\nray_reconstruction = on\n");
            Expect(!last.BeerRR && last["ray_reconstruction"]=="on","standard when raw key absent");
            state.SelectPreset(Profile.City(0));
            state.Options["ray_reconstruction"] = "beer rr";
            state.Options["workers"] = "5";
            state.Engine = Path.Combine(home,"Fast088-v2","renderer","vodka.exe");
            state.Save();
            state.Load(rtx);
            Expect(state.Automatic && state.Options.BeerRR && state.Game == state.GameIn(game), "upgrade from 0.8.8 Hotfix 1");
            Expect(state.Options["workers"] == "5", "saved worker override survives hardware suggestion");
            state.Engine = state.Managed;
            Fixture(Path.Combine(state.Cache,"shaders","cc"),new string('e',62));
            Bootstrap.RecordPreparation(state,rtx);
            Expect(Bootstrap.Prepared(state,rtx),"warm key for native");
            state.RoadHf1 = true;
            Expect(!Bootstrap.Prepared(state,rtx),"different road shader needs verification");
            state.RoadHf1 = false;
            Expect(Bootstrap.Prepared(state,rtx),"prior compatible cache survives");
            state.TunedShaders = false;
            Expect(!Bootstrap.Prepared(state,rtx) && state.Plan(false).EnvironmentVariables["LARP_SHADER_PROFILES"] == null, "tuning opt-out");
            state.TunedShaders = true;
            state.Save();
            state.Load(new Gpu("NVIDIA RTX 4080",16,false));
            Expect(state.Plan(true).EnvironmentVariables["LARP_SHADER_PROFILES"] == null, "other GPUs skip new shader selection");
            state.Load(rtx);
            state.FastCompute = true;
            Reject(()=>state.Plan(true),"optional compute pack absent");
            state.FastCompute = false;
            state.Options["frame_warp"] = "on";
            Reject(()=>state.CheckFeatures(rtx),"Frame Warp still requires a custom installation");
            state.Options["frame_warp"] = "off";
            state.Options["ray_reconstruction"] = "off";
            state.Engine = Path.Combine(root,"External City","vodka.exe");
            var folder = Path.GetDirectoryName(state.Engine);
            Fixture(folder,"vodka.exe");
            Fixture(folder,Bootstrap.Runtimes);
            Directory.CreateDirectory(Path.Combine(folder,"shader-replace"));
            var custom = state.Plan(false).EnvironmentVariables;
            Expect(custom["SEAGLASS_FOLIAGE_DEPTH"] == null && custom["SEAGLASS_HITCH_REPORT"] == null, "custom renderer ignores new switches");
            Expect(custom["LARP_SHADER_PROFILES"] == null && custom["SEAGLASS_SUN"] == null && custom["SEAGLASS_ROOT_PACKETS"] == null,
                "custom renderer isolated");
        }
        static void CheckProfiles(string root)
        {
            var small = new Gpu("Discrete", 8, false);
            var big = new Gpu("Test RTX", 16, false);
            Expect(small.SuggestedConsole == "series-s" && big.SuggestedConsole == "series-x", "suggestions");
            Expect(new Gpu("",0,false).SuggestedConsole == "series-s", "no device");
            Expect(new Gpu("Test",16,true).SuggestedConsole == "series-s", "integrated");
            Expect(new Gpu("Test",11,false).SuggestedConsole == "series-x", "boundary");
            var state = new Session(root);
            state.Load(small);
            Expect(state.Options["console"] == "series-s", "small first run");
            Expect(!state.PreloadAll && !state.StartupBannerOnly, "old profiles default to selective preload and full progress");
            state.PreloadAll = true;
            state.StartupBannerOnly = true;
            state.Options["console"] = "series-x";
            state.Save();
            state = new Session(root);
            state.Load(small);
            Expect(state.Options["console"] == "series-x", "manual override survives restart");
            Expect(state.PreloadAll && state.StartupBannerOnly, "startup options survive restart");
            Expect(!File.ReadAllText(state.Preset).Contains("preload_all") && !state.Options.Picture("").Contains("startup_banner"),
                "startup choices stay local");
            var native = Profile.Fast(false);
            Expect(native["upscaler_mode"] == "native" && native["frame_rate"] == "120" && native["frame_generation"] == "off","fast");
            var doubled = Profile.Fast(true);
            Expect(doubled["frame_rate"] == "144" && doubled["frame_generation"] == "2x","2x preset");
            foreach (string limit in new[]{"20","30","40","50","60","120","144","240","uncapped"}) {
                native["frame_rate"] = limit;
                Expect(Profile.Parse(native.Serialize()).Serialize() == native.Serialize(),"profile " + limit);
            }
            Reject(()=> Profile.Parse("console=series-x"),"incomplete profile");
            Reject(()=> Profile.Parse(native.Serialize()+"console=series-s"),"duplicate field");
            Reject(()=> Profile.Parse(native.Serialize()+"renderer=program.exe"),"path injection");
            Reject(()=> native["console"] = "series-s --extra","argument injection");
            doubled["upscaler"] = "off";
            Reject(()=> doubled.Check(),"unsupported generator");
            string ini = native.Picture("[controls]\nframe_rate = my binding\n[picture]\nframe_rate = 30\nextra = 10\n");
            Expect(ini.Contains("extra = 10") && ini.Contains("frame_rate = my binding") && !ini.Contains("frame_rate = 30"),"ini merge");
            Expect(ini == native.Picture(ini), "stable serialization");
            Expect(native.Picture("").Contains("panel_scale = 75%"), "compact F9 on first launch");
            string stored = native.Picture("[picture]\nPanel_Scale = 100%\n[controls]\n");
            Expect(stored.Contains("Panel_Scale = 100%") && !stored.Contains("panel_scale = 75%"), "keep F9 size choice");
            string inherited = native.Picture("[picture]\n[controls]\npanel_scale = 125%\n");
            Expect(inherited.Contains("panel_scale = 75%" + Environment.NewLine + "[controls]") &&
                inherited == native.Picture(inherited), "upgrade F9 size only in picture section");
            Reject(()=> native.Picture("[picture]\n[picture]\n"),"duplicate picture group");
        }
        static void CheckPictureSync(string root)
        {
            var gpu = new Gpu("GeForce RTX 5080",16,false);
            var state = new Session(Path.Combine(root,"Picture sync"));
            string legacy = "[picture]\nray_reconstruction = on\nrr_raw = on\nupscaler = dlss\n" +
                "resolution = 3840x2160\nupscaler_mode = quality\npanel_scale = 90%\n" +
                "frame_pacing = off\nfull_reflections = on\n[controls]\nframe_rate = my binding\n";
            Session.Write(state.Settings, legacy);
            state.Load(gpu);
            Expect(state.Options.BeerRR && state.Options["resolution"] == "3840x2160" &&
                state.Options["upscaler_mode"] == "quality", "old raw mode and 4K DLSS Quality");
            state.Save();
            var saved = File.ReadAllText(state.Settings);
            Expect(saved.Contains("raw_reflections = on") && !saved.Contains("rr_raw") &&
                File.ReadAllText(state.Settings+".previous") == legacy, "migrate legacy key and keep backup");
            var f10 = saved.Replace("raw_reflections = on", "raw_reflections = off")
                .Replace("upscaler_mode = quality", "upscaler_mode = ultra quality");
            Session.Write(state.Settings,f10);
            state.RefreshPicture();
            Expect(state.Options["ray_reconstruction"] == "on" && state.Options["upscaler_mode"] == "ultra quality",
                "F10 changes update the editor after play");
            state.Save();
            Expect(File.ReadAllText(state.Settings) == f10, "unchanged picture preserved");
            state.Options["frame_rate"] = "120";
            state.Save();
            var edited = File.ReadAllText(state.Settings);
            Expect(edited.Contains("frame_rate = 120") && edited.Contains("frame_rate = my binding") &&
                edited.Contains("panel_scale = 90%") && edited.Contains("frame_pacing = off") &&
                edited.Contains("full_reflections = on"), "single edit preserves F10 options and controls");
            state.SelectPreset(Profile.Fast(false));
            state.Save();
            state.Load(gpu);
            Expect(state.Options["resolution"] == "2560x1440" && state.Options["upscaler_mode"] == "native" &&
                File.ReadAllText(state.Settings).Contains("full_reflections = on"), "preset restores managed fields only");
        }
        static void CheckPlans(string root)
        {
            string bin = Path.Combine(root,"Local renderer");
            string game = Path.Combine(root,"Game & files");
            var a = new Session(Path.Combine(root,"Private data"));
            a.Engine = Path.Combine(bin, "renderer.exe");
            a.Game = Path.Combine(game, "game.exe");
            Reject(()=> a.Plan(false), "missing engine");
            Fixture(bin, "renderer.exe", "SDL3.dll", @"D3D12\D3D12Core.dll", @"dlss\nvngx_dlss.dll", @"streamline\sl.interposer.dll");
            Fixture(game,"game.exe","appdata0.rpf","data.rpf","common.rpf","levels.rpf");
            Directory.CreateDirectory(Path.Combine(bin,"shader-replace"));
            var rr = new Session(Path.Combine(root,"Reflections")) { Game = a.Game };
            rr.Engine = rr.Managed;
            string rrBin = Path.GetDirectoryName(rr.Managed);
            Directory.CreateDirectory(Path.Combine(rrBin, "shader-replace"));
            Fixture(rrBin, "vodka.exe", "SDL3.dll", @"D3D12\D3D12Core.dll", @"dlss\nvngx_dlss.dll", @"streamline\sl.interposer.dll");
            var rtx = new Gpu("GeForce RTX 5080",16,false);
            var p = rr.Options;
            Expect(!p.BeerRR && !p.Picture("").Contains("raw_reflections") && rr.Plan(false).EnvironmentVariables["LARP_RR_RAW"] == null, "normal renderer stays stock");
            Expect(rr.Plan(false).EnvironmentVariables["SEAGLASS_RR_WATER_MOTION"] == "0", "no water motion without Beer RR");
            p["ray_reconstruction"] = "beer rr";
            p.CheckReflections(true,rtx);
            Reject(()=>p.CheckReflections(true, new Gpu("Radeon RX 7600 XT",16,false)), "RTX only");
            Reject(()=>p.CheckReflections(false,rtx), "Beer RR needs managed renderer");
            Reject(()=>rr.Plan(false), "missing RR DLL");
            Fixture(rrBin,@"dlss\nvngx_dlssd.dll");
            var picture = p.Picture("[picture]\nrr_raw = off\n[controls]\nmode = auto\n");
            Expect(picture.Contains("ray_reconstruction = on") && picture.Contains("raw_reflections = on") &&
                !picture.Contains("rr_raw") && picture.Contains("mode = auto"), "picture maps raw correctly");
            Expect(Profile.Parse(p.Serialize()).BeerRR,"Beer RR profile roundtrip");
            var preparing = rr.Plan(true).EnvironmentVariables;
            Expect(preparing["LARP_RR_RAW"] == "1" && preparing["LARP_RR"] == "1" &&
                preparing["LARP_UPSCALER"] == "dlss", "prepare raw material for Beer RR");
            var beer = rr.Plan(false).EnvironmentVariables;
            Expect(beer["LARP_UPSCALER"] == null && beer["LARP_RR"] == null && beer["LARP_RR_RAW"] == null,
                "F10 owns interactive RR and upscaler settings");
            Expect(beer["LARP_RR_GLASS_MEMORY"] == "1" && beer["SEAGLASS_RR_WATER_MOTION"] == "1",
                "Beer RR lighting enabled on request");
            Expect(beer["LARP_DSTORAGE_STORE_ZLIB"] == "0" && beer["LARP_DSTORAGE_ZLIB_RECLAIM"] == "1" &&
                beer["LARP_ANISO_16"] == "1" && beer["LARP_RR_WATER"] == "1", "managed graphics and storage options");
            Expect(a.Plan(false).EnvironmentVariables["LARP_RR_RAW"] == null &&
                a.Plan(false).EnvironmentVariables["LARP_RR_WATER"] == null, "leave a custom renderer untouched");
            Expect(p["upscaler_mode"] == "native" && p["frame_generation"] == "off", "Beer leaves render mode and FG alone");
            p["upscaler"] = "fsr";
            Reject(()=>p.Check(),"raw requires DLSS");
            p["upscaler"] = "dlss";
            rr.Engine = a.Engine;
            Reject(()=>rr.Plan(false), "no raw switch on custom renderer");
            rr.Engine = rr.Managed;
            p["ray_reconstruction"] = "on";
            Expect(!p.BeerRR && !p.Picture(picture).Contains("raw_reflections") && p.Picture(picture).Contains("ray_reconstruction = on") &&
                rr.Plan(true).EnvironmentVariables["LARP_RR_RAW"] == "0" && rr.Plan(false).EnvironmentVariables["LARP_RR"] == null,"standard RR restores material shader");
            p["ray_reconstruction"] = "off";
            Expect(p.Picture(picture).Contains("ray_reconstruction = off") && !p.Picture(picture).Contains("raw_reflections"), "disable all RR");
            foreach (var console in new[]{"series-x","series-s"}) {
                a.Options["console"] = console;
                var launch = a.Plan(false);
                var env = launch.EnvironmentVariables;
                Expect(!launch.UseShellExecute && launch.FileName == a.Engine && launch.WorkingDirectory == bin,"renderer path");
                Expect(launch.Arguments.Contains("\""+a.Game+"\" --execute --console "+console+" "),"console "+console);
                string prepare = "prepare-shaders \""+game+"\" --prepare-mode ";
                Expect(a.Plan(true).Arguments == prepare+"balanced --console "+console,"balanced command");
                Expect(env["LARP_LAZY_PIPELINES"]=="1" && env["LARP_LAZY_DRAWN_REPLAY"]=="1" &&
                    env["LARP_PRELOAD_NO_DEPTH"]==null && env["LARP_KEEP_GRAPHICS_PIPELINES"]==null &&
                    env["LARP_PIPELINE_BANNER"]==null,"preserve default startup");
                var gpu = new Gpu("Adapter",16,false);
                Expect(!Bootstrap.NeedsPreparation(a,gpu,false,false),"external default skips automatic preparation");
                a.PreloadAll = true;
                Expect(Bootstrap.NeedsPreparation(a,gpu,false,false),"full prepares a compatible external renderer");
                Expect(a.Plan(true).Arguments == prepare+"full --console "+console,"full command");
                var full = a.Plan(false);
                var flags = full.EnvironmentVariables;
                Expect(flags["LARP_LAZY_PIPELINES"]=="0" && flags["LARP_LAZY_DRAWN_REPLAY"]==null &&
                    flags["LARP_PRELOAD_NO_DEPTH"]=="all" && flags["LARP_KEEP_GRAPHICS_PIPELINES"]=="all",
                    "replay and retain known pipelines within memory limits");
                Expect(full.Arguments == launch.Arguments && flags["LARP_CACHE_DIR"] == a.Cache &&
                    flags["LARP_PIPELINE_BANNER"] == null, "full keeps game arguments, cache and progress");
                a.StartupBannerOnly = true;
                Expect(a.Plan(false).EnvironmentVariables["LARP_PIPELINE_BANNER"]=="startup","progress only on startup");
                a.PreloadAll = false;
                var quiet = a.Plan(false).EnvironmentVariables;
                Expect(quiet["LARP_PIPELINE_BANNER"]=="startup" && quiet["LARP_LAZY_PIPELINES"]=="1","banner independent");
                a.StartupBannerOnly = false;
                Expect(env["LARP_DATA_DIR"] == a.Data && env["LARP_CACHE_DIR"] == a.Cache && env["LARP_NO_MODS"] == "1","private state");
                Expect(env["LARP_DEFER_LISTS"] == "1" && env["SEAGLASS_BIND_PLAN"] == "1","fixed policy");
            }
            a.DemandHigh = a.DeferredClose = a.ReuseRtSizes = a.SkipEmpty = a.TightVram = false;
            var off = a.Plan(false).EnvironmentVariables;
            var flagsToTest = new[] { "LARP_THIN_PRIORITY", "LARP_TITLE_PRIORITY_MAX", "LARP_DEFER_CLOSE", "LARP_RT_PREBUILD_MEMO", "SEAGLASS_SKIP_EMPTY_DRAWS", "SEAGLASS_TIGHT_VRAM" };
            foreach (var key in flagsToTest) Expect(off[key] == null, "explicitly off " + key);
            a.DemandHigh = a.DeferredClose = a.ReuseRtSizes = a.SkipEmpty = a.TightVram = true;
            var trial = a.Plan(false).EnvironmentVariables;
            Expect(trial["LARP_THIN_PRIORITY"] == "demand-high", "trial LARP_THIN_PRIORITY");
            Expect(trial["LARP_TITLE_PRIORITY_MAX"] == "1", "trial LARP_TITLE_PRIORITY_MAX");
            Expect(trial["LARP_DEFER_CLOSE"] == "1", "trial LARP_DEFER_CLOSE");
            Expect(trial["LARP_RT_PREBUILD_MEMO"] == "1", "trial LARP_RT_PREBUILD_MEMO");
            Expect(trial["SEAGLASS_SKIP_EMPTY_DRAWS"] == "1", "trial SEAGLASS_SKIP_EMPTY_DRAWS");
            Expect(trial["SEAGLASS_TIGHT_VRAM"] == "1", "trial SEAGLASS_TIGHT_VRAM");
            var scan = a.Plan(true).EnvironmentVariables;
            foreach (var key in flagsToTest) Expect(scan[key] == null, "prepare ignores " + key);
            a.Options = Profile.Fast(true);
            Reject(()=>a.Plan(false),"missing DLSS-G");
            Fixture(bin,@"streamline\nvngx_dlssg.dll",@"streamline\sl.dlss_g.dll");
            Expect(a.Plan(false).EnvironmentVariables["SEAGLASS_SKIP_EMPTY_DRAWS"] == null, "FG bypasses empty draws trial");
            a.Options["policy"] = "adaptive";
            Expect(a.Plan(false).EnvironmentVariables["LARP_DEFER_LISTS"] == "stride","adaptive policy");
            Expect(!Directory.Exists(a.Root),"plan is read only");
            a.Save();
            a.InstallSettings();
            a.Options["frame_generation"] = "off";
            a.InstallSettings();
            Expect(File.ReadAllText(a.Settings+".previous").Contains("frame_generation = 2x"),"ini backup");
            Expect(!File.ReadAllText(a.Preset).Contains(root),"shareable profile has no paths");
            a.Game = a.Engine;
            Reject(()=>a.Plan(false),"recursive launch");
        }
        static void CheckFastOptions(string root)
        {
            var gpu = new Gpu("GeForce RTX 5080",16,false);
            var state = new Session(Path.Combine(root,"Lighting"));
            var game = Path.Combine(root,"Lighting game");
            Fixture(game,"game_scarlett_master.exe","appdata0.rpf","data.rpf","common.rpf","levels.rpf");
            state.Game = state.GameIn(game);
            state.Engine = state.Managed;
            var engine = Path.GetDirectoryName(state.Managed);
            Fixture(engine,"vodka.exe");
            Fixture(engine,Bootstrap.Runtimes);
            Directory.CreateDirectory(Path.Combine(engine,"shader-replace"));
            state.Options["ray_reconstruction"] = "beer rr";
            state.Save();
            var picture = File.ReadAllText(state.Settings);
            foreach (var mode in Enumerable.Range(0,16)) {
                state.LampFence = (mode & 1) != 0;
                state.WaterMotion = (mode & 2) != 0;
                state.LimitFlares = (mode & 4) != 0;
                state.NightExposure = (mode & 8) != 0;
                state.Save();
                var loaded = new Session(state.Root);
                loaded.Load(gpu);
                foreach (var rr in new[]{"off","on","beer rr"}) {
                    loaded.Options["ray_reconstruction"] = rr;
                    foreach (var prepare in new[]{true,false}) {
                        var env = loaded.Plan(prepare).EnvironmentVariables;
                        Expect(env["LARP_LAMP_TILE_FENCE"] == (state.LampFence ? "1" : "0") &&
                            env["SEAGLASS_RR_WATER_MOTION"] == (state.WaterMotion && rr == "beer rr" ? "1" : "0") &&
                            env["SEAGLASS_LIMIT_FLARES"] == (state.LimitFlares ? "1" : "0") &&
                            env["SEAGLASS_NIGHT_EXPOSURE"] == (state.NightExposure && rr == "off" ? "1" : "0"),
                            "lighting choices " + mode + " RR=" + rr + " prepare=" + prepare);
                    }
                }
            }
            foreach (var mode in Enumerable.Range(0,64)) {
                state.LampStability = (mode & 1) != 0;
                state.ProtectShadows = (mode & 2) != 0;
                state.RrPresetE = (mode & 4) != 0;
                state.SmoothLamps = (mode & 8) != 0;
                state.SeparateHud = (mode & 16) != 0;
                state.ExtendedQueue = (mode & 32) != 0;
                state.Save();
                var loaded = new Session(state.Root);
                loaded.Load(gpu);
                foreach (var prepare in new[]{true,false}) {
                    var env = loaded.Plan(prepare).EnvironmentVariables;
                    Expect(env["LARP_RR_RAW"] == (prepare ? "1" : null) && env["LARP_RR"] == (prepare ? "1" : null) &&
                        env["LARP_UPSCALER"] == (prepare ? "dlss" : null) && loaded.Options.BeerRR &&
                        loaded.Options["frame_generation"] == "off" && env["LARP_RESOLUTION"] == "2560x1440", "preserve native Beer RR");
                    Expect(env["LARP_DLSS_BIAS_MASK"] == (state.LampStability ? null : "legacy") &&
                        env["LARP_LOCAL_SHADOW_ISOLATION"] == (state.ProtectShadows ? null : "0") &&
                        env["LARP_RR_PRESET"] == (state.RrPresetE ? "e" : null) &&
                        env["LARP_SHADOW_SMOOTHING"] == (state.SmoothLamps ? null : "0") &&
                        env["LARP_FG_UI_ALPHA"] == (state.SeparateHud ? "1" : null) &&
                        env["SEAGLASS_EXTENDED_QUEUE"] == (state.ExtendedQueue ? "1" : "0"),
                        "Fast options " + mode + " prepare=" + prepare);
                }
                Expect(File.ReadAllText(loaded.Settings) == picture, "startup switches preserve picture");
            }
            state.LampStability = state.ProtectShadows = state.SmoothLamps = false;
            state.Options["ray_reconstruction"] = "off";
            var normal = state.Plan(false).EnvironmentVariables;
            Expect(normal["LARP_DLSS_BIAS_MASK"] == null && normal["LARP_RR_PRESET"] == null, "inactive RR leaves driver defaults");
            state.Options["upscaler"] = "fsr";
            Expect(state.Plan(false).EnvironmentVariables["LARP_FG_UI_ALPHA"] == null, "non-NVIDIA plan ignores HUD switch");
            Expect(state.Plan(false).EnvironmentVariables["SEAGLASS_NIGHT_EXPOSURE"] == "0", "night exposure requires DLSS");
            state.Options["upscaler"] = "dlss";
            state.Options["ray_reconstruction"] = "on";
            Fixture(engine,"custom.exe");
            state.Engine = Path.Combine(engine,"custom.exe");
            foreach (var prepare in new[]{true,false}) {
                var external = state.Plan(prepare).EnvironmentVariables;
                foreach (string key in new[]{"LARP_DLSS_BIAS_MASK","LARP_LOCAL_SHADOW_ISOLATION","LARP_RR_PRESET",
                    "LARP_SHADOW_SMOOTHING","LARP_FG_UI_ALPHA","SEAGLASS_EXTENDED_QUEUE","LARP_LAMP_TILE_FENCE",
                    "SEAGLASS_RR_WATER_MOTION","SEAGLASS_LIMIT_FLARES","SEAGLASS_NIGHT_EXPOSURE"})
                    Expect(external[key] == null, "custom renderer ignores " + key);
            }
        }
        static void CheckGameplay(string root)
        {
            string home = Path.Combine(root,"Gameplay checks");
            var gpu = new Gpu("Adapter",16,false);
            var state = new Session(home);
            state.Load(gpu);
            Expect(!state.Traffic && !state.Police && !state.FreeRoam,"gameplay starts off");
            Expect(state.DemandHigh && state.DeferredClose && state.ReuseRtSizes && state.SkipEmpty && !state.TightVram,
                "optimized scheduling and memory defaults");
            var game = Path.Combine(root,"Free roam game");
            Fixture(game,"game_scarlett_master.exe","appdata0.rpf","data.rpf","common.rpf","levels.rpf");
            state.Game = state.GameIn(game);
            var engine = Path.GetDirectoryName(state.Managed);
            state.Engine = state.Managed;
            Fixture(engine,"vodka.exe");
            Fixture(engine,Bootstrap.Runtimes);
            Directory.CreateDirectory(Path.Combine(engine,"shader-replace"));
            Session.Write(Path.Combine(engine,"build.txt"),Bootstrap.Version+"\n9F86D081884C7D659A2FEAA0C55AD015A3BF4F1B2B0B822CD15D6C15B0F00A08\n");
            Fixture(state.SavesPath,"progress");
            Func<byte[]> unexpected = () => { throw new Exception("Unexpected network request"); };
            int downloads = 0;
            string archive = Environment.GetEnvironmentVariable("SEAGLASS_TEST_VISE_ZIP");
            foreach (var choice in new[] { 0,1,2,3,0 }) {
                state.Traffic = (choice & 1) != 0;
                state.Police = (choice & 2) != 0;
                state.Save();
                state = new Session(home);
                state.Load(gpu);
                Expect(state.Traffic == ((choice & 1) != 0) && state.Police == ((choice & 2) != 0), "round trip gameplay " + choice);
                Expect(!File.ReadAllText(state.Preset).Contains("traffic=") && !File.ReadAllText(state.Preset).Contains("police="), "local switches");
                var play = state.Plan(false);
                var prepare = state.Plan(true);
                Expect(prepare.FileName == state.Managed && prepare.EnvironmentVariables["LARP_NO_MODS"] == "1","always prepare without mods");
                var script = Gameplay.Script(state.Traffic,state.Police);
                if (choice == 0) {
                    Gameplay.Configure(state,play,unexpected);
                    Expect(play.FileName == state.Managed && script == "" && play.WorkingDirectory == engine,"clean launch including after mods");
                    Expect(!File.Exists(Path.Combine(engine,"xinput1_4.dll")), "base renderer remains unmodified");
                    continue;
                }
                Expect(script.Contains("local TRAFFIC_ENABLED = " + (state.Traffic ? "true" : "false")) &&
                    script.Contains("local POLICE_ENABLED = " + (state.Police ? "true" : "false")),"script switches " + choice);
                Reject(()=>Gameplay.Configure(state,prepare,unexpected),"preparation cannot load the gameplay runtime");
                state.Engine = Path.Combine(root,"external","vodka.exe");
                Expect(!state.FreeRoam,"mod selection does not apply to third-party renderers");
                Gameplay.Configure(state,play,unexpected);
                Expect(play.FileName == state.Managed,"no side effects on external selection");
                state.Engine = state.Managed;
                if (choice == 1) {
                    Reject(()=>Gameplay.Configure(state,play,()=>new byte[8]),"short runtime download");
                    Reject(()=>Gameplay.Configure(state,play,()=>new byte[17525573]),"wrong runtime checksum");
                    Expect(play.FileName == state.Managed && !File.Exists(Path.Combine(state.GameplayFolder,"xinput1_4.dll")),"invalid archive never staged");
                }
                if (!String.IsNullOrEmpty(archive)) {
                    Gameplay.Configure(state,play,()=>{downloads++; return File.ReadAllBytes(archive);});
                    Expect(play.FileName == Path.Combine(state.GameplayFolder,"vodka.exe") &&
                        play.WorkingDirectory == state.GameplayFolder,"separate free roam executable");
                    Expect(play.EnvironmentVariables["LARP_CACHE_DIR"] == state.Cache &&
                        play.EnvironmentVariables["LARP_DATA_DIR"] == state.Data &&
                        play.EnvironmentVariables["LARP_SHADER_REPLACE"] == Path.Combine(engine,"shader-replace"), "same graphics and profile");
                    string scripts = Path.Combine(state.GameplayFolder,"scripts");
                    Expect(File.ReadAllText(Path.Combine(scripts,"FreeRoam.luau")) == script && Directory.GetFiles(scripts).Length == 1,
                        "exactly one script with current settings");
                    Expect(Directory.GetFiles(Path.Combine(state.GameplayFolder,"plugins")).Length == 1 &&
                        File.Exists(Path.Combine(state.GameplayFolder,@"plugins\vise-luau.asi")), "only the script plugin");
                    Expect(!File.Exists(Path.Combine(game,"vise.ini")) && File.ReadAllText(Path.Combine(state.SavesPath,"progress")) == "test",
                        "no edits to game or saves");
                }
            }
            if (!String.IsNullOrEmpty(archive)) {
                Expect(downloads == 1,"reuse verified runtime across selections");
                state.Traffic = true;
                Fixture(state.GameplayFolder,@"plugins\other.asi");
                Reject(()=>Gameplay.Configure(state,state.Plan(false),unexpected),"foreign plugin blocked");
            }
            state.DemandHigh = state.DeferredClose = state.ReuseRtSizes = state.SkipEmpty = false;
            state.Save();
            state = new Session(home);
            state.Load(gpu);
            Expect(!state.DemandHigh && !state.DeferredClose && !state.ReuseRtSizes && !state.SkipEmpty, "explicit disabled options survive restart");
        }
        static void CheckBootstrap(string root)
        {
            string game = Path.Combine(root,"Test game");
            string home = Path.Combine(root,"Automatic");
            var state = new Session(home);
            Expect(state.Automatic, "initial automatic setup");
            Reject(()=>state.GameIn(game),"missing game executable");
            Fixture(game,"game_scarlett_master.exe","appdata0.rpf","data.rpf","common.rpf","levels.rpf");
            state.Game = state.GameIn(game);
            state.CheckGame();
            Expect(!Bootstrap.Installed(state),"no renderer installed");
            var gpu = new Gpu("Adapter",16,false);
            string expectedGame = state.Game;
            state.Engine = Path.Combine(home, "Fast077-v1", "renderer", "vodka.exe");
            state.Save();
            state.Load(gpu);
            Expect(state.Automatic && state.Game == expectedGame && state.Managed == Path.Combine(home,
                "Fast099-v1", "renderer", "vodka.exe"), "managed update keeps saved game path");
            state.Engine = Path.Combine(home, "Fast081-v1", "renderer", "vodka.exe");
            state.Save();
            state.Load(gpu);
            Expect(state.Automatic && state.Game == expectedGame, "prior managed installation stays separate");
            state.Engine = Path.Combine(home, "Fast083-v1", "renderer", "vodka.exe");
            state.Save();
            state.Load(gpu);
            Expect(state.Automatic && state.Game == expectedGame, "upgrade from public 0.8.3");
            state.Engine = Path.Combine(home, "Fast085-v1", "renderer", "vodka.exe");
            state.Save();
            // The previous public version did not write the new local flags.
            Session.Write(Path.Combine(home, "startup.ini"), "picture_sync=on\npreload_all=on\ndemand_high=off\n");
            state = new Session(home);
            state.Load(gpu);
            Expect(state.Automatic && state.Game == expectedGame && state.PreloadAll && !state.DemandHigh,
                "upgrade from public 0.8.5 keeps renderer selection and local options");
            Expect(state.LampStability && state.ProtectShadows && state.SmoothLamps &&
                !state.SeparateHud && !state.RrPresetE && !state.ExtendedQueue, "lighting and queue upgrade defaults");
            // Existing 0.8.8 installs must prepare the patched renderer, even with a valid old build.
            var oldDir = Path.Combine(home, "Fast088-v1", "renderer");
            Fixture(oldDir, "vodka.exe");
            Session.Write(Path.Combine(oldDir,"build.txt"),"seaglass-fast-088-v1\n9F86D081884C7D659A2FEAA0C55AD015A3BF4F1B2B0B822CD15D6C15B0F00A08\n");
            foreach (var runtime in Bootstrap.Runtimes) Fixture(oldDir,runtime);
            var priorCache = state.Cache;
            var priorSettings = state.Settings;
            Session.Write(Path.Combine(home, "paths.txt"), Path.Combine(oldDir, "vodka.exe")+"\n"+expectedGame+"\n");
            state = new Session(home);
            state.Load(gpu);
            Expect(state.Automatic && !Bootstrap.Installed(state) && state.Game == expectedGame,
                "0.8.8 hotfix replaces the managed renderer on next launch");
            Expect(state.Cache == priorCache && state.Settings == priorSettings && state.PreloadAll && !state.DemandHigh,
                "0.8.8 hotfix keeps cache, settings and startup choices");
            Expect(File.Exists(Path.Combine(oldDir, "vodka.exe")), "previous renderer preserved");
            var old090 = Path.Combine(home,"Fast090-v1","renderer","vodka.exe");
            Session.Write(old090, "0.9.0");
            Session.Write(Path.Combine(home, "paths.txt"), old090 + "\n" + expectedGame + "\n");
            state = new Session(home);
            state.Load(gpu);
            Expect(state.Automatic && !Bootstrap.Installed(state) && state.Game == expectedGame &&
                Bootstrap.Version == "seaglass-fast-099-v1" && File.ReadAllText(old090) == "0.9.0",
                "upgrade from 0.9.0 leaves its renderer intact");
            Expect(state.Cache == priorCache && state.Settings == priorSettings && state.PreloadAll && !state.DemandHigh &&
                !state.LampFence && state.WaterMotion && !state.LimitFlares && !state.NightExposure,
                "0.9.0 retains local choices and receives new defaults");
            state.PreloadAll = false;
            var prior092 = Path.Combine(home,"Fast092-v1","renderer","vodka.exe");
            Session.Write(prior092, "0.9.2");
            Session.Write(Path.Combine(home, "paths.txt"), prior092 + "\n" + expectedGame + "\n");
            state = new Session(home);
            state.Load(gpu);
            Expect(state.Automatic && !Bootstrap.Installed(state) && state.Game == expectedGame &&
                state.Cache == priorCache && state.Settings == priorSettings &&
                File.ReadAllText(prior092) == "0.9.2", "0.9.2 upgrade preserves saves and cache");
            Expect(state.FastStream && state.LoadAhead && state.TreeHandoff && state.SteadyLights &&
                !state.FoliageDepth && !state.RainMotion && !state.HitchReport, "0.9.3 defaults");
            Expect(state.VramGuard && state.WarmCallbacks && state.QuickVariants && !state.GlassGuard,
                "0.9.9 load control defaults");
            state.PreloadAll = false;
            var prior093 = Path.Combine(home,"Fast093-v1","renderer","vodka.exe");
            Session.Write(prior093, "0.9.3");
            Fixture(state.SavesPath,"progress");
            Fixture(state.Cache,@"pipelines\known-pipelines.bin");
            state.Engine = prior093;
            state.Options["ray_reconstruction"] = "beer rr";
            state.Options["neural_rendering"] = "on";
            state.Save();
            string previousPicture = File.ReadAllText(state.Settings);
            state = new Session(home);
            state.Load(new Gpu("RTX 5080",16,false));
            Expect(state.Automatic && !Bootstrap.Installed(state) && state.Game == expectedGame &&
                state.Cache == priorCache && state.Settings == priorSettings &&
                File.ReadAllText(prior093) == "0.9.3" && File.ReadAllText(Path.Combine(state.SavesPath,"progress")) == "test" &&
                File.ReadAllText(Path.Combine(state.Cache,@"pipelines\known-pipelines.bin")) == "test", "0.9.3 upgrade preserves data");
            Expect(state.Options.BeerRR && state.Options["neural_rendering"] == "on" &&
                File.ReadAllText(state.Settings) == previousPicture, "0.9.3 upgrade keeps opted-in graphics");
            state.Options["ray_reconstruction"] = "off";
            state.Options["neural_rendering"] = "off";
            string custom = Path.Combine(root, "external", "Fast090-v1", "renderer", "vodka.exe");
            state.Engine = custom;
            state.Save();
            state.Load(gpu);
            Expect(!state.Automatic && state.Engine == custom, "custom renderer unaffected by update");
            state.Engine = "";
            var setup = Bootstrap.Setup(state);
            Expect(!setup.Arguments.Contains(state.Game) && setup.Arguments.Contains("-OfferInstall") &&
                !setup.UseShellExecute, "isolated first run");
            foreach (var part in Bootstrap.Parts)
                Expect(File.Exists(Path.Combine(setup.WorkingDirectory,part)),"setup part "+part);
            string script = File.ReadAllText(Path.Combine(setup.WorkingDirectory, "Setup.ps1"));
            Expect(script.Contains(Bootstrap.Version) && script.Contains(Path.GetFileName(state.InstallerRoot)), "launcher and setup agree");
            var vsInstall = File.ReadLines(Path.Combine(setup.WorkingDirectory, "Toolchain.ps1"))
                .Single(line => line.Contains("Install-SeaglassPrerequisite 'Microsoft.VisualStudio.2022.BuildTools'"));
            Expect(vsInstall.Contains("--wait") && vsInstall.Contains("--add Microsoft.VisualStudio.Workload.VCTools") &&
                vsInstall.Contains("--includeRecommended") && !vsInstall.Contains("--norestart"),
                "interactive Visual Studio installation uses supported arguments");
            var engine = Path.GetDirectoryName(state.Managed);
            state.Engine = state.Managed;
            Fixture(engine,"vodka.exe");
            Session.Write(Path.Combine(engine,"build.txt"),Bootstrap.Version+"\n9F86D081884C7D659A2FEAA0C55AD015A3BF4F1B2B0B822CD15D6C15B0F00A08\n");
            Expect(!Bootstrap.Installed(state), "runtime repair requested");
            Fixture(engine,Bootstrap.Runtimes);
            Session.Write(Path.Combine(engine,@"streamline\sl.reflex.dll"),"");
            Expect(!Bootstrap.Installed(state), "empty reflex library");
            Fixture(engine,@"streamline\sl.reflex.dll");
            Expect(Bootstrap.Installed(state) && state.Automatic, "verified local engine");
            Expect(!Bootstrap.Prepared(state,gpu),"preparation needed");
            Bootstrap.RecordPreparation(state,gpu);
            Fixture(state.Cache,@"shaders\sample",@"pipelines\known-pipelines.bin");
            Expect(!Bootstrap.Prepared(state,gpu),"unrelated cache files ignored");
            string shader = Path.Combine("shaders", "00", new string('b', 62));
            Session.Write(Path.Combine(state.Cache,shader), "");
            Expect(!Bootstrap.Prepared(state,gpu),"empty shader ignored");
            Fixture(state.Cache,shader);
            Expect(!Bootstrap.Prepared(state,new Gpu("Adapter",16,false,12)),"driver change");
            Expect(Bootstrap.Prepared(state,gpu),"preparation reused");
            state.Options["ray_reconstruction"] = "beer rr";
            Expect(!Bootstrap.Prepared(state,gpu), "raw material has a separate warm marker");
            Bootstrap.RecordPreparation(state,gpu);
            Expect(Bootstrap.Prepared(state,gpu), "raw preparation remembered");
            state.Options["ray_reconstruction"] = "off";
            Expect(Bootstrap.Prepared(state,gpu), "normal preparation untouched");
            Expect(File.Exists(Path.Combine(state.Cache,"prepared.version")), "legacy Series X marker retained");
            state.PreloadAll = true;
            Expect(Bootstrap.NeedsPreparation(state,gpu,false,false),"balanced cache still needs first full pass");
            Expect(Bootstrap.FullSummary("prepared     175/178 shaders (175 cached, 0 newly translated, 155 pipelines, 3 skipped)"),"cached pass with skips");
            Expect(!Bootstrap.FullSummary("prepared     0/0 shaders (no shader containers found)") &&
                !Bootstrap.FullSummary("prepared     1/1 shaders (1 cached, 0 newly translated, 0 pipelines, 0 skipped)"),"empty full preparation rejected");
            Bootstrap.RecordPreparation(state,gpu);
            Expect(!Bootstrap.NeedsPreparation(state,gpu,false,false) && Bootstrap.NeedsPreparation(state,gpu,true,false) &&
                Bootstrap.NeedsPreparation(state,gpu,false,true),"reuse full unless requested or reinstalling");
            state.StartupBannerOnly = true;
            Expect(Bootstrap.Prepared(state,gpu),"progress preference leaves cache intact");
            Expect(!Bootstrap.Prepared(state,new Gpu("Adapter",16,false,12)),"driver change invalidates full");
            state.Options["console"] = "series-s";
            Expect(!Bootstrap.Prepared(state,gpu),"full is console specific");
            Bootstrap.RecordPreparation(state,gpu);
            state.PreloadAll = false;
            Expect(Bootstrap.Prepared(state,gpu),"full also satisfies balanced");
            state.Options["console"] = "series-x";
            state.PreloadAll = true;
            Expect(Bootstrap.Prepared(state,gpu),"previous console still cached");
            Expect(!Bootstrap.Prepared(state,new Gpu("Other",8,false)),"GPU change");
            Session.Write(state.Engine,"different");
            Expect(!Bootstrap.Installed(state),"changed binary rejected");
        }
        static void CheckSaves(string root)
        {
            const string slot = @"1111111111111111\11111111-2222-3333-4444-555555555555\SARC0001~aaaaaaaaaaaaaaaa\v1";
            string live = Path.Combine(root,"live"), parent = Path.Combine(root,"bak");
            string file = Path.Combine(slot,"0");
            Fixture(live,file,Path.Combine(slot,"manifest"));
            var copy = Saves.Backup(live,parent);
            Expect(File.ReadAllText(Path.Combine(copy,file)) == "test","backup contents");
            Session.Write(Path.Combine(live,file),"second");
            var old = Saves.Restore(copy,live);
            Expect(File.ReadAllText(Path.Combine(old,file)) == "second","previous contents");
            Expect(File.ReadAllText(Path.Combine(live,file)) == "test","restore");
            Reject(()=>Saves.Backup(live,live),"overlap");
            Fixture(copy,"extra.exe");
            Reject(()=>Saves.Restore(copy,live),"reject foreign files");
            Expect(File.ReadAllText(Path.Combine(live,file)) == "test","survive failed import");
        }
        static void CheckUi(string root)
        {
            var session = new Session(Path.Combine(root,"ui"));
            var ui = new App(session,new Gpu("Example RTX adapter",16,false));
            foreach (var name in new[]{"PreloadAll","StartupBannerOnly", "Traffic", "Police", "DemandHigh", "DeferredClose",
                "ReuseRtSizes", "SkipEmpty", "TightVram", "LampStability", "ProtectShadows", "SmoothLamps", "RrPresetE", "SeparateHud", "ExtendedQueue",
                "LampFence", "WaterMotion", "LimitFlares", "NightExposure"}) {
                var option = ui.Find<CheckBox>(name);
                bool optimized = new[] { "DemandHigh", "DeferredClose", "ReuseRtSizes", "SkipEmpty",
                    "LampStability", "ProtectShadows", "SmoothLamps", "WaterMotion" }.Contains(name);
                Expect(option.IsChecked == optimized, "default " + name);
                option.IsChecked = name != "LampStability" && name != "ProtectShadows" && name != "SmoothLamps" && name != "WaterMotion";
                option.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            }
            foreach (string name in new[]{"Play","Graphics","Gameplay","Saves"}) {
                ui.Page(name);
                ui.View.Measure(new Size(920,660));
                ui.View.Arrange(new Rect(0,0,920,660));
                ui.View.UpdateLayout();
                Expect(ui.Find<StackPanel>(name + "Page").Visibility == Visibility.Visible, name+" page");
            }
            ui.Apply(Profile.Fast(true));
            Expect(session.PreloadAll && session.StartupBannerOnly,"changing presets preserves both startup choices");
            session.Save();
            var restored = new Session(session.Root);
            restored.Load(new Gpu("Adapter",16,false));
            Expect(restored.Traffic && restored.Police && ui.Find<TextBlock>("GameplaySummary").Text.Contains("Traffic and police"), "gameplay UI selection survives preset and restart");
            Expect(restored.DemandHigh && restored.DeferredClose && restored.ReuseRtSizes && restored.SkipEmpty && restored.TightVram, "experiments stored on this PC");
            Expect(!restored.LampStability && !restored.ProtectShadows && !restored.SmoothLamps &&
                restored.RrPresetE && restored.SeparateHud && restored.ExtendedQueue, "Fast options persist across preset and restart");
            Expect(restored.LampFence && !restored.WaterMotion && restored.LimitFlares && restored.NightExposure,
                "lighting controls survive a preset and restart");
            string profile = File.ReadAllText(session.Preset);
            foreach (string flag in new[]{"tight_vram","smooth_lamps","lamp_stability","protect_shadows","rr_preset_e","separate_hud","extended_queue",
                "lamp_tile_fence","rr_water_motion","limit_flares","night_exposure"})
                Expect(!profile.Contains(flag), "local setting outside shared profile " + flag);
            ui.Find<ComboBox>("ConsoleChoice").SelectedIndex = 1;
            var summary = ui.Find<TextBlock>("Summary").Text;
            Expect(summary.Contains("Series S") && summary.Contains("144 FPS"),"manual selector retains other settings");
            ui.View.Close();
        }
        [STAThread]
        static int Main()
        {
            string root = Path.Combine(Path.GetTempPath(),"sg-" + Guid.NewGuid().ToString("N").Substring(0,12));
            if (Directory.Exists(root)) return 1;
            Directory.CreateDirectory(root);
            try {
                CheckCity(root);
                CheckProfiles(root);
                CheckPictureSync(root);
                CheckPlans(root);
                CheckBootstrap(root);
                CheckFastOptions(root);
                CheckGameplay(root);
                CheckSaves(root);
                CheckUi(root);
                Console.WriteLine("{0} checks passed. No renderer or game launched.", checks);
                return 0;
            } catch (Exception e) {
                Console.Error.WriteLine(e);
                return 1;
            } finally { Directory.Delete(root,true); }
        }
    }
}
