using System.Runtime.InteropServices;
using System.Text;

namespace KeyboardLayoutSwitcher;

static class RawKeyboard
{
    [StructLayout(LayoutKind.Sequential)]
    struct Registration
    {
        public ushort Page, Usage;
        public uint Flags;
        public nint Window;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Header
    {
        public uint Type, Size;
        public nint Device, Parameter;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Packet
    {
        public Header Header;
        public ushort Scan, Flags, Reserved, VirtualKey;
        public uint Message, Extra;
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterRawInputDevices(ref Registration registration, uint count, uint size);
    [DllImport("user32.dll")]
    static extern uint GetRawInputData(nint input, uint command, out Packet packet, ref uint size, uint headerSize);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern uint GetRawInputDeviceInfo(nint device, uint command, StringBuilder? data, ref uint size);

    static readonly Dictionary<nint, string> Cache = new();

    [StructLayout(LayoutKind.Sequential)]
    struct DeviceInfo
    {
        public nint Handle;
        public uint Type;
    }

    [DllImport("user32.dll")]
    static extern uint GetRawInputDeviceList([Out] DeviceInfo[]? devices, ref uint count, uint size);

    public static HashSet<string> Connected()
    {
        uint count = 0, size = (uint)Marshal.SizeOf<DeviceInfo>();
        var ids = new HashSet<string>();
        if (GetRawInputDeviceList(null, ref count, size) != 0 || count == 0) return ids;
        var devices = new DeviceInfo[count];
        var read = GetRawInputDeviceList(devices, ref count, size);
        if (read == uint.MaxValue) return ids;
        for (int i = 0; i < read; i++)
            if (devices[i].Type == 1 && Identify(devices[i].Handle) is string id) ids.Add(id);
        return ids;
    }

    public static bool Register(nint window)
    {
        Cache.Clear();
        var registration = new Registration { Page = 1, Usage = 6, Flags = 0x2100, Window = window };
        return RegisterRawInputDevices(ref registration, 1, (uint)Marshal.SizeOf<Registration>());
    }

    public static void Forget(nint device) => Cache.Remove(device);

    public static string? Read(nint input)
    {
        uint size = (uint)Marshal.SizeOf<Packet>();
        var read = GetRawInputData(input, 0x10000003, out var packet, ref size, (uint)Marshal.SizeOf<Header>());
        var device = packet.Header.Device;
        if (read != Marshal.SizeOf<Packet>() || packet.Header.Type != 1 || device == 0 ||
            packet.VirtualKey == 255 || packet.Message is not (0x100 or 0x104)) return null;

        return Identify(device);
    }

    static string? Identify(nint device)
    {
        if (Cache.TryGetValue(device, out var id)) return id;
        uint chars = 0;
        if (GetRawInputDeviceInfo(device, 0x20000007, null, ref chars) != 0 || chars is 0 or > 32768)
            return null;
        var name = new StringBuilder((int)chars);
        if (GetRawInputDeviceInfo(device, 0x20000007, name, ref chars) == uint.MaxValue || name.Length == 0)
            return null;
        return Cache[device] = Settings.Id(name.ToString());
    }
}
