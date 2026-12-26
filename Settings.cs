using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace KeyboardLayoutSwitcher;

enum Mode { Ignore, International, Hangul, Latin }
record Rule(string Name, Mode Mode);

class Settings
{
    public Dictionary<string, Rule> Rules { get; set; } = new()
    {
        ["VID_046D&PID_C339"] = new("Logitech G Pro", Mode.International),
        ["VID&0204E8_PID&7021"] = new("Mini Bluetooth", Mode.Hangul)
    };

    // A mesma placa pode expor várias coleções HID. Agrupar por modelo também
    // mantém a associação quando o Windows atribui um novo handle ao teclado.
    public static string Id(string path)
    {
        var match = Regex.Match(path.ToUpperInvariant(),
            @"VID(?:_[0-9A-F]{4}&PID_|&[0-9A-F]{4,8}_PID&)[0-9A-F]{4}");
        return match.Success ? match.Value : path.ToUpperInvariant();
    }

    static readonly string FileName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "KeyboardLayoutSwitcher", "teclados.json");

    public static Settings Load()
    {
        if (!File.Exists(FileName)) return new();
        var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FileName));
        if (settings?.Rules == null || settings.Rules.Values.Any(r =>
            r == null || string.IsNullOrWhiteSpace(r.Name) || !Enum.IsDefined(r.Mode)))
            throw new InvalidDataException("Configuração inválida.");
        return settings;
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
        File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(this,
            new JsonSerializerOptions { WriteIndented = true }));
        File.Move(FileName + ".tmp", FileName, true);
    }
}

record Layouts(nint International, nint Korean)
{
    public static Layouts Installed()
    {
        // O idioma (metade baixa do HKL) pode ser pt-BR mesmo para KBDUSX.
        var key = @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Keyboard Layouts\00020409";
        var id = Convert.ToInt32(Registry.GetValue(key, "Layout Id", "0001") as string ?? "0001", 16);
        var handles = InputLanguage.InstalledInputLanguages.Cast<InputLanguage>().Select(i => i.Handle);
        return new(handles.FirstOrDefault(h => ((long)h >> 16 & 0xffff) == (0xf000 | id)),
                   handles.FirstOrDefault(h => ((long)h & 0xffff) == 0x0412));
    }
}
