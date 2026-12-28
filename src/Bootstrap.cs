// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Seaglass
{
    internal static class Bootstrap
    {
        internal const string Version = "seaglass-fast-090-v1";
        internal static readonly string[] Parts = {
            "Setup.ps1", "Source.ps1", "Toolchain.ps1", "Assemble.ps1", "ApplyDelta.ps1", "Shadows.ps1", "seaglass.patch"
        };
        internal static readonly string[] Runtimes = {
            @"D3D12\D3D12Core.dll",
            @"dlss\nvngx_dlss.dll",
            @"dlss\nvngx_dlssd.dll",
            @"fsr\amd_fidelityfx_framegeneration_dx12.dll",
            @"fsr\amd_fidelityfx_loader_dx12.dll",
            @"fsr\amd_fidelityfx_upscaler_dx12.dll",
            @"SDL3.dll",
            @"streamline\nvngx_dlssg.dll",
            @"streamline\sl.common.dll",
            @"streamline\sl.dlss_g.dll",
            @"streamline\sl.interposer.dll",
            @"streamline\sl.pcl.dll",
            @"streamline\sl.reflex.dll",
            @"xess\libxell.dll",
            @"xess\libxess.dll",
            @"xess\libxess_fg.dll",
        };
        static string Hash(Stream stream)
        {
            using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(stream)).Replace("-","");
        }
        static string Stamp(Session state, Gpu gpu)
        {
            var input = Version + "\n" + gpu.Name + "\n" + gpu.DriverVersion + "\n" + state.Game + "\n" +
                File.GetLastWriteTimeUtc(state.Game).Ticks + "\n" + state.Engine + "\n" + File.GetLastWriteTimeUtc(state.Engine).Ticks + "\n" + state.VariantKey;
            using (var text = new MemoryStream(Encoding.UTF8.GetBytes(input))) return Hash(text);
        }
        // The original prepared.version always used the renderer's Series X default.
        // Full preparation covers balanced work too, but never the other way around.
        static string Marker(Session state, bool full)
        {
            string console = state.Options["console"] == "series-s" ? ".series-s" : "";
            // Preserve full vs balanced and raw vs standard markers. Stamp also covers the active shader pack.
            string raw = state.Options.BeerRR ? ".beer-rr" : "";
            return Path.Combine(state.Cache, "prepared" + console + raw + (full ? ".full" : "") + ".version");
        }
        internal static void RecordPreparation(Session state, Gpu gpu)
        {
            string stamp = Stamp(state, gpu);
            Session.Write(Marker(state, false), stamp);
            if (state.PreloadAll) Session.Write(Marker(state, true), stamp);
        }
        internal static bool FullSummary(string line)
        {
            // The renderer also returns success when it scanned an empty directory.
            return Regex.IsMatch(line, @"^prepared\s+[1-9]\d*/[1-9]\d* shaders \(\d+ cached, \d+ newly translated, [1-9]\d* pipelines, \d+ skipped\)\s*$");
        }
        internal static bool NeedsPreparation(Session state, Gpu gpu, bool manual, bool installing)
        {
            return manual || installing || ((state.Automatic || state.PreloadAll) && !Prepared(state, gpu));
        }
        internal static bool Prepared(Session state, Gpu gpu)
        {
            var mark = Marker(state, state.PreloadAll);
            var shaders = Path.Combine(state.Cache, "shaders");
            if (!File.Exists(mark) || File.ReadAllText(mark) != Stamp(state,gpu) || !Directory.Exists(shaders))
                return false;
            foreach (var bin in Directory.EnumerateDirectories(shaders)) {
                if (!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(bin), "^[0-9a-fA-F]{2}$") ||
                    (File.GetAttributes(bin) & FileAttributes.ReparsePoint) != 0) continue;
                foreach (var entry in new DirectoryInfo(bin).EnumerateFiles()) {
                    if (entry.Name.Length == 62 && entry.Name.All(Uri.IsHexDigit) &&
                        (entry.Attributes & FileAttributes.ReparsePoint) == 0 && entry.Length > 0) return true;
                }
            }
            return false;
        }
        internal static bool Installed(Session state)
        {
            string folder = Path.GetDirectoryName(state.Managed);
            string marker = Path.Combine(folder,"build.txt");
            if (!File.Exists(marker) || !File.Exists(state.Managed)) return false;
            foreach (var name in Runtimes) {
                var file = new FileInfo(Path.Combine(folder, name));
                if (!file.Exists || file.Length == 0) return false;
            }
            var lines = File.ReadAllLines(marker);
            if (lines.Length != 2 || lines[0] != Version) return false;
            using (var input = File.OpenRead(state.Managed))
                return String.Equals(Hash(input),lines[1],StringComparison.OrdinalIgnoreCase);
        }
        internal static ProcessStartInfo Setup(Session state)
        {
            string work = Path.Combine(state.InstallerRoot,"setup-" + Guid.NewGuid().ToString("N").Substring(0,12));
            if (Directory.Exists(work)) throw new IOException("Unexpected setup folder.");
            Directory.CreateDirectory(work);
            foreach (string part in Parts) {
                using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("Seaglass.Engine." + part))
                using (var output = new FileStream(Path.Combine(work,part),FileMode.CreateNew,FileAccess.Write)) {
                    if (input == null) throw new InvalidDataException("Missing setup resource. Rebuild the launcher.");
                    input.CopyTo(output);
                }
            }
            return new ProcessStartInfo {
                FileName=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
                WorkingDirectory=work,
                UseShellExecute=false,
                Arguments="-NoLogo -NoProfile -ExecutionPolicy RemoteSigned -File \"" + Path.Combine(work,"Setup.ps1") +
                          "\" -Root \"" + state.InstallerRoot + "\" -OfferInstall"
            };
        }
    }
}
