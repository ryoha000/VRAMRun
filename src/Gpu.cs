using System.Diagnostics;
using System.Runtime.InteropServices;

namespace VRAMRun;

internal record Gpu(string Name, ulong Capacity, long Luid)
{
    public string Label => $"{Name}   ·   {Capacity / 1073741824d:0.##} GiB";

    // DXGI lists adapters in display order. Use their LUID, not their index,
    // when opening the corresponding kernel-mode graphics adapter.
    public static Gpu[] Enumerate()
    {
        List<Gpu> result = [];
        CreateDXGIFactory1(typeof(IFactory).GUID, out var factory);
        try
        {
            for (uint index = 0; ; index++)
            {
                int hr = factory.EnumAdapters1(index, out var adapter);
                if (hr == unchecked((int)0x887A0002)) break; // DXGI_ERROR_NOT_FOUND
                Marshal.ThrowExceptionForHR(hr);
                try
                {
                    adapter.GetDesc1(out var info);
                    if ((info.Flags & 2) == 0 && info.DedicatedVideoMemory > 0)
                        result.Add(new(info.DescriptionText, info.DedicatedVideoMemory, info.Luid));
                }
                finally { Marshal.ReleaseComObject(adapter); }
            }
        }
        finally { Marshal.ReleaseComObject(factory); }
        return result.OrderByDescending(g => g.Capacity).ToArray();
    }

    public List<Entry> Read()
    {
        var adapter = new OpenAdapter { Luid = Luid };
        int status = D3DKMTOpenAdapterFromLuid(ref adapter);
        if (status < 0) throw new InvalidOperationException($"GPU を開けません (0x{status:X8})");
        try
        {
            List<Entry> rows = [];
            bool supported = false;
            using var self = Process.GetCurrentProcess();
            int session = self.SessionId;
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    if (process.Id == 0) continue;
                    using var handle = Processes.OpenProcess(Processes.Query, false, process.Id);
                    if (handle.IsInvalid) continue;
                    var query = new MemoryInfo { Process = handle.DangerousGetHandle(), Adapter = adapter.Handle };
                    status = D3DKMTQueryVideoMemoryInfo(ref query);
                    if (status < 0) continue;
                    supported = true;
                    if (query.Usage == 0 || process.Id == Environment.ProcessId) continue;
                    var entry = Processes.Describe(handle, process.Id, query.Usage, session);
                    if (entry is not null) rows.Add(entry);
                }
            }
            if (!supported) throw new InvalidOperationException("この GPU の使用量を取得できませんでした。");
            return Rank(rows);
        }
        finally { D3DKMTCloseAdapter(ref adapter.Handle); }
    }

    internal static List<Entry> Rank(IEnumerable<Entry> rows) =>
        rows.OrderByDescending(e => e.Bytes).ThenBy(e => e.Pid).ToList();

    // Only the COM slots up to the two methods we call are needed.
    [ComImport, Guid("770aae78-f26f-4dba-a829-253c83d1b387"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFactory
    {
        void SetPrivateData(); void SetPrivateDataInterface(); void GetPrivateData(); void GetParent();
        void EnumAdapters(); void MakeWindowAssociation(); void GetWindowAssociation();
        void CreateSwapChain(); void CreateSoftwareAdapter();
        [PreserveSig] int EnumAdapters1(uint index, out IAdapter adapter);
    }

    [ComImport, Guid("29038f61-3839-4626-91fd-086879011a05"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAdapter
    {
        void SetPrivateData(); void SetPrivateDataInterface(); void GetPrivateData(); void GetParent();
        void EnumOutputs(); void GetDesc(); void CheckInterfaceSupport();
        void GetDesc1(out Description info);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 4)]
    private struct Description
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DescriptionText;
        public uint Vendor, Device, Subsystem, Revision;
        public nuint DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        public long Luid;
        public uint Flags;
        public uint Padding;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct OpenAdapter { public long Luid; public uint Handle; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryInfo
    {
        public IntPtr Process;
        public uint Adapter, SegmentGroup; // 0 = D3DKMT_MEMORY_SEGMENT_GROUP_LOCAL
        public ulong Budget, Usage, Reservation, Available;
        public uint PhysicalAdapterIndex;
    }

    [DllImport("dxgi.dll", PreserveSig = false)]
    private static extern void CreateDXGIFactory1(in Guid iid, out IFactory factory);
    [DllImport("gdi32.dll")] private static extern int D3DKMTOpenAdapterFromLuid(ref OpenAdapter adapter);
    [DllImport("gdi32.dll")] private static extern int D3DKMTQueryVideoMemoryInfo(ref MemoryInfo info);
    [DllImport("gdi32.dll")] private static extern int D3DKMTCloseAdapter(ref uint handle);
}
