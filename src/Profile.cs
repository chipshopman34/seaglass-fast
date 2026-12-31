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
            new Field("console", "Console profile", "series-x|series-s|ps5-pro"),
            new Field("resolution", "Resolution", "2560x1440|1920x1080|3840x2160|3440x1440|1280x720|2560x1600|1920x1200|5120x2160|5120x1440|3840x2400|3840x1600|3840x1080|2880x1920|2880x1800|2560x1080|2160x1440|1680x1050|1664x936|1600x1200|1600x900|1440x1080|1440x900|1280x960|1280x800"),
            new Field("frame_rate", "FPS limit", "60|20|30|40|50|120|144|240|uncapped"),
            new Field("display_mode", "Window", "borderless|windowed"),
            new Field("texture_detail", "Textures", "full|1 level down|2 levels down"),
            new Field("upscaler", "Upscaler", "dlss|fsr|xess|off"),
            new Field("upscaler_mode", "Render mode", "native|ultra quality|quality|balanced|performance|ultra performance"),
            new Field("upscaler_sharpener", "Sharpening filter", "rcas|cas|nis"),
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
            new Field("draw_scale", "Draw distance", "100%|20%|30%|40%|50%|60%|70%|80%|90%|125%|150%"),
            new Field("workers", "Render workers", "6|5|8"),
            new Field("policy", "Scheduling", "workers|adaptive"),
            new Field("pacing", "40 / 60 FPS pacing fallback", "on|off"),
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
        internal static bool UseEightWorkers(Gpu gpu, int logicalProcessors)
        {
            return gpu.Rtx50 && gpu.MemoryGiB >= 16 && logicalProcessors >= 16;
        }
        internal Profile(Gpu gpu = null)
        {
            foreach (var f in Fields) data[f.Key] = f.Choices[0];
            // Hardware suggestions apply only when creating a preset. Saved profiles own their worker count.
            if (gpu != null && UseEightWorkers(gpu, Environment.ProcessorCount)) data["workers"] = "8";
        }
        internal static Profile Fast(bool doubled, Gpu gpu = null)
        {
            var p = new Profile(gpu);
            p["frame_rate"] = doubled ? "144" : "120";
            if (doubled) p["frame_generation"] = "2x";
            return p;
        }
        // A new installation always starts at native resolution. Leave the
        // alternative GPU suggestion and saved profiles available separately.
        internal static Profile Native(Gpu gpu)
        {
            var p = Suggested(gpu);
            p["resolution"] = "2560x1440";
            p["upscaler_mode"] = "native";
            p["frame_generation"] = "off";
            p["ray_reconstruction"] = "off";
            p["neural_rendering"] = "off";
            return p;
        }

        // The Pro profile changes Classic's picture settings on a Series X base.
        // Only the launcher and portable profiles use the ps5-pro identifier.
        internal bool IsPs5Pro { get { return this["console"] == "ps5-pro"; } }
        internal string RendererConsole { get { return IsPs5Pro ? "series-x" : this["console"]; } }
        internal static Profile Ps5Pro()
        {
            var p = new Profile();
            p["console"] = "ps5-pro";
            p["resolution"] = "2560x1440";
            p["frame_rate"] = "uncapped";
            p["display_mode"] = "borderless";
            p["texture_detail"] = "full";
            p["upscaler"] = "dlss";
            p["upscaler_mode"] = "native";
            p["upscaler_sharpening"] = "off";
            p["frame_generation"] = "off";
            p["ray_reconstruction"] = "off";
            p["neural_rendering"] = "off";
            p["motion_blur"] = "on";
            p["depth_of_field"] = "on";
            p["heat_haze"] = "on";
            p["aim_vignette"] = "on";
            p["workers"] = "6";
            p["pacing"] = "off";
            return p;
        }

        // Only a deliberate preset selection writes these additional picture
        // keys. F10 owns them after the profile has been applied once.
        bool cityPicture;
        static readonly string[] CityNr = {
            "neural_rendering_passes = 1x", "neural_rendering_scale = 100%",
            "neural_rendering_preset = A", "neural_rendering_style = natural",
            "neural_rendering_strength = 80%", "neural_rendering_detail = 100%",
            "neural_rendering_local_tone = 0%", "neural_rendering_skin_detail = auto"
        };
        internal static Profile City(int choice, Gpu gpu = null)
        {
            if (choice < 0 || choice > 5) throw new ArgumentOutOfRangeException("choice");
            var p = Fast(false, gpu);
            p.cityPicture = true;
            // The six city choices control render scale, frame cap and generation.
            // Ray reconstruction and neural rendering require a separate selection.
            p["ray_reconstruction"] = "off";
            p["neural_rendering"] = "off";
            if (choice == 1 || choice >= 4) p["upscaler_mode"] = "ultra quality";
            if (choice >= 2) {
                p["frame_generation"] = "2x";
                p["frame_rate"] = choice == 2 || choice == 5 ? "30" : "uncapped";
            }
            return p;
        }
        internal static Profile Suggested(Gpu gpu)
        {
            var p = new Profile(gpu);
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
        // F10 writes settings.ini directly. Read recognized picture options
        // into the editor and launch plan without importing session flags.
        // Import a legacy output size only if no launcher profile owns it yet.
        // Return whether the title's own render scale explicitly differs from 1:1.
        internal bool ReadPicture(string contents, bool importResolution = false)
        {
            bool fractional = false;
            bool picture = true, raw = false, currentRawKey = false, sawRaw = false, sawRr = false;
            using (var input = new StringReader(contents)) {
                string line;
                while ((line = input.ReadLine()) != null) {
                    var name = line.Trim();
                    if (name.StartsWith("[")) {
                        picture = String.Equals(name, "[picture]", StringComparison.OrdinalIgnoreCase);
                        continue;
                    }
                    if (!picture) continue;
                    var pair = name.Split(';','#')[0].Split('=');
                    if (pair.Length != 2) continue;
                    var key = pair[0].Trim().ToLowerInvariant();
                    var value = pair[1].Trim().ToLowerInvariant();
                    if (key == "resolution" && !importResolution) continue;
                    if (key == "scaling_mode") {
                        fractional = value != "1/1" && value != "default" && value != "auto";
                        continue;
                    }
                    if (key == "raw_reflections" || key == "rr_raw") {
                        if (key == "raw_reflections") currentRawKey = true;
                        else if (currentRawKey) continue;
                        sawRaw = true;
                        raw = value == "on" || value == "1" || value == "true";
                        continue;
                    }
                    if (value == "default" || value == "auto") {
                        switch (key) {
                            case "upscaler": case "frame_generation": case "ray_reconstruction":
                            case "neural_rendering": case "frame_warp": case "reflex":
                                value = "off"; break;
                            case "upscaler_mode":
                                value = this["console"] == "series-s" ? "quality" : "performance"; break;
                        }
                    }
                    if (key == "ray_reconstruction" && value == "on") sawRr = true;
                    var field = Fields.FirstOrDefault(f => f.Key == key);
                    if (field != null && !Session.Contains(key) && field.Choices.Contains(value))
                        this[key] = value;
                }
            }
            if ((sawRaw || sawRr) && this["ray_reconstruction"] != "off")
                this["ray_reconstruction"] = raw ? "beer rr" : "on";
            return fractional;
        }
        internal bool BeerRR { get { return this["ray_reconstruction"] == "beer rr"; } }
        // Sync only the keys owned by a fresh preset or a launcher edit.
        // Preserve manual scale changes from F10 across ordinary saves.
        internal string SyncRendererKeys(string contents, bool seedNative1440, bool updateRaw,
                                         bool launcherResolution, bool seedPro)
        {
            bool picture = false, found = false;
            bool fullScale = seedNative1440 || (seedPro && this["upscaler_mode"] == "native");
            var result = new StringBuilder();
            using (var input = new StringReader(contents)) {
                string line;
                while ((line = input.ReadLine()) != null) {
                    var name = line.Trim();
                    if (name.StartsWith("[")) {
                        picture = String.Equals(name, "[picture]", StringComparison.OrdinalIgnoreCase);
                        result.AppendLine(line);
                        if (picture) {
                            if (found) throw new InvalidDataException("Multiple picture sections in settings.ini.");
                            found = true;
                            if (updateRaw) result.AppendLine("raw_reflections = " + (BeerRR ? "on" : "off"));
                            if (fullScale) result.AppendLine("scaling_mode = 1/1");
                            if (seedPro) result.AppendLine("frame_pacing = off");
                        }
                        continue;
                    }
                    if (picture) {
                        var key = name.Split('=')[0].Trim().ToLowerInvariant();
                        if (updateRaw && (key == "beer_rr" || key == "raw_reflections" || key == "rr_raw")) continue;
                        if (launcherResolution && key == "resolution") continue;
                        if (fullScale && key == "scaling_mode") continue;
                        if (seedPro && key == "frame_pacing") continue;
                    }
                    result.AppendLine(line);
                }
            }
            if (!found) throw new InvalidDataException("Missing picture section. Select a graphics preset first.");
            return result.ToString();
        }

        // A preset replaces the picture fields as a set. An ordinary edit
        // changes only the chosen fields, preserving other F10 selections.
        internal string Picture(string previous, Profile baseline = null)
        {
            // Rewrite the old rr_raw switch even on the first launch after upgrading.
            bool migrate = previous.IndexOf("rr_raw", StringComparison.OrdinalIgnoreCase) >= 0;
            var edits = Fields.Where(f => !Session.Contains(f.Key) &&
                (baseline == null || this[f.Key] != baseline[f.Key] || (migrate && f.Key == "ray_reconstruction"))).ToArray();
            var extras = new List<string>();
            if (cityPicture && baseline == null) {
                extras.Add("vignette = off");
                if (this["neural_rendering"] == "on") extras.AddRange(CityNr);
            }
            if (edits.Length == 0) return previous;
            var output = new StringBuilder();
            bool picture = true, found = false, panelScale = baseline != null;
            using (var input = new StringReader(previous)) {
                string line;
                while ((line = input.ReadLine()) != null) {
                    var name = line.Trim();
                    if (name.StartsWith("[")) {
                        if (found && picture && !panelScale) output.AppendLine("panel_scale = 75%");
                        picture = String.Equals(name, "[picture]", StringComparison.OrdinalIgnoreCase);
                        if (picture) {
                            if (found) throw new InvalidDataException("Duplicate picture section in local settings.");
                            found = true;
                            WriteSection(output, edits, extras);
                            continue;
                        }
                    }
                    if (picture) {
                        var key = name.Split('=')[0].Trim().ToLowerInvariant();
                        if (key == "panel_scale") panelScale = true;
                        if (extras.Any(row => row.Split('=')[0].Trim() == key)) continue;
                        if (edits.Any(f => f.Key == key || ((key == "raw_reflections" || key == "rr_raw") && f.Key == "ray_reconstruction"))) continue;
                    }
                    output.AppendLine(line);
                }
            }
            if (!found) WriteSection(output, edits, extras);
            // The compact F9 default is set once. Preserve all later in-game size edits.
            if ((!found || picture) && !panelScale) output.AppendLine("panel_scale = 75%");
            return output.ToString();
        }
        void WriteSection(StringBuilder output, IEnumerable<Field> edits, IEnumerable<string> extras)
        {
            output.AppendLine("[picture]");
            foreach (var row in extras) output.AppendLine(row);
            foreach (var field in edits) {
                if (field.Key == "ray_reconstruction") {
                    output.AppendLine("ray_reconstruction = " + (BeerRR ? "on" : this[field.Key]));
                    if (BeerRR) output.AppendLine("raw_reflections = on");
                } else output.AppendLine(field.Key + " = " + this[field.Key]);
            }
        }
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
