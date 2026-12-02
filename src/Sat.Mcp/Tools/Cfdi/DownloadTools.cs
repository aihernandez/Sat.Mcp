using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Sat.Mcp.Cfdi.Downloads;
using Sat.Mcp.Storage;

namespace Sat.Mcp.Tools.Cfdi;

[McpServerToolType]
internal sealed class DownloadTools(DownloadCoordinator coordinator)
{
    [McpServerTool(Name = "sat_solicitar_descarga", ReadOnly = false, Destructive = false, UseStructuredContent = true)]
    [Description("Abre un folio técnico de recuperación de comprobantes existentes. Reutiliza idOperacion al reintentar la misma intención.")]
    public Task<RequestResult> SubmitAsync(
        string perfil,
        string rol,
        DateOnly fechaInicial,
        DateOnly fechaFinal,
        Guid idOperacion,
        CancellationToken cancellationToken,
        string familia = "cfdi")
    {
        return RunAsync(async () => RequestResult.FromRequest(
            await coordinator.SubmitAsync(perfil, rol, fechaInicial, fechaFinal, idOperacion, familia, cancellationToken)));
    }

    [McpServerTool(Name = "sat_listar_solicitudes", ReadOnly = true, UseStructuredContent = true)]
    [Description("Lista solicitudes de recuperación de un perfil con filtros opcionales por estado y periodo.")]
    public Task<RequestList> List(
        string perfil, string? estado = null, DateOnly? fechaInicial = null, DateOnly? fechaFinal = null)
    {
        return RunAsync(() => Task.FromResult(new RequestList(coordinator.List(perfil, estado, fechaInicial, fechaFinal)
            .Select(RequestResult.FromRequest).ToArray())));
    }

    [McpServerTool(Name = "sat_consultar_descarga", ReadOnly = true, UseStructuredContent = true)]
    [Description("Comprueba estado e identificadores de paquetes de una solicitud del perfil.")]
    public Task<RequestResult> VerifyAsync(string perfil, Guid solicitudRef, CancellationToken cancellationToken)
    {
        return RunAsync(async () => RequestResult.FromRequest(await coordinator.VerifyAsync(perfil, solicitudRef, cancellationToken)));
    }

    [McpServerTool(Name = "sat_descargar_paquete", ReadOnly = false, Destructive = false, UseStructuredContent = true)]
    [Description("Recupera el ZIP original o reutiliza su referencia privada tras verificar integridad.")]
    public Task<SavedPackage> DownloadAsync(
        string perfil, Guid solicitudRef, string idPaquete, CancellationToken cancellationToken)
    {
        return RunAsync(() => coordinator.DownloadAsync(perfil, solicitudRef, idPaquete, cancellationToken));
    }

    [McpServerTool(Name = "sat_diagnosticar_integracion", ReadOnly = true, UseStructuredContent = true)]
    [Description("Consulta el registro local de operaciones de un perfil autorizado.")]
    public Task<IntegrationStatus> Diagnose(string perfil)
    {
        return RunAsync(() => Task.FromResult(new IntegrationStatus(perfil, coordinator.GetAudit(perfil))));
    }

    internal static async Task<T> RunAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation();
        }
        catch (UnauthorizedAccessException)
        {
            throw new McpException("La operación o referencia no está disponible para este perfil.");
        }
        catch (ArgumentException error)
        {
            throw new McpException(error.Message);
        }
        catch (InvalidDataException error)
        {
            throw new McpException(error.Message);
        }
        catch (Exception error) when (error is IOException or TimeoutException or JsonException or InvalidOperationException)
        {
            throw new McpException("No se pudo completar la consulta local. Verifica la disponibilidad del firmador y el estado en la bitácora.");
        }
    }
}

internal sealed record RequestList(IReadOnlyList<RequestResult> Solicitudes);
internal sealed record IntegrationStatus(string Perfil, IReadOnlyList<AuditEntry> Eventos);

internal sealed record RequestResult(
    Guid SolicitudRef,
    string Familia,
    string Rol,
    DateOnly FechaInicial,
    DateOnly FechaFinal,
    string EstadoLocal,
    string? IdSolicitudSat,
    string? CodigoSat,
    IReadOnlyList<string> IdsPaquetes,
    string? AccionSiguiente)
{
    public static RequestResult FromRequest(DownloadRequest request)
    {
        var nextAction = request.State switch
        {
            "no_enviada" => "Revisar la conexión y autenticación del firmador y reintentar con el mismo idOperacion.",
            "incierta" => "Revisar el folio con el operador antes de solicitar de nuevo.",
            _ => null
        };

        return new(
            request.Id,
            request.Family,
            request.Role,
            request.From,
            request.Through,
            request.State,
            request.OfficialId,
            request.ProviderCode,
            request.PackageIds,
            nextAction);
    }
}
