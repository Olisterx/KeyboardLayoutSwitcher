using System.Runtime.InteropServices;

namespace KeyboardLayoutSwitcher;

public partial class Form1 : Form
{
    // Constantes do Windows
    private const int WM_INPUT = 0x00FF;
    private const uint WM_KEYDOWN = 0x0100;
    private const uint WM_SYSKEYDOWN = 0x0104;
    private const uint RIDEV_INPUTSINK = 0x00000100;
    private const uint RID_INPUT = 0x10000003;
    private const uint RIDI_DEVICENAME = 0x20000007;
    private const uint RIM_TYPEKEYBOARD = 1;

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICE
    {
        public ushort usUsagePage;
        public ushort usUsage;
        public uint dwFlags;
        public IntPtr hwndTarget;
    }

        [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left, top, right, bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO
    {
        public uint cbSize;
        public uint flags;
        public IntPtr hwndActive;
        public IntPtr hwndFocus;
        public IntPtr hwndCapture;
        public IntPtr hwndMenuOwner;
        public IntPtr hwndMoveSize;
        public IntPtr hwndCaret;
        public RECT rcCaret;
    }

    [DllImport("user32.dll")]
    private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("imm32.dll")]
    private static extern IntPtr ImmGetContext(IntPtr hWnd);

    [DllImport("imm32.dll")]
    private static extern bool ImmReleaseContext(IntPtr hWnd, IntPtr hIMC);

    [DllImport("imm32.dll")]
    private static extern bool ImmGetConversionStatus(IntPtr hIMC, out uint conversion, out uint sentence);

