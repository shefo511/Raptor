using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinRT.Interop;

namespace Raptor;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        SetWindowIcon();
        AppearanceManager.Initialize(ShellRoot);
        try { SystemBackdrop = new MicaBackdrop(); }
        catch { }
        RootNavigation.SelectedItem = RootNavigation.MenuItems[0];
        ContentFrame.Navigate(typeof(OverviewPage));
    }

    private void SetWindowIcon()
    {
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Raptor.ico");
            if (!File.Exists(iconPath)) return;
            var hwnd = WindowNative.GetWindowHandle(this);
            var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
            AppWindow.GetFromWindowId(windowId).SetIcon(iconPath);
        }
        catch
        {
            // The executable still carries the same icon; keep startup resilient if
            // the shell rejects a runtime window-icon update on an older Windows build.
        }
    }

    private void RootNavigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItemContainer?.Tag is not string tag) return;
        var page = tag switch
        {
            "overview" => typeof(OverviewPage),
            "feature1" => typeof(StorageHunterPage),
            "settings" => typeof(SettingsPage),
            _ => typeof(PlaceholderPage)
        };
        ContentFrame.Navigate(page, tag);
    }
}