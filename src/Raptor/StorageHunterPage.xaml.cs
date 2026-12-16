using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Raptor;

public sealed partial class StorageHunterPage : Page
{
    private readonly StorageHunterService _service = new();
    private readonly ObservableCollection<StorageEntry> _backupEntries = [];
    private readonly ObservableCollection<StorageEntry> _cleanEntries = [];
    private readonly ObservableCollection<CleanupGroup> _cleanGroups = [];
    private readonly ObservableCollection<StorageEntry> _optionEntries = [];
    private bool _hibernateEnabled;
    private bool _updatingSelectAll;

    public StorageHunterPage()
    {
        InitializeComponent();
        BackupList.ItemsSource = _backupEntries;
        CleanList.ItemsSource = _cleanGroups;
        OptionsList.ItemsSource = _optionEntries;
        LoadDrives();
        RefreshHibernateStatus();
        RefreshDriveSummary();
        _ = RefreshVirtualMemoryStatusAsync();
    }

    private void LoadDrives()
    {
        var drives = _service.GetDestinationDrives();
        BackupDriveCombo.ItemsSource = drives;
        if (drives.Count > 0) BackupDriveCombo.SelectedIndex = 0;
    }

    private void RefreshDriveSummary()
    {
        try
        {
            var (total, free) = _service.GetSystemDriveSpace();
            var used = total - free;
            DriveTitle.Text = $"System drive · {StorageEntry.FormatSize(used)} used";
            DriveDetails.Text = $"{StorageEntry.FormatSize(free)} free of {StorageEntry.FormatSize(total)}";
            DriveUsageBar.Value = total > 0 ? used * 100d / total : 0;
        }
        catch (Exception ex)
        {
            DriveTitle.Text = "System drive unavailable";
            DriveDetails.Text = ex.Message;
        }
    }

    private void RefreshHibernateStatus()
    {
        _hibernateEnabled = _service.IsHibernateEnabled();
        HibernateStatus.Text = _hibernateEnabled ? "Enabled · uses disk space for hibernation" : "Disabled · hiberfil.sys is not present";
        HibernateButton.Content = _hibernateEnabled ? "Disable Hibernate" : "Enable Hibernate";
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        ScanButton.IsEnabled = false;
        StatusText.Text = "Scanning C:… Folder contents are grouped under their parent folders.";
        try
        {
            await LoadScanResultsAsync();
            StatusText.Text = "Scan complete. Review each tab before taking action.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Scan failed: {ex.Message}";
        }
        finally
        {
            ScanButton.IsEnabled = true;
        }
    }

    private async Task LoadScanResultsAsync()
    {
        var found = await _service.ScanAsync();
        _backupEntries.Clear();
        _cleanEntries.Clear();
        _cleanGroups.Clear();
        _optionEntries.Clear();

        foreach (var entry in found)
        {
            if (entry.CanBackup) _backupEntries.Add(entry);
            else if (entry.CanClean) _cleanEntries.Add(entry);
            else _optionEntries.Add(entry);
        }

        foreach (var category in _cleanEntries.GroupBy(x => x.Category).OrderBy(g => g.Key))
            _cleanGroups.Add(new CleanupGroup(category.Key, category.ToList()));

        var cleanSize = _cleanEntries.Sum(x => x.SizeBytes);
        ResultsSummary.Text = $"{_backupEntries.Count} backup folders · {_cleanEntries.Count} cleanup items · {_optionEntries.Count} analysis items";
        CleanSummary.Text = $"{_cleanEntries.Count} items · {StorageEntry.FormatSize(cleanSize)}";
        _updatingSelectAll = true;
        SelectAllCleanCheckBox.IsChecked = false;
        _updatingSelectAll = false;
        RefreshDriveSummary();
    }

