using System.Diagnostics;
using System.Security.Cryptography;
using System.Runtime.InteropServices;

namespace Raptor;

public sealed class StorageEntry
{
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string Path { get; init; } = "";
    public string Category { get; init; } = "";
    public long SizeBytes { get; init; }
    public bool CanClean { get; init; }
    public bool CanBackup { get; init; }
    public bool IsRecycleBin { get; init; }
    public bool IsWindowsUpdateCache { get; init; }
    public bool PreserveGameFiles { get; init; }
    public bool IsRaptorBackup { get; init; }
    public IReadOnlyList<string> PreviewItems { get; init; } = Array.Empty<string>();
    public string Risk { get; init; } = "Review";
    public bool IsSelected { get; set; }
    public string SizeLabel => FormatSize(SizeBytes);

    public static string FormatSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = Math.Max(0, bytes);
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1) { size /= 1024; unit++; }
        return $"{size:0.##} {units[unit]}";
    }
}

public sealed record StorageDrive(string Root, string Label, long AvailableBytes);
public sealed class CleanupResult
{
    public long RemovedBytes { get; internal set; }
    public int SkippedItems { get; internal set; }
    public bool HasAccessDenied { get; internal set; }
    public List<string> FailureSamples { get; } = [];
    internal void Skip(string path, Exception? error = null)
    {
        SkippedItems++;
        if (error is UnauthorizedAccessException || error?.Message.Contains("denied", StringComparison.OrdinalIgnoreCase) == true)
            HasAccessDenied = true;
        if (FailureSamples.Count < 5) FailureSamples.Add(error is null ? path : $"{path}: {error.Message}");
    }
}
internal sealed class CleanupAccumulator
{
    public long RemovedBytes;
    public int SkippedItems;
    public bool HasAccessDenied;
    public List<string> FailureSamples { get; } = [];
    public void Skip(string path, Exception? error = null)
    {
        SkippedItems++;
        if (error is UnauthorizedAccessException || error?.Message.Contains("denied", StringComparison.OrdinalIgnoreCase) == true)
            HasAccessDenied = true;
        if (FailureSamples.Count < 5) FailureSamples.Add(error is null ? path : $"{path}: {error.Message}");
    }
}

