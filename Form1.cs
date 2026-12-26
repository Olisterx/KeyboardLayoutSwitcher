namespace KeyboardLayoutSwitcher;

partial class Form1 : Form
{
    readonly Settings settings;
    readonly Switcher switcher;
    Layouts layouts = Layouts.Installed();
    HashSet<string> connected = [];
    readonly NotifyIcon tray = new() { Icon = SystemIcons.Application, Text = "Keyboard Layout Switcher" };
    readonly ContextMenuStrip menu = new();
    readonly ToolStripMenuItem pauseItem = new("Pausar");
    bool paused, detecting, registered;
    string? lastId;

    public Form1(Settings settings)
    {
        this.settings = settings;
        switcher = new(message => status.Text = message);
        InitializeComponent();
        Shown += (_, _) => test.Focus();
        RefreshLayouts();
        RefreshRules(settings.Rules.Keys.FirstOrDefault());
        devices.SelectedIndexChanged += (_, _) => ShowRule();
        detect.Click += (_, _) => Detect(!detecting);
        save.Click += (_, _) => SaveRule();
        pause.Click += (_, _) => Pause();
        pauseItem.Click += (_, _) => Pause();
        menu.Items.Add("Abrir", null, (_, _) => Restore());
        menu.Items.Add(pauseItem);
        menu.Items.Add("Sair", null, (_, _) => Close());
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (_, _) => Restore();
        tray.Visible = true;
    }

    void RefreshLayouts()
    {
        switcher.Cancel();
        layouts = Layouts.Installed();
        RefreshConnected();
        available.Text = $"EUA Internacional  {(layouts.International == 0 ? "ausente" : "OK")}        " +
                         $"Coreano  {(layouts.Korean == 0 ? "ausente" : "OK")}";
    }

    void RefreshConnected()
    {
        connected = RawKeyboard.Connected();
        ShowConnection();
    }

    void ShowConnection() => connection.Text = connected.Contains(devices.Text)
        ? "Conectado" : "Não detectado";

    void Restore()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        RefreshLayouts();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized)
        {
            Detect(false);
            Hide();
        }
    }

    void Pause()
    {
        paused = !paused;
        Detect(false);
        pause.Text = pauseItem.Text = paused ? "Retomar" : "Pausar";
        tray.Text = paused ? "Keyboard Layout Switcher · Pausado" : "Keyboard Layout Switcher";
    }

    void Detect(bool enabled)
    {
        switcher.Cancel();
        detecting = enabled;
        detect.Text = enabled ? "Cancelar" : "Detectar teclado";
        status.Text = enabled ? "Pressione Shift no teclado desejado" :
            paused ? "Troca pausada" : "Aguardando teclado";
    }

    void RefreshRules(string? selected)
    {
        devices.Items.Clear();
        foreach (var id in settings.Rules.Keys) devices.Items.Add(id);
        if (selected != null)
        {
            if (!devices.Items.Contains(selected)) devices.Items.Add(selected);
            devices.SelectedItem = selected;
        }
        ShowRule();
    }

    void ShowRule()
    {
        ShowConnection();
        var rule = settings.Rules.GetValueOrDefault(devices.Text);
        nameBox.Text = rule?.Name ?? "Novo teclado";
        mode.SelectedIndex = (int)(rule?.Mode ?? Mode.Ignore);
    }

    void SaveRule()
    {
        if (devices.SelectedItem is not string id || mode.SelectedIndex < 0 || nameBox.Text.Trim() == "")
        {
            status.Text = "Escolha um dispositivo, um nome e um modo.";
            return;
        }
        var copy = new Settings { Rules = new(settings.Rules) };
        copy.Rules[id] = new(nameBox.Text.Trim(), (Mode)mode.SelectedIndex);
        try { copy.Save(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(ex.Message, "Não foi possível salvar");
            return;
        }
        settings.Rules = copy.Rules;
        Detect(false);
        if (lastId == id) source.Text = settings.Rules[id].Name;
        status.Text = paused ? "Salvo · Troca pausada" : "Salvo · Pressione Shift para testar";
        test.Focus();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        registered = RawKeyboard.Register(Handle);
        if (!registered) MessageBox.Show("Falha no registro de entrada dos teclados. Reinicie o aplicativo.");
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0xfe)
        {
            RawKeyboard.Forget(m.LParam);
            RefreshConnected();
        }
        if (registered && m.Msg == 0xff && RawKeyboard.Read(m.LParam) is string id)
        {
            lastId = id;
            var rule = settings.Rules.GetValueOrDefault(id);
            source.Text = rule?.Name ?? id;
            if (detecting)
            {
                Detect(false);
                RefreshRules(id);
                status.Text = "Escolha o modo e clique em Salvar";
            }
            else if (!paused)
                switcher.Input(id, rule ?? new(id, Mode.Ignore), layouts);
        }
        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            switcher.Cancel();
            tray.Dispose();
            menu.Dispose();
        }
        base.Dispose(disposing);
    }
}
