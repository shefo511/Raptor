using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace Raptor;

internal sealed record PrivilegedCleanupResult(bool Success, long RemovedBytes, int SkippedItems, IReadOnlyList<string> FailureSamples, string? Error);

internal static class PrivilegedCleanupClient
{
    private const string PipeName = "Raptor.Privileged.v1";

    public static Task<PrivilegedCleanupResult> CleanAsync(string target, CancellationToken cancellationToken = default)
    {
        if (target is not ("UserTemp" or "WindowsTemp"))
            throw new ArgumentOutOfRangeException(nameof(target), "The requested cleanup target is not allowlisted.");
        return SendAsync("CleanTemporaryFiles", target, cancellationToken);
    }

    public static async Task DisablePagingFileAsync(CancellationToken cancellationToken = default)
    {
        var result = await SendAsync("DisablePagingFile", string.Empty, cancellationToken);
        if (!result.Success)
            throw new InvalidOperationException(result.Error ?? "The privileged paging-file operation failed.");
    }

    private static async Task<PrivilegedCleanupResult> SendAsync(string operation, string target, CancellationToken cancellationToken)
    {
        await using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(3500, cancellationToken);
        await using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 4096, leaveOpen: true) { AutoFlush = true };
        using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
        var request = JsonSerializer.Serialize(new { Operation = operation, Target = target });
        await writer.WriteLineAsync(request.AsMemory(), cancellationToken);
        var responseLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(responseLine))
            throw new IOException("The privileged service closed the connection without a response.");

        var response = JsonSerializer.Deserialize<PrivilegedCleanupResultDto>(responseLine)
            ?? throw new IOException("The privileged service returned an invalid response.");
        return new PrivilegedCleanupResult(response.Success, response.RemovedBytes, response.SkippedItems,
            response.FailureSamples ?? [], response.Error);
    }

    private sealed record PrivilegedCleanupResultDto(bool Success, long RemovedBytes, int SkippedItems, List<string>? FailureSamples, string? Error);
}
