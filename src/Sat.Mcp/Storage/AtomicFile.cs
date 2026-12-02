namespace Sat.Mcp.Storage;

internal static class AtomicFile
{
    public static async Task WriteIfMissingAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken token)
    {
        if (File.Exists(path))
        {
            return;
        }

        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try
        {
            await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await stream.WriteAsync(bytes, token);
                stream.Flush(flushToDisk: true);
            }

            try
            {
                File.Move(temporaryPath, path);
            }
            catch (IOException) when (File.Exists(path))
            {
                // A concurrent writer already published the destination.
            }
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
