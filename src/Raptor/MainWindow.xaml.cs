using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Raptor;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        AppearanceManager.Initialize(ShellRoot);

        try
        {
            SystemBackdrop = new MicaBackdrop();
        }
        catch
        {
            // Keep the themed solid/acrylic surfaces as a safe fallback.
        }

        RootNavigation.SelectedItem = RootNavigation.MenuItems[0];
        ContentFrame.Navigate(typeof(OverviewPage));
    }

    private void RootNavigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItemContainer?.Tag is not string tag)
            return;

        Type page = tag switch
        {
            "overview" => typeof(OverviewPage),
            "settings" => typeof(SettingsPage),
            _ => typeof(PlaceholderPage)
        };

        ContentFrame.Navigate(page, tag);
    }
}