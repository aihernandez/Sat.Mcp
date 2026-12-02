using System.Net;
using System.Text;
using System.Xml.Linq;
using FluentAssertions;
using Sat.Mcp.Cfdi;
using Xunit;

namespace Sat.Mcp.UnitTests.Cfdi;

public sealed class SatCfdiClientTests
{
    private const string PrintedExpression =
        "?id=660bc9f1-e23b-43d4-adff-7cd2e348432c&re=XAXX010101000&rr=XEXX010101000&tt=25.5&fe=QWJjZA%3D%3D";

    [Fact]
    public async Task QueryAsync_SyntheticInvoice_SendsDocumentedPublicSoapRequest()
    {
        var handler = new RecordingSoapHandler(CreateResponse("true"));
        using var http = new HttpClient(handler);
        var client = new SatCfdiClient(http);

        await client.ConsultarAsync(PrintedExpression, TestContext.Current.CancellationToken);

        var request = Assert.IsType<CapturedRequest>(handler.Request);
        request.Method.Should().Be(HttpMethod.Post);
        request.Address.Should().Be("https://consultaqr.facturaelectronica.sat.gob.mx/ConsultaCFDIService.svc");
        request.MediaType.Should().Be("text/xml");
        request.SoapActions.Should().Equal("\"http://tempuri.org/IConsultaCFDIService/Consulta\"");
        request.HasAuthorization.Should().BeFalse();
        XNamespace soap = "http://schemas.xmlsoap.org/soap/envelope/";
        XNamespace service = "http://tempuri.org/";
        var envelope = Assert.IsType<XElement>(XDocument.Parse(request.Body).Root);
        envelope.Name.Should().Be(soap + "Envelope");
        var query = envelope.Element(soap + "Body")?.Element(service + "Consulta");
        Assert.Equal(PrintedExpression, query?.Element(service + "expresionImpresa")?.Value);
    }

    [Theory]
    [InlineData("true")]
    [InlineData("1")]
    public async Task QueryAsync_NillableSoapFields_ReturnsNullAndPreservesReportedStatuses(string nil)
    {
        using var http = new HttpClient(new RecordingSoapHandler(CreateResponse(nil)));
        var client = new SatCfdiClient(http);

        var result = await client.ConsultarAsync(PrintedExpression, TestContext.Current.CancellationToken);

        result.Should().BeEquivalentTo(new
        {
            CodigoEstatus = "S - Comprobante obtenido satisfactoriamente.",
            Estado = "Vigente",
            EsCancelable = "Cancelable con aceptación",
            EstatusCancelacion = "En proceso",
            ValidacionEFOS = (string?)null
        });
    }

    private static string CreateResponse(string nil)
    {
        return $$"""
        <s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/"
                    xmlns:t="http://tempuri.org/"
                    xmlns:d="http://schemas.datacontract.org/2004/07/Sat.Cfdi.Negocio.ConsultaCfdi.Servicio"
                    xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
          <s:Body>
            <t:ConsultaResponse>
              <t:ConsultaResult>
                <d:CodigoEstatus>S - Comprobante obtenido satisfactoriamente.</d:CodigoEstatus>
                <d:EsCancelable>Cancelable con aceptación</d:EsCancelable>
                <d:Estado>Vigente</d:Estado>
                <d:EstatusCancelacion>En proceso</d:EstatusCancelacion>
                <d:ValidacionEFOS xsi:nil="{{nil}}" />
              </t:ConsultaResult>
            </t:ConsultaResponse>
          </s:Body>
        </s:Envelope>
        """;
    }

    private sealed class RecordingSoapHandler(string response) : HttpMessageHandler
    {
        public CapturedRequest? Request { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var content = Assert.IsAssignableFrom<HttpContent>(request.Content);
            request.Headers.TryGetValues("SOAPAction", out var actions);
            Request = new CapturedRequest(
                request.Method,
                request.RequestUri?.AbsoluteUri,
                content.Headers.ContentType?.MediaType,
                actions?.ToArray() ?? [],
                request.Headers.Contains("Authorization"),
                await content.ReadAsStringAsync(cancellationToken));

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response, Encoding.UTF8, "text/xml")
            };
        }
    }

    private sealed record CapturedRequest(
        HttpMethod Method,
        string? Address,
        string? MediaType,
        string[] SoapActions,
        bool HasAuthorization,
        string Body);
}
