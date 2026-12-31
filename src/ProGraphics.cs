// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Seaglass
{
    // Standard PS5 Pro column vs Series X, EngineHook d20f72b5db71
    // (enginehook-settings/src/profiles_table.rs). The console stays Series X.
    // RT sun and local lighting are startup choices, never hot-switched.
    internal static class ProGraphics
    {
        const string Marker = "; Seaglass PS5 Pro overrides";
        const string Saved = "; Seaglass before PS5 Pro | ";
        static readonly string[] Picture = { "motion_blur_scale = 1.5" };
        static readonly string[] Advanced = {
            "directional_shadow_quality = low",
            "global_illumination_quality = high",
            "local_shadow_quality = low",
            "bvh_quality = ultra",
            "rt_directional_shadows = high",
            "rt_local_shadows = high",
            "rt_lod_light_shadows = on",
            "shadow_alpha_shadow_quality = high"
        };
        static readonly HashSet<string> Keys = MakeKeys();
        static HashSet<string> MakeKeys()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var group in new[] { Picture, Advanced })
                foreach (string pair in group) set.Add(Key(pair));
            return set;
        }
        static string Key(string line)
        {
            int pos = line.IndexOf('=');
            return pos < 1 ? "" : line.Substring(0, pos).Trim();
        }
        internal static string Apply(string ini, bool enabled)
        {
            // Retain pre-existing F10 overrides when switching out of the preset.
            // Only restore entries for these nine keys, never arbitrary comments.
            var result = new StringBuilder();
            bool picture = false, advanced = false;
            bool reapplying = ini.Contains(Marker) || ini.Contains(Saved);
            if (!enabled && !reapplying) return ini;
            using (var input = new StringReader(ini)) {
                string line;
                while ((line = input.ReadLine()) != null) {
                    if (line.Trim() == Marker) continue;
                    if (line.StartsWith(Saved, StringComparison.Ordinal)) {
                        string original = line.Substring(Saved.Length);
                        if (!enabled && Keys.Contains(Key(original))) result.AppendLine(original);
                        else result.AppendLine(line);
                        continue;
                    }
                    if (Keys.Contains(Key(line))) {
                        // Only the first application stashes pre-existing values.
                        if (enabled && !reapplying)
                            result.AppendLine(Saved + line);
                        continue;
                    }
                    result.AppendLine(line);
                    if (!enabled) continue;
                    string header = line.Trim();
                    if (!picture && header.Equals("[picture]", StringComparison.OrdinalIgnoreCase)) {
                        result.AppendLine(Marker);
                        foreach (var pair in Picture) result.AppendLine(pair);
                        picture = true;
                    }
                    if (!advanced && header.Equals("[untested]", StringComparison.OrdinalIgnoreCase)) {
                        foreach (var pair in Advanced) result.AppendLine(pair);
                        advanced = true;
                    }
                }
            }
            if (enabled && !picture) throw new InvalidDataException("PS5 Pro requires a picture section.");
            if (enabled && !advanced) {
                result.AppendLine("[untested]");
                foreach (var pair in Advanced) result.AppendLine(pair);
            }
            return result.ToString();
        }
    }
}