    private async void Backup_Click(object sender, RoutedEventArgs e)
    {
        var selected = _backupEntries.Where(x => x.IsSelected).ToList();
        if (selected.Count == 0)
        {
            await ShowMessageAsync("Nothing selected", "Select one or more folders. Expand a folder to review its contents first.");
            return;
        }
        if (BackupDriveCombo.SelectedItem is not StorageDrive drive)
        {
            await ShowMessageAsync("Choose a destination", "Select a fixed or removable partition other than the system drive.");
            return;
        }

        var estimate = selected.Sum(x => x.SizeBytes);
        var confirm = await ConfirmAsync("Copy and verify personal files?",
            $"Raptor will copy {selected.Count} folder(s) to {Path.Combine(drive.Root, "RAPTOR_Storage_BackUP")} and verify each copied file with SHA-256. Original files will NOT be deleted. Estimated data: {StorageEntry.FormatSize(estimate)}.");
        if (confirm != ContentDialogResult.Primary) return;

        try
        {
            StatusText.Text = "Preparing verified backup…";
            var progress = new Progress<string>(message => StatusText.Text = message);
            var copied = await _service.BackupFoldersAsync(selected, drive.Root, progress);
            StatusText.Text = $"Backup verified: {StorageEntry.FormatSize(copied)} copied. Originals remain on C:.";
            await ShowMessageAsync("Backup complete", $"{StorageEntry.FormatSize(copied)} copied and verified. Original files were not changed.");
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Backup stopped: {ex.Message}";
            await ShowMessageAsync("Backup not completed", $"{ex.Message}\nOriginal files were not deleted. Already verified copies remain in the backup folder.");
        }
    }

    private void SelectAllClean_Checked(object sender, RoutedEventArgs e)
    {
        if (_updatingSelectAll) return;
        foreach (var entry in _cleanEntries.Where(x => !x.IsRaptorBackup)) entry.IsSelected = true;
        CleanList.ItemsSource = null;
        CleanList.ItemsSource = _cleanGroups;
    }

    private void SelectAllClean_Unchecked(object sender, RoutedEventArgs e)
    {
        if (_updatingSelectAll) return;
        foreach (var entry in _cleanEntries) entry.IsSelected = false;
        CleanList.ItemsSource = null;
        CleanList.ItemsSource = _cleanGroups;
    }

    private async void Clean_Click(object sender, RoutedEventArgs e)
    {
        var selected = _cleanEntries.Where(x => x.IsSelected).ToList();
        if (selected.Count == 0)
        {
            await ShowMessageAsync("Nothing selected", "Select one or more cleanup locations first.");
            return;
        }

        var estimate = selected.Sum(x => x.SizeBytes);
        var includesRecycleBin = selected.Any(x => x.IsRecycleBin);
        var includesRaptorBackup = selected.Any(x => x.IsRaptorBackup);
        var warningParts = new List<string>();
        if (includesRecycleBin) warningParts.Add("Selected Recycle Bin items will be permanently deleted.");
        if (includesRaptorBackup) warningParts.Add("The selected Raptor backup folder(s) and all copied files will be permanently deleted. Original source files outside the backup are not changed.");
        var warning = warningParts.Count == 0 ? "" : " " + string.Join(" ", warningParts);
        var confirm = await ConfirmAsync("Clean selected items?",
            $"Raptor will clean {selected.Count} selected location(s). Locked and protected cache files will be skipped. Estimated size: {StorageEntry.FormatSize(estimate)}.{warning}");
        if (confirm != ContentDialogResult.Primary) return;

        try
        {
            StatusText.Text = "Cleaning selected locations…";
            var progress = new Progress<string>(message => StatusText.Text = message);
            var removed = await _service.CleanSelectedAsync(selected, progress);
            long systemRemovedBytes = 0;
            var systemSkippedItems = 0;
            var systemSamples = new List<string>();
            string? systemRetryNotice = null;

            if (removed.HasAccessDenied)
            {
                var retryTargets = selected
                    .Select(GetPrivilegedCleanupTarget)
                    .Where(target => target is not null)
                    .Distinct(StringComparer.Ordinal)
                    .Cast<string>()
                    .ToList();

                if (retryTargets.Count > 0 &&
                    await ConfirmAsync("Retry temporary files with SYSTEM privileges?",
                        "Raptor can make a separate retry through its protected Windows service. This is limited to the selected user/Windows temporary folders. It will not take ownership, change file permissions, force-unlock files, or delete files that are still in use. Continue?") == ContentDialogResult.Primary)
                {
                    foreach (var target in retryTargets)
                    {
                        try
                        {
                            StatusText.Text = $"Retrying {target} with SYSTEM privileges…";
                            var privileged = await PrivilegedCleanupClient.CleanAsync(target);
                            if (!privileged.Success)
                                throw new InvalidOperationException(privileged.Error ?? "The privileged cleanup request failed.");
                            systemRemovedBytes += privileged.RemovedBytes;
                            systemSkippedItems += privileged.SkippedItems;
                            systemSamples.AddRange(privileged.FailureSamples);
                        }
                        catch (Exception ex)
                        {
                            systemRetryNotice = $"SYSTEM retry unavailable: {ex.Message}. Install or repair Raptor using the latest setup package, then retry.";
                            break;
                        }
                    }
                }
            }

            var totalRemoved = removed.RemovedBytes + systemRemovedBytes;
            StatusText.Text = $"Cleanup finished. {StorageEntry.FormatSize(totalRemoved)} removed.";
            var details = removed.FailureSamples.Count == 0 ? "" : "\n\nInitial cleanup examples:\n" + string.Join("\n", removed.FailureSamples);
            if (systemSamples.Count > 0)
                details += "\n\nSYSTEM retry examples:\n" + string.Join("\n", systemSamples.Take(5));
            if (!string.IsNullOrWhiteSpace(systemRetryNotice))
                details += "\n\n" + systemRetryNotice;
            var summary = $"{StorageEntry.FormatSize(removed.RemovedBytes)} removed during normal cleanup. {removed.SkippedItems} item(s) were skipped in that pass.";
            if (systemRemovedBytes > 0 || systemSkippedItems > 0)
                summary += $"\nSYSTEM retry: {StorageEntry.FormatSize(systemRemovedBytes)} additionally removed; {systemSkippedItems} still skipped.";
            if (!string.IsNullOrWhiteSpace(systemRetryNotice))
                summary += "\n" + systemRetryNotice;
            await ShowMessageAsync("Cleanup finished", summary + details);
            await LoadScanResultsAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Cleanup stopped: {ex.Message}";
            await ShowMessageAsync("Cleanup stopped", ex.Message);
        }
    }

