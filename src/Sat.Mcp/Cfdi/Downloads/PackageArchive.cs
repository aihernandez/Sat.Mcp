using System.IO.Compression;
using System.IO.Hashing;
using Sat.Mcp.Integrations.Sat;

namespace Sat.Mcp.Cfdi.Downloads;

internal static class PackageArchive
{
    internal const long MaxExpandedBytes = 256L * 1024 * 1024;

    public static async Task ValidateAsync(Stream stream, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (stream.Length is 0 or > DownloadProtocol.MaxPackageSize)
        {
            throw new InvalidDataException("El paquete supera el tamaño permitido o está vacío.");
        }

        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var buffer = new byte[64 * 1024];
        var checksum = new Crc32();
        var hasDocument = false;
        var remaining = MaxExpandedBytes;
        foreach (var entry in archive.Entries)
        {
            token.ThrowIfCancellationRequested();
            if (entry.Length > remaining)
            {
                throw new InvalidDataException("El contenido descomprimido supera el tamaño permitido.");
            }

            hasDocument |= entry.Name.Length > 0 && entry.Length > 0;
            checksum.Reset();
            await using var content = entry.Open();
            var unread = entry.Length;
            int count;
            while ((count = await content.ReadAsync(buffer, token)) != 0)
            {
                unread -= count;
                if (unread < 0)
                {
                    throw new InvalidDataException("Una entrada ZIP excede el tamaño declarado.");
                }

                checksum.Append(buffer.AsSpan(0, count));
            }

            if (unread != 0 || checksum.GetCurrentHashAsUInt32() != entry.Crc32)
            {
                throw new InvalidDataException("Una entrada ZIP está incompleta o tiene una huella CRC incorrecta.");
            }

            remaining -= entry.Length;
        }

        if (!hasDocument)
        {
            throw new InvalidDataException("El paquete ZIP no contiene documentos.");
        }
    }
}
