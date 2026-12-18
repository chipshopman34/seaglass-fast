// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Seaglass
{
    // Use only while the game is stopped. A backup root has the same layout as saves.
    internal static class Saves
    {
        private const long MaxBytes = 512L * 1024 * 1024;
        private const int MaxEntries = 4096;
        private static readonly string[] Layout = {
            @"[0-9a-f]{16}",
            @"[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}",
            @"(?:Player|SARC[0-9]{4}|SettingsProfileSettings)~[0-9a-f]{16}",
            @"v[0-9]{1,10}",
            @"(?:[0-9]{1,4}|manifest|blobs)"
        };

        internal static string Backup(string savesFolder, string destinationParent)
        {
            string source = LocalFolder(savesFolder);
            string parent = LocalFolder(destinationParent);
            Separate(source, parent);
            string backup = Path.Combine(parent, "Seaglass-" + Stamp());
            InstallCopy(source, backup, false);
            return backup;
        }

        internal static string Restore(string sourceFolder, string savesFolder)
        {
            string source = LocalFolder(sourceFolder);
            string live = LocalFolder(savesFolder);
            Separate(source, live);
            return InstallCopy(source, live, true);
        }

        private static string Stamp()
        {
            return DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)
                + "-" + Guid.NewGuid().ToString("N").Substring(0, 10);
        }

        private static string LocalFolder(string value)
        {
            if (String.IsNullOrWhiteSpace(value) || !Regex.IsMatch(value, @"\A[A-Za-z]:[\\/]"))
                throw new IOException("Choose a local folder using its full path.");
            string normalized = value.Replace('/', '\\').TrimEnd('\\');
            if (normalized.Length < 4)
                throw new IOException("Choose a folder below the drive root.");
            string current = normalized.Substring(0, 3);
            DriveType drive = new DriveInfo(current).DriveType;
            if (drive != DriveType.Fixed && drive != DriveType.Removable)
                throw new IOException("Use a local drive for save transfers.");
            foreach (string part in normalized.Substring(3).Split('\\'))
            {
                if (part.Length == 0 || part.EndsWith(".") || part.EndsWith(" ") ||
                    part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                    Regex.IsMatch(part, @"~[0-9]+(?:\.|\z)|\A(?:con|prn|aux|nul|com[0-9]|lpt[0-9])(?:\.|\z)",
                        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                    throw new IOException("Choose a normal folder without relative paths or short aliases.");
                current = Path.Combine(current, part);
                try { CheckEntry(current, true); }
                catch (DirectoryNotFoundException) { }
                catch (FileNotFoundException) { }
            }
            return Path.GetFullPath(current);
        }

        private static void Separate(string first, string second)
        {
            first += "\\";
            second += "\\";
            if (first.StartsWith(second, StringComparison.OrdinalIgnoreCase) ||
                second.StartsWith(first, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Choose separate folders. Neither can be inside the other.");
        }

        private static void CheckEntry(string path, bool directory)
        {
            FileAttributes attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReparsePoint) != 0 ||
                ((attributes & FileAttributes.Directory) != 0) != directory)
                throw new IOException("Unexpected file type, symbolic link or junction in the save path.");
        }

        private sealed class Inventory
        {
            internal readonly List<string> Files = new List<string>();
            private int entries;
            private long total;

            internal void Read(string folder, int depth, bool allowEmpty)
            {
                CheckEntry(folder, true);
                bool data = false, manifest = false, any = false;
                foreach (string item in Directory.EnumerateFileSystemEntries(folder))
                {
                    if (++entries > MaxEntries) throw new IOException("Too many save entries.");
                    string name = Path.GetFileName(item);
                    if (!Regex.IsMatch(name, @"\A" + Layout[depth] + @"\z",
                        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                        throw new InvalidDataException("Unrecognized save entry. Select the complete saves folder.");
                    any = true;
                    if (depth < Layout.Length - 1)
                    {
                        Read(item, depth + 1, false);
                        continue;
                    }
                    CheckEntry(item, false);
                    long length = new FileInfo(item).Length;
                    if (length > MaxBytes - total) throw new IOException("Save files exceed 512 MiB.");
                    total += length;
                    if (length > 0 && name == "0") data = true;
                    if (length > 0 && name.Equals("manifest", StringComparison.OrdinalIgnoreCase)) manifest = true;
                    Files.Add(item);
                }
                if ((!any && !allowEmpty) || (depth == Layout.Length - 1 && (!data || !manifest)))
                    throw new InvalidDataException("Empty or incomplete save folder. Nothing was replaced.");
            }
        }

        // Exclusive creation ensures a failed copy can only clean up its own staging folder.
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateDirectory(string path, IntPtr security);

        [StructLayout(LayoutKind.Sequential)]
        private struct FileDetails
        {
            public uint Attributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME Created, Accessed, Modified;
            public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetFileInformationByHandle(
            Microsoft.Win32.SafeHandles.SafeFileHandle handle, out FileDetails details);

        private static string InstallCopy(string source, string target, bool restore)
        {
            Inventory inventory = new Inventory();
            inventory.Read(source, 0, false);
            string parent = Path.GetDirectoryName(target);
            bool exists = Directory.Exists(target);
            if (exists && !restore) throw new IOException("A backup with this name already exists.");
            if (exists) new Inventory().Read(target, 0, true);
            string previous = exists ? target + ".before-" + Stamp() : null;
            string stage = Path.Combine(parent, ".sg-" + Guid.NewGuid().ToString("N").Substring(0, 16));
            // Leave all three trees accessible to legacy Windows applications.
            int longest = Math.Max(Math.Max(stage.Length, target.Length), previous == null ? 0 : previous.Length);
            foreach (string file in inventory.Files)
                if (longest + file.Length - source.Length >= 248)
                    throw new PathTooLongException("Choose a shorter save or backup location.");
            Directory.CreateDirectory(parent);
            LocalFolder(parent);
            if (!CreateDirectory(stage, IntPtr.Zero)) throw new Win32Exception(Marshal.GetLastWin32Error());
            bool installed = false;
            try
            {
                long remaining = MaxBytes;
                foreach (string file in inventory.Files)
                {
                    string relative = file.Substring(source.Length + 1);
                    string output = Path.Combine(stage, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    CheckEntry(file, false);
                    using (FileStream input = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read))
                    using (FileStream copy = File.Open(output, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        FileDetails details;
                        if (!GetFileInformationByHandle(input.SafeFileHandle, out details))
                            throw new Win32Exception(Marshal.GetLastWin32Error());
                        if (details.Links != 1) throw new IOException("Hard-linked saves are unsupported.");
                        if (input.Length > remaining) throw new IOException("Save files exceed 512 MiB.");
                        remaining -= input.Length;
                        input.CopyTo(copy);
                        copy.Flush(true);
                    }
                    File.SetLastWriteTimeUtc(output, File.GetLastWriteTimeUtc(file));
                }
                if (exists) Directory.Move(target, previous);
                try
                {
                    Directory.Move(stage, target);
                    installed = true;
                }
                catch (Exception installError)
                {
                    if (exists)
                    {
                        try { Directory.Move(previous, target); }
                        catch (Exception rollbackError)
                        {
                            throw new IOException("Restore failed. Your previous saves are in " + previous,
                                new AggregateException(installError, rollbackError));
                        }
                    }
                    throw;
                }
                return previous;
            }
            finally
            {
                if (!installed)
                {
                    try { Directory.Delete(stage, true); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
    }
}
