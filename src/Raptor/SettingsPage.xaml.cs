using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Velopack;
using Velopack.Sources;

namespace Raptor;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        SettingsCategories.SelectedIndex = 0;
        LightModeButton.IsChecked = AppearanceManager.Current.Mode == "Light";
        DarkModeButton.IsChecked = AppearanceManager.Current.Mode == "Dark";
        for (var i = 0; i < ThemeSelector.Items.Count; i++)
            if (ThemeSelector.Items[i] is ComboBoxItem item && item.Tag is string tag && tag == AppearanceManager.Current.Theme)
            {
                ThemeSelector.SelectedIndex = i;
                break;
            }
        UpdateThemePreview();
    }

    private void SettingsCategories_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SettingsCategories.SelectedItem is not ListViewItem item || item.Tag is not string category) return;
        AppearancePanel.Visibility = category == "appearance" ? Visibility.Visible : Visibility.Collapsed;
        UpdatesPanel.Visibility = category == "updates" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateThemePreview();

    private void UpdateThemePreview()
    {
        var item = ThemeSelector.SelectedItem as ComboBoxItem;
        var theme = item?.Tag as string ?? "Arctic";
        ThemePreview.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(AppearanceManager.GetAccentColor(theme));
        ThemePreviewName.Text = (item?.Content as FrameworkElement) is StackPanel panel && panel.Children.Count > 1 && panel.Children[1] is TextBlock label
            ? label.Text : theme;
    }

    private void ApplyAppearance_Click(object sender, RoutedEventArgs e)
    {
        var mode = DarkModeButton.IsChecked == true ? "Dark" : "Light";
        var theme = (ThemeSelector.SelectedItem as ComboBoxItem)?.Tag as string ?? "Arctic";
        AppearanceManager.ApplySettings(mode, theme);
        AppearanceStatus.Text = "Appearance applied and saved.";
    }

    private UpdateManager? _updateManager;
    private UpdateInfo? _pendingUpdate;

    private async void CheckForUpdates_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdatesButton.IsEnabled = false;
        InstallUpdateButton.Visibility = Visibility.Collapsed;
        UpdateStatus.Text = "Checking for updates…";
        try
        {
            _updateManager = new UpdateManager(new GithubSource("https://github.com/shefo511/Raptor", null, false));
            if (!_updateManager.IsInstalled)
            {
                UpdateStatus.Text = "In-app updates are available after installing Raptor with the official setup installer.";
                return;
            }
            _pendingUpdate = await _updateManager.CheckForUpdatesAsync();
            if (_pendingUpdate is null) UpdateStatus.Text = "You're up to date. No newer version is available.";
            else
            {
                UpdateStatus.Text = $"Raptor {_pendingUpdate.TargetFullRelease.Version} is available.";
                InstallUpdateButton.Visibility = Visibility.Visible;
            }
        }
        catch { UpdateStatus.Text = "Couldn't check for updates. Check your internet connection and try again."; }
        finally { CheckUpdatesButton.IsEnabled = true; }
    }

    private async void InstallUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_updateManager is null || _pendingUpdate is null) return;
        InstallUpdateButton.IsEnabled = false;
        CheckUpdatesButton.IsEnabled = false;
        UpdateStatus.Text = "Downloading update…";
        try
        {
            await _updateManager.DownloadUpdatesAsync(_pendingUpdate, progress =>
                DispatcherQueue.TryEnqueue(() => UpdateStatus.Text = $"Downloading update… {progress}%"));
            UpdateStatus.Text = "Update downloaded. Restarting Raptor…";
            _updateManager.ApplyUpdatesAndRestart(_pendingUpdate.TargetFullRelease);
        }
        catch
        {
            UpdateStatus.Text = "The update couldn't be installed. Please try again later.";
            InstallUpdateButton.IsEnabled = true;
            CheckUpdatesButton.IsEnabled = true;
        }
    }
}