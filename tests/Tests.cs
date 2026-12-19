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
            state.Options["console"] = "series-x";
            state.Save();
            state.Load(small);
            Expect(state.Options["console"] == "series-x", "manual override survives restart");
            var native = Profile.Fast(false);
            Expect(native["upscaler_mode"] == "native" && native["frame_rate"] == "120" && native["frame_generation"] == "off","fast");
            var doubled = Profile.Fast(true);
            Expect(doubled["frame_rate"] == "144" && doubled["frame_generation"] == "2x","2x preset");
            foreach (string limit in new[]{"30","40","50","60","120","144","240","uncapped"}) {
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
            foreach (var console in new[]{"series-x","series-s"}) {
                a.Options["console"] = console;
                var launch = a.Plan(false);
                var env = launch.EnvironmentVariables;
                Expect(!launch.UseShellExecute && launch.FileName == a.Engine && launch.WorkingDirectory == bin,"renderer path");
                Expect(launch.Arguments.Contains("\""+a.Game+"\" --execute --console "+console+" "),"console "+console);
                Expect(a.Plan(true).Arguments == "prepare-shaders \""+game+"\" --prepare-mode balanced","shader command");
                Expect(env["LARP_DATA_DIR"] == a.Data && env["LARP_CACHE_DIR"] == a.Cache && env["LARP_NO_MODS"] == "1","private state");
                Expect(env["LARP_DEFER_LISTS"] == "1" && env["SEAGLASS_BIND_PLAN"] == "1","fixed policy");
            }
            a.Options = Profile.Fast(true);
            Reject(()=>a.Plan(false),"missing DLSS-G");
            Fixture(bin,@"streamline\nvngx_dlssg.dll",@"streamline\sl.dlss_g.dll");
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
                "Fast081-v1", "renderer", "vodka.exe"), "managed update keeps saved game path");
            string custom = Path.Combine(root, "external", "Fast077-v1", "renderer", "vodka.exe");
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
            Expect(!Bootstrap.Prepared(state,new Gpu("Other",8,false)),"GPU change");
            Session.Write(state.Engine,"different");
            Expect(!Bootstrap.Installed(state),"changed binary rejected");
        }
        static void CheckSaves(string root)
        {
            const string slot = @"1111111111111111\11111111-2222-3333-4444-555555555555\SARC0001~aaaaaaaaaaaaaaaa\v1";
            string live = Path.Combine(root,"live"), parent = Path.Combine(root,"copies");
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
            var ui = new App(new Session(Path.Combine(root,"ui")),new Gpu("Example RTX adapter",16,false));
            foreach (string name in new[]{"Play","Graphics","Saves"}) {
                ui.Page(name);
                ui.View.Measure(new Size(920,660));
                ui.View.Arrange(new Rect(0,0,920,660));
                ui.View.UpdateLayout();
                Expect(ui.Find<StackPanel>(name + "Page").Visibility == Visibility.Visible, name+" page");
            }
            ui.Apply(Profile.Fast(true));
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
                CheckProfiles(root);
                CheckPlans(root);
                CheckBootstrap(root);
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
