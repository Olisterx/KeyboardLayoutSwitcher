namespace KeyboardLayoutSwitcher;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        using var mutex = new Mutex(true, @"Local\KeyboardLayoutSwitcher", out var first);
        if (!first)
        {
            MessageBox.Show("O aplicativo já está aberto. Procure o ícone na bandeja do Windows.",
                "Keyboard Layout Switcher");
            return;
        }
        try
        {
            using var form = new Form1(Settings.Load());
            Application.Run(form);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
            System.Text.Json.JsonException or InvalidDataException)
        {
            MessageBox.Show("Confira %LocalAppData%\\KeyboardLayoutSwitcher\\teclados.json\n" + ex.Message,
                "Falha ao abrir a configuração");
        }
    }
}
