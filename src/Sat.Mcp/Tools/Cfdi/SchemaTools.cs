using System.ComponentModel;
using System.Text;
using System.Xml;
using System.Xml.Schema;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Sat.Mcp.Cfdi;
using Sat.Mcp.Documents;

namespace Sat.Mcp.Tools.Cfdi;

[McpServerToolType]
internal sealed class SchemaTools(CfdiSchemaValidator validator)
{
    [McpServerTool(Name = "sat_buscar_claves_catalogo", ReadOnly = true, UseStructuredContent = true)]
    [Description("Busca claves enumeradas en el XSD local del SAT. La fuente XSD proporciona claves y su estructura.")]
    public Task<CatalogResult> SearchCodes(string catalogo, string? clave = null, int posicion = 0)
    {
        return DownloadTools.RunAsync(() => Task.FromResult(validator.SearchCodes(catalogo, clave, posicion)));
    }

    [McpServerTool(Name = "sat_validar_estructura_cfdi", ReadOnly = true, UseStructuredContent = true)]
    [Description("Comprueba la estructura local del CFDI con los XSD instalados del SAT. Los resultados muestran tipo y ubicación de cada incidencia.")]
    public SchemaReport Validate(string? archivo = null, string? xml = null)
    {
        if ((archivo is null) == (xml is null) || xml?.Length > CfdiXmlReader.MaxDocumentSize)
        {
            throw new McpException("Indica exactamente un CFDI XML dentro del tamaño permitido o una referencia privada.");
        }

        try
        {
            using Stream document = xml is null
                ? PrivateInbox.OpenXml(archivo!, CfdiXmlReader.MaxDocumentSize)
                : new MemoryStream(Encoding.UTF8.GetBytes(xml), writable: false);
            return validator.Validate(document);
        }
        catch (InvalidDataException error)
        {
            throw new McpException(error.Message);
        }
        catch (Exception error) when (error is XmlException or XmlSchemaException or IOException or UnauthorizedAccessException)
        {
            throw new McpException("No se pudo validar el CFDI. Comprueba el XML y la instalación del paquete de esquemas SAT.");
        }
    }
}
