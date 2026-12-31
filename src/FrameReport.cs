// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Seaglass
{
    // Export only renderer counters. Never copy a line or an arbitrary value
    // from a game log. Keep the final update of each stutter burst.
    internal static class FrameReport
    {
        static readonly string[] Fields = (
            "group events worst_us baseline_us span_us gpu_wait_us frame_wait_us " +
            "present_us pace_wait_us prep_us residency_wait_us pso_wait_us pso_wait_events " +
            "compile_events copy_events pso_made pso_loaded pso_active pso_pending " +
            "heapfeed_us copies_us copies_bytes copyback_us copyback_bytes draws").Split(' ');
        static readonly Regex Number = new Regex(@"(?:^|\s)([a-z_]+)=(\d{1,20})(?=\s|$)", RegexOptions.CultureInvariant);
        static readonly Regex Ansi = new Regex(@"\x1B\[[0-9;]*m");
        static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
        static string Ms(ulong us) { return (us / 1000.0).ToString("0.0", Culture); }

        internal static bool Finish(string root, string source)
        {
            if (String.IsNullOrEmpty(source) || !File.Exists(source)) return false;
            try {
                var entries = new SortedDictionary<ulong,ulong[]>();
                var startup = new HashSet<ulong>();
                bool sawWorld = false;
                foreach (var raw in File.ReadLines(source)) {
                    if (raw.Length > 8192) continue;
                    if (raw.Contains("settings: world draw current=") &&
                        raw.Contains("larp_hle::settings")) sawWorld = true;
                    if (!raw.Contains("Seaglass hitch report")) continue;
                    var row = new ulong[Fields.Length];
                    foreach (Match m in Number.Matches(Ansi.Replace(raw,""))) {
                        int n = Array.IndexOf(Fields,m.Groups[1].Value);
                        if (n >= 0) UInt64.TryParse(m.Groups[2].Value,NumberStyles.None,Culture,out row[n]);
                    }
                    if (row[0] == 0 || row[1] == 0 || row[2] == 0) continue;
                    if (!entries.ContainsKey(row[0])) {
                        if (entries.Count >= 4096) continue;
                        if (!sawWorld) startup.Add(row[0]);
                    }
                    entries[row[0]] = row;
                }
                var text = new StringBuilder("Seaglass 0.9.9   /   Frame report\r\n");
                text.AppendLine("Frames of at least 32 ms are grouped into bursts. Timings can overlap.");
                text.AppendLine("These counters show work around a hitch. They cannot prove its cause.");
                if (entries.Count == 0) text.AppendLine("No reportable bursts were logged in this run.");
                else if (sawWorld) {
                    text.AppendFormat(Culture,"{0} started during startup. {1} started after the first world settings message.\r\n",
                        startup.Count, entries.Count - startup.Count);
                    text.AppendLine("Later bursts can include menus, loading screens and exit.");
                } else text.AppendLine("No world settings marker was logged. This report can include startup.");
                if (entries.Count == 4096) text.AppendLine("Showing the first 4096 bursts.");
                foreach (var pair in entries) {
                    var r = pair.Value;
                    text.AppendLine();
                    if (sawWorld) text.AppendLine(startup.Contains(pair.Key) ? "Startup" : "After world settings");
                    text.AppendFormat(Culture,"#{0}    {1} long frames    Worst {2} ms    Typical {3}\r\n",
                        r[0],r[1],Ms(r[2]),r[3]==0 ? "unavailable" : Ms(r[3])+" ms");
                    text.AppendFormat(Culture,"GPU wait {0} ms    Present {1} ms    Preparation {2} ms    Pipeline wait {3} ms\r\n",
                        Ms(r[5]),Ms(r[7]),Ms(r[9]),Ms(r[11]));
                    text.AppendFormat(Culture,"Pipeline builds {0}    Loads {1}    Pending {2}    Copied {3:0.00} MiB    Draws {4}\r\n",
                        r[15],r[16],r[18],r[21]/1048576.0,r[24]);
                }
                string body = text.ToString();
                Session.Write(Path.Combine(Path.GetDirectoryName(source),"Frame report.txt"),body);
                Session.Write(Path.Combine(root,"Last frame report.txt"),body);
                return true;
            } catch (IOException) { return false; }
              catch (UnauthorizedAccessException) { return false; }
        }
    }
}
