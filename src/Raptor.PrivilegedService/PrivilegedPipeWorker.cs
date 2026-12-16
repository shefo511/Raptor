using Microsoft.Win32;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

internal sealed class PrivilegedPipeWorker(ILogger<PrivilegedPipeWorker> logger) : BackgroundService
{
    private const string PipeName = "Raptor.Privileged.v1";
    private const int MaxRequestLength = 4096;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Raptor Privileged Service started.");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var pipe = CreatePipe();
                await pipe.WaitForConnectionAsync(stoppingToken);
                await HandleClientAsync(pipe, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Privileged pipe request failed."); await Task.Delay(500, stoppingToken); }
        }
    }

    private static NamedPipeServerStream CreatePipe()
    {
        var security = new PipeSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        security.AddAccessRule(new PipeAccessRule(system, PipeAccessRights.ReadWrite, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(administrators, PipeAccessRights.ReadWrite, AccessControlType.Allow));
        return NamedPipeServerStreamAcl.Create(
            PipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.WriteThrough,
            4096, 4096, security);
    }

    private async Task HandleClientAsync(NamedPipeServerStream pipe, CancellationToken token)
    {
        string? clientSid = null;
        bool isAdministrator = false;
        pipe.RunAsClient(() =>
        {
            using var identity = WindowsIdentity.GetCurrent();
            clientSid = identity.User?.Value;
            isAdministrator = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        });

        using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
        using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 4096, leaveOpen: true) { AutoFlush = true };
        var line = await reader.ReadLineAsync(token);
        if (string.IsNullOrWhiteSpace(line) || line.Length > MaxRequestLength)
        {
            await writer.WriteLineAsync(JsonSerializer.Serialize(PrivilegedResponse.Fail("Invalid request.")));
            return;
        }
        if (!isAdministrator || string.IsNullOrWhiteSpace(clientSid))
        {
            await writer.WriteLineAsync(JsonSerializer.Serialize(PrivilegedResponse.Fail("An elevated administrator session is required.")));
            return;
        }

        try
        {
            var request = JsonSerializer.Deserialize<PrivilegedRequest>(line);
            if (request is null || request.Operation != "CleanTemporaryFiles")
                throw new InvalidOperationException("The requested operation is not allowed.");

            var root = ResolveApprovedRoot(request.Target, clientSid);
            var result = CleanDirectoryContents(root, token);
            await writer.WriteLineAsync(JsonSerializer.Serialize(new PrivilegedResponse(
                true, result.RemovedBytes, result.SkippedItems, result.FailureSamples, null)));
            logger.LogInformation("SYSTEM cleanup completed for target {Target}: {RemovedBytes} bytes removed, {SkippedItems} skipped.",
                request.Target, result.RemovedBytes, result.SkippedItems);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Rejected or failed privileged cleanup request.");
            await writer.WriteLineAsync(JsonSerializer.Serialize(PrivilegedResponse.Fail(ex.Message)));
        }
    }

    private static string ResolveApprovedRoot(string target, string clientSid)
    {
        string root;
        if (target == "WindowsTemp")
        {
            root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
        }
        else if (target == "UserTemp")
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                $@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\{clientSid}");
            var profile = key?.GetValue("ProfileImagePath") as string;
            if (string.IsNullOrWhiteSpace(profile))
                throw new InvalidOperationException("Could not resolve the signed-in user's Windows profile.");
            profile = Environment.ExpandEnvironmentVariables(profile);
            root = Path.Combine(profile, "AppData", "Local", "Temp");
        }
        else
        {
            throw new InvalidOperationException("This cleanup target is not allowlisted.");
        }

        root = Path.GetFullPath(root);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("The approved temporary folder no longer exists.");
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new UnauthorizedAccessException("The temporary folder is a reparse point and will not be traversed.");
        return root;
    }

    private static CleanupSummary CleanDirectoryContents(string root, CancellationToken token)
    {
        var result = new CleanupSummary();
        CleanDirectory(root, token, result);
        return result;
    }

    private static void CleanDirectory(string directory, CancellationToken token, CleanupSummary result)
    {
        token.ThrowIfCancellationRequested();
        IEnumerable<string> directories;
        try { directories = Directory.EnumerateDirectories(directory).ToArray(); }
        catch (Exception ex) { result.Skip(directory, ex); return; }

        foreach (var child in directories)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0)
                {
                    result.Skip(child, null);
                    continue;
                }
                CleanDirectory(child, token, result);
                // A non-empty directory is expected when one of its children was locked or denied.
                // Do not report a second, misleading "directory not empty" error.
                bool isEmpty;
                try { isEmpty = !Directory.EnumerateFileSystemEntries(child).Any(); }
                catch { continue; } // The recursive pass already recorded the inaccessible child.
                if (isEmpty) Directory.Delete(child, recursive: false);
            }
            catch (Exception ex) { result.Skip(child, ex); }
        }

        IEnumerable<string> files;
        try { files = Directory.EnumerateFiles(directory).ToArray(); }
        catch (Exception ex) { result.Skip(directory, ex); return; }

        foreach (var file in files)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var attributes = File.GetAttributes(file);
                if ((attributes & FileAttributes.ReparsePoint) != 0) { result.Skip(file, null); continue; }
                var length = new FileInfo(file).Length;
                if ((attributes & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(file, attributes & ~FileAttributes.ReadOnly);

                Exception? failure = null;
                for (var attempt = 0; attempt < 3; attempt++)
                {
                    try
                    {
                        File.Delete(file);
                        if (!File.Exists(file)) { result.RemovedBytes += length; failure = null; }
                        else failure = new IOException("Windows did not remove the file.");
                        break;
                    }
                    catch (IOException ex) when (attempt < 2)
                    {
                        failure = ex;
                        Thread.Sleep(120 * (attempt + 1));
                    }
                    catch (Exception ex) { failure = ex; break; }
                }

                if (failure is not null)
                {
                    if ((attributes & FileAttributes.ReadOnly) != 0)
                    {
                        try { File.SetAttributes(file, attributes); } catch { }
                    }
                    result.Skip(file, failure);
                }
            }
            catch (Exception ex) { result.Skip(file, ex); }
        }
    }

    private sealed class CleanupSummary
    {
        public long RemovedBytes { get; set; }
        public int SkippedItems { get; set; }
        public List<string> FailureSamples { get; } = [];
        public void Skip(string path, Exception? error)
        {
            SkippedItems++;
            if (FailureSamples.Count < 5)
                FailureSamples.Add(error is null ? path : $"{path}: {error.Message}");
        }
    }

    private sealed record PrivilegedRequest(string Operation, string Target);
    private sealed record PrivilegedResponse(bool Success, long RemovedBytes, int SkippedItems, List<string> FailureSamples, string? Error)
    {
        public static PrivilegedResponse Fail(string message) => new(false, 0, 0, [], message);
    }
}