    private static string? GetPrivilegedCleanupTarget(StorageEntry entry)
    {
        try
        {
            var path = Path.GetFullPath(entry.Path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var userTemp = Path.GetFullPath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Local", "Temp")).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var windowsTemp = Path.GetFullPath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (string.Equals(path, userTemp, StringComparison.OrdinalIgnoreCase)) return "UserTemp";
            if (string.Equals(path, windowsTemp, StringComparison.OrdinalIgnoreCase)) return "WindowsTemp";
        }
        catch { }
        return null;
    }

    private async Task RefreshVirtualMemoryStatusAsync()
    {
        try
        {
            var status = await VirtualMemoryManager.GetStatusAsync();
            VirtualMemoryStatus.Text = $"Pagefile.sys: {StorageEntry.FormatSize(status.PageFileBytes)} · Swapfile.sys: {StorageEntry.FormatSize(status.SwapFileBytes)}\nConfiguration: {(status.AutomaticManaged ? "Windows-managed automatically" : status.PageFileBytes > 0 ? "Custom/manual or pending restart" : "Disabled or pending restart")}.";
            VirtualMemoryButton.IsEnabled = !status.AutomaticManaged;
            VirtualMemoryButton.Content = status.AutomaticManaged ? "Already Windows-managed" : "Restore Windows-managed size";
            DisablePagingFileButton.IsEnabled = true;
        }
        catch (Exception ex) { VirtualMemoryStatus.Text = $"Could not read virtual-memory configuration: {ex.Message}"; VirtualMemoryButton.IsEnabled = false; DisablePagingFileButton.IsEnabled = false; }
    }

    private async void VirtualMemory_Click(object sender, RoutedEventArgs e)
    {
        if (await ConfirmAsync("Restore Windows-managed virtual memory?", "Raptor will tell Windows to manage the paging file automatically again. This does not delete pagefile.sys or swapfile.sys. Windows may need a restart before the new setting takes effect. This is the recommended safe configuration.") != ContentDialogResult.Primary) return;
        VirtualMemoryButton.IsEnabled = false;
        try
        {
            await VirtualMemoryManager.SetAutomaticManagedAsync();
            await RefreshVirtualMemoryStatusAsync();
            StatusText.Text = "Virtual memory is set to Windows-managed. Restart Windows to apply the configuration.";
            await ShowMessageAsync("Virtual memory setting updated", "Windows automatic pagefile management is enabled. Pagefile.sys and Swapfile.sys remain under Windows control. Restart Windows to apply the setting.");
        }
        catch (Exception ex) { await RefreshVirtualMemoryStatusAsync(); StatusText.Text = $"Virtual memory setting failed: {ex.Message}"; await ShowMessageAsync("Could not update virtual memory", ex.Message); }
    }

    private async void DisablePagingFile_Click(object sender, RoutedEventArgs e)
    {
        if (await ConfirmAsync("Disable the Windows paging file?",
            "Raptor will disable automatic paging-file management and remove configured pagefile entries using Windows management APIs. Windows applies this at the next restart; the active pagefile.sys will not be deleted while Windows is running. Disabling a pagefile can cause applications or Windows to fail when RAM is exhausted and can prevent some crash dumps. Swapfile.sys is controlled by Windows separately and may remain. Continue only if you understand these risks.") != ContentDialogResult.Primary) return;

        DisablePagingFileButton.IsEnabled = false;
        VirtualMemoryButton.IsEnabled = false;
        try
        {
            await VirtualMemoryManager.DisablePagingFileAsync();
            await RefreshVirtualMemoryStatusAsync();
            StatusText.Text = "Paging-file settings disabled. Restart Windows to apply; active system files are not deleted while Windows is running.";
            await ShowMessageAsync("Paging-file settings updated",
                "Windows confirmed that automatic management is off and no pagefile settings remain. Restart Windows to apply. Raptor did not delete pagefile.sys or swapfile.sys directly; Windows controls when those files are removed.");
        }
        catch (Exception ex)
        {
            await RefreshVirtualMemoryStatusAsync();
            StatusText.Text = $"Could not disable paging-file settings: {ex.Message}";
            await ShowMessageAsync("Could not update virtual memory", ex.Message);
        }
    }

    private async void Hibernate_Click(object sender, RoutedEventArgs e)
    {
        var enabling = !_hibernateEnabled;
        var message = enabling
            ? "Enable Hibernate? Windows will recreate hiberfil.sys and use disk space. Fast Startup may also become available."
            : "Disable Hibernate? Windows will remove hiberfil.sys and may also disable Fast Startup. Hibernate will no longer be available until re-enabled.";
        if (await ConfirmAsync(enabling ? "Enable Hibernate?" : "Disable Hibernate?", message) != ContentDialogResult.Primary) return;

        try
        {
            StatusText.Text = "Windows may ask for administrator approval…";
            var result = await _service.SetHibernateAsync(enabling);
            RefreshHibernateStatus();
            RefreshDriveSummary();
            StatusText.Text = result ? "Hibernate setting updated." : "Windows did not confirm the requested Hibernate state.";
            await ShowMessageAsync("Hibernate setting", result ? "The Hibernate setting was updated successfully." : "The requested state could not be verified. Check Windows power settings.");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            StatusText.Text = "Administrator approval was cancelled.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Hibernate change failed: {ex.Message}";
            await ShowMessageAsync("Unable to change Hibernate", ex.Message);
        }
    }

    private async Task<ContentDialogResult> ConfirmAsync(string title, string message)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            PrimaryButtonText = "Continue",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot
        };
        return await dialog.ShowAsync();
    }

    private async Task ShowMessageAsync(string title, string message)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            CloseButtonText = "OK",
            XamlRoot = XamlRoot
        };
        await dialog.ShowAsync();
    }
}
public sealed class CleanupGroup
{
    public string Name { get; }
    public IReadOnlyList<StorageEntry> Items { get; }
    public string SizeLabel => StorageEntry.FormatSize(Items.Sum(x => x.SizeBytes));

    public CleanupGroup(string name, IReadOnlyList<StorageEntry> items)
    {
        Name = name;
        Items = items;
    }
}
