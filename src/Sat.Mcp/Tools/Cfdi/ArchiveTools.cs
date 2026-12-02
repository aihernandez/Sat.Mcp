using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Sat.Mcp.Documents.Archive;

namespace Sat.Mcp.Tools.Cfdi;

[McpServerToolType]
internal sealed class ArchiveTools(InvoiceArchive archive)
{
    [McpServerTool(Name = "sat_importar_paquete", ReadOnly = false, Destructive = false, UseStructuredContent = true)]
    [Description("Importa a un archivo local los XML de un paquete CFDI finalizado del perfil.")]
    public Task<ImportResult> ImportAsync(string perfil, string paquete, CancellationToken cancellationToken)
    {
        return DownloadTools.RunAsync(() => archive.ImportAsync(perfil, paquete, cancellationToken));
    }

    [McpServerTool(Name = "sat_buscar_comprobantes", ReadOnly = true, UseStructuredContent = true)]
    [Description("Busca CFDI archivados por periodo, RFC, UUID o tipo en este perfil.")]
    public Task<SearchResult> Search(
        string perfil,
        DateOnly? fechaInicial = null,
        DateOnly? fechaFinal = null,
        string? rfc = null,
        Guid? uuid = null,
        string? tipo = null,
        int posicion = 0)
    {
        return DownloadTools.RunAsync(() =>
            Task.FromResult(archive.Search(perfil, fechaInicial, fechaFinal, rfc, uuid, tipo, posicion)));
    }

    [McpServerTool(Name = "sat_conciliar_comprobantes", ReadOnly = false, Destructive = false, UseStructuredContent = true)]
    [Description("Compara CFDI de un periodo con registros locales por UUID, moneda e importe.")]
    public Task<ReconciliationResult> Reconcile(
        string perfil, DateOnly fechaInicial, DateOnly fechaFinal, IReadOnlyList<LedgerLine> registros)
    {
        return DownloadTools.RunAsync(() => Task.FromResult(archive.Reconcile(perfil, fechaInicial, fechaFinal, registros)));
    }

    [McpServerTool(Name = "sat_exportar_comprobantes", ReadOnly = false, Destructive = false, UseStructuredContent = true)]
    [Description("Guarda las diferencias de una conciliación del perfil en un archivo CSV privado.")]
    public Task<ExportResult> ExportAsync(
        string perfil, Guid resultadoId, CancellationToken cancellationToken, string formato = "csv")
    {
        if (!string.Equals(formato, "csv", StringComparison.OrdinalIgnoreCase))
        {
            throw new McpException("Selecciona el formato CSV.");
        }

        return DownloadTools.RunAsync(() => archive.ExportAsync(perfil, resultadoId, cancellationToken));
    }
}
