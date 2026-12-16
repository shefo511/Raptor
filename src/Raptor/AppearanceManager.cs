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
    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Raptor");
    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "appearance.json");

    private static readonly Dictionary<string, (string Name, string Color)> Palettes = new()
    {
        ["Frost"] = ("Frost", "#5278E8"),
        ["Ocean"] = ("Ocean", "#168FA8"),
        ["Violet"] = ("Violet", "#8865D8"),
        ["Rose"] = ("Rose", "#D56C91"),
        ["Mint"] = ("Mint", "#299B79"),
        ["Graphite"] = ("Graphite", "#78869B")
    };

    private static FrameworkElement? _root;
    private static AppearanceSettings _settings = new();

    public static AppearanceSettings Current => _settings;
    public static IReadOnlyList<string> ThemeNames => Palettes.Keys.ToList();

    public static void Initialize(FrameworkElement root)
    {
        _root = root;
        try
        {
            if (File.Exists(SettingsPath))
            {
                var loaded = JsonSerializer.Deserialize<AppearanceSettings>(File.ReadAllText(SettingsPath));
                if (loaded is not null)
                    _settings = loaded;
            }
        }
        catch
        {
            _settings = new AppearanceSettings();
        }

        if (_settings.Mode is not ("Light" or "Dark"))
            _settings.Mode = "Light";
        if (!Palettes.ContainsKey(_settings.Theme))
            _settings.Theme = "Frost";

        Apply();
    }

    public static void SetMode(string mode)
    {
        if (mode is not ("Light" or "Dark"))
            return;

        _settings.Mode = mode;
        Apply();
        Save();
    }

    public static void SetTheme(string theme)
    {
        if (!Palettes.ContainsKey(theme))
            return;

        _settings.Theme = theme;
        Apply();
        Save();
    }

    private static void Apply()
    {
        if (_root is null)
            return;

        _root.RequestedTheme = _settings.Mode == "Dark" ? ElementTheme.Dark : ElementTheme.Light;

        var accent = ParseColor(Palettes[_settings.Theme].Color);
        var accentSoft = Color.FromArgb(0x32, accent.R, accent.G, accent.B);
        var accentBorder = Color.FromArgb(0x88, accent.R, accent.G, accent.B);

        var resources = Application.Current.Resources;
        resources["AccentBrush"] = new SolidColorBrush(accent);
        resources["AccentSoftBrush"] = new SolidColorBrush(accentSoft);
        resources["AccentBorderBrush"] = new SolidColorBrush(accentBorder);
        resources["AccentForegroundBrush"] = new SolidColorBrush(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF));
    }

    private static Color ParseColor(string hex)
    {
        return Color.FromArgb(
            0xFF,
            Convert.ToByte(hex.Substring(1, 2), 16),
            Convert.ToByte(hex.Substring(3, 2), 16),
            Convert.ToByte(hex.Substring(5, 2), 16));
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(_settings));
        }
        catch
        {
            // Appearance preferences are best-effort; never prevent the app from opening.
        }
    }
}