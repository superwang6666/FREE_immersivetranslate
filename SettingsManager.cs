using System;
using System.IO;
using System.Text.Json;

namespace LiteTrans;

public enum GenerationMode
{
    ItemName           = 0,  // A: 物品命名
    SkillName          = 1,  // B: 技能命名
    ItemDescription    = 2,  // C: 物品描述
    BackgroundStory    = 3,  // D: 背景故事
    ActivityDescription = 4, // E: 活动说明
    FeatureUnlockGuide = 5,  // F: 功能开启说明
}

public record AppSettings
{
    public string         ApiKey      { get; init; } = string.Empty;
    public string         BaseUrl     { get; init; } = "https://api.anthropic.com";
    public string         ModelName   { get; init; } = "claude-3-5-haiku-20241022";
    public GenerationMode CurrentMode { get; init; } = GenerationMode.ItemName;

    // Hotkey settings
    public bool           UseCustomHotkey { get; init; } = false;
    public HotkeyModifier HotkeyModifiers { get; init; } = HotkeyModifier.Control;
    public string         HotkeyKeyName   { get; init; } = "D3";
}

[Flags]
public enum HotkeyModifier
{
    None    = 0,
    Alt     = 1,
    Control = 2,
    Shift   = 4,
    Win     = 8
}

/// <summary>
/// Persists application settings to %APPDATA%\LiteTrans\settings.json.
/// </summary>
public static class SettingsManager
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "LiteTrans",
        "settings.json");

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new AppSettings();
            string json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOpts) ?? new AppSettings();
        }
        catch
        {
            // Corrupted or inaccessible file — return safe default.
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, JsonOpts));
    }
}
