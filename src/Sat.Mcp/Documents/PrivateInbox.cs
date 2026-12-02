using ModelContextProtocol;

namespace Sat.Mcp.Documents;

internal static class PrivateInbox
{
    private const string FileReferencePrefix = "sat://archivos/";

    public static FileStream OpenXml(string reference, int maxSize)
    {
        if (!reference.StartsWith(FileReferencePrefix, StringComparison.Ordinal)
            || !Guid.TryParseExact(reference[FileReferencePrefix.Length..], "D", out var id)
            || id == Guid.Empty)
        {
            throw new McpException("La referencia no corresponde a un archivo de la bandeja privada.");
        }

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(appData))
        {
            throw new McpException("La bandeja privada local no está disponible.");
        }

        var inbox = new DirectoryInfo(Path.Combine(appData, "Sat.Mcp", "inbox"));
        if (IsLinkedOrMissing(inbox) || IsLinkedOrMissing(inbox.Parent!))
        {
            throw new McpException("La bandeja privada local no está disponible.");
        }

        var file = new FileInfo(Path.Combine(inbox.FullName, $"{id:D}.xml"));
        if (IsLinkedOrMissing(file) || file.Length > maxSize)
        {
            throw new McpException("El archivo no está disponible o supera el tamaño permitido.");
        }

        return file.OpenRead();
    }

    private static bool IsLinkedOrMissing(FileSystemInfo target)
    {
        return !target.Exists || target.Attributes.HasFlag(FileAttributes.ReparsePoint);
    }
}
