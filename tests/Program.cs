using System.Diagnostics;
using KeyboardLayoutSwitcher;
using System.Runtime.InteropServices;

static class Integration
{
    [StructLayout(LayoutKind.Sequential, Size = 40)]
    struct Stroke
    {
        public uint Type, Padding;
        public ushort Key, Scan;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    static extern uint SendInput(uint count, Stroke[] inputs, int size);

    static bool TypeSample()
    {
        if (!Environment.Is64BitProcess) return false;
        var strokes = new ushort[] { 0x13, 0x25, 0x39 }.SelectMany(scan => new Stroke[]
        {
            new() { Type = 1, Scan = scan, Flags = 8 },
            new() { Type = 1, Scan = scan, Flags = 10 }
        }).ToArray();
        return SendInput(6, strokes, Marshal.SizeOf<Stroke>()) == 6;
    }

    [STAThread]
    static int Main(string[] args)
    {
        var layouts = Layouts.Installed();
        if (args.Length == 0 || args[0] == "--devices")
        {
            Console.WriteLine(layouts);
            var connected = RawKeyboard.Connected();
            foreach (var (id, rule) in Settings.Load().Rules)
                Console.WriteLine($"{rule.Name}: {connected.Contains(id)}");
            if (args.Length != 0) return 0;
        }
        if (layouts.International == 0 || layouts.Korean == 0) return 2;
        if (Settings.Id(@"\\?\HID#VID&0204e8_PID&7021#x") != "VID&0204E8_PID&7021" ||
            Settings.Id(@"\\?\HID#VID_046D&PID_C339&MI_01") != "VID_046D&PID_C339") return 3;

        int result = 1;
        using var form = new Form { Text = "Teste de layout • mantenha o foco nesta janela" };
        var box = new TextBox { Dock = DockStyle.Fill, Multiline = true };
        form.Controls.Add(box);
        if (args.Length > 0)
        {
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            var timer = new System.Windows.Forms.Timer { Interval = 10 };
            timer.Tick += async (_, _) =>
            {
                timer.Stop();
                var adapter = new Switcher(Console.WriteLine);
                var target = Target.Current();
                if (target.Focus.ToString() == args[0])
                {
                    var desired = Enum.Parse<Mode>(args[1]);
                    if (args.Length == 3) adapter.Input("mini", new("Mini", Mode.Hangul), layouts);
                    for (int i = 0; i < 10; i++) adapter.Input("test", new("Test", desired), layouts);
                    await Task.Delay(850);
                    if (target == Target.Current()) result = 0;
                }
                Application.ExitThread();
            };
            timer.Start();
            Application.Run();
            return result;
        }

        form.Shown += async (_, _) =>
        {
            form.Activate();
            box.Focus(); await Task.Delay(1300);
            await Task.Delay(250);
            var t = Target.Current();
            if (t.Focus != box.Handle) { form.Close(); return; }
            var old = t.Layout;
            t.Request(layouts.Korean);
            await Task.Delay(250);
            var original = t.Conversion();
            try
            {
                foreach (var mode in new[] { Mode.International, Mode.Hangul, Mode.Latin,
                    Mode.Hangul, Mode.International, Mode.Hangul, Mode.International, Mode.Ignore })
                {
                    bool race = mode == Mode.Ignore;
                    using var child = Process.Start(Environment.ProcessPath!,
                        $"{box.Handle} " + (race ? "International cancel" : mode.ToString()))!;
                    await child.WaitForExitAsync();
                    if (child.ExitCode != 0 || t != Target.Current()) return;
                    Console.WriteLine($"Teste {mode}: HKL={t.Layout} IME={t.Conversion()}");
                    if (mode is Mode.International or Mode.Ignore)
                    {
                        if (t.Layout != layouts.International) return;
                    }
                    else if (t.Layout != layouts.Korean || (t.Conversion() & 1) != (mode == Mode.Hangul ? 1 : 0))
                        return;
                    box.Clear();
                    if (t != Target.Current() || !box.Focused) return;
                    if (!TypeSample()) return;
                    await Task.Delay(300);
                    var expected = mode == Mode.Hangul ? "가" : "rk";
                    Console.WriteLine($"Texto esperado {expected}: {box.Text.Trim() == expected}, tamanho {box.Text.Length}, latino {box.Text.Trim() == "rk"}");
                    if (box.Text.Trim() != expected) return;
                }
                result = 0;
            }
            finally
            {
                if (t == Target.Current())
                {
                    t.Request(layouts.Korean);
                    await Task.Delay(200);
                    if (original != null && t.Conversion() is int current && ((original ^ current) & 1) != 0 && t.Toggle(layouts.Korean)) await Task.Delay(200);
                    t.Request(old);
                    await Task.Delay(250);
                    if (t.Layout != old) result = 1;
                }
                form.Close();
            }
        };
        Application.Run(form);
        Console.WriteLine(result == 0 ? "OK" : "Falhou ou perdeu o foco");
        return result;
    }
}
