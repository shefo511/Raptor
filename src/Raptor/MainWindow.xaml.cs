using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Raptor;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Keep startup independent of optional OS-specific backdrop/composition support.
        RootNavigation.SelectedItem = RootNavigation.MenuItems[0];
        ContentFrame.Navigate(typeof(OverviewPage));
    }

    private void RootNavigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItemContainer?.Tag is not string tag) return;
        Type page = tag == "overview" ? typeof(OverviewPage) : typeof(PlaceholderPage);
        ContentFrame.Navigate(page, tag);
    }
}
