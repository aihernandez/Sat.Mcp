using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Sat.Mcp.Cfdi;

namespace Sat.Mcp.Tools;

[McpServerToolType]
internal sealed class CfdiTools(SatCfdiClient client)
{
    [McpServerTool(Name = "sat_consultar_cfdi", ReadOnly = true, UseStructuredContent = true)]
    [Description("Consulta el estado de un CFDI en el SAT. Envía los datos de la factura al servicio público del SAT.")]
    public async Task<ConsultaCfdiResult> ConsultarAsync(
        [Description("Folio fiscal UUID del timbre digital.")] Guid uuid,
        [Description("RFC del emisor del CFDI.")] string rfcEmisor,
        [Description("RFC del receptor del CFDI.")] string rfcReceptor,
        [Description("Total del CFDI como texto con punto decimal. Ejemplo: 25.50.")] string total,
        [Description("Últimos ocho caracteres del atributo Sello del CFDI. Distingue mayúsculas de minúsculas.")]
        string ultimosOchoDelSello,
        CancellationToken cancellationToken)
    {
        if (uuid == Guid.Empty)
        {
            throw new McpException("Indica el folio fiscal UUID del CFDI.");
        }

        rfcEmisor = NormalizarRfc(rfcEmisor, "emisor");
        rfcReceptor = NormalizarRfc(rfcReceptor, "receptor");

        if (string.IsNullOrEmpty(total) || !Regex.IsMatch(total, @"\A[0-9]{1,18}(\.[0-9]{1,6})?\z"))
        {
            throw new McpException("Indica el total con hasta 18 enteros y seis decimales, separados por un punto.");
        }

        if (ultimosOchoDelSello?.Length != 8
            || !Regex.IsMatch(ultimosOchoDelSello, @"\A[A-Za-z0-9+/]{6,8}={0,2}\z"))
        {
            throw new McpException("Indica exactamente los últimos ocho caracteres del sello del emisor.");
        }

        var monto = decimal.Parse(total, CultureInfo.InvariantCulture).ToString("0.######", CultureInfo.InvariantCulture);
        var expresionImpresa = $"?id={uuid:D}&re={Uri.EscapeDataString(rfcEmisor)}"
            + $"&rr={Uri.EscapeDataString(rfcReceptor)}&tt={monto}&fe={Uri.EscapeDataString(ultimosOchoDelSello)}";

        try
        {
            return await client.ConsultarAsync(expresionImpresa, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new McpException("El servicio de consulta del SAT excedió el tiempo de espera.");
        }
        catch (HttpRequestException)
        {
            throw new McpException("No se pudo completar la consulta al SAT. Verifica la conexión HTTPS e inténtalo de nuevo.");
        }
        catch (Exception exception) when (exception is XmlException or InvalidDataException)
        {
            throw new McpException("El SAT devolvió una respuesta distinta al acuse SOAP esperado.");
        }
    }

    private static string NormalizarRfc(string rfc, string rol)
    {
        var normalizado = rfc?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalizado)
            || !Regex.IsMatch(normalizado, @"\A[A-ZÑ&]{3,4}[0-9]{6}[A-Z0-9]{3}\z"))
        {
            throw new McpException($"El RFC del {rol} debe tener el formato de 12 o 13 caracteres.");
        }

        return normalizado;
    }
}
