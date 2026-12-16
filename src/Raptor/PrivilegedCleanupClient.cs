using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace Raptor;

internal sealed record PrivilegedCleanupResult(bool Success, long RemovedBytes, int SkippedItems, IReadOnlyList<string> FailureSamples, string? Error);

internal static class PrivilegedCleanupClient
{
    private const string PipeName = "Raptor.Privileged.v1";

    public static async Task<PrivilegedCleanupResult> CleanAsync(string target, CancellationToken cancellationToken = default)
    {
        if (target is not ("UserTemp" or "WindowsTemp"))
            throw new ArgumentOutOfRangeException(nameof(target), "The requested cleanup target is not allowlisted.");

        await using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(3500, cancellationToken);
        await using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 4096, leaveOpen: true) { AutoFlush = true };
        using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
        var request = JsonSerializer.Serialize(new { Operation = "CleanTemporaryFiles", Target = target });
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
