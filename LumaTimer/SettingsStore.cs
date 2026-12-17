using System;
using System.IO;
using System.Text.Json;
namespace LumaTimer;
public sealed class TimerSettings
{
    public int DurationSeconds { get; set; } = 1500;
    public bool AlwaysOnTop { get; set; } = true;
    public bool BellEnabled { get; set; } = true;
    public bool AcrylicFrosting { get; set; } = true;
    public double? Left { get; set; }
    public double? Top { get; set; }
}
public static class SettingsStore
{
    private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LumaTimer");
    private static readonly string FileName = Path.Combine(Folder, "settings.json");
    public static TimerSettings Load()
    {
        try { var s = JsonSerializer.Deserialize<TimerSettings>(File.ReadAllText(FileName)); if (s != null) { s.DurationSeconds = Math.Clamp(s.DurationSeconds, 1, 5999); return s; } } catch (Exception) { }
        return new();
    }
    public static void Save(TimerSettings settings)
    {
        try { Directory.CreateDirectory(Folder); string temp = FileName + ".tmp"; File.WriteAllText(temp, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true })); File.Move(temp, FileName, true); } catch (Exception) { }
    }
}