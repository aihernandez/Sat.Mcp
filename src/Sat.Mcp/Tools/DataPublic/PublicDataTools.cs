using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Sat.Mcp.DataPublic;
using Sat.Mcp.Tools.Cfdi;

namespace Sat.Mcp.Tools.DataPublic;

[McpServerToolType]
internal sealed class PublicDataTools(PublicListings listings)
{
    [McpServerTool(Name = "sat_sincronizar_datos_publicos", ReadOnly = false, Destructive = false, UseStructuredContent = true)]
    [Description("Actualiza una copia local de un listado abierto del SAT sin consultar datos del contribuyente.")]
    public Task<PublicationSnapshot> RefreshAsync(string listado, CancellationToken cancellationToken)
    {
        return DownloadTools.RunAsync(async () =>
        {
            try
            {
                return await listings.RefreshAsync(listado, cancellationToken);
            }
            catch (HttpRequestException)
            {
                throw new McpException("No se pudo actualizar el listado oficial. La copia anterior se conserva.");
            }
            catch (InvalidDataException error)
            {
                throw new McpException($"{error.Message} El archivo recibido no se publicó.");
            }
        });
    }

    [McpServerTool(Name = "sat_consultar_listados_rfc", ReadOnly = true, UseStructuredContent = true)]
    [Description("Busca un RFC en una copia local de los listados 69-B, 69-B Bis y categorías disponibles del artículo 69.")]
    public Task<LookupResult> Lookup(string listado, string rfc, CancellationToken cancellationToken)
    {
        return DownloadTools.RunAsync(() => Task.FromResult(listings.Lookup(listado, rfc, cancellationToken)));
    }
}