public sealed class StorageHunterService
{
    private static readonly string SystemDrive = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ?? "C:\\";
    private static readonly string[] PersonalFolderNames = ["Downloads", "Desktop", "Documents", "Pictures", "Videos", "Music"];
    private const string RaptorBackupFolderName = "RAPTOR_Storage_BackUP";
    private static readonly HashSet<string> ProtectedGameDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "My Games", "Saved Games", "Rockstar Games", "Electronic Arts", "EA Games",
        "Ubisoft", "Ubisoft Game Launcher", "Steam", "SteamLibrary", "Epic Games",
        "GOG Galaxy", "Battle.net", "Riot Games", "VALORANT", "Minecraft",
        "XboxGames", "ModifiableWindowsApps", "PlayStation"
    };
    private static readonly HashSet<string> ProtectedGameFileExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".dll", ".pak", ".pck", ".vpk", ".wad", ".bsp", ".assets",
        ".assetbundle", ".sav", ".save", ".rom", ".rpf", ".big", ".bundle",
        ".resource", ".unity3d", ".uasset", ".umap"
    };

    public IReadOnlyList<StorageDrive> GetDestinationDrives()
    {
        return DriveInfo.GetDrives()
            .Where(d => d.IsReady && (d.DriveType == DriveType.Fixed || d.DriveType == DriveType.Removable) &&
                        !string.Equals(d.RootDirectory.FullName, SystemDrive, StringComparison.OrdinalIgnoreCase))
            .Select(d => new StorageDrive(d.RootDirectory.FullName,
                $"{d.Name.TrimEnd('\\')}  ·  {StorageEntry.FormatSize(d.AvailableFreeSpace)} free",
                d.AvailableFreeSpace))
            .ToList();
    }

    public (long Total, long Free) GetSystemDriveSpace()
    {
        var drive = new DriveInfo(SystemDrive);
        return (drive.TotalSize, drive.AvailableFreeSpace);
    }

    public async Task<IReadOnlyList<StorageEntry>> ScanAsync(CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            var results = new List<StorageEntry>();
            var userRoot = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            foreach (var folderName in PersonalFolderNames)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var path = Path.Combine(userRoot, folderName);
                if (!IsOnSystemDrive(path) || !Directory.Exists(path) || IsReparsePoint(path)) continue;
                var size = GetDirectorySize(path, cancellationToken);
                if (size > 0)
                    results.Add(new StorageEntry { Name = folderName, Description = "Personal files · Copy to another partition", Path = path, Category = "Personal files", SizeBytes = size, CanBackup = true, PreviewItems = GetPreviewFiles(path, 150, cancellationToken), Risk = "Safe to copy" });
            }

            var cleanPersonalFolders = new[]
            {
                (Path.Combine(userRoot, "Downloads"), "Downloads"),
                (Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Documents")
            };
            foreach (var (path, name) in cleanPersonalFolders.DistinctBy(x => x.Item1, StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(path) || !IsOnSystemDrive(path) || !Directory.Exists(path) || IsReparsePoint(path)) continue;
                var size = GetDirectorySize(path, cancellationToken, preserveGameFiles: true);
                if (size > 0)
                    results.Add(new StorageEntry
                    {
                        Name = name,
                        Description = "Personal files · game folders and recognized game files are protected",
                        Path = path,
                        Category = "Personal files",
                        SizeBytes = size,
                        CanClean = true,
                        PreserveGameFiles = true,
                        PreviewItems = GetPreviewFiles(path, 150, cancellationToken, preserveGameFiles: true),
                        Risk = "Permanent deletion · recognized game content is skipped"
                    });
            }

            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var tempPaths = new[]
            {
                (Path.GetTempPath(), "User temporary files", "Temporary files"),
                (Path.Combine(windows, "Temp"), "Windows temporary files", "Temporary files"),
                (Path.Combine(local, "D3DSCache"), "DirectX shader cache", "Application caches"),
                (Path.Combine(local, "CrashDumps"), "Application crash dumps", "Diagnostic files"),
                (Path.Combine(programData, "Microsoft", "Windows", "WER"), "Windows error reports", "Diagnostic files"),
                (Path.Combine(local, "Microsoft", "Windows", "Explorer"), "Thumbnail cache", "Application caches"),
                (Path.Combine(windows, "ServiceProfiles", "NetworkService", "AppData", "Local", "Microsoft", "Windows", "DeliveryOptimization", "Cache"), "Delivery Optimization cache", "Windows caches")
            };

            foreach (var (path, name, category) in tempPaths.DistinctBy(x => x.Item1, StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!IsOnSystemDrive(path) || !Directory.Exists(path) || IsReparsePoint(path)) continue;
                var size = GetDirectorySize(path, cancellationToken);
                if (size > 0)
                    results.Add(new StorageEntry { Name = name, Description = path, Path = path, Category = category, SizeBytes = size, CanClean = true, Risk = "Review before cleaning" });
            }

            var windowsOld = Path.Combine(SystemDrive, "Windows.old");
            if (Directory.Exists(windowsOld) && !IsReparsePoint(windowsOld))
            {
                var size = GetDirectorySize(windowsOld, cancellationToken);
                results.Add(new StorageEntry { Name = "Windows.old", Description = "Previous Windows installation · deleting removes rollback option", Path = windowsOld, Category = "Windows recovery", SizeBytes = size, Risk = "Review carefully · rollback data" });
            }



            var recycleBinSize = GetRecycleBinSizeBytes();
            if (recycleBinSize > 0)
                results.Add(new StorageEntry { Name = "Recycle Bin", Description = "Deleted files awaiting permanent removal · empty only after review", Path = "shell:RecycleBinFolder", Category = "Recycle Bin", SizeBytes = recycleBinSize, IsRecycleBin = true, CanClean = true, Risk = "Permanent deletion after confirmation" });

            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady && (d.DriveType == DriveType.Fixed || d.DriveType == DriveType.Removable)))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var backupPath = Path.Combine(drive.RootDirectory.FullName, RaptorBackupFolderName);
                if (string.Equals(drive.RootDirectory.FullName, SystemDrive, StringComparison.OrdinalIgnoreCase) ||
                    !Directory.Exists(backupPath) || IsReparsePoint(backupPath)) continue;
                var size = GetDirectorySize(backupPath, cancellationToken);
                if (size > 0)
                    results.Add(new StorageEntry
                    {
                        Name = "Raptor backup · " + drive.RootDirectory.FullName.TrimEnd('\\'),
                        Description = backupPath + " · delete only after confirming the backup is no longer needed",
                        Path = backupPath,
                        Category = "Raptor backups",
                        SizeBytes = size,
                        CanClean = true,
                        IsRaptorBackup = true,
                        Risk = "Permanent deletion · backup contents"
                    });
            }

            var updateCache = Path.Combine(windows, "SoftwareDistribution", "Download");
            if (Directory.Exists(updateCache) && !IsReparsePoint(updateCache))
            {
                var size = GetDirectorySize(updateCache, cancellationToken);
                if (size > 0)
                    results.Add(new StorageEntry { Name = "Windows Update download cache", Description = "Stops Windows Update services temporarily, clears downloaded update payloads, then restores services.", Path = updateCache, Category = "Windows Update", SizeBytes = size, CanClean = true, IsWindowsUpdateCache = true, Risk = "Safe cleanup · downloaded payloads only" });
            }

            foreach (var fileName in new[] { "hiberfil.sys", "MEMORY.DMP" })
            {
                cancellationToken.ThrowIfCancellationRequested();
                var path = Path.Combine(SystemDrive, fileName);
                try
                {
                    var info = new FileInfo(path);
                    if (info.Exists)
                        results.Add(new StorageEntry { Name = fileName, Description = fileName == "hiberfil.sys" ? "Hibernate / Fast Startup system file" : "Windows crash dump · review before removal", Path = path, Category = "System storage", SizeBytes = info.Length, Risk = "Analysis only" });
                }
                catch { }
            }

            return (IReadOnlyList<StorageEntry>)results.OrderByDescending(x => x.SizeBytes).ToList();
        }, cancellationToken);
    }

    public async Task<long> BackupFoldersAsync(IEnumerable<StorageEntry> entries, string destinationRoot, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var selected = entries.Where(e => e.CanBackup && e.Category == "Personal files").ToList();
        if (selected.Count == 0) return 0;

        var destinationFullPath = Path.GetFullPath(destinationRoot);
        var destinationDriveRoot = Path.GetPathRoot(destinationFullPath) ?? throw new IOException("The backup destination is not a valid drive.");
        var destinationDrive = new DriveInfo(destinationDriveRoot);
        if (!destinationDrive.IsReady || (destinationDrive.DriveType != DriveType.Fixed && destinationDrive.DriveType != DriveType.Removable))
            throw new IOException("Choose a ready, fixed local partition for the backup.");
        if (string.Equals(destinationDriveRoot, SystemDrive, StringComparison.OrdinalIgnoreCase))
            throw new IOException("The backup destination must be a partition other than the Windows system drive.");

        var estimatedBytes = selected.Sum(x => x.SizeBytes);
        const long safetyReserve = 64L * 1024 * 1024;
        if (destinationDrive.AvailableFreeSpace < estimatedBytes + safetyReserve)
            throw new IOException($"Not enough free space. Need approximately {StorageEntry.FormatSize(estimatedBytes + safetyReserve)} including a safety reserve.");

        var backupRoot = Path.Combine(destinationFullPath, "RAPTOR_Storage_BackUP");
        Directory.CreateDirectory(backupRoot);
        long copiedBytes = 0;

        foreach (var entry in selected)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relative = Path.GetRelativePath(SystemDrive, entry.Path);
            var targetRoot = Path.Combine(backupRoot, "C", relative);
            progress?.Report($"Copying {entry.Name}…");
            copiedBytes += await CopyAndVerifyDirectoryAsync(entry.Path, targetRoot, progress, cancellationToken);
        }

        progress?.Report("Backup copy and verification completed. Originals were not changed.");
        return copiedBytes;
    }

    private static async Task<long> CopyAndVerifyDirectoryAsync(string source, string destination, IProgress<string>? progress, CancellationToken token)
    {
        Directory.CreateDirectory(destination);
        long copied = 0;
        string[] directories;
        try { directories = Directory.GetDirectories(source); }
        catch { return copied; }
        foreach (var directory in directories)
        {
            token.ThrowIfCancellationRequested();
            if (IsReparsePoint(directory)) continue;
            var target = Path.Combine(destination, Path.GetFileName(directory));
            copied += await CopyAndVerifyDirectoryAsync(directory, target, progress, token);
        }

        string[] files;
        try { files = Directory.GetFiles(source); }
        catch { return copied; }
        foreach (var file in files)
        {
            token.ThrowIfCancellationRequested();
            var extension = Path.GetExtension(file);
            if (extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".url", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".website", StringComparison.OrdinalIgnoreCase) ||
                IsReparsePoint(file)) continue;
            var target = Path.Combine(destination, Path.GetFileName(file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);

            var sourceHash = await HashFileAsync(file, token);
            if (File.Exists(target))
            {
                var existingHash = await HashFileAsync(target, token);
                if (CryptographicOperations.FixedTimeEquals(sourceHash, existingHash))
                {
                    copied += new FileInfo(file).Length;
                    continue;
                }
                throw new IOException($"A different file already exists in the backup: {target}. Nothing was overwritten.");
            }

            await using (var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true))
            await using (var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 1024, true))
                await input.CopyToAsync(output, token);

            var targetHash = await HashFileAsync(target, token);
            if (!CryptographicOperations.FixedTimeEquals(sourceHash, targetHash))
            {
                File.Delete(target);
                throw new IOException($"Verification failed for {file}. The original file was left untouched.");
            }
            copied += new FileInfo(file).Length;
            progress?.Report($"Verified {Path.GetFileName(file)}");
        }
        return copied;
    }

    private static async Task<byte[]> HashFileAsync(string path, CancellationToken token)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, true);
        return await SHA256.HashDataAsync(stream, token);
    }

    public async Task<CleanupResult> CleanSelectedAsync(IEnumerable<StorageEntry> entries, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var result = new CleanupResult();
        foreach (var entry in entries.Where(e => e.CanClean))
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report($"Cleaning {entry.Name}…");
            try
            {
                if (entry.IsRecycleBin) { await EmptyRecycleBinAsync(); result.RemovedBytes += entry.SizeBytes; continue; }
                if (entry.IsWindowsUpdateCache) { result.RemovedBytes += await WindowsUpdateCacheCleaner.CleanAsync(entry.Path, cancellationToken); continue; }
                if (entry.IsRaptorBackup)
                {
                    if (!IsValidRaptorBackupPath(entry.Path) || !Directory.Exists(entry.Path) || IsReparsePoint(entry.Path))
                    {
                        result.Skip(entry.Path, new UnauthorizedAccessException("The path is not a valid Raptor-managed backup folder."));
                        continue;
                    }
                    var backupResult = await Task.Run(() => CleanDirectoryContents(entry.Path, cancellationToken), cancellationToken);
                    result.RemovedBytes += backupResult.RemovedBytes;
                    result.SkippedItems += backupResult.SkippedItems;
                    result.HasAccessDenied |= backupResult.HasAccessDenied;
                    foreach (var sample in backupResult.FailureSamples) if (result.FailureSamples.Count < 5) result.FailureSamples.Add(sample);
                    if (backupResult.SkippedItems == 0 && Directory.Exists(entry.Path) && !Directory.EnumerateFileSystemEntries(entry.Path).Any())
                        Directory.Delete(entry.Path, false);
                    continue;
                }
                if (!IsOnSystemDrive(entry.Path) || !Directory.Exists(entry.Path) || IsReparsePoint(entry.Path)) { result.Skip(entry.Path); continue; }
                var item = await Task.Run(() => CleanDirectoryContents(entry.Path, cancellationToken, entry.PreserveGameFiles), cancellationToken);
                result.RemovedBytes += item.RemovedBytes;
                result.SkippedItems += item.SkippedItems;
                result.HasAccessDenied |= item.HasAccessDenied;
                foreach (var sample in item.FailureSamples) if (result.FailureSamples.Count < 5) result.FailureSamples.Add(sample);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { result.Skip(entry.Path, ex); }
        }
        return result;
    }

    private static CleanupResult CleanDirectoryContents(string root, CancellationToken token, bool preserveGameFiles = false)
    {
        var acc = new CleanupAccumulator();
        DeleteDirectoryContentsSafely(root, root, token, acc, preserveGameFiles);
        var result = new CleanupResult { RemovedBytes = acc.RemovedBytes, SkippedItems = acc.SkippedItems, HasAccessDenied = acc.HasAccessDenied };
        foreach (var sample in acc.FailureSamples) if (result.FailureSamples.Count < 5) result.FailureSamples.Add(sample);
        return result;
    }

    private static void DeleteDirectoryContentsSafely(string directory, string root, CancellationToken token, CleanupAccumulator result, bool preserveGameFiles)
    {
        token.ThrowIfCancellationRequested();
        string[] directories;
        try { directories = Directory.GetDirectories(directory); }
        catch (Exception ex) { result.Skip(directory, ex); return; }
        foreach (var child in directories)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (IsReparsePoint(child)) { result.Skip(child); continue; }
                if (preserveGameFiles && IsProtectedGameContent(child, root)) continue;
                DeleteDirectoryContentsSafely(child, root, token, result, preserveGameFiles);
                // Child failures are already recorded at the file level. Do not add a
                // misleading "directory is not empty" error for their parent folders.
                try
                {
                    if (Directory.EnumerateFileSystemEntries(child).Any()) continue;
                }
                catch
                {
                    // The recursive pass already recorded the inaccessible child.
                    continue;
                }
                var attr = File.GetAttributes(child);
                if ((attr & FileAttributes.ReadOnly) != 0) File.SetAttributes(child, attr & ~FileAttributes.ReadOnly);
                Directory.Delete(child, false);
            }
            catch (Exception ex) { result.Skip(child, ex); }
        }
        string[] files;
        try { files = Directory.GetFiles(directory); }
        catch (Exception ex) { result.Skip(directory, ex); return; }
        foreach (var file in files)
        {
            token.ThrowIfCancellationRequested();
            FileAttributes original = 0;
            try
            {
                original = File.GetAttributes(file);
                if ((original & FileAttributes.ReparsePoint) != 0) { result.Skip(file); continue; }
                if (preserveGameFiles && IsProtectedGameContent(file, root)) continue;
                var length = new FileInfo(file).Length;
                if ((original & FileAttributes.ReadOnly) != 0) File.SetAttributes(file, original & ~FileAttributes.ReadOnly);
                Exception? failure = null;
                for (var attempt = 0; attempt < 3; attempt++)
                {
                    try { File.Delete(file); if (!File.Exists(file)) { result.RemovedBytes += length; failure = null; } else failure = new IOException("Windows did not remove the file."); break; }
                    catch (IOException ex) when (attempt < 2) { failure = ex; Thread.Sleep(120 * (attempt + 1)); }
                    catch (Exception ex) { failure = ex; break; }
                }
                if (failure is not null)
                {
                    if ((original & FileAttributes.ReadOnly) != 0) { try { File.SetAttributes(file, original); } catch { } }
                    result.Skip(file, failure);
                }
            }
            catch (Exception ex) { result.Skip(file, ex); }
        }
    }

    public long GetRecycleBinSizeBytes()
    {
        try
        {
            var info = new SHQUERYRBINFO { cbSize = (uint)Marshal.SizeOf<SHQUERYRBINFO>() };
            return SHQueryRecycleBin(SystemDrive, ref info) == 0 ? (long)info.i64Size : 0;
        }
        catch { return 0; }
    }

    public Task EmptyRecycleBinAsync()
    {
        return Task.Run(() =>
        {
            const uint flags = 0x00000001 | 0x00000002 | 0x00000004; // no confirmation, no progress UI, no sound; caller confirms first
            var result = SHEmptyRecycleBin(IntPtr.Zero, SystemDrive, flags);
            if (result != 0) Marshal.ThrowExceptionForHR(result);
        });
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SHQUERYRBINFO
    {
        public uint cbSize;
        public long i64Size;
        public long i64NumItems;
    }

    [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBin(string? pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

    [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? pszRootPath, uint dwFlags);

    public bool IsHibernateEnabled() => File.Exists(Path.Combine(SystemDrive, "hiberfil.sys"));

    public async Task<bool> SetHibernateAsync(bool enabled)
    {
        return await Task.Run(() =>
        {
            var start = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = enabled ? "/hibernate on" : "/hibernate off",
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            };
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start powercfg.");
            process.WaitForExit();
            if (process.ExitCode != 0) throw new InvalidOperationException($"powercfg exited with code {process.ExitCode}.");
            return IsHibernateEnabled() == enabled;
        });
    }

    private static bool IsOnSystemDrive(string path)
    {
        try { return Path.GetFullPath(path).StartsWith(SystemDrive, StringComparison.OrdinalIgnoreCase); }
        catch { return false; }
    }

    private static bool IsReparsePoint(string path)
    {
        try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
        catch { return true; }
    }

    private static bool IsProtectedGameContent(string path, string root)
    {
        try
        {
            var relative = Path.GetRelativePath(root, path);
            var segments = relative.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
            if (segments.Any(segment =>
                ProtectedGameDirectoryNames.Contains(segment) ||
                segment.Contains("game", StringComparison.OrdinalIgnoreCase) ||
                segment.Contains("steam", StringComparison.OrdinalIgnoreCase) ||
                segment.Contains("rockstar", StringComparison.OrdinalIgnoreCase) ||
                segment.Contains("ubisoft", StringComparison.OrdinalIgnoreCase) ||
                segment.Contains("riot", StringComparison.OrdinalIgnoreCase) ||
                segment.Contains("xbox", StringComparison.OrdinalIgnoreCase) ||
                segment.Contains("battle.net", StringComparison.OrdinalIgnoreCase) ||
                segment.Contains("gog", StringComparison.OrdinalIgnoreCase))) return true;
            return ProtectedGameFileExtensions.Contains(Path.GetExtension(path));
        }
        catch { return true; }
    }

    private static bool IsValidRaptorBackupPath(string path)
    {
        try
        {
            var full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var root = Path.GetPathRoot(full);
            if (string.IsNullOrWhiteSpace(root) || string.Equals(root, SystemDrive, StringComparison.OrdinalIgnoreCase)) return false;
            if (!string.Equals(Path.GetFileName(full), RaptorBackupFolderName, StringComparison.OrdinalIgnoreCase)) return false;
            var parent = Path.GetDirectoryName(full)?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!string.Equals(parent, root, StringComparison.OrdinalIgnoreCase)) return false;
            var drive = new DriveInfo(root);
            return drive.IsReady && (drive.DriveType == DriveType.Fixed || drive.DriveType == DriveType.Removable);
        }
        catch { return false; }
    }

    private static IReadOnlyList<string> GetPreviewFiles(string root, int limit, CancellationToken token, bool preserveGameFiles = false)
    {
        var items = new List<string>();
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0 && items.Count < limit)
        {
            token.ThrowIfCancellationRequested();
            var current = pending.Pop();
            try
            {
                foreach (var file in Directory.EnumerateFiles(current))
                {
                    if (items.Count >= limit) break;
                    try
                    {
                        var extension = Path.GetExtension(file);
                        if (IsReparsePoint(file) || extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) || extension.Equals(".url", StringComparison.OrdinalIgnoreCase) || extension.Equals(".website", StringComparison.OrdinalIgnoreCase) || (preserveGameFiles && IsProtectedGameContent(file, root))) continue;
                        var relative = Path.GetRelativePath(root, file);
                        items.Add($"{relative}  ·  {StorageEntry.FormatSize(new FileInfo(file).Length)}");
                    }
                    catch { }
                }
                foreach (var directory in Directory.EnumerateDirectories(current))
                    if (!IsReparsePoint(directory) && !(preserveGameFiles && IsProtectedGameContent(directory, root))) pending.Push(directory);
            }
            catch { }
        }
        return items;
    }

    private static long GetDirectorySize(string path, CancellationToken token, bool preserveGameFiles = false)
    {
        long size = 0;
        var pending = new Stack<string>();
        pending.Push(path);
        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            var current = pending.Pop();
            try
            {
                foreach (var file in Directory.EnumerateFiles(current))
                {
                    token.ThrowIfCancellationRequested();
                    try { if (!IsReparsePoint(file) && !(preserveGameFiles && IsProtectedGameContent(file, path))) size += new FileInfo(file).Length; } catch { }
                }
                foreach (var directory in Directory.EnumerateDirectories(current))
                    if (!IsReparsePoint(directory) && !(preserveGameFiles && IsProtectedGameContent(directory, path))) pending.Push(directory);
            }
            catch { /* Access denied and transient folders are skipped. */ }
        }
        return size;
    }
}
