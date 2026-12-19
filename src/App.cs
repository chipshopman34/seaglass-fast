// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using Microsoft.Win32;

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
            bool existing = File.Exists(session.Preset);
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
            Apply(state.Options);
            Page("Play");
            foreach (var name in new[]{"Play","Graphics","Saves"}) Bind(name + "Tab", () => Page(name));
            Bind("PickFolder", Folder);
            Bind("Auto", () => { state.Engine = ""; ReflectEngine(); Changed(); });
            Bind("PickEngine", () => Pick(true));
            Bind("PickGame", () => Pick(false));
            Bind("Fast", () => Apply(Profile.Fast(false)));
            Bind("Double", () => Apply(Profile.Fast(true)));
            Bind("Suggested", () => Apply(Profile.Suggested(device)));
            Bind("Export", Export);
            Bind("Import", Import);
            Bind("Backup", () => Transfer(false));
            Bind("Restore", () => Transfer(true));
            Bind("Validate", () => {
                state.CheckGame();
                if (state.Automatic && !Bootstrap.Installed(state)) {
                    Status("Game files found. Play will set up Seaglass Fast.");
                    return;
                }
                if (state.Automatic) state.Engine = state.Managed;
                state.Plan(false);
                Status("Files found. The renderer checks hardware at startup.");
            });
            Bind("Save", () => { state.Options.Check(); state.Save(); Status("Profile saved on this PC."); });
            Bind("Launch", () => Start(false));
            Bind("Prepare", () => Start(true));
            Bind("OpenFolder", () => { Directory.CreateDirectory(state.Root); Process.Start("explorer.exe", "\"" + state.Root + "\""); });
            Status(warning ?? (existing ? "Saved profile loaded." : "GPU suggestion selected. Adjust it before saving."),warning != null);
        }
        internal T Find<T>(string name) where T : FrameworkElement { return (T)View.FindName(name); }
        static Brush Ink(string color) { return (Brush)new BrushConverter().ConvertFromString(color); }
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
            foreach (string key in new[]{"Play","Graphics","Saves"}) {
                bool active = name == key;
                Find<StackPanel>(key + "Page").Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                var tab = Find<Button>(key + "Tab");
                tab.Background = Ink(active ? "#234C5B" : "Transparent");
                tab.Foreground = Ink(active ? "#8FF2D7" : "#D8E9EF");
            }
            Find<TextBlock>("Heading").Text = name == "Play" ? "Play" : name == "Graphics" ? "Graphics" : "Saved games";
            Find<ScrollViewer>("Viewport").ScrollToTop();
        }
        static string Label(string item)
        {
            switch (item) {
                case "series-s": return "Series S";
                case "series-x": return "Series X";
                case "dlss": case "fsr": case "rcas": case "cas": return item.ToUpperInvariant();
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
                        string help = f.Key == "workers" ? "The renderer must support the requested timing controls. Fixed workers match the Fast presets."
                            : f.Key == "frame_warp" ? "Requires a compatible renderer, hardware and local NVIDIA components. Leave these off if unsure." : null;
                        if (help != null) card.Children.Add(new TextBlock { Text=help, Style=(Style)View.Resources["Body"], Margin=new Thickness(0,5,0,2) });
                    }
                    var row = new DockPanel { Margin = new Thickness(0,12,0,0) };
                    box = new ComboBox { Width = 214 };
                    System.Windows.Automation.AutomationProperties.SetName(box, f.Caption);
                    DockPanel.SetDock(box, Dock.Right);
                    row.Children.Add(box);
                    row.Children.Add(new TextBlock { Text=f.Caption, VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(0,0,6,0) });
                    card.Children.Add(row);
                }
                editors.Add(f.Key, box);
                foreach (string choice in f.Choices) box.Items.Add(Label(choice));
                box.SelectionChanged += (sender,args) => {
                    if (loading || box.SelectedIndex < 0) return;
                    state.Options[f.Key] = f.Choices[box.SelectedIndex];
                    Changed();
                };
            }
        }
        internal void Apply(Profile profile)
        {
            loading = true;
            state.Options = profile;
            foreach (var f in Profile.Fields) editors[f.Key].SelectedIndex = Array.IndexOf(f.Choices, profile[f.Key]);
            loading = false;
            Changed();
        }
        void Changed()
        {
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
            if (engine) state.Engine = dlg.FileName;
            else state.Game = dlg.FileName;
            ShowPath(engine ? "EnginePath":"GamePath", dlg.FileName);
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
        void Transfer(bool restore)
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog()) {
                dlg.Description = restore ? "Pick a trusted saves folder or a Seaglass backup." : "Choose a destination outside the saves folder.";
                dlg.ShowNewFolderButton = !restore;
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                if (restore && MessageBox.Show(View,"Import this folder into your local profile? Existing saves will be kept in a separate folder.\n\n" + dlg.SelectedPath,
                    "Import saved games",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No) != MessageBoxResult.Yes) return;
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
            state.CheckGame();
            state.Options.Check();
            bool auto = state.Automatic;
            if (auto && (state.Options["frame_warp"]=="on" || state.Options["neural_rendering"]=="on"))
                throw new InvalidOperationException("Experimental NVIDIA add-ons require a separately configured renderer. Disable them for automatic setup.");
            if (auto) state.Engine = state.Managed;
            bool install = auto && !Bootstrap.Installed(state);
            if (!install) state.Plan(false);
            bool warm = prepare || (auto && (install || !Bootstrap.Prepared(state,device)));
            string caption = prepare ? "Prepare shaders" : install ? "Set up and play" : "Play";
            string detail = install ?
                "Build Seaglass Fast on this computer?\n\nSetup will download pinned VODKA 0.8.1 source from GitHub, apply the included changes, compile it and fetch runtime files from their publishers. This requires internet and several GB of space. You will be asked before installing missing Microsoft or Rust tools.\n\n" :
                "Run this trusted renderer and its installed components?\n\n" + state.Engine + "\n\n";
            if (warm) detail += prepare ? "Prepare shaders, then stop.\n\n" : "After shader preparation, the game will start automatically.\n\n";
            if (MessageBox.Show(View,detail + "Game\n" + state.Game,caption,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No) != MessageBoxResult.Yes) return;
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
            var play = state.Plan(false);
            state.InstallSettings();
            if (warm) {
                Run(state.Plan(true),"Preparing shaders. The first run may take a while.",() => {
                    Bootstrap.RecordPreparation(state,device);
                    if (only) Status("Preparation finished.");
                    else Play(play);
                });
            } else Play(play);
        }
        void Play(ProcessStartInfo play)
        {
            Run(play,"Renderer running.",() => Status("Renderer closed."));
        }
        void Run(ProcessStartInfo info, string status, Action done)
        {
            var process = new Process { StartInfo=info, EnableRaisingEvents=true };
            process.Exited += (s,e) => View.Dispatcher.BeginInvoke(new Action(() => {
                int code = process.ExitCode;
                process.Dispose();
                Busy(false);
                if (code != 0) { Status("Stopped with exit code " + code + ". Check the output and retry.",true); return; }
                try { done(); } catch (Exception ex) { Status(ex.GetBaseException().Message,true); }
            }));
            Busy(true);
            try {
                if (!process.Start()) throw new IOException("Unable to start the selected program.");
                Status(status);
            } catch { process.Dispose(); Busy(false); throw; }
        }
    }
}
