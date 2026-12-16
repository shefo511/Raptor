using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Velopack;
using Velopack.Sources;

namespace Raptor;

public sealed partial class PlaceholderPage : Page
{
    private UpdateManager? _updateManager;
    private UpdateInfo? _pendingUpdate;

    public PlaceholderPage() { InitializeComponent(); }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        var tag = e.Parameter as string ?? "feature1";
        PageTitle.Text = tag switch { "feature1" => "Feature 1", "feature2" => "Feature 2", "feature3" => "Feature 3", "feature4" => "Feature 4", "settings" => "Settings", "about" => "About Raptor", _ => "Raptor" };
        Eyebrow.Text = tag == "settings" ? "PREFERENCES" : tag == "about" ? "THE PROJECT" : "WORKSPACE";
        UpdatePanel.Visibility = tag == "about" ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void CheckForUpdates_Click(object sender, RoutedEventArgs e)
    {
        CheckUpdatesButton.IsEnabled = false;
        InstallUpdateButton.Visibility = Visibility.Collapsed;
        UpdateStatus.Text = "Checking GitHub for updates…";

        try
        {
            _updateManager = new UpdateManager(new GithubSource("https://github.com/shefo511/Raptor", null, false));
            if (!_updateManager.IsInstalled)
            {
                UpdateStatus.Text = "In-app updates are enabled after installing Raptor with the official Raptor-Setup.exe installer.";
                return;
            }

            _pendingUpdate = await _updateManager.CheckForUpdatesAsync();
            if (_pendingUpdate is null)
            {
                UpdateStatus.Text = "You're up to date. No newer version is available.";
                return;
            }

            UpdateStatus.Text = $"Raptor {_pendingUpdate.TargetFullRelease.Version} is available. Download and install it now?";
            InstallUpdateButton.Visibility = Visibility.Visible;
        }
        catch (Exception)
        {
            UpdateStatus.Text = "Couldn't check for updates. Check your internet connection and try again.";
        }
        finally
        {
            CheckUpdatesButton.IsEnabled = true;
        }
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
            {
                DispatcherQueue.TryEnqueue(() => UpdateStatus.Text = $"Downloading update… {progress}%");
            });

            UpdateStatus.Text = "Update downloaded. Restarting Raptor to finish installation…";
            _updateManager.ApplyUpdatesAndRestart(_pendingUpdate.TargetFullRelease);
        }
        catch (Exception)
        {
            UpdateStatus.Text = "The update couldn't be installed. Please try again later.";
            InstallUpdateButton.IsEnabled = true;
            CheckUpdatesButton.IsEnabled = true;
        }
    }
}
