using System;
using System.IO;
using System.Text.Json;

namespace MemeText;

/// <summary>All user-facing settings. Persisted to %APPDATA%\MemeText\settings.json
/// so the next run starts from whatever you used last.</summary>
public sealed record MemeSettings
{
    public string Text { get; init; } = "";
    public string FontFamily { get; init; } = "Impact";
    public bool Bold { get; init; }
    public bool AllCaps { get; init; } = true;
    public int FontSize { get; init; } = 72;          // pixels
    public int WrapWidthPercent { get; init; } = 90;  // of selection width
    public double PositionX { get; init; }            // -1..1, centre of selection = 0
    public double PositionY { get; init; } = -0.7;    // near the top, classic meme spot
    public int TextColor { get; init; } = 0xFFFFFF;   // 0xRRGGBB
    public int OutlineColor { get; init; } = 0x000000;
    public bool LockOutline { get; init; } = true;    // locked = 5% of font size
    public double OutlinePercent { get; init; } = 5.0;
    public bool Shadow { get; init; } = true;
    public int ShadowColor { get; init; } = 0x000000;
    public int ShadowOpacity { get; init; } = 70;     // percent
    public int ShadowDistance { get; init; } = 8;     // pixels
    public double ShadowAngle { get; init; } = -90;   // degrees, 0 = right, -90 = straight down
    public int ShadowBlur { get; init; } = 4;         // pixels

    public const double LockedOutlinePercent = 5.0;
    public double EffectiveOutlinePercent => LockOutline ? LockedOutlinePercent : OutlinePercent;

    static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MemeText", "settings.json");

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static MemeSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<MemeSettings>(File.ReadAllText(FilePath), Json) ?? new();
        }
        catch { /* corrupt or unreadable: fall back to defaults */ }
        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
            File.Move(tmp, FilePath, overwrite: true);
        }
        catch { /* never let a settings write break the effect */ }
    }
}
