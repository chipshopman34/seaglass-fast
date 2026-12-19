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
            Options = File.Exists(Preset) ? Profile.Read(Preset) : Profile.Suggested(gpu);
            string file = Path.Combine(Root, "paths.txt");
            if (!File.Exists(file) || new FileInfo(file).Length > 65536) return;
            var rows = File.ReadAllLines(file);
            if (rows.Length == 2) {
                Engine = rows[0];
                Game = rows[1];
                // Migrate only the previous managed target. Keep custom installations as selected.
                string previous = Path.Combine(Root, "Fast077-v1", "renderer", "vodka.exe");
                if (String.Equals(Engine, previous, StringComparison.OrdinalIgnoreCase)) Engine = "";
            }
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
            Write(Path.Combine(Root, "paths.txt"), Engine + "\n" + Game + "\n");
            Write(Preset, Options.Serialize());
        }
        internal void InstallSettings()
        {
            var old = File.Exists(Settings) ? File.ReadAllText(Settings) : "";
            string next = Options.Picture(old);
            if (old.Length > 0 && next != old) Write(Settings + ".previous", old);
            if (next != old) Write(Settings, next);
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
        internal string InstallerRoot { get { return Path.Combine(Root, "Fast081-v1"); } }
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
            string engine = LocalExe(Engine, "renderer"), title = LocalExe(Game, "game");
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
            if (p["ray_reconstruction"] == "on") Required(bin, @"dlss\nvngx_dlssd.dll");

            // Windows paths cannot contain a quote. Do not pass a final backslash before a quote.
            string folder = game.EndsWith("\\") ? game + "." : game;
            var start = new ProcessStartInfo {
                FileName = engine, WorkingDirectory = bin, UseShellExecute = false,
                Arguments = prepare ? "prepare-shaders \"" + folder + "\" --prepare-mode balanced"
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
            env["LARP_SUBRENDER_WORKERS"] = p["workers"];
            env["LARP_DEFER_LISTS"] = p["policy"] == "adaptive" ? "stride" : "1";
            env["SEAGLASS_SCHEDULER"] = "1";
            env["SEAGLASS_PACING"] = p["pacing"] == "on" ? "1" : "0";
            env["SEAGLASS_BIND_PLAN"] = p["bindings"] == "on" ? "1" : "0";
            if (p["weather_fix"] == "on") env["LARP_WEATHER_FIX"] = "1";
            env["LARP_LAZY_PIPELINES"] = "1";
            env["LARP_LAZY_DRAWN_REPLAY"] = "1";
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
