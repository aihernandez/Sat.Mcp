using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Sat.Mcp.Integrations.Sat;

namespace Sat.Mcp.Signer.Signing;

internal sealed partial class SatDownloadSoapClient(
    HttpClient http, X509Certificate2 certificate, string rfc, TimeProvider clock)
{
    private static readonly XNamespace Soap = SoapSignatures.SoapNamespace;
    private static readonly XNamespace Auth = SoapSignatures.AuthNamespace;
    private static readonly XNamespace Sat = SoapSignatures.ServiceNamespace;

    public async Task<DownloadReply> InvokeAsync(DownloadCommand command, CancellationToken token)
    {
        var host = command.Family switch
        {
            "cfdi" => "cfdi",
            "retenciones" => "reten",
            _ => throw new ArgumentException("Familia de comprobantes inválida.")
        };
        var requestHost = $"https://{host}descargamasivasolicitud.clouda.sat.gob.mx";
        var (url, action, operation, payload) = CreateRequest(command, host, requestHost);
        string accessToken;
        string envelope;
        try
        {
            accessToken = await AuthenticateAsync(requestHost, token);
            envelope = SoapSignatures.Operation(operation, payload, certificate);
        }
        catch (Exception error) when (
            command.Operation is DownloadOperation.SubmitIssued or DownloadOperation.SubmitReceived
            && (error is HttpRequestException or IOException or InvalidDataException or XmlException
                or CryptographicException or InvalidOperationException or FormatException
                || error is OperationCanceledException && !token.IsCancellationRequested))
        {
            return new DownloadReply("desconocido", NotSubmitted: true);
        }

        var response = await PostAsync(url, action, envelope, accessToken, token);
        return ParseReply(command.Operation, operation, response);
    }

    private async Task<string> AuthenticateAsync(string requestHost, CancellationToken token)
    {
        var authentication = await PostAsync(
            requestHost + "/Autenticacion/Autenticacion.svc",
            Auth.NamespaceName + "/IAutenticacion/Autentica",
            SoapSignatures.Authenticate(certificate, clock.GetUtcNow()), null, token);
        var accessToken = (string?)authentication.Element(Auth + "AutenticaResult");
        if (accessToken is null || !TokenCharacters().IsMatch(accessToken))
        {
            throw new InvalidDataException("El SAT no devolvió un token válido.");
        }

        return accessToken;
    }

    private (string Url, string Action, string Operation, XElement Payload) CreateRequest(
        DownloadCommand command, string host, string requestHost)
    {
        if (command.Operation is DownloadOperation.SubmitIssued or DownloadOperation.SubmitReceived)
        {
            if (command.From is not { } from || command.Through is not { } through || from > through)
            {
                throw new ArgumentException("Periodo de descarga inválido.");
            }

            var issued = command.Operation == DownloadOperation.SubmitIssued;
            var operation = issued ? "SolicitaDescargaEmitidos" : "SolicitaDescargaRecibidos";
            var payload = new XElement(Sat + "solicitud",
                new XAttribute("FechaInicial", DateText(from) + "T00:00:00"),
                new XAttribute("FechaFinal", DateText(through) + "T23:59:59"),
                new XAttribute(issued ? "RfcEmisor" : "RfcReceptor", rfc),
                new XAttribute("RfcSolicitante", rfc),
                new XAttribute("TipoSolicitud", "CFDI"));
            return (requestHost + "/SolicitaDescargaService.svc",
                Sat.NamespaceName + "/ISolicitaDescargaService/" + operation, operation, payload);
        }

        if (command.Operation == DownloadOperation.Verify && Guid.TryParse(command.OfficialId, out var requestId))
        {
            const string operation = "VerificaSolicitudDescarga";
            var payload = new XElement(Sat + "solicitud", new XAttribute("IdSolicitud", requestId.ToString("D")),
                new XAttribute("RfcSolicitante", rfc));
            return (requestHost + "/VerificaSolicitudDescargaService.svc",
                Sat.NamespaceName + "/IVerificaSolicitudDescargaService/" + operation, operation, payload);
        }

        if (command.Operation == DownloadOperation.Package && command.PackageId is { } package && PackageId().IsMatch(package))
        {
            var payload = new XElement(Sat + "peticionDescarga", new XAttribute("IdPaquete", package),
                new XAttribute("RfcSolicitante", rfc));
            return ($"https://{host}descargamasiva.clouda.sat.gob.mx/DescargaMasivaService.svc",
                Sat.NamespaceName + "/IDescargaMasivaTercerosService/Descargar", "PeticionDescargaMasivaTercerosEntrada",
                payload);
        }

        throw new ArgumentException("Operación de recuperación inválida.");
    }

    private async Task<XElement> PostAsync(
        string url, string action, string envelope, string? accessToken, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Content = new StringContent(envelope, Encoding.UTF8, "text/xml");
        request.Headers.Add("SOAPAction", "\"" + action + "\"");
        if (accessToken is not null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", "WRAP access_token=\"" + accessToken + "\"");
        }

        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        await using var content = await response.Content.ReadAsStreamAsync(token);
        using var reader = XmlReader.Create(content, new XmlReaderSettings
        {
            Async = true,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = DownloadProtocol.MaxResponseFrame
        });
        var xml = await XDocument.LoadAsync(reader, LoadOptions.None, token);
        var result = xml.Root?.Element(Soap + "Body")?.Elements().SingleOrDefault()
            ?? throw new InvalidDataException("El SAT devolvió un XML SOAP sin respuesta.");
        if (result.Name == Soap + "Fault")
        {
            throw new InvalidDataException("El SAT devolvió un fallo SOAP.");
        }

        if (result.Name == Sat + "RespuestaDescargaMasivaTercerosSalida")
        {
            var header = xml.Root?.Element(Soap + "Header")?.Element(Sat + "respuesta");
            var code = (string?)header?.Attribute("CodEstatus");
            if (code is not null)
            {
                result.SetAttributeValue("CodEstatus", code);
            }
        }

        return result;
    }

    private static DownloadReply ParseReply(DownloadOperation operation, string method, XElement response)
    {
        if (operation == DownloadOperation.Package)
        {
            if (response.Name != Sat + "RespuestaDescargaMasivaTercerosSalida")
            {
                throw new InvalidDataException("La respuesta de descarga no coincide con su contrato.");
            }

            var code = (string?)response.Attribute("CodEstatus") ?? "";
            var value = (string?)response.Element(Sat + "Paquete");
            return new DownloadReply(code, Zip: code == "5000" && !string.IsNullOrWhiteSpace(value)
                ? Convert.FromBase64String(value)
                : null);
        }

        var item = response.Name == Sat + (method + "Response") ? response.Element(Sat + (method + "Result")) : null;
        if (item is null)
        {
            throw new InvalidDataException("La respuesta del SAT no coincide con la operación.");
        }

        return new DownloadReply((string?)item.Attribute("CodEstatus") ?? "",
            (string?)item.Attribute("IdSolicitud"), (int?)item.Attribute("EstadoSolicitud"),
            operation == DownloadOperation.Verify ? item.Elements(Sat + "IdsPaquetes").Select(id => id.Value).ToArray() : null);
    }

    private static string DateText(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9_-]{0,127}\z", RegexOptions.CultureInvariant)]
    private static partial Regex PackageId();

    [GeneratedRegex(@"\A[A-Za-z0-9._%+&=/-]{1,8192}\z", RegexOptions.CultureInvariant)]
    private static partial Regex TokenCharacters();
}
