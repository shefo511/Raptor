using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Raptor;

public sealed partial class StorageHunterPage : Page
{
    private readonly StorageHunterService _service = new();
    private readonly ObservableCollection<StorageEntry> _entries = [];
    private bool _hibernateEnabled;

    public StorageHunterPage()
    {
        InitializeComponent();
        ResultsList.ItemsSource = _entries;
        LoadDrives();
        RefreshHibernateStatus();
        RefreshDriveSummary();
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
            var percent = total > 0 ? used * 100d / total : 0;
            DriveTitle.Text = $"System drive · {StorageEntry.FormatSize(used)} used";
            DriveDetails.Text = $"{StorageEntry.FormatSize(free)} free of {StorageEntry.FormatSize(total)}";
            DriveUsageBar.Value = percent;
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
        HibernateStatus.Text = _hibernateEnabled ? "Hibernate is enabled" : "Hibernate is disabled";
        HibernateButton.Content = _hibernateEnabled ? "Disable Hibernate" : "Enable Hibernate";
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        ScanButton.IsEnabled = false;
        StatusText.Text = "Scanning C:… Large folders may take a little time.";
        try
        {
            var found = await _service.ScanAsync();
            _entries.Clear();
            foreach (var entry in found) _entries.Add(entry);
            var total = found.Sum(x => x.SizeBytes);
            ResultsSummary.Text = $"{found.Count} items · {StorageEntry.FormatSize(total)} identified";
            StatusText.Text = "Scan complete. Select items to back up or clean. System files are analysis-only.";
            RefreshDriveSummary();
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

    private async void Backup_Click(object sender, RoutedEventArgs e)
    {
        var selected = _entries.Where(x => x.IsSelected && x.CanBackup).ToList();
        if (selected.Count == 0)
        {
            await ShowMessageAsync("Nothing selected", "Select one or more personal folders in the scan results first.");
            return;
        }
        if (BackupDriveCombo.SelectedItem is not StorageDrive drive)
        {
            await ShowMessageAsync("Choose a destination", "Select a fixed partition other than the system drive.");
            return;
        }

        var estimate = selected.Sum(x => x.SizeBytes);
        var confirm = await ConfirmAsync("Copy and verify personal files?",
            $"Raptor will copy {selected.Count} folder(s) to {Path.Combine(drive.Root, "RAPTOR_Storage_BackUP")} and verify each copied file with SHA-256. The original files will NOT be deleted. Estimated data: {StorageEntry.FormatSize(estimate)}.");
        if (confirm != ContentDialogResult.Primary) return;

        try
        {
            StatusText.Text = "Preparing verified backup…";
            var progress = new Progress<string>(message => StatusText.Text = message);
            var copied = await _service.BackupFoldersAsync(selected, drive.Root, progress);
            StatusText.Text = $"Backup verified: {StorageEntry.FormatSize(copied)} copied. Original files remain on C:.";
            await ShowMessageAsync("Backup complete", $"{StorageEntry.FormatSize(copied)} copied and verified in RAPTOR_Storage_BackUP. You can review the backup before deleting anything manually.");
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Backup stopped: {ex.Message}";
            await ShowMessageAsync("Backup not completed", $"{ex.Message}\nOriginal files were not deleted. Any already verified copies remain in the backup folder.");
        }
    }

    private async void Clean_Click(object sender, RoutedEventArgs e)
    {
        var selected = _entries.Where(x => x.IsSelected && x.CanClean).ToList();
        if (selected.Count == 0)
        {
            await ShowMessageAsync("Nothing safe selected", "Select temporary files or cache entries marked for review. Windows-managed system entries cannot be cleaned here.");
            return;
        }

        var estimate = selected.Sum(x => x.SizeBytes);
        var confirm = await ConfirmAsync("Clean selected temporary files?",
            $"Raptor will attempt to remove contents from {selected.Count} selected temporary/cache location(s). Locked and protected files will be skipped. Estimated size: {StorageEntry.FormatSize(estimate)}.");
        if (confirm != ContentDialogResult.Primary) return;

        try
        {
            StatusText.Text = "Cleaning selected temporary files…";
            var progress = new Progress<string>(message => StatusText.Text = message);
            var removed = await _service.CleanSelectedAsync(selected, progress);
            StatusText.Text = $"Cleanup finished. Approximately {StorageEntry.FormatSize(removed)} removed.";
            await ShowMessageAsync("Cleanup finished", $"Approximately {StorageEntry.FormatSize(removed)} was removed. Some files may have been skipped because Windows or an application was using them.");
            await Scan_Click_RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Cleanup stopped: {ex.Message}";
            await ShowMessageAsync("Cleanup stopped", ex.Message);
        }
    }

    private async Task Scan_Click_RefreshAsync()
    {
        var found = await _service.ScanAsync();
        _entries.Clear();
        foreach (var entry in found) _entries.Add(entry);
        ResultsSummary.Text = $"{found.Count} items · {StorageEntry.FormatSize(found.Sum(x => x.SizeBytes))} identified";
        RefreshDriveSummary();
    }

    private async void EmptyRecycleBin_Click(object sender, RoutedEventArgs e)
    {
        var size = _service.GetRecycleBinSizeBytes();
        if (size <= 0)
        {
            await ShowMessageAsync("Recycle Bin is empty", "There are no items available to remove, or Windows did not provide the current size.");
            return;
        }

        var confirm = await ConfirmAsync("Permanently empty Recycle Bin?",
            $"This permanently deletes all items currently in the Windows Recycle Bin. They will not be recoverable from the Recycle Bin afterward. Raptor will not touch any other folder. Estimated size: {StorageEntry.FormatSize(size)}.");
        if (confirm != ContentDialogResult.Primary) return;

        try
        {
            StatusText.Text = "Emptying Recycle Bin…";
            await _service.EmptyRecycleBinAsync();
            StatusText.Text = "Recycle Bin emptied.";
            await ShowMessageAsync("Recycle Bin emptied", "Windows completed the Recycle Bin operation.");
            await Scan_Click_RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Unable to empty Recycle Bin: {ex.Message}";
            await ShowMessageAsync("Recycle Bin operation failed", ex.Message);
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
