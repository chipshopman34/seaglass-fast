// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Seaglass
{
    // Only the optional, managed single-player process runs in this directory.
    // The launcher, base renderer, game and externally selected renderers stay separate.
    internal static class Gameplay
    {
        const string Bundle = "VISE-Runner-Bundle-0.9.8-windows-x64";
        const string Address = "https://github.com/letilav0/VISE/releases/download/v0.9.8/" + Bundle + ".zip";
        const string Digest = "5D1E76C053630D163497635390DA769F77DCA5F99097079C472ED06BF4919F35";
        const int BundleBytes = 17525573;
        const string Config = "[vise]\nenable_overlay = false\ntick_hz = 60\ngame_tick = frame\n" +
            "log_level = info\nupdate_reminder = false\nenable_plugin_watch = false\nenable_luau_watch = false\n\n[luau]\nmax_scripts = 1\n";
        static readonly string[] LocalRuntime = { "vodka.exe", "SDL3.dll", @"D3D12\D3D12Core.dll" };
        // This is the entire selection. Leave menus, examples and input plugins out.
        static readonly Dictionary<string,string> Pinned = new Dictionary<string,string> {
            { @"xinput1_4.dll", "08359304FA3D924B9D0A73D32F9C16EBE27B3843F3F2A52A190901F6AC3A843E" },
            { @"vise_core.dll", "8E641290AEBF516E4E10D52FA46BA48D5A5FDF8C528E8936376D9A52ED12A1E4" },
            { @"plugins\vise-luau.asi", "9A99DCE42F886C6FB7E3842204451F122B95C4AD51B86A01FE05D773CAFA9466" },
            { @"profiles\1.0.2.1.json", "4716AFF968E8541F5920D983673C901961A6A1DB96353110E928FF70D6BDFA22" },
            { @"profiles\natives.1.0.2.1.json", "2AE5631F14F1C71BA3309EC6371226841128AF288C10C6068C3819B2E24E15FD" },
            { @"licenses\VISE.txt", "F2ABFC0F7F7168FFC35149304D20099C85CBE78C48BD64DD51B91775611E0C15" },
            { @"licenses\Luau.txt", "C7C6F287CC2594EEC205AAC1A5561D2A9D12C375483AFF6B32F379DA99544F84" },
        };
        static string Hash(Stream stream)
        {
            using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(stream)).Replace("-","");
        }
        static string HashFile(string file)
        {
            using (var input = File.OpenRead(file)) return Hash(input);
        }
        static bool Matches(string path, string digest)
        {
            return File.Exists(path) && HashFile(path) == digest;
        }
        internal static string Script(bool traffic, bool police)
        {
            if (!traffic && !police) return "";
            using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("Seaglass.FreeRoam.luau")) {
                if (input == null) throw new InvalidDataException("The free roam script is missing. Rebuild the launcher.");
                using (var reader = new StreamReader(input,Encoding.UTF8)) {
                    var script = reader.ReadToEnd();
                    if (traffic) script = script.Replace("local TRAFFIC_ENABLED = false","local TRAFFIC_ENABLED = true");
                    if (police) script = script.Replace("local POLICE_ENABLED = false","local POLICE_ENABLED = true");
                    return script;
                }
            }
        }
        static byte[] Download()
        {
            // Older .NET Framework hosts can default to TLS 1.0.
            if (ServicePointManager.SecurityProtocol != 0 &&
                (ServicePointManager.SecurityProtocol & SecurityProtocolType.Tls12) == 0)
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var uri = new Uri(Address);
            for (int attempt=0; attempt<4; attempt++) {
                if (uri.Scheme != "https" || !uri.IsDefaultPort || uri.UserInfo.Length != 0 ||
                    !(uri.Host == "github.com" || uri.Host.EndsWith(".githubusercontent.com",StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("Unexpected script runtime download location.");
                var request = (HttpWebRequest)WebRequest.Create(uri);
                request.UserAgent = "Seaglass-Fast/0.8.8.1";
                request.AllowAutoRedirect = false;
                request.Timeout = request.ReadWriteTimeout = 60000;
                using (var response = (HttpWebResponse)request.GetResponse()) {
                    int status = (int)response.StatusCode;
                    if (status >= 300 && status < 400 && response.Headers["Location"] != null) {
                        uri = new Uri(uri, response.Headers["Location"]);
                        continue;
                    }
                    if (status != 200 || response.ContentLength > BundleBytes)
                        throw new IOException("Unexpected script runtime response.");
                    using (var reader = new BinaryReader(response.GetResponseStream()))
                        return reader.ReadBytes(BundleBytes+1);
                }
            }
            throw new IOException("Too many redirects while downloading the script runtime.");
        }
        static void Plain(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("The free roam runtime requires a regular local path. Check " + path);
        }
        static void Folder(string path)
        {
            Directory.CreateDirectory(path);
            Plain(path);
        }
        static void ValidateFolder(string root)
        {
            var allowed = new HashSet<string>(Pinned.Keys, StringComparer.OrdinalIgnoreCase);
            allowed.UnionWith(LocalRuntime);
            allowed.UnionWith(new[] { "vise.ini", "vise.log", @"scripts\FreeRoam.luau" });
            foreach (var dir in new[] { "", "D3D12", "profiles", "plugins", "scripts", "licenses" }) {
                string path = Path.Combine(root,dir);
                Folder(path);
                foreach (var file in Directory.EnumerateFileSystemEntries(path)) {
                    Plain(file);
                    if (Directory.Exists(file)) {
                        if (dir == "plugins" || dir == "scripts")
                            throw new IOException("Additional gameplay folders are not supported. Check " + file);
                        continue;
                    }
                    string name = Path.Combine(dir, Path.GetFileName(file));
                    if (!allowed.Contains(name) && (dir == "plugins" || dir == "profiles" || dir == "scripts" ||
                        new[] { ".dll", ".asi", ".exe", ".luau", ".lua" }.Contains(Path.GetExtension(file),StringComparer.OrdinalIgnoreCase)))
                        throw new IOException("Unexpected file in the managed gameplay folder. Check " + file);
                }
            }
        }
        static void InstallFile(string path, Stream data, string digest)
        {
            if (Matches(path,digest)) return;
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".part";
            try {
                using (var target = new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    data.CopyTo(target);
                if (HashFile(temp) != digest) throw new InvalidDataException("File verification failed for " + Path.GetFileName(path));
                if (File.Exists(path)) File.Replace(temp,path,null);
                else File.Move(temp,path);
            } finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        static void InstallBundle(string root, byte[] bytes)
        {
            if (bytes == null || bytes.Length != BundleBytes) throw new InvalidDataException("Incomplete script runtime download.");
            using (var stream = new MemoryStream(bytes,false)) {
                if (Hash(stream) != Digest) throw new InvalidDataException("The script runtime checksum is incorrect.");
                stream.Position = 0;
                using (var zip = new ZipArchive(stream,ZipArchiveMode.Read)) {
                    foreach (var item in Pinned) {
                        var entry = zip.GetEntry(Bundle + "/" + item.Key.Replace('\\','/'));
                        if (entry == null || entry.Length < 1 || entry.Length > 8*1024*1024)
                            throw new InvalidDataException("Missing runtime component " + item.Key);
                        using (var input = entry.Open()) InstallFile(Path.Combine(root,item.Key),input,item.Value);
                    }
                }
            }
        }
        static void WriteText(string path, string text)
        {
            if (!File.Exists(path) || File.ReadAllText(path) != text) Session.Write(path,text);
        }

        // The base launch plan already points at the verified shaders, graphics
        // libraries, cache and saves. Change only the gameplay process location.
        internal static void Configure(Session state, ProcessStartInfo plan, Func<byte[]> fetch = null)
        {
            if (!state.FreeRoam) return;
            if (!String.Equals(plan.FileName,state.Managed,StringComparison.OrdinalIgnoreCase) ||
                !plan.Arguments.StartsWith("run \"",StringComparison.Ordinal) ||
                !Bootstrap.Installed(state))
                throw new InvalidOperationException("Free roam options need the managed Seaglass Fast renderer.");
            Plain(state.Root);
            Plain(state.InstallerRoot);
            string bin = Path.GetDirectoryName(state.Managed);
            Plain(bin);
            Plain(Path.Combine(bin,"D3D12"));
            string root = state.GameplayFolder;
            ValidateFolder(root);
            if (!Pinned.All(item => Matches(Path.Combine(root,item.Key),item.Value)))
                InstallBundle(root,fetch == null ? Download() : fetch());
            foreach (var name in LocalRuntime) {
                var file = Path.Combine(bin,name);
                Plain(file);
                using (var input = File.OpenRead(file)) {
                    var digest = Hash(input);
                    input.Position = 0;
                    InstallFile(Path.Combine(root,name),input,digest);
                }
            }
            WriteText(Path.Combine(root,"vise.ini"),Config);
            WriteText(Path.Combine(root,@"scripts\FreeRoam.luau"),Script(state.Traffic,state.Police));
            plan.FileName = Path.Combine(root,"vodka.exe");
            plan.WorkingDirectory = root;
        }
    }
}
