using System;
using System.IO;
using System.Text.Json;

namespace PasswordGen;

public class AppSettings
{
    public int Length { get; set; } = 12;
    public bool Digits { get; set; } = true;
    public bool Upper { get; set; } = true;
    public bool Lower { get; set; } = true;
    public bool Special { get; set; } = true;
    public bool HideOnBlur { get; set; }
}

/// <summary>
/// Настройки приложения (секреты не сохраняются — история живёт только в памяти).
/// </summary>
public static class AppSettingsStore
{
    public static AppSettings Settings { get; } = Load();

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PasswordGen", "settings.json");

    private static AppSettings Load()
    {
        try
        {
            var json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(Settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // настройки не критичны — молча игнорируем ошибки записи
        }
    }
}
