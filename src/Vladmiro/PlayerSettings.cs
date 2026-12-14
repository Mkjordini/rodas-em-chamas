using Microsoft.Xna.Framework.Input;
using System.Text.Json;

namespace Vladmiro;

public sealed class PlayerSettings
{
    public Keys MoveUp { get; set; } = Keys.W;
    public Keys MoveDown { get; set; } = Keys.S;
    public Keys MoveLeft { get; set; } = Keys.A;
    public Keys MoveRight { get; set; } = Keys.D;
    public Keys Drift { get; set; } = Keys.LeftShift;
    public Keys Dash { get; set; } = Keys.Space;

    public bool MusicEnabled { get; set; } = true;
    public bool SfxEnabled { get; set; } = true;
    public bool ScreenShake { get; set; } = true;

    private static string SavePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RodaEmChamas", "settings.json");

    public static PlayerSettings Load()
    {
        try
        {
            if (!File.Exists(SavePath)) return new PlayerSettings();
            var settings = JsonSerializer.Deserialize<PlayerSettings>(File.ReadAllText(SavePath)) ?? new PlayerSettings();
            settings.Sanitize();
            return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new PlayerSettings();
        }
    }

    private void Sanitize()
    {
        var defaults = new PlayerSettings();
        if (MoveUp == MoveDown) { MoveUp = defaults.MoveUp; MoveDown = defaults.MoveDown; }
        if (MoveLeft == MoveRight) { MoveLeft = defaults.MoveLeft; MoveRight = defaults.MoveRight; }
        if (Drift == Dash || Drift == Keys.None) Drift = defaults.Drift;
        if (Dash == Keys.None) Dash = defaults.Dash;
    }

    public void Save()
    {
        string temporary = SavePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, SavePath, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Falha ao salvar configuracoes: {ex.Message}");
        }
    }

    public static string KeyLabel(Keys key) => key switch
    {
        Keys.Space => "Espaco",
        Keys.LeftShift => "Shift Esq",
        Keys.RightShift => "Shift Dir",
        Keys.LeftControl => "Ctrl Esq",
        Keys.RightControl => "Ctrl Dir",
        Keys.Up => "Seta Cima",
        Keys.Down => "Seta Baixo",
        Keys.Left => "Seta Esq",
        Keys.Right => "Seta Dir",
        Keys.OemComma => ",",
        Keys.OemPeriod => ".",
        Keys.OemMinus => "-",
        Keys.None => "(nenhuma)",
        _ => key.ToString() is var name && name.Length == 2 && name[0] == 'D' && char.IsDigit(name[1]) ? name[1].ToString() : name
    };

    public string MoveLabel() => $"{KeyLabel(MoveUp)}/{KeyLabel(MoveLeft)}/{KeyLabel(MoveDown)}/{KeyLabel(MoveRight)}";
    public string DriftLabel() => KeyLabel(Drift);
    public string DashLabel() => KeyLabel(Dash);
}
