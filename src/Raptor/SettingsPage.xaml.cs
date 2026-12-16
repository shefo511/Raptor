using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Raptor;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        LightModeButton.IsChecked = AppearanceManager.Current.Mode == "Light";
        DarkModeButton.IsChecked = AppearanceManager.Current.Mode == "Dark";

        for (var i = 0; i < ThemeSelector.Items.Count; i++)
        {
            if (ThemeSelector.Items[i] is ComboBoxItem item &&
                item.Tag is string tag &&
                tag == AppearanceManager.Current.Theme)
            {
                ThemeSelector.SelectedIndex = i;
                break;
            }
        }
    }

    private void Mode_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string mode })
            AppearanceManager.SetMode(mode);
    }

    private void Theme_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ThemeSelector.SelectedItem is ComboBoxItem { Tag: string theme })
            AppearanceManager.SetTheme(theme);
    }
}