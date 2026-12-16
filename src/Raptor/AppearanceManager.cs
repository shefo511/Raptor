using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Raptor;

public sealed class AppearanceSettings
{
    public string Mode { get; set; } = "Light";
    public string Theme { get; set; } = "Arctic";
}

public static class AppearanceManager
{
    private static readonly string SettingsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Raptor");
    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "appearance.json");

    private sealed record Palette(string Accent, string Foreground);
    private static readonly Dictionary<string, Palette> Palettes = new()
    {
        ["Arctic"] = new("#4F75F2", "#FFFFFFFF"),
        ["Royal"] = new("#5455D9", "#FFFFFFFF"),
        ["Ultraviolet"] = new("#8654DE", "#FFFFFFFF"),
        ["Aurora"] = new("#008F9A", "#FFFFFFFF"),
        ["Pacific"] = new("#087FAF", "#FFFFFFFF"),
        ["Emerald"] = new("#16865F", "#FFFFFFFF"),
        ["Jade"] = new("#159987", "#FFFFFFFF"),
        ["Sakura"] = new("#D4558D", "#FFFFFFFF"),
        ["Ruby"] = new("#C94058", "#FFFFFFFF"),
        ["Coral"] = new("#DF6955", "#FFFFFFFF"),
        ["Ember"] = new("#C45B32", "#FFFFFFFF"),
        ["Solar"] = new("#B78319", "#FF171B25"),
        ["Graphite"] = new("#66758B", "#FFFFFFFF"),
        ["Midnight"] = new("#354F91", "#FFFFFFFF"),
        ["Lime"] = new("#719B2B", "#FF151B12")
    };

    private static FrameworkElement? _root;
    private static AppearanceSettings _settings = new();
    public static AppearanceSettings Current => _settings;

    public static Color GetAccentColor(string theme) =>
        Palettes.TryGetValue(theme, out var palette) ? ParseColor(palette.Accent) : ParseColor(Palettes["Arctic"].Accent);

    public static void Initialize(FrameworkElement root)
    {
        _root = root;
        try
        {
            if (File.Exists(SettingsPath))
                _settings = JsonSerializer.Deserialize<AppearanceSettings>(File.ReadAllText(SettingsPath)) ?? new();
        }
        catch { _settings = new(); }

        if (_settings.Mode is not ("Light" or "Dark")) _settings.Mode = "Light";
        if (!Palettes.ContainsKey(_settings.Theme)) _settings.Theme = "Arctic";
        ApplyToWindow();
    }

    public static void ApplySettings(string mode, string theme)
    {
        if (mode is not ("Light" or "Dark") || !Palettes.ContainsKey(theme)) return;
        _settings = new AppearanceSettings { Mode = mode, Theme = theme };
        ApplyToWindow();
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(_settings));
        }
        catch { }
    }

    private static void ApplyToWindow()
    {
        if (_root is null) return;
        _root.RequestedTheme = _settings.Mode == "Dark" ? ElementTheme.Dark : ElementTheme.Light;
        var palette = Palettes[_settings.Theme];
        var accent = ParseColor(palette.Accent);
        var foreground = ParseColor(palette.Foreground);
        var softAlpha = _settings.Mode == "Dark" ? (byte)0x45 : (byte)0x22;
        SetBrush("AccentBrush", accent);
        SetBrush("AccentSoftBrush", Color.FromArgb(softAlpha, accent.R, accent.G, accent.B));
        SetBrush("AccentBorderBrush", Color.FromArgb(0x88, accent.R, accent.G, accent.B));
        SetBrush("AccentForegroundBrush", foreground);
        SetBrush("NavigationSelectedBrush", Color.FromArgb(softAlpha, accent.R, accent.G, accent.B));
        SetBrush("NavigationSelectedTextBrush", accent);
        SetBrush("ChipBrush", Color.FromArgb(softAlpha, accent.R, accent.G, accent.B));
        SetBrush("ChipTextBrush", accent);
    }

    private static void SetBrush(string key, Color color)
    {
        if (Application.Current.Resources[key] is SolidColorBrush brush)
            brush.Color = color;
        else
            Application.Current.Resources[key] = new SolidColorBrush(color);
    }

    private static Color ParseColor(string hex) => Color.FromArgb(0xFF,
        Convert.ToByte(hex.Substring(1, 2), 16),
        Convert.ToByte(hex.Substring(3, 2), 16),
        Convert.ToByte(hex.Substring(5, 2), 16));
}