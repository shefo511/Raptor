using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Raptor;

public sealed class AppearanceSettings
{
    public string Mode { get; set; } = "Light";
    public string Theme { get; set; } = "Frost";
}

public static class AppearanceManager
{
    private static readonly string SettingsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Raptor");
    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "appearance.json");
    private static readonly Dictionary<string, string> Palettes = new()
    {
        ["Frost"] = "#5278E8", ["Ocean"] = "#168FA8", ["Violet"] = "#8865D8",
        ["Rose"] = "#D56C91", ["Mint"] = "#299B79", ["Graphite"] = "#78869B"
    };

    private static FrameworkElement? _root;
    private static AppearanceSettings _settings = new();
    public static AppearanceSettings Current => _settings;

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
        if (!Palettes.ContainsKey(_settings.Theme)) _settings.Theme = "Frost";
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
        var accent = ParseColor(Palettes[_settings.Theme]);
        var resources = Application.Current.Resources;
        resources["AccentBrush"] = new SolidColorBrush(accent);
        resources["AccentSoftBrush"] = new SolidColorBrush(Color.FromArgb(0x32, accent.R, accent.G, accent.B));
        resources["AccentBorderBrush"] = new SolidColorBrush(Color.FromArgb(0x88, accent.R, accent.G, accent.B));
        resources["AccentForegroundBrush"] = new SolidColorBrush(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF));
    }

    private static Color ParseColor(string hex) => Color.FromArgb(0xFF,
        Convert.ToByte(hex.Substring(1, 2), 16),
        Convert.ToByte(hex.Substring(3, 2), 16),
        Convert.ToByte(hex.Substring(5, 2), 16));
}