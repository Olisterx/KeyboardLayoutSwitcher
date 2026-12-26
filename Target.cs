using System.Runtime.InteropServices;

namespace KeyboardLayoutSwitcher;

readonly record struct Target(nint Window, nint Focus, uint Thread)
{
    [StructLayout(LayoutKind.Sequential)]
    struct GuiInfo
    {
        public uint Size, Flags;
        public nint Active, Focus, Capture, Menu, Move, Caret;
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread, ref GuiInfo info);
    [DllImport("user32.dll")] static extern nint GetKeyboardLayout(uint thread);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool PostMessage(nint window, uint message, nint wParam, nint lParam);
    [DllImport("imm32.dll")] static extern nint ImmGetDefaultIMEWnd(nint window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern nint SendMessageTimeout(nint window, uint message, nint command,
        nint value, uint flags, uint timeout, out nint result);
    [DllImport("imm32.dll")] static extern nint ImmGetContext(nint window);
    [DllImport("imm32.dll")] static extern bool ImmReleaseContext(nint window, nint context);
    [DllImport("imm32.dll")] static extern bool ImmGetConversionStatus(nint context, out uint flags, out uint sentence);

    public static Target Current()
    {
        var window = GetForegroundWindow();
        var info = new GuiInfo { Size = (uint)Marshal.SizeOf<GuiInfo>() };
        if (window == 0 || !GetGUIThreadInfo(0, ref info) || info.Active != window || info.Focus == 0)
            return default;
        var thread = GetWindowThreadProcessId(info.Focus, out _);
        return thread == 0 ? default : new(window, info.Focus, thread);
    }

    public nint Layout => GetKeyboardLayout(Thread);
    public bool Request(nint layout) => PostMessage(Focus, 0x50, 0, layout);

    // O bit IME_CMODE_NATIVE indica Hangul no IME coreano.
    public int? Conversion()
    {
        var context = ImmGetContext(Focus);
        if (context != 0)
        {
            try
            {
                if (ImmGetConversionStatus(context, out var flags, out _))
                {
                    return (int)flags;
                }
            }
            finally { ImmReleaseContext(Focus, context); }
        }

        var ime = ImmGetDefaultIMEWnd(Focus);
        if (ime == 0 || SendMessageTimeout(ime, 0x283, 1, 0, 2, 60, out var mode) == 0 ||
            mode < 0 || mode > 0xffff) return null;
        return (int)mode;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct KeyboardData
    {
        public ushort Key, Scan;
        public uint Flags, Time;
        public nuint Extra;
        // A união INPUT também precisa acomodar MOUSEINPUT.
        public uint Padding1, Padding2;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Input
    {
        public uint Type;
        public KeyboardData Data;
    }

    [DllImport("user32.dll")] static extern uint SendInput(uint count, Input[] inputs, int size);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

    public bool Toggle(nint korean)
    {
        if (Current() != this || Layout != korean ||
            GetAsyncKeyState(0x11) < 0 || GetAsyncKeyState(0x12) < 0 ||
            GetAsyncKeyState(0x5b) < 0 || GetAsyncKeyState(0x5c) < 0) return false;
        Input[] keys = [new() { Type = 1, Data = new() { Key = 0x15 } },
                        new() { Type = 1, Data = new() { Key = 0x15, Flags = 2 } }];
        return SendInput(2, keys, Marshal.SizeOf<Input>()) == 2;
    }
}
