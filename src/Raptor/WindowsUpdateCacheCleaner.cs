using System.Diagnostics;
using System.Text;

namespace Raptor;

/// <summary>
/// Clears only the downloaded payloads in SoftwareDistribution\\Download.
/// Windows Update services are stopped only if they were running and are restored
/// to their original running/stopped state in a finally block.
/// </summary>
internal static class WindowsUpdateCacheCleaner
{
    public static async Task<long> CleanAsync(string cachePath, CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(cachePath);
        var windowsRoot = Path.GetFullPath(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
        var expected = Path.GetFullPath(Path.Combine(windowsRoot, "SoftwareDistribution", "Download"));
        if (!string.Equals(fullPath.TrimEnd(Path.DirectorySeparatorChar), expected.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing to clean an unexpected Windows Update cache path.");

        if ((File.GetAttributes(fullPath) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidOperationException("Refusing to clean a redirected Windows Update cache directory.");

        var before = GetDirectorySize(fullPath);
        var escapedPath = fullPath.Replace("'", "''", StringComparison.Ordinal);
        var script = $@"
$ErrorActionPreference = 'Stop'
$names = @('wuauserv', 'bits')
$wasRunning = @{{}}
try {{
    foreach ($name in $names) {{
        $service = Get-Service -Name $name -ErrorAction SilentlyContinue
        if ($null -eq $service) {{ continue }}
        $wasRunning[$name] = ($service.Status -eq 'Running')
        if ($wasRunning[$name]) {{
            Stop-Service -Name $name -Force -ErrorAction Stop
            (Get-Service -Name $name).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(30))
        }}
    }}

    if (Test-Path -LiteralPath '{escapedPath}') {{
        Get-ChildItem -LiteralPath '{escapedPath}' -Force -ErrorAction SilentlyContinue | ForEach-Object {{
            try {{
                Remove-Item -LiteralPath $_.FullName -Recurse -Force -ErrorAction Stop
            }} catch {{
                Write-Output ('SKIPPED: ' + $_.FullName + ' — ' + $_.Exception.Message)
            }}
        }}
    }}
}}
finally {{
    foreach ($name in $names) {{
        if ($wasRunning.ContainsKey($name) -and $wasRunning[$name]) {{
            try {{ Start-Service -Name $name -ErrorAction Stop }} catch {{ Write-Error ('Could not restore service ' + $name + ': ' + $_.Exception.Message) }}
        }}
    }}
}}";

        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        var start = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe"),
            Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = new Process { StartInfo = start };
        if (!process.Start()) throw new InvalidOperationException("Could not start the Windows Update cache cleanup process.");
        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Windows Update cache cleanup failed (exit {process.ExitCode}). {stderr}".Trim());

        var after = GetDirectorySize(fullPath);
        return Math.Max(0, before - after);
    }

    private static long GetDirectorySize(string path)
    {
        if (!Directory.Exists(path)) return 0;
        long total = 0;
        var pending = new Stack<string>();
        pending.Push(path);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            try
            {
                foreach (var file in Directory.EnumerateFiles(current))
                {
                    try
                    {
                        if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) == 0)
                            total += new FileInfo(file).Length;
                    }
                    catch { }
                }
                foreach (var directory in Directory.EnumerateDirectories(current))
                {
                    try
                    {
                        if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0)
                            pending.Push(directory);
                    }
                    catch { }
                }
            }
            catch { }
        }
        return total;
    }
}
