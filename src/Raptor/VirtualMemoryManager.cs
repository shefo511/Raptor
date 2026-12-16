using System.Diagnostics;
using System.Text;

namespace Raptor;

internal sealed record VirtualMemoryStatus(bool AutomaticManaged, long PageFileBytes, long SwapFileBytes);

internal static class VirtualMemoryManager
{
    public static async Task<VirtualMemoryStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        const string script = "$ErrorActionPreference='Stop'; $cs=Get-CimInstance -ClassName Win32_ComputerSystem; Write-Output ([string]$cs.AutomaticManagedPagefile)";
        var output = await RunPowerShellAsync(script, cancellationToken);
        if (!bool.TryParse(output.Trim(), out var automatic))
            throw new InvalidOperationException("Windows returned an unrecognized virtual-memory configuration.");
        var systemRoot = Path.GetFullPath(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), ".."));
        return new VirtualMemoryStatus(automatic, GetFileSize(Path.Combine(systemRoot, "pagefile.sys")), GetFileSize(Path.Combine(systemRoot, "swapfile.sys")));
    }

    public static async Task SetAutomaticManagedAsync(CancellationToken cancellationToken = default)
    {
        const string script = "$ErrorActionPreference='Stop'; $cs=Get-CimInstance -ClassName Win32_ComputerSystem; Set-CimInstance -InputObject $cs -Property @{ AutomaticManagedPagefile = $true } | Out-Null; $verify=Get-CimInstance -ClassName Win32_ComputerSystem; if (-not $verify.AutomaticManagedPagefile) { throw 'Windows did not confirm automatic pagefile management.' }; Write-Output 'OK'";
        var output = await RunPowerShellAsync(script, cancellationToken);
        if (!output.Contains("OK", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Windows did not confirm the virtual-memory setting.");
    }

    public static Task DisablePagingFileAsync(CancellationToken cancellationToken = default)
    {
        // This operation is executed by the allowlisted LocalSystem service so the
        // Windows paging-file provider receives the required system privileges.
        return PrivilegedCleanupClient.DisablePagingFileAsync(cancellationToken);
    }

    private static long GetFileSize(string path)
    {
        try { var info = new FileInfo(Path.GetFullPath(path)); return info.Exists ? info.Length : 0; } catch { return 0; }
    }

    private static async Task<string> RunPowerShellAsync(string script, CancellationToken token)
    {
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        var start = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe"),
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        start.ArgumentList.Add("-NoProfile"); start.ArgumentList.Add("-NonInteractive"); start.ArgumentList.Add("-ExecutionPolicy"); start.ArgumentList.Add("Bypass"); start.ArgumentList.Add("-EncodedCommand"); start.ArgumentList.Add(encoded);
        using var process = new Process { StartInfo = start };
        if (!process.Start()) throw new InvalidOperationException("Could not start Windows PowerShell.");
        var stdoutTask = process.StandardOutput.ReadToEndAsync(token); var stderrTask = process.StandardError.ReadToEndAsync(token);
        await process.WaitForExitAsync(token);
        var stdout = await stdoutTask; var stderr = await stderrTask;
        if (process.ExitCode != 0) throw new InvalidOperationException($"Windows virtual-memory command failed (exit {process.ExitCode}). {stderr}".Trim());
        return stdout;
    }
}
