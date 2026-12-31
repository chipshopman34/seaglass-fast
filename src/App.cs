// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyVersion("0.9.9.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.9.9.0")]
[assembly: System.Reflection.AssemblyProduct("Seaglass Fast")]

namespace Seaglass
{
    internal sealed class App
    {
        internal readonly Window View;
        readonly Session state;
        readonly Gpu device;
        readonly Dictionary<string, ComboBox> editors = new Dictionary<string,ComboBox>();
        bool loading, working;

        [STAThread]
        static void Main()
        {
            bool first;
            using (var gate = new System.Threading.Mutex(true, @"Local\SeaglassLauncherPublicV1", out first)) {
                if (!first) { MessageBox.Show("Seaglass is already open."); return; }
                try {
                    string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SeaglassLauncher");
                    var app = new Application();
                    var ui = new App(new Session(home), Gpu.Detect());
                    app.Run(ui.View);
                } catch (Exception e) { MessageBox.Show(e.GetBaseException().Message, "Seaglass Launcher"); }
            }
        }
        internal App(Session session, Gpu gpu)
        {
            state = session;
            device = gpu;
            using (var xml = typeof(App).Assembly.GetManifestResourceStream("Seaglass.Main.xaml"))
                View = (Window)XamlReader.Load(xml);
            View.Height = Math.Min(View.Height, SystemParameters.WorkArea.Height - 12);
            View.Width = Math.Min(View.Width, SystemParameters.WorkArea.Width - 12);
            View.Closing += (s,e) => { if (working) { e.Cancel = true; Status("Close the renderer before exiting.",true); } };
            bool existing = File.Exists(session.Preset) || File.Exists(session.Settings);
            string warning = null;
            try { state.Load(gpu); }
            catch (Exception ex) { warning = ex.Message + " Review settings before saving."; }
            Find<TextBlock>("Device").Text = gpu.Name;
            Find<TextBlock>("Memory").Text = gpu.MemoryGiB > 0 ? gpu.MemoryGiB + " GiB VRAM" : "VRAM unknown";
            Find<TextBlock>("Advice").Text = "Suggested for this GPU\n" + Label(gpu.SuggestedConsole);
            Find<TextBox>("DataPath").Text = state.Root;
            ReflectEngine();
            ShowPath("GamePath", state.Game);
            BuildEditor();
            DisplayProfile();
            Page("Play");
            foreach (var name in new[]{"Play","Graphics","Gameplay","Saves"}) Bind(name + "Tab", () => Page(name));
            Bind("PickFolder", Folder);
            Bind("FrameReportButton", () => {
                string report = Path.Combine(state.Root, "Last frame report.txt");
                if (!File.Exists(report)) { Status("Enable the stutter report and finish a session first."); return; }
                Process.Start(new ProcessStartInfo { FileName=report, UseShellExecute=true });
            });
            Bind("Auto", () => { state.Engine = ""; ReflectEngine(); Changed(); });
            var preload = Find<CheckBox>("PreloadAll");
            var banner = Find<CheckBox>("StartupBannerOnly");
            preload.IsChecked = state.PreloadAll;
            banner.IsChecked = state.StartupBannerOnly;
            preload.Click += (s,e) => { state.PreloadAll = preload.IsChecked == true; Changed(); };
            banner.Click += (s,e) => { state.StartupBannerOnly = banner.IsChecked == true; Changed(); };
            BindOption("DemandHigh", state.DemandHigh, on => state.DemandHigh = on);
            BindOption("DeferredClose", state.DeferredClose, on => state.DeferredClose = on);
            BindOption("ReuseRtSizes", state.ReuseRtSizes, on => state.ReuseRtSizes = on);
            BindOption("SkipEmpty", state.SkipEmpty, on => state.SkipEmpty = on);
            BindOption("TightVram", state.TightVram, on => state.TightVram = on);
            BindOption("RrPresetE", state.RrPresetE, on => state.RrPresetE = on);
            BindOption("LampStability", state.LampStability, on => state.LampStability = on);
            BindOption("SmoothLamps", state.SmoothLamps, on => state.SmoothLamps = on);
            BindOption("SeparateHud", state.SeparateHud, on => state.SeparateHud = on);
            BindOption("ProtectShadows", state.ProtectShadows, on => state.ProtectShadows = on);
            BindOption("ExtendedQueue", state.ExtendedQueue, on => state.ExtendedQueue = on);
            BindOption("TunedShaders", state.TunedShaders, on => state.TunedShaders = on);
            BindOption("RoadLighting", state.RoadLighting, on => state.RoadLighting = on);
            BindOption("TiledPool", state.TiledPool, on => state.TiledPool = on);
            BindOption("StableGlass", state.StableGlass, on => state.StableGlass = on);
            BindOption("SunShadows", state.SunShadows, on => state.SunShadows = on);
            BindOption("RoadLong", state.RoadLong, on => state.RoadLong = on);
            BindOption("FastCompute", state.FastCompute, on => state.FastCompute = on);
            BindOption("PagerChecks", state.PagerChecks, on => state.PagerChecks = on);
            BindOption("RtAhead", state.RtAhead, on => state.RtAhead = on);
            BindOption("UpscalerAhead", state.UpscalerAhead, on => state.UpscalerAhead = on);
            BindOption("PrepareStall", state.PrepareStall, on => state.PrepareStall = on);
            BindOption("PictureQueue", state.PictureQueue, on => state.PictureQueue = on);
            BindOption("RootPackets", state.RootPackets, on => state.RootPackets = on);
            BindOption("PcHeapsQuick", state.PcHeapsQuick, on => state.PcHeapsQuick = on);
            BindOption("ResetLetGo", state.ResetLetGo, on => state.ResetLetGo = on);
            BindOption("CleanPixels", state.CleanPixels, on => state.CleanPixels = on);
            BindOption("SteadyShadows", state.SteadyShadows, on => state.SteadyShadows = on);
            BindOption("PadTaps", state.PadTaps, on => state.PadTaps = on);
            BindOption("LampFence", state.LampFence, on => state.LampFence = on);
            BindOption("WaterMotion", state.WaterMotion, on => state.WaterMotion = on);
            BindOption("LimitFlares", state.LimitFlares, on => state.LimitFlares = on);
            BindOption("NightExposure", state.NightExposure, on => state.NightExposure = on);
            BindOption("VramGuard", state.VramGuard, on => state.VramGuard = on);
            BindOption("WarmCallbacks", state.WarmCallbacks, on => state.WarmCallbacks = on);
            BindOption("QuickVariants", state.QuickVariants, on => state.QuickVariants = on);
            BindOption("GlassGuard", state.GlassGuard, on => state.GlassGuard = on);
            BindOption("FastStream", state.FastStream, on => state.FastStream = on);
            BindOption("LoadAhead", state.LoadAhead, on => state.LoadAhead = on);
            BindOption("SteadyLights", state.SteadyLights, on => state.SteadyLights = on);
            BindOption("TreeHandoff", state.TreeHandoff, on => state.TreeHandoff = on);
            BindOption("FoliageDepth", state.FoliageDepth, on => state.FoliageDepth = on);
            BindOption("RainMotion", state.RainMotion, on => state.RainMotion = on);
            BindOption("HitchReport", state.HitchReport, on => state.HitchReport = on);
            BindOption("RayBins", state.RayBins, on => state.RayBins = on);
            BindOption("RoadHf1", state.RoadHf1, on => state.RoadHf1 = on);
            BindOption("ThinHeadstart", state.ThinHeadstart, on => state.ThinHeadstart = on);
            BindOption("Traffic", state.Traffic, on => state.Traffic = on);
            BindOption("Police", state.Police, on => state.Police = on);
            Bind("UseFastGameplay", () => { state.Engine = ""; ReflectEngine(); Changed(); });
            Bind("PickEngine", () => Pick(true));
            Bind("PickGame", () => Pick(false));
            Bind("Fast", () => Apply(Profile.Fast(false, device)));
            Bind("Ps5Pro", () => {
                Apply(Profile.Ps5Pro());
                Status("PS5 Pro graphics selected. Play applies the lighting and shadow overrides on a Series X base.");
            });
            Bind("Double", () => Apply(Profile.Fast(true, device)));
            Bind("Suggested", () => Apply(Profile.Suggested(device)));
            for (int i = 0; i < 6; i++) {
                int choice = i;
                Bind("City" + i, () => {
                    if (!state.Automatic) throw new InvalidOperationException("Choose Use Fast on the Play page for the city profiles.");
                    var p = Profile.City(choice, device);
                    p.CheckReflections(true, device);
                    Apply(p);
                    Status("City profile selected. Beer RR and Neural Rendering are off. Play saves the picture settings.");
                });
            }
            Bind("Export", Export);
            Bind("Import", Import);
            Bind("Backup", () => Transfer(false));
            Bind("Restore", () => Transfer(true));
            Bind("Validate", () => {
                state.CheckGame();
                state.CheckFeatures(device);
                if (state.Automatic && !Bootstrap.Installed(state)) {
                    Status("Game files found. Play will set up Seaglass Fast.");
                    return;
                }
                if (state.Automatic) state.Engine = state.Managed;
                state.Plan(false);
                Status("Files found. The renderer checks hardware at startup.");
            });
            Bind("Save", () => { RequireStopped(); state.Save(); Status("Profile saved on this PC."); });
            Bind("Launch", () => Start(false));
            Bind("Prepare", () => Start(true));
            Bind("OpenFolder", () => { Directory.CreateDirectory(state.Root); Process.Start("explorer.exe", "\"" + state.Root + "\""); });
            Status(warning ?? (existing ? "Saved profile loaded." : "Native 1440p selected. Beer RR, Neural Rendering and frame generation are off."),warning != null);
        }
        internal T Find<T>(string name) where T : FrameworkElement { return (T)View.FindName(name); }
        static Brush Ink(string color) { return (Brush)new BrushConverter().ConvertFromString(color); }
        void BindOption(string name, bool enabled, Action<bool> update)
        {
            var option = Find<CheckBox>(name);
            option.IsChecked = enabled;
            option.Click += (s,e) => { update(option.IsChecked == true); Changed(); };
        }
        void Bind(string name, Action action)
        {
            Find<Button>(name).Click += (s,e) => {
                if (working) return;
                try { action(); }
                catch (Exception ex) { Status(ex.GetBaseException().Message, true); }
            };
        }
        void Status(string message, bool error = false)
        {
            var line = Find<TextBlock>("Status");
            line.Text = message;
            line.Foreground = Ink(error ? "#AC3A17" : "#255D58");
        }
        internal void Page(string name)
        {
            foreach (string key in new[]{"Play","Graphics","Gameplay","Saves"}) {
                bool active = name == key;
                Find<StackPanel>(key + "Page").Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                var tab = Find<Button>(key + "Tab");
                tab.Background = Ink(active ? "#234C5B" : "Transparent");
                tab.Foreground = Ink(active ? "#8FF2D7" : "#D8E9EF");
            }
            Find<TextBlock>("Heading").Text = name == "Saves" ? "Saved games" : name;
            Find<ScrollViewer>("Viewport").ScrollToTop();
        }
        static string Label(string item)
        {
            switch (item) {
                case "beer rr": return "Beer RR (experimental)";
                case "ps5-pro": return "PS5 Pro";
                case "series-s": return "Series S";
                case "series-x": return "Series X";
                case "dlss": case "fsr": case "rcas": case "nis": case "cas": return item.ToUpperInvariant();
                case "xess": return "XeSS";
                case "workers": return "Fixed workers";
                case "adaptive": return "Adaptive (experimental)";
                case "2x": case "3x": case "4x": return item.Replace("x","\u00D7");
                default: return Char.ToUpperInvariant(item[0]) + item.Substring(1);
            }
        }
        void BuildEditor()
        {
            var editor = Find<StackPanel>("Editor");
            StackPanel card = null;
            var groups = new Dictionary<string, string> {
                {"resolution", "Display"}, {"upscaler", "Image reconstruction"},
                {"frame_generation","Motion and latency"}, {"rain_fix","World and camera"},
                {"workers","Renderer"}, {"frame_warp","Experimental NVIDIA features"}
            };
            foreach (var f in Profile.Fields) {
                ComboBox box;
                if (f.Key == "console") box = Find<ComboBox>("ConsoleChoice");
                else {
                    if (groups.ContainsKey(f.Key)) {
                        card = new StackPanel();
                        editor.Children.Add(new Border { Style = (Style)View.Resources["Card"], Child = card });
                        card.Children.Add(new TextBlock { Text=groups[f.Key], FontSize=18, FontWeight=FontWeights.SemiBold });
                        string help = f.Key == "workers" ? "Use F10 to adjust smooth frame pacing. The 40 / 60 FPS fallback runs only when native pacing is off."
                            : f.Key == "frame_warp" ? "Frame Warp needs a custom renderer. Neural Rendering needs compatible hardware and a locally supplied nvngx_dlssnr.dll. Both are off by default." : null;
                        if (help != null) card.Children.Add(new TextBlock { Text=help, Style=(Style)View.Resources["Body"], Margin=new Thickness(0,5,0,2) });
                    }
                    var row = new DockPanel { Margin = new Thickness(0,12,0,0) };
                    box = new ComboBox { Width = 214 };
                    System.Windows.Automation.AutomationProperties.SetName(box, f.Caption);
                    DockPanel.SetDock(box, Dock.Right);
                    row.Children.Add(box);
                    row.Children.Add(new TextBlock { Text=f.Caption, VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(0,0,6,0) });
                    card.Children.Add(row);
                    if (f.Key == "ray_reconstruction") {
                        card.Children.Add(new TextBlock {
                            Text="Beer RR sends raw reflections to DLSS to reduce noise on chrome and wet surfaces. Requires Seaglass Fast and an NVIDIA RTX GPU. May use more VRAM and lower FPS. Restart to switch.",
                            Style=(Style)View.Resources["Body"], Margin=new Thickness(0,7,0,2)
                        });
                    }
                }
                editors.Add(f.Key, box);
                foreach (string choice in f.Choices) box.Items.Add(f.Key == "ray_reconstruction" && choice == "on" ? "Standard" : Label(choice));
                box.SelectionChanged += (sender,args) => {
                    if (loading || box.SelectedIndex < 0) return;
                    state.Options[f.Key] = f.Choices[box.SelectedIndex];
                    Changed();
                };
            }
        }
        internal void Apply(Profile profile)
        {
            state.SelectPreset(profile);
            DisplayProfile();
        }
        void DisplayProfile()
        {
            loading = true;
            foreach (var f in Profile.Fields) editors[f.Key].SelectedIndex = Array.IndexOf(f.Choices, state.Options[f.Key]);
            loading = false;
            Changed();
        }
        void ShowGameplay()
        {
            bool managed = state.Automatic;
            Find<CheckBox>("Traffic").IsEnabled = Find<CheckBox>("Police").IsEnabled = managed;
            Find<Button>("UseFastGameplay").Visibility = managed ? Visibility.Collapsed : Visibility.Visible;
            Find<TextBlock>("GameplaySummary").Text = !managed ? "Custom renderer selected" :
                !state.FreeRoam ? "Both options are off" :
                state.Traffic && state.Police ? "Next launch · Traffic and police" :
                state.Traffic ? "Next launch · Traffic only" : "Next launch · Police only";
            Find<TextBlock>("GameplayHelp").Text = !managed ?
                "These options only run with Seaglass Fast. Switch back to Fast to use them." :
                "Both pause during detected missions or wanted activity. The first launch with either option on downloads the VISE script runtime for game build 1.0.2.1. With both off, the standard renderer runs without it.";
        }
        void Changed()
        {
            ShowGameplay();
            var p = state.Options;
            string cap = p["frame_rate"] == "uncapped" ? "Uncapped" : p["frame_rate"] + " FPS cap";
            string scale = p["upscaler"] == "off" ? "Default scaling" : Label(p["upscaler"]) + " " + Label(p["upscaler_mode"]);
            Find<TextBlock>("Summary").Text = String.Join("    \u00B7    ", Label(p["console"]), p["resolution"], cap, scale, "FG " + Label(p["frame_generation"]));
            Status("Unsaved changes. Play saves this profile.");
        }
        void ShowPath(string name, string path)
        {
            var box = Find<TextBox>(name);
            box.Text = path.Length > 0 ? path : "Select an executable";
            box.ToolTip = path;
            box.CaretIndex = box.Text.Length;
            box.ScrollToEnd();
        }
        void ReflectEngine()
        {
            Find<StackPanel>("CityProfiles").IsEnabled = state.Automatic && (device.Rtx || device.Name == "Unknown GPU");
            Find<Button>("Ps5Pro").IsEnabled = state.Automatic && (device.Rtx || device.Name == "Unknown GPU");
            Find<CheckBox>("GlassGuard").IsEnabled = device.Rtx50 || device.Name == "Unknown GPU";
            Find<CheckBox>("TunedShaders").IsEnabled = device.Rtx50;
            Find<CheckBox>("SunShadows").IsEnabled = state.SunSupported;
            Find<CheckBox>("SteadyShadows").IsEnabled = state.SunSupported;
            Find<CheckBox>("RayBins").IsEnabled = state.SunSupported;
            Find<StackPanel>("FastOptions").IsEnabled = state.Automatic;
            Find<Expander>("Extras93").IsEnabled = state.Automatic;
            if (state.Automatic) {
                var box = Find<TextBox>("EnginePath");
                box.Text = Bootstrap.Installed(state) ? "Seaglass Fast  /  Installed" : "Seaglass Fast  /  Automatic setup";
                box.ToolTip = state.Managed;
            } else ShowPath("EnginePath", state.Engine);
        }
        void Folder()
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog()) {
                dlg.Description = "Select the folder containing the game executable and data files.";
                dlg.ShowNewFolderButton = false;
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                state.Game = state.GameIn(dlg.SelectedPath);
                ShowPath("GamePath",state.Game);
                Changed();
                state.CheckGame();
                Status("Game folder selected. Press Play when ready.");
            }
        }
        void Pick(bool engine)
        {
            var dlg = new OpenFileDialog { Filter="Windows executable|*.exe", Title=engine ? "Choose a trusted renderer" : "Choose the game executable" };
            if (dlg.ShowDialog(View) != true) return;
            if (engine) {
                state.Engine = dlg.FileName;
                ReflectEngine();
            } else {
                state.Game = dlg.FileName;
                ShowPath("GamePath", state.Game);
            }
            Changed();
        }
        void Export()
        {
            var dlg = new SaveFileDialog { Filter="Seaglass profile|*.sgprofile", FileName="Seaglass.sgprofile", DefaultExt=".sgprofile" };
            if (dlg.ShowDialog(View) != true) return;
            state.Options.Check();
            Session.Write(dlg.FileName, state.Options.Serialize());
            Status("Settings exported without local paths or saves.");
        }
        void Import()
        {
            var dlg = new OpenFileDialog { Filter="Seaglass profile|*.sgprofile" };
            if (dlg.ShowDialog(View) == true) {
                var next = Profile.Read(dlg.FileName);
                next.Check();
                Apply(next);
            }
        }
        static void RequireStopped()
        {
            foreach (var name in new[] { "vodka", "larp", "game_scarlett_master" }) {
                var processes = Process.GetProcessesByName(name);
                foreach (var process in processes) process.Dispose();
                if (processes.Length != 0) throw new InvalidOperationException("Save and close the running game first.");
            }
        }
        void Transfer(bool restore)
        {
            RequireStopped();
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog()) {
                dlg.Description = restore ? "Pick a trusted saves folder or a Seaglass backup." : "Choose a destination outside the saves folder.";
                dlg.ShowNewFolderButton = !restore;
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                if (restore && MessageBox.Show(View,"Import this folder into your local profile? Existing saves will be kept in a separate folder.\n\n" + dlg.SelectedPath,
                    "Import saved games",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No) != MessageBoxResult.Yes) return;
                RequireStopped();
                string result = restore ? Saves.Restore(dlg.SelectedPath,state.SavesPath) : Saves.Backup(state.SavesPath,dlg.SelectedPath);
                Status(restore ? "Saves imported." : "Backup complete.");
                if (result != null) MessageBox.Show(View,result,restore ? "Previous saves" : "New backup");
            }
        }
        void Busy(bool on)
        {
            working = on;
            foreach (var key in new[]{"Panels","ConsoleChoice","Save","Launch"}) Find<FrameworkElement>(key).IsEnabled = !on;
        }
        void Start(bool prepare)
        {
            RequireStopped();
            state.CheckGame();
            state.CheckFeatures(device);
            bool auto = state.Automatic;
            if (auto) state.Engine = state.Managed;
            bool install = auto && !Bootstrap.Installed(state);
            if (!install) state.Plan(false);
            bool warm = Bootstrap.NeedsPreparation(state, device, prepare, install);
            string caption = prepare ? "Prepare shaders" : install ? "Set up and play" : "Play";
            string detail = install ?
                "Build Seaglass Fast on this computer?\n\nSetup will download pinned VODKA 0.9.1 source from git.gtahub.st, apply the included changes, compile it and fetch runtime files from their publishers. This requires internet and several GB of space. You will be asked before installing missing Microsoft or Rust tools.\n\n" :
                "Run this trusted renderer and its installed components?\n\n" + state.Engine + "\n\n";
            if (!prepare && state.FreeRoam) {
                string features = state.Traffic && state.Police ? "Calmer traffic and police grace period" :
                    state.Traffic ? "Calmer traffic" : "Police grace period";
                detail += features + " will run in single-player free roam. If needed, Seaglass will download and verify VISE 0.9.8 from GitHub in a separate folder. Game build 1.0.2.1 is required.\n\n";
            }
            if (state.PreloadAll) {
                if (warm) detail += "Run full shader and pipeline preparation before launch. The first pass can take several minutes.\n\n";
                if (!prepare) detail += "Load recorded pipelines during startup. This uses more RAM and can take longer. New scenes may still need additional pipelines.\n\n";
            }
            if (warm) detail += prepare ? "Stop after preparation without starting the game.\n\n" : "After shader preparation, the game will start automatically.\n\n";
            if (MessageBox.Show(View,detail + "Game\n" + state.Game,caption,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No) != MessageBoxResult.Yes) return;
            RequireStopped();
            state.Save();
            if (install) {
                Run(Bootstrap.Setup(state),"Setting up Fast. Follow the setup window.",() => {
                    if (!Bootstrap.Installed(state)) throw new IOException("Setup did not finish. Check the build tools and retry.");
                    ReflectEngine();
                    Ready(true,prepare);
                });
            } else Ready(warm,prepare);
        }
        void Ready(bool warm, bool only)
        {
            RequireStopped();
            var play = state.Plan(false);
            if (warm) {
                string message = state.PreloadAll ? "Full preload — scanning game files…" : "Preparing shaders. The first run may take a while.";
                Run(state.Plan(true),message,() => {
                    Bootstrap.RecordPreparation(state,device);
                    if (only) Status("Preparation finished.");
                    else Play(play);
                },state.PreloadAll);
            } else Play(play);
        }
        async void Play(ProcessStartInfo play)
        {
            try { RequireStopped(); } catch (Exception ex) { Status(ex.Message,true); return; }
            if (state.FreeRoam) {
                Busy(true);
                Status("Checking the optional free roam runtime…");
                try {
                    await Task.Run(() => Gameplay.Configure(state,play));
                    RequireStopped();
                } catch (Exception ex) {
                    Busy(false);
                    Status(ex.GetBaseException().Message + " Turn both Gameplay options off for a standard launch.",true);
                    return;
                }
            }
            Run(play,state.FreeRoam ? "Renderer running with free roam options." : "Renderer running.",
                () => {
                    state.RefreshPicture();
                    DisplayProfile();
                    Status("Renderer closed.");
                });
        }
        async void Run(ProcessStartInfo info, string status, Action done, bool full = false)
        {
            Busy(true);
            try {
                using (var process = new Process { StartInfo=info }) {
                    bool ready = false;
                    string error = null;
                    if (full) {
                        info.CreateNoWindow = info.RedirectStandardOutput = info.RedirectStandardError = true;
                        process.ErrorDataReceived += (s,e) => {
                            if (!String.IsNullOrWhiteSpace(e.Data)) error = e.Data.Substring(0, Math.Min(e.Data.Length, 180));
                        };
                    }
                    string sessionLog = null;
                    if (info.Arguments.StartsWith("run ",StringComparison.Ordinal) && info.EnvironmentVariables["SEAGLASS_HITCH_REPORT"] == "1") {
                        string dir = Path.Combine(state.Root, "sessions", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                        Directory.CreateDirectory(dir);
                        sessionLog = Path.Combine(dir, "renderer.log");
                        info.EnvironmentVariables["LARP_LOG_FILE"] = sessionLog;
                    }
                    if (!process.Start()) throw new IOException("Unable to start the selected program.");
                    Status(status);
                    if (full) {
                        process.BeginErrorReadLine();
                        // Drain the summary before recording success, even on a very fast cache hit.
                        string line;
                        while ((line = await process.StandardOutput.ReadLineAsync()) != null) {
                            if (line.StartsWith("PROGRESS ")) Status("Full preload — " + line.Substring(9) + " shaders checked");
                            else if (line.StartsWith("prepared ")) ready = Bootstrap.FullSummary(line);
                        }
                    }
                    await Task.Run((Action)process.WaitForExit);
                    if (sessionLog != null) {
                        bool saved = await Task.Run(() => FrameReport.Finish(state.Root,sessionLog));
                        if (!saved) Debug.WriteLine("No frame report produced.");
                    }
                    if (process.ExitCode != 0)
                        throw new IOException("Stopped with exit code " + process.ExitCode + ". " + (error ?? "Check the output and retry."));
                    if (full && !ready)
                        throw new IOException("No pipelines confirmed. Check the game folder and renderer, or turn off full preload and retry.");
                }
                Busy(false);
                done();
            } catch (Exception ex) {
                Busy(false);
                Status(ex.GetBaseException().Message,true);
            }
        }
    }
}
