using System.ComponentModel;
using System.Xml;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Sat.Mcp.Cfdi;
using Sat.Mcp.Documents;

namespace Sat.Mcp.Tools.Cfdi;

[McpServerToolType]
internal sealed class CfdiXmlTools
{
    [McpServerTool(Name = "sat_leer_xml_cfdi", ReadOnly = true, UseStructuredContent = true)]
    [Description("Lee los campos de un CFDI XML aportado. Usa el texto XML o una referencia de la bandeja privada local.")]
    public CfdiSummary Read(
        [Description("Referencia de la bandeja privada con formato sat://archivos/<UUID>.")] string? archivo = null,
        [Description("Contenido XML de un CFDI aportado para su lectura.")] string? xml = null)
    {
        if ((archivo is null) == (xml is null))
        {
            throw new McpException("Indica exactamente un XML o una referencia de archivo.");
        }

        try
        {
            return xml is not null ? CfdiXmlReader.Read(xml) : ReadInboxFile(archivo!);
        }
        catch (InvalidDataException error)
        {
            throw new McpException(error.Message);
        }
        catch (XmlException)
        {
            throw new McpException("El XML es inválido, excede el tamaño permitido o usa una DTD.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new McpException("El archivo no está disponible en la bandeja privada.");
        }
    }

    private static CfdiSummary ReadInboxFile(string reference)
    {
        using var stream = PrivateInbox.OpenXml(reference, CfdiXmlReader.MaxDocumentSize);
        return CfdiXmlReader.Read(stream);
    }
}
