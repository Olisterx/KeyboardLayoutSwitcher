namespace KeyboardLayoutSwitcher;

partial class Form1
{
    readonly Label source = new() { Text = "Nenhum teclado detectado" };
    readonly Label status = new() { Text = "Aguardando teclado" };
    readonly Label available = new();
    readonly Label connection = new();
    readonly ComboBox devices = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ComboBox mode = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly TextBox nameBox = new() { MaxLength = 42 };
    readonly TextBox test = new() { Multiline = true, ScrollBars = ScrollBars.Vertical };
    readonly Button pause = new() { Text = "Pausar" };
    readonly Button detect = new() { Text = "Detectar teclado" };
    readonly Button save = new() { Text = "Salvar" };

    void InitializeComponent()
    {
        SuspendLayout();
        Text = "Keyboard Layout Switcher";
        Font = new Font("Segoe UI", 10);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(680, 540);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        ForeColor = Color.FromArgb(29, 46, 68);
        var accent = Color.FromArgb(0, 93, 103);

        void Place(Control c, int x, int y, int w, int h)
        {
            c.SetBounds(x, y, w, h);
            if (c is Label label)
            {
                label.AutoEllipsis = true;
                label.UseMnemonic = false;
            }
            if (c is Button b)
            {
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = Color.LightGray;
                b.Cursor = Cursors.Hand;
            }
            Controls.Add(c);
        }

        source.Font = new Font(Font.FontFamily, 15, FontStyle.Bold);
        status.ForeColor = accent;
        Place(new Label { Text = "Último teclado usado", ForeColor = Color.DimGray }, 26, 7, 490, 22);
        Place(source, 24, 28, 490, 32);
        Place(status, 26, 61, 510, 30);
        Place(pause, 540, 23, 114, 36);
        Place(new Label { Text = "Teclado para configurar" }, 26, 98, 300, 24);
        connection.TextAlign = ContentAlignment.TopRight;
        connection.ForeColor = accent;
        Place(connection, 327, 98, 155, 24);
        Place(devices, 26, 125, 456, 32);
        Place(detect, 496, 121, 158, 36);
        Place(new Label { Text = "Nome do teclado selecionado" }, 26, 174, 238, 24);
        Place(new Label { Text = "Modo ao digitar" }, 279, 174, 210, 24);
        Place(nameBox, 26, 201, 238, 32);
        mode.Items.AddRange(["Ignorar", "EUA Internacional", "Coreano · 한글", "Coreano · ABC"]);
        Place(mode, 279, 201, 241, 32);
        save.BackColor = accent;
        save.ForeColor = Color.White;
        Place(save, 535, 197, 119, 36);
        Place(available, 26, 256, 475, 26);
        var refresh = new Button { Text = "Atualizar" };
        refresh.Click += (_, _) => RefreshLayouts();
        Place(refresh, 535, 249, 119, 35);
        Place(new Label { Text = "Teste de digitação", Font = new Font(Font, FontStyle.Bold) }, 26, 309, 320, 25);
        Place(new Label { Text = "Ao mudar de teclado, toque em Shift e aguarde. No coreano padrão, rk produz 가." },
            26, 337, 632, 30);
        test.Font = new Font(Font.FontFamily, 15);
        Place(test, 26, 372, 628, 92);
        Place(new Label { Text = "Minimize para manter o app na bandeja. Fechar encerra a troca automática.",
            ForeColor = Color.DimGray }, 26, 491, 630, 32);
        ResumeLayout(false);
        PerformLayout();
    }
}