    [DllImport("imm32.dll")]
    private static extern bool ImmGetOpenStatus(IntPtr hIMC);

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTHEADER
    {
        public uint dwType;
        public uint dwSize;
        public IntPtr hDevice;
        public IntPtr wParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWKEYBOARD
    {
        public ushort MakeCode;
        public ushort Flags;
        public ushort Reserved;
        public ushort VKey;
        public uint Message;
        public uint ExtraInformation;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(
        RAWINPUTDEVICE[] pRawInputDevices, uint uiNumDevices, uint cbSize);

    [DllImport("user32.dll")]
    private static extern uint GetRawInputData(
        IntPtr hRawInput, uint uiCommand, IntPtr pData, ref uint pcbSize, uint cbSizeHeader);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint GetRawInputDeviceInfo(
        IntPtr hDevice, uint uiCommand, IntPtr pData, ref uint pcbSize);
    private const uint WM_INPUTLANGCHANGEREQUEST = 0x0050;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadKeyboardLayout(string pwszKLID, uint Flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint idThread);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    private readonly ListBox listBox1 = new();
    // Memória do app: para cada janela (identificada pelo número da thread),
    // true = o IME coreano já está em Hangul
    private readonly Dictionary<uint, bool> estadoHangul = new();

    public Form1()
    {
        InitializeComponent();
        Text = "Detector de teclados";
        Width = 1000;
        Height = 500;
        listBox1.Dock = DockStyle.Fill;
        listBox1.Font = new Font("Consolas", 10);
        Controls.Add(listBox1);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        var device = new RAWINPUTDEVICE
        {
            usUsagePage = 0x01,   // dispositivos genéricos de desktop
            usUsage = 0x06,       // teclado
            dwFlags = RIDEV_INPUTSINK, // receber mesmo com a janela em segundo plano
            hwndTarget = Handle
        };

        if (!RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf<RAWINPUTDEVICE>()))
        {
            MessageBox.Show("Falha ao registrar o Raw Input.");
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_INPUT)
        {
            HandleRawInput(m.LParam);
        }
        base.WndProc(ref m);
    }

    private void HandleRawInput(IntPtr lParam)
    {
        uint headerSize = (uint)Marshal.SizeOf<RAWINPUTHEADER>();
        uint size = 0;

        // 1ª chamada: descobrir o tamanho do pacote
        GetRawInputData(lParam, RID_INPUT, IntPtr.Zero, ref size, headerSize);
        if (size == 0) return;

        IntPtr buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            // 2ª chamada: ler o pacote de verdade
            if (GetRawInputData(lParam, RID_INPUT, buffer, ref size, headerSize) != size) return;

            var header = Marshal.PtrToStructure<RAWINPUTHEADER>(buffer);
            if (header.dwType != RIM_TYPEKEYBOARD) return;
            if (header.hDevice == IntPtr.Zero) return; // teclas simuladas pelo próprio app

            var kb = Marshal.PtrToStructure<RAWKEYBOARD>(buffer + (int)headerSize);
            if (kb.Message != WM_KEYDOWN && kb.Message != WM_SYSKEYDOWN) return;

            if (kb.VKey == 255) return; // ignora a tecla fantasma

            string name = GetDeviceName(header.hDevice);
            bool isMiniKeyboard = name.Contains("VID&0204e8_PID&7021", StringComparison.OrdinalIgnoreCase);

            string result = SwitchLayoutIfNeeded(isMiniKeyboard);
            listBox1.Items.Add($"VK={kb.VKey,3} | {(isMiniKeyboard ? "MINI BT" : "OUTRO")} | {result}");
            listBox1.TopIndex = listBox1.Items.Count - 1;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static void PressHangulKey()
    {
        var inputs = new INPUT[2];

        inputs[0].type = INPUT_KEYBOARD;       // apertar
        inputs[0].U.ki.wVk = VK_HANGUL;

        inputs[1].type = INPUT_KEYBOARD;       // soltar
        inputs[1].U.ki.wVk = VK_HANGUL;
        inputs[1].U.ki.dwFlags = KEYEVENTF_KEYUP;

        SendInput(2, inputs, Marshal.SizeOf<INPUT>());
    }
    
        private static string LerModoIme(IntPtr hwnd)
    {
        uint threadAlvo = GetWindowThreadProcessId(hwnd, out _);
        uint threadNossa = GetCurrentThreadId();

        var info = new GUITHREADINFO { cbSize = (uint)Marshal.SizeOf<GUITHREADINFO>() };
        GetGUIThreadInfo(threadAlvo, ref info);
        IntPtr foco = info.hwndFocus != IntPtr.Zero ? info.hwndFocus : hwnd;

        bool conectou = AttachThreadInput(threadNossa, threadAlvo, true);
        try
        {
            IntPtr himc = ImmGetContext(foco);
            if (himc == IntPtr.Zero) return "sem contexto de IME";

            try
            {
                ImmGetConversionStatus(himc, out uint conv, out _);
                bool aberto = ImmGetOpenStatus(himc);
                return $"conv={conv} aberto={aberto}";
            }
            finally
            {
                ImmReleaseContext(foco, himc);
            }
        }
        finally
        {
            if (conectou) AttachThreadInput(threadNossa, threadAlvo, false);
        }
    }
        private async Task SetHangulModeAsync(IntPtr hwnd)
    {
        uint threadId = GetWindowThreadProcessId(hwnd, out _);

        await Task.Delay(150); // dá tempo do Windows terminar a troca de layout

        string antes = LerModoIme(hwnd);

        estadoHangul.TryGetValue(threadId, out bool jaEstaEmHangul);
        if (jaEstaEmHangul)
        {
            Log($"IME [{antes}]: pela memória já está em Hangul, não apertei");
            return;
        }

        PressHangulKey();
        estadoHangul[threadId] = true;

        await Task.Delay(150);
        Log($"IME antes [{antes}] | apertei Hangul | depois [{LerModoIme(hwnd)}]");
    }

    private void Log(string texto)
    {
        BeginInvoke(new Action(() =>
        {
            listBox1.Items.Add(texto);
            listBox1.TopIndex = listBox1.Items.Count - 1;
        }));
    }

    private string SwitchLayoutIfNeeded(bool useHangul)
    {
        // 00000412 = Coreano | 00020409 = Inglês (EUA) Internacional
        IntPtr target = LoadKeyboardLayout(useHangul ? "00000412" : "00020409", 0);

        IntPtr hwnd = GetForegroundWindow();
        uint threadId = GetWindowThreadProcessId(hwnd, out _);
        IntPtr current = GetKeyboardLayout(threadId);

        if (current == target) return "já estava no layout certo";

        PostMessage(hwnd, WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, target);
        if (useHangul) _ = SetHangulModeAsync(hwnd);
        return "troquei para " + (useHangul ? "Hangul" : "Inglês Intl.");
    }

    private const uint WM_IME_CONTROL = 0x0283;
    private const int IMC_SETCONVERSIONMODE = 0x0002;
    private const int IME_CMODE_NATIVE = 0x0001; // no IME coreano, "nativo" = modo Hangul
    private const int IMC_GETCONVERSIONMODE = 0x0001;

    [DllImport("imm32.dll")]
    private static extern IntPtr ImmGetDefaultIMEWnd(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const ushort VK_HANGUL = 0x15;

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUTUNION
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public INPUTUNION U;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private static string GetDeviceName(IntPtr hDevice)
    {
        uint size = 0;
        GetRawInputDeviceInfo(hDevice, RIDI_DEVICENAME, IntPtr.Zero, ref size);
        if (size == 0) return "(desconhecido)";

        IntPtr buffer = Marshal.AllocHGlobal((int)size * 2); // 2 bytes por caractere
        try
        {
            GetRawInputDeviceInfo(hDevice, RIDI_DEVICENAME, buffer, ref size);
            return Marshal.PtrToStringUni(buffer) ?? "(desconhecido)";
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }
}