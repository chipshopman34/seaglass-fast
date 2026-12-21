// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace Seaglass
{
    // One finite set of options for the editor, preset parser and runtime adapter.
    internal sealed class Field
    {
        internal readonly string Key, Caption;
        internal readonly string[] Choices;
        internal Field(string key, string caption, string choices)
        {
            Key = key;
            Caption = caption;
            Choices = choices.Split('|');
        }
    }

    internal sealed class Profile
    {
        internal static readonly Field[] Fields = {
            new Field("console", "Console profile", "series-x|series-s"),
            new Field("resolution", "Resolution", "2560x1440|1920x1080|3840x2160|3440x1440|1280x720|2560x1600|1920x1200"),
            new Field("frame_rate", "FPS limit", "60|30|40|50|120|144|240|uncapped"),
            new Field("display_mode", "Window", "borderless|windowed"),
            new Field("texture_detail", "Textures", "full|1 level down|2 levels down"),
            new Field("upscaler", "Upscaler", "dlss|fsr|xess|off"),
            new Field("upscaler_mode", "Render mode", "native|quality|balanced|performance|ultra performance"),
            new Field("upscaler_sharpener", "Sharpening filter", "rcas|cas"),
            new Field("upscaler_sharpening", "Sharpening", "0.4|off|0.1|0.2|0.3|0.5|0.6|0.7|0.8|0.9|1"),
            new Field("ray_reconstruction", "Ray reconstruction", "off|on|beer rr"),
            new Field("frame_generation", "Frame generation", "off|2x|3x|4x"),
            new Field("frame_generator", "Frame generator", "dlss|fsr|xess"),
            new Field("reflex", "NVIDIA Reflex", "off|on|boost"),
            new Field("rain_fix", "Rain fix", "on|off"),
            new Field("weather_fix", "Dynamic weather", "on|off"),
            new Field("motion_blur", "Motion blur", "off|on"),
            new Field("depth_of_field", "Depth of field", "off|on"),
            new Field("heat_haze", "Heat haze", "off|on"),
            new Field("aim_vignette", "Aim vignette", "off|on"),
            new Field("draw_scale", "Draw distance", "100%|50%|70%|80%|90%|125%|150%"),
            new Field("workers", "Render workers", "6|5|8"),
            new Field("policy", "Scheduling", "workers|adaptive"),
            new Field("pacing", "40 / 60 FPS pacing", "on|off"),
            new Field("bindings", "Binding plan", "on|off"),
            new Field("frame_warp", "Reflex 2 Frame Warp", "off|on"),
            new Field("neural_rendering", "Neural rendering", "off|on")
        };
        static readonly string[] Session = { "console","workers","policy","pacing","bindings","weather_fix" };
        readonly Dictionary<string,string> data = new Dictionary<string,string>();
        internal string this[string key]
        {
            get { return data[key]; }
            set {
                var field = Fields.FirstOrDefault(x => x.Key == key);
                if (field == null || !field.Choices.Contains(value))
                    throw new InvalidDataException("Unknown profile option or unsupported value for " + key + ".");
                data[key] = value;
            }
        }
        internal Profile()
        {
            foreach (var f in Fields) data[f.Key] = f.Choices[0];
        }
        internal static Profile Fast(bool doubled)
        {
            var p = new Profile();
            p["frame_rate"] = doubled ? "144" : "120";
            if (doubled) p["frame_generation"] = "2x";
            return p;
        }
        internal static Profile Suggested(Gpu gpu)
        {
            var p = new Profile();
            p["console"] = gpu.SuggestedConsole;
            bool small = p["console"] == "series-s";
            if (small) p["resolution"] = "1920x1080";
            if (gpu.Integrated || gpu.MemoryGiB < 7) p["texture_detail"] = "2 levels down";
            bool fast = !small && gpu.Rtx && gpu.MemoryGiB >= 16;
            p["frame_rate"] = small ? "30" : fast ? "60" : "40";
            p["upscaler"] = gpu.Rtx ? "dlss" : gpu.MemoryGiB == 0 ? "off" : "fsr";
            p["frame_generator"] = gpu.Rtx ? "dlss" : "fsr";
            p["upscaler_mode"] = fast ? "native" : "quality";
            return p;
        }
        internal string Serialize()
        {
            return String.Join("\n", Fields.Select(f => f.Key + "=" + this[f.Key])) + "\n";
        }
        internal static Profile Parse(string text)
        {
            var result = new Profile();
            var seen = new HashSet<string>();
            foreach (var row in text.Split('\n')) {
                var line = row.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int cut = line.IndexOf('=');
                if (cut <= 0 || !seen.Add(line.Substring(0,cut)))
                    throw new InvalidDataException("Invalid or repeated profile entry.");
                result[line.Substring(0,cut)] = line.Substring(cut+1);
            }
            if (seen.Count != Fields.Length) throw new InvalidDataException("Incomplete profile.");
            return result;
        }
        internal static Profile Read(string file)
        {
            if (new FileInfo(file).Length > 16384) throw new InvalidDataException("Profile is too large.");
            return Parse(File.ReadAllText(file));
        }
        // Keep runtime-specific options and non-picture sections, including controls.
        internal string Picture(string previous)
        {
            var output = new StringBuilder();
            bool picture = false, found = false, panelScale = false;
            using (var input = new StringReader(previous)) {
                string line;
                while ((line = input.ReadLine()) != null) {
                    var name = line.Trim();
                    if (name.StartsWith("[")) {
                        if (picture && !panelScale) output.AppendLine("panel_scale = 75%");
                        picture = String.Equals(name, "[picture]", StringComparison.OrdinalIgnoreCase);
                        if (picture) {
                            if (found) throw new InvalidDataException("Duplicate picture section in local settings.");
                            found = true;
                            WriteSection(output);
                            continue;
                        }
                    }
                    if (picture) {
                        var key = name.Split('=')[0].Trim().ToLowerInvariant();
                        if (key == "panel_scale") panelScale = true;
                        if (key == "rr_raw" || (data.ContainsKey(key) && !Session.Contains(key))) continue;
                    }
                    output.AppendLine(line);
                }
            }
            if (!found) WriteSection(output);
            // The compact F9 default is set once. Preserve all later in-game size edits.
            if ((!found || picture) && !panelScale) output.AppendLine("panel_scale = 75%");
            return output.ToString();
        }
        void WriteSection(StringBuilder output)
        {
            output.AppendLine("[picture]");
            foreach (var field in Fields.Where(f => !Session.Contains(f.Key))) {
                if (field.Key == "ray_reconstruction") {
                    output.AppendLine("ray_reconstruction = " + (BeerRR ? "on" : this[field.Key]));
                    if (BeerRR) output.AppendLine("rr_raw = on");
                } else output.AppendLine(field.Key + " = " + this[field.Key]);
            }
        }
        internal bool BeerRR { get { return this["ray_reconstruction"] == "beer rr"; } }
        internal void CheckReflections(bool managed, Gpu gpu)
        {
            if (!BeerRR) return;
            if (!managed) throw new InvalidOperationException("Select Use Fast for Beer RR, or choose Standard or Off under Ray reconstruction.");
            if (!gpu.Rtx && gpu.Name != "Unknown GPU")
                throw new InvalidOperationException("Beer RR needs an NVIDIA RTX GPU. Select Off under Ray reconstruction.");
        }
        internal void Check()
        {
            bool gen = this["frame_generation"] != "off";
            if (BeerRR && this["upscaler"] != "dlss")
                throw new InvalidOperationException("Choose DLSS under Upscaler to use Beer RR. Native render mode is supported.");
            if (this["upscaler"] == "off" && gen)
                throw new InvalidOperationException("Choose a supported upscaler for frame generation.");
            if (this["upscaler"] != "dlss" && new[]{"neural_rendering","frame_warp","ray_reconstruction"}.Any(k => this[k] == "on"))
                throw new InvalidOperationException("Select DLSS for the enabled NVIDIA effects.");
            if (this["frame_generator"] == "fsr" && gen && this["frame_generation"] != "2x")
                throw new InvalidOperationException("This FSR profile supports 2x frame generation.");
        }
    }
}
