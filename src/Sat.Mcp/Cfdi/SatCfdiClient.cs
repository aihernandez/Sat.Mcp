using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Sat.Mcp.Cfdi;

internal sealed class SatCfdiClient(HttpClient httpClient)
{
    private const string Endpoint =
        "https://consultaqr.facturaelectronica.sat.gob.mx/ConsultaCFDIService.svc";

    private static readonly XNamespace SoapNamespace = "http://schemas.xmlsoap.org/soap/envelope/";
    private static readonly XNamespace ServiceNamespace = "http://tempuri.org/";
    private static readonly XNamespace DataNamespace =
        "http://schemas.datacontract.org/2004/07/Sat.Cfdi.Negocio.ConsultaCfdi.Servicio";
    private static readonly XName NilAttribute = XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance");

    public async Task<ConsultaCfdiResult> ConsultarAsync(string expresionImpresa, CancellationToken cancellationToken)
    {
        var consulta = new XElement(ServiceNamespace + "Consulta",
            new XElement(ServiceNamespace + "expresionImpresa", expresionImpresa));
        var envelope = new XElement(SoapNamespace + "Envelope",
            new XElement(SoapNamespace + "Body", consulta));

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Add("SOAPAction", "\"http://tempuri.org/IConsultaCFDIService/Consulta\"");
        request.Content = new StringContent(envelope.ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "text/xml");

        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            Async = true,
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = 64 * 1024,
            XmlResolver = null
        });
        var document = await XDocument.LoadAsync(reader, LoadOptions.None, cancellationToken);
        var acuse = document.Element(SoapNamespace + "Envelope")?
            .Element(SoapNamespace + "Body")?
            .Element(ServiceNamespace + "ConsultaResponse")?
            .Element(ServiceNamespace + "ConsultaResult");

        var codigoEstatus = ReadNullableString(acuse?.Element(DataNamespace + "CodigoEstatus"));
        if (acuse is null || string.IsNullOrWhiteSpace(codigoEstatus))
        {
            throw new InvalidDataException("La respuesta SOAP carece de un acuse con código de estatus.");
        }

        return new ConsultaCfdiResult(
            codigoEstatus,
            ReadNullableString(acuse.Element(DataNamespace + "Estado")),
            ReadNullableString(acuse.Element(DataNamespace + "EsCancelable")),
            ReadNullableString(acuse.Element(DataNamespace + "EstatusCancelacion")),
            ReadNullableString(acuse.Element(DataNamespace + "ValidacionEFOS")));
    }

    private static string? ReadNullableString(XElement? element)
    {
        return element?.Attribute(NilAttribute)?.Value.Trim() is "true" or "1" ? null : element?.Value;
    }
}
