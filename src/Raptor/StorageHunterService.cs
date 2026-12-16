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

public sealed class StorageHunterService
{
    private static readonly string SystemDrive = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ?? "C:\\";
    private static readonly string[] PersonalFolderNames = ["Downloads", "Desktop", "Documents", "Pictures", "Videos", "Music"];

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

            var updateCache = Path.Combine(windows, "SoftwareDistribution", "Download");
            if (Directory.Exists(updateCache))
            {
                var size = GetDirectorySize(updateCache, cancellationToken);
                if (size > 0)
                    results.Add(new StorageEntry { Name = "Windows Update download cache", Description = "Managed by Windows Update · not directly deleted", Path = updateCache, Category = "Windows components", SizeBytes = size, Risk = "Windows-managed" });
            }

            foreach (var fileName in new[] { "hiberfil.sys", "pagefile.sys", "swapfile.sys", "MEMORY.DMP" })
            {
                cancellationToken.ThrowIfCancellationRequested();
                var path = Path.Combine(SystemDrive, fileName);
                try
                {
                    var info = new FileInfo(path);
                    if (info.Exists)
                        results.Add(new StorageEntry { Name = fileName, Description = fileName == "hiberfil.sys" ? "Hibernate / Fast Startup system file" : "Windows-managed system file · analysis only", Path = path, Category = "System storage", SizeBytes = info.Length, Risk = "Analysis only" });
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

    public async Task<long> CleanSelectedAsync(IEnumerable<StorageEntry> entries, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        long freed = 0;
        foreach (var entry in entries.Where(e => e.CanClean))
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report($"Cleaning {entry.Name}…");
            if (entry.IsRecycleBin)
            {
                await EmptyRecycleBinAsync();
                freed += entry.SizeBytes;
                continue;
            }
            if (!IsOnSystemDrive(entry.Path) || !Directory.Exists(entry.Path)) continue;
            freed += await Task.Run(() => CleanDirectoryContents(entry.Path, cancellationToken), cancellationToken);
        }
        return freed;
    }

    private static long CleanDirectoryContents(string root, CancellationToken token)
        => DeleteDirectoryContentsSafely(root, token);

    private static long DeleteDirectoryContentsSafely(string directory, CancellationToken token)
    {
        long removed = 0;
        string[] directories;
        try { directories = Directory.GetDirectories(directory); }
        catch { return 0; }

        foreach (var child in directories)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (IsReparsePoint(child))
                {
                    Directory.Delete(child, false);
                    continue;
                }
                removed += DeleteDirectoryContentsSafely(child, token);
                Directory.Delete(child, false);
            }
            catch { /* Locked, protected, or inaccessible content is skipped. */ }
        }

        string[] files;
        try { files = Directory.GetFiles(directory); }
        catch { return removed; }
        foreach (var file in files)
        {
            token.ThrowIfCancellationRequested();
            if (IsReparsePoint(file)) continue;
            try
            {
                var length = new FileInfo(file).Length;
                File.Delete(file);
                if (!File.Exists(file)) removed += length;
            }
            catch { /* Locked or protected content is skipped. */ }
        }
        return removed;
    }

    public long GetRecycleBinSizeBytes()
    {
        try
        {
            var info = new SHQUERYRBINFO { cbSize = (uint)Marshal.SizeOf<SHQUERYRBINFO>() };
            return SHQueryRecycleBin(null, ref info) == 0 ? (long)info.i64Size : 0;
        }
        catch { return 0; }
    }

    public Task EmptyRecycleBinAsync()
    {
        return Task.Run(() =>
        {
            const uint flags = 0x00000001 | 0x00000002 | 0x00000004; // no confirmation, no progress UI, no sound; caller confirms first
            var result = SHEmptyRecycleBin(IntPtr.Zero, null, flags);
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

    private static IReadOnlyList<string> GetPreviewFiles(string root, int limit, CancellationToken token)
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
                        if (IsReparsePoint(file)) continue;
                        var relative = Path.GetRelativePath(root, file);
                        items.Add($"{relative}  ·  {StorageEntry.FormatSize(new FileInfo(file).Length)}");
                    }
                    catch { }
                }
                foreach (var directory in Directory.EnumerateDirectories(current))
                    if (!IsReparsePoint(directory)) pending.Push(directory);
            }
            catch { }
        }
        return items;
    }

    private static IReadOnlyList<(string Path, long Size)> FindLargeFiles(string userRoot, long minimumBytes, int limit, CancellationToken token)
    {
        var found = new List<(string Path, long Size)>();
        var pending = new Stack<string>();
        foreach (var name in PersonalFolderNames)
        {
            var folder = Path.Combine(userRoot, name);
            if (Directory.Exists(folder) && !IsReparsePoint(folder)) pending.Push(folder);
        }

        while (pending.Count > 0 && found.Count < limit)
        {
            token.ThrowIfCancellationRequested();
            var current = pending.Pop();
            try
            {
                foreach (var file in Directory.EnumerateFiles(current))
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        if (IsReparsePoint(file)) continue;
                        var length = new FileInfo(file).Length;
                        if (length >= minimumBytes) found.Add((file, length));
                    }
                    catch { }
                }
                foreach (var directory in Directory.EnumerateDirectories(current))
                    if (!IsReparsePoint(directory)) pending.Push(directory);
            }
            catch { }
        }
        return found.OrderByDescending(x => x.Size).Take(limit).ToList();
    }

    private static long GetDirectorySize(string path, CancellationToken token)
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
                    try { if (!IsReparsePoint(file)) size += new FileInfo(file).Length; } catch { }
                }
                foreach (var directory in Directory.EnumerateDirectories(current))
                    if (!IsReparsePoint(directory)) pending.Push(directory);
            }
            catch { /* Access denied and transient folders are skipped. */ }
        }
        return size;
    }
}
