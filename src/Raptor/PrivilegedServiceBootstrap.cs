using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Raptor;

internal static class PrivilegedServiceBootstrap
{
    private const string ServiceName = "RaptorPrivilegedService";
    private const string ServiceExecutable = "Raptor.PrivilegedService.exe";

    public static void EnsureInstalled()
    {
        var sourceDirectory = Path.Combine(AppContext.BaseDirectory, "PrivilegedService");
        var sourceExecutable = Path.Combine(sourceDirectory, ServiceExecutable);
        if (!File.Exists(sourceExecutable)) return; // Development runs may not include the service payload.

        var protectedDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Shefo Apps", "Raptor", "PrivilegedService");
        var protectedExecutable = Path.Combine(protectedDirectory, ServiceExecutable);
        Directory.CreateDirectory(protectedDirectory);

        var serviceState = QueryService();
        var sourceHash = SHA256.HashData(File.ReadAllBytes(sourceExecutable));
        var destinationHash = File.Exists(protectedExecutable)
            ? SHA256.HashData(File.ReadAllBytes(protectedExecutable))
            : [];

        var binaryChanged = !CryptographicOperations.FixedTimeEquals(sourceHash, destinationHash);
        if (binaryChanged && serviceState.Exists && !serviceState.Stopped)
        {
            RunSc("stop", ServiceName, out _);
            WaitForStopped();
        }

        if (binaryChanged)
        {
            foreach (var file in Directory.EnumerateFiles(sourceDirectory))
            {
                var destination = Path.Combine(protectedDirectory, Path.GetFileName(file));
                File.Copy(file, destination, overwrite: true);
            }
        }

        if (!serviceState.Exists || binaryChanged || !serviceState.Running)
            RunServiceCommand(protectedExecutable, "--install");
    }

    private static (bool Exists, bool Running, bool Stopped) QueryService()
    {
        var output = RunSc("query", ServiceName, out var exitCode, allowNonZeroExit: true);
        if (exitCode != 0) return (false, false, false);
        var stopped = Regex.IsMatch(output, @"STATE\s*:\s*1\b", RegexOptions.IgnoreCase);
        var running = Regex.IsMatch(output, @"STATE\s*:\s*4\b", RegexOptions.IgnoreCase);
        return (true, running, stopped);
    }

    private static void WaitForStopped()
    {
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var state = QueryService();
            if (!state.Exists || state.Stopped) return;
            Thread.Sleep(250);
        }
        throw new TimeoutException("Raptor Privileged Service did not stop in time for its update.");
    }

    private static string RunSc(string argument1, string argument2, out int exitCode, bool allowNonZeroExit = false)
    {
        var start = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "sc.exe"),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add(argument1);
        start.ArgumentList.Add(argument2);
        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("Could not start the Windows service controller.");
        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        exitCode = process.ExitCode;
        var output = outputTask.GetAwaiter().GetResult();
        var error = errorTask.GetAwaiter().GetResult();
        if (exitCode != 0 && !allowNonZeroExit)
            throw new InvalidOperationException($"Windows service controller failed (exit {exitCode}). {error} {output}".Trim());
        return output + Environment.NewLine + error;
    }

    public static void RemoveInstalledService()
    {
        var state = QueryService();
        if (state.Exists && !state.Stopped)
        {
            RunSc("stop", ServiceName, out _);
            WaitForStopped();
        }

        var protectedDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Shefo Apps", "Raptor", "PrivilegedService");
        var protectedExecutable = Path.Combine(protectedDirectory, ServiceExecutable);
        if (state.Exists)
        {
            if (File.Exists(protectedExecutable))
                RunServiceCommand(protectedExecutable, "--uninstall");
            else
                RunSc("delete", ServiceName, out _);
        }

        if (Directory.Exists(protectedDirectory))
            Directory.Delete(protectedDirectory, recursive: true);
    }

    private static void RunServiceCommand(string executable, string argument)
    {
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = executable,
            Arguments = argument,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        }) ?? throw new InvalidOperationException("Could not start the privileged service installer.");
        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        var output = outputTask.GetAwaiter().GetResult();
        var error = errorTask.GetAwaiter().GetResult();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Privileged service setup failed (exit {process.ExitCode}). {error} {output}".Trim());
    }

    public static void LogFailure(Exception exception)
    {
        try
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Raptor", "Logs");
            Directory.CreateDirectory(directory);
            File.AppendAllText(Path.Combine(directory, "privileged-service.log"),
                $"[{DateTimeOffset.Now:O}] {exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch { }
    }
}
