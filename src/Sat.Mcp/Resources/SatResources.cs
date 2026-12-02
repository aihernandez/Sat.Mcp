using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Sat.Mcp.Cfdi;
using Sat.Mcp.Cfdi.Downloads;
using Sat.Mcp.Documents;
using Sat.Mcp.Profiles;
using Sat.Mcp.Tools.Cfdi;

namespace Sat.Mcp.Resources;

[McpServerResourceType]
internal sealed class SatResources(FiscalProfiles profiles, DownloadCoordinator coordinator, CfdiSchemaValidator schemas)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [McpServerResource(UriTemplate = "sat://cobertura", Name = "cobertura", MimeType = "application/json")]
    [Description("Cobertura operativa de Sat.Mcp y perfiles visibles al operador local.")]
    public string Coverage()
    {
        return JsonSerializer.Serialize(new
    {
        consultaPublica = true,
        lecturaXml = true,
        guiasDocumentales = true,
        perfilesConfigurados = profiles.AuthorizedProfiles().Select(profile => profile.Alias).ToArray(),
        descargaAutenticada = "requiere firmador local habilitado",
        frontera = "consulta y recuperación"
    }, JsonOptions);
    }

    [McpServerResource(UriTemplate = "sat://tramites/{clave}", Name = "tramites", MimeType = "application/json")]
    [Description("Ficha oficial de recuperación documental.")]
    public string Guide(string clave)
    {
        return JsonSerializer.Serialize(SatDocumentCatalog.Find(clave)
        ?? throw new McpException("La ficha no está disponible para esa clave."), JsonOptions);
    }

    [McpServerResource(UriTemplate = "sat://catalogos/{catalogo}/{version}", Name = "catalogo_cfdi", MimeType = "application/json")]
    [Description("Primeras claves del catálogo XSD instalado para CFDI 3.3 o 4.0.")]
    public Task<string> Catalog(string catalogo, string version)
    {
        if (version is not ("3.3" or "4.0"))
        {
            throw new McpException("Selecciona la versión 3.3 o 4.0.");
        }

        return DownloadTools.RunAsync(() => Task.FromResult(JsonSerializer.Serialize(
            schemas.SearchCodes(catalogo, null, 0), JsonOptions)));
    }

    [McpServerResource(UriTemplate = "sat://descargas/{id}/acuse", Name = "acuse_descarga", MimeType = "application/json")]
    [Description("Constancia local de una solicitud visible al operador.")]
    public Task<string> Receipt(Guid id)
    {
        return DownloadTools.RunAsync(() => Task.FromResult(JsonSerializer.Serialize(
            RequestResult.FromRequest(coordinator.GetLocalReceipt(id)), JsonOptions)));
    }

    [McpServerResource(UriTemplate = "sat://descargas/{id}/paquetes/{package}", Name = "paquete_descarga", MimeType = "application/zip")]
    [Description("Recupera los bytes de un ZIP finalizado del perfil autorizado.")]
    public Task<BlobResourceContents> Package(Guid id, string package, CancellationToken cancellationToken)
    {
        return DownloadTools.RunAsync(async () => BlobResourceContents.FromBytes(
            await coordinator.ReadSavedPackageAsync(id, package, cancellationToken),
            $"sat://descargas/{id:D}/paquetes/{package}", "application/zip"));
    }
}
