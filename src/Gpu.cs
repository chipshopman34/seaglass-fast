// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Seaglass
{
    // Hardware hints for a new profile. No graphics device is created.
    internal sealed class Gpu
    {
        internal string Name { get; private set; }
        internal int MemoryGiB { get; private set; }
        internal bool Integrated { get; private set; }
        internal ulong DriverVersion { get; private set; }
        internal bool Rtx { get; private set; }
        internal bool CanUseSun
        {
            get {
                if (!Rtx || Integrated || DriverVersion == 0) return false;
                uint low = (uint)(DriverVersion & 0xFFFF);
                uint major = (uint)((DriverVersion >> 16) & 0xFFFF);
                if (major < 10 || low >= 10000) return false;
                uint release = (major % 10) * 10000 + low;
                // Keep unknown and known problematic drivers on the regular shader.
                return release >= 40000 && (release < 61600 || release >= 62100);
            }
        }
        internal bool Rtx50 {
            get {
                return Rtx && !Integrated && Regex.IsMatch(Name, @"\bRTX\s*50[0-9]{2}",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
        }
        internal string SuggestedConsole
        {
            get { return Integrated || MemoryGiB < 11 ? "series-s" : "series-x"; }
        }

        internal Gpu(string name, int memoryGiB, bool integrated)
            : this(name, memoryGiB, integrated, 0) { }

        internal Gpu(string name, int memoryGiB, bool integrated, ulong driver)
        {
            DriverVersion = driver;
            Name = String.IsNullOrWhiteSpace(name) ? "Unknown GPU" : name.Trim();
            MemoryGiB = Math.Max(0, memoryGiB);
            Integrated = integrated;
            Rtx = Regex.IsMatch(Name, @"\bRTX(?:\b|[0-9])",
                                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        internal static Gpu Detect()
        {
            Gpu best = null;
            try
            {
                Guid factoryId = typeof(IFactory).GUID;
                Guid listId = typeof(IAdapterList).GUID;
                Guid adapterId = typeof(IAdapter).GUID;
                Guid graphics = new Guid("0c9ece4d-2f6e-4f01-8c96-e89e331b47b1"); // D3D12 graphics
                IFactory factory;
                IAdapterList list;
                DXCoreCreateAdapterFactory(ref factoryId, out factory);
                factory.CreateAdapterList(1, ref graphics, ref listId, out list);

                uint count = list.GetAdapterCount();
                for (uint i = 0; i < count; ++i)
                {
                    IAdapter adapter;
                    if (list.GetAdapter(i, ref adapterId, out adapter) < 0) continue;
                    Gpu candidate = ReadAdapter(adapter);
                    if (candidate == null) continue;
                    // Prefer discrete hardware, then the largest local memory pool.
                    if (best == null || (best.Integrated && !candidate.Integrated) ||
                        (candidate.Integrated == best.Integrated && candidate.MemoryGiB > best.MemoryGiB))
                        best = candidate;
                }
            }
            catch (Exception)
            {
                // Older Windows installations may lack DXCore. Detection is optional.
            }
            return best ?? new Gpu(null, 0, false);
        }

        private static Gpu ReadAdapter(IAdapter adapter)
        {
            byte[] data = new byte[8];
            if (adapter.GetProperty(Field.Hardware, (UIntPtr)1, ref data[0]) < 0 || data[0] == 0)
                return null;
            if (adapter.GetProperty(Field.Integrated, (UIntPtr)1, ref data[0]) < 0)
                return null;
            bool integrated = data[0] != 0;
            int memory = 0;
            if (adapter.GetProperty(Field.LocalBytes, (UIntPtr)8, ref data[0]) >= 0)
            {
                // Dedicated adapter bytes exclude shared system RAM.
                double gib = BitConverter.ToUInt64(data, 0) / 1073741824.0;
                if (gib < Int32.MaxValue)
                    memory = (int)Math.Round(gib, MidpointRounding.AwayFromZero);
            }

            string name = null;
            UIntPtr size;
            if (adapter.GetPropertySize(Field.Description, out size) >= 0 &&
                size.ToUInt64() > 0 && size.ToUInt64() <= 65536)
            {
                byte[] text = new byte[size.ToUInt32()];
                if (adapter.GetProperty(Field.Description, size, ref text[0]) >= 0)
                    name = Encoding.UTF8.GetString(text).TrimEnd('\0');
            }
            ulong version = adapter.GetProperty(Field.DriverVersion, (UIntPtr)8, ref data[0]) >= 0
                ? BitConverter.ToUInt64(data, 0) : 0;
            return new Gpu(name, memory, integrated, version);
        }

        // Minimal COM declarations for the Windows SDK DXCore interfaces.
        private enum Field : uint { DriverVersion = 1, Description = 2, LocalBytes = 7, Hardware = 11, Integrated = 12 }

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("dxcore.dll", ExactSpelling = true, PreserveSig = false)]
        private static extern void DXCoreCreateAdapterFactory(ref Guid id, out IFactory factory);

        [ComImport, Guid("78ee5945-c36e-4b13-a669-005dd11c0f06"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFactory
        {
            void CreateAdapterList(uint count, ref Guid attribute, ref Guid id, out IAdapterList list);
        }

        [ComImport, Guid("526c7776-40e9-459b-b711-f32ad76dfc28"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAdapterList
        {
            [PreserveSig] int GetAdapter(uint index, ref Guid id, out IAdapter adapter);
            [PreserveSig] uint GetAdapterCount();
        }

        [ComImport, Guid("f0db4c7f-fe5a-42a2-bd62-f2a6cf6fc83e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAdapter
        {
            [PreserveSig] byte IsValid();
            [PreserveSig] byte IsAttributeSupported(ref Guid attribute);
            [PreserveSig] byte IsPropertySupported(Field field);
            [PreserveSig] int GetProperty(Field field, UIntPtr bytes, ref byte firstByte);
            [PreserveSig] int GetPropertySize(Field field, out UIntPtr bytes);
        }
    }
}
