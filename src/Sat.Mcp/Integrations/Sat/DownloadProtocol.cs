using System.Buffers.Binary;
using System.Text.Json;

namespace Sat.Mcp.Integrations.Sat;

internal enum DownloadOperation
{
    SubmitIssued = 1,
    SubmitReceived = 2,
    Verify = 3,
    Package = 4
}

internal sealed record DownloadCommand(
    string Profile,
    DownloadOperation Operation,
    string Family,
    DateOnly? From = null,
    DateOnly? Through = null,
    string? OfficialId = null,
    string? PackageId = null);

internal sealed record DownloadReply(
    string Code,
    string? OfficialId = null,
    int? Status = null,
    string[]? PackageIds = null,
    byte[]? Zip = null,
    bool NotSubmitted = false);

internal static class DownloadProtocol
{
    public const int MaxPackageSize = 64 * 1024 * 1024;
    public const int MaxRequestFrame = 8 * 1024;
    public const int MaxResponseFrame = (MaxPackageSize + 2) / 3 * 4 + 64 * 1024;

    public static async Task WriteAsync<T>(Stream stream, T item, int limit, CancellationToken token)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(item);
        if (payload.Length > limit)
        {
            throw new InvalidDataException("El mensaje excede el tamaño permitido.");
        }

        var header = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(header, payload.Length);
        await stream.WriteAsync(header, token);
        await stream.WriteAsync(payload, token);
        await stream.FlushAsync(token);
    }

    public static async Task<T> ReadAsync<T>(Stream stream, int limit, CancellationToken token)
    {
        var header = new byte[sizeof(int)];
        await stream.ReadExactlyAsync(header, token);
        var size = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (size <= 0 || size > limit)
        {
            throw new InvalidDataException("Longitud de mensaje inválida.");
        }

        var payload = new byte[size];
        await stream.ReadExactlyAsync(payload, token);
        return JsonSerializer.Deserialize<T>(payload)
            ?? throw new InvalidDataException("Mensaje inválido.");
    }
}
