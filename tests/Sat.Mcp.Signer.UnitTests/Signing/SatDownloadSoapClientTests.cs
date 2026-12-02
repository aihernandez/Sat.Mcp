using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Sat.Mcp.Integrations.Sat;
using Sat.Mcp.Signer.Signing;
using Xunit;

namespace Sat.Mcp.Signer.UnitTests.Signing;

public sealed class SatDownloadSoapClientTests
{
    private const string SyntheticRfc = "XAXX010101000";
    private const string Token = "synthetic.example.token";
    private static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";
    private static readonly XNamespace Sat = "http://DescargaMasivaTerceros.sat.gob.mx";
    private static readonly XNamespace Auth = "http://DescargaMasivaTerceros.gob.mx";
    private static readonly XNamespace SignatureNamespace = "http://www.w3.org/2000/09/xmldsig#";

    [Theory]
    [InlineData("cfdi", "cfdi", 1, "SolicitaDescargaEmitidos", "RfcEmisor")]
    [InlineData("retenciones", "reten", 2, "SolicitaDescargaRecibidos", "RfcReceptor")]
    public async Task InvokeAsync_OwnProfileAndPeriod_SignsDocumentedActionsAndKeepsTokenInHttp(
        string family, string hostPrefix, int kind, string operation, string roleField)
    {
        using var rsa = RSA.Create(2048);
        using var certificate = CreateCertificate(rsa);
        var transport = new StubHandler(SatEnvelope(new XElement(Sat + (operation + "Response"),
            new XElement(Sat + (operation + "Result"),
                new XAttribute("CodEstatus", "5000"),
                new XAttribute("IdSolicitud", "4e80345d-917f-40bb-a98f-4a73939343c5")))));
        using var http = new HttpClient(transport);
        var client = new SatDownloadSoapClient(http, certificate, SyntheticRfc, TimeProvider.System);
        var request = new DownloadCommand("alpha", (DownloadOperation)kind, family,
            new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        var reply = await client.InvokeAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal("5000", reply.Code);
        Assert.Equal("4e80345d-917f-40bb-a98f-4a73939343c5", reply.OfficialId);
        Assert.Collection(transport.Requests,
            first =>
            {
                Assert.Equal($"https://{hostPrefix}descargamasivasolicitud.clouda.sat.gob.mx/Autenticacion/Autenticacion.svc", first.Url);
                Assert.Equal("\"http://DescargaMasivaTerceros.gob.mx/IAutenticacion/Autentica\"", first.Action);
                Assert.Null(first.Authorization);
                Assert.Contains(first.Xml.Descendants(), item => item.Name == Auth + "Autentica");
                Assert.NotEmpty(first.Xml.Descendants(SignatureNamespace + "SignatureValue").Single().Value);
            },
            second =>
            {
                Assert.Equal($"https://{hostPrefix}descargamasivasolicitud.clouda.sat.gob.mx/SolicitaDescargaService.svc", second.Url);
                Assert.Equal($"\"{Sat}/ISolicitaDescargaService/{operation}\"", second.Action);
                Assert.Equal($"WRAP access_token=\"{Token}\"", second.Authorization);
                var payload = Assert.Single(second.Xml.Descendants(Sat + "solicitud"));
                Assert.Equal(SyntheticRfc, (string?)payload.Attribute(roleField));
                Assert.Equal(SyntheticRfc, (string?)payload.Attribute("RfcSolicitante"));
                Assert.Equal("2026-11-01T00:00:00", (string?)payload.Attribute("FechaInicial"));
                Assert.Equal("2026-11-30T23:59:59", (string?)payload.Attribute("FechaFinal"));
                Assert.True(VerifyOperationSignature(payload, certificate));
            });
    }

    [Fact]
    public async Task InvokeAsync_UnsupportedOperation_RejectsBeforeAuthentication()
    {
        using var rsa = RSA.Create(2048);
        using var certificate = CreateCertificate(rsa);
        var transport = new StubHandler("");
        using var http = new HttpClient(transport);
        var client = new SatDownloadSoapClient(http, certificate, SyntheticRfc, TimeProvider.System);

        await Assert.ThrowsAsync<ArgumentException>(() => client.InvokeAsync(
            new DownloadCommand("alpha", (DownloadOperation)99, "cfdi"), TestContext.Current.CancellationToken));

        Assert.Empty(transport.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, Token, false)]
    [InlineData(HttpStatusCode.OK, "invalid token", false)]
    [InlineData(HttpStatusCode.OK, Token, true)]
    public async Task InvokeAsync_FailedAuthentication_ConfirmsDownloadWasNotSubmitted(
        HttpStatusCode status,
        string token,
        bool timeout)
    {
        using var rsa = RSA.Create(2048);
        using var certificate = CreateCertificate(rsa);
        var transport = new StubHandler("", authenticationStatus: status, authenticationToken: token, authenticationTimeout: timeout);
        using var http = new HttpClient(transport);
        var client = new SatDownloadSoapClient(http, certificate, SyntheticRfc, TimeProvider.System);

        var reply = await client.InvokeAsync(CreateSubmission(), TestContext.Current.CancellationToken);

        Assert.True(reply.NotSubmitted);
        Assert.Null(reply.OfficialId);
        Assert.EndsWith("/Autenticacion/Autenticacion.svc", Assert.Single(transport.Requests).Url);
    }

    [Fact]
    public async Task InvokeAsync_FailedSubmissionResponse_LeavesOutcomeUncertain()
    {
        using var rsa = RSA.Create(2048);
        using var certificate = CreateCertificate(rsa);
        var transport = new StubHandler("", operationStatus: HttpStatusCode.ServiceUnavailable);
        using var http = new HttpClient(transport);
        var client = new SatDownloadSoapClient(http, certificate, SyntheticRfc, TimeProvider.System);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.InvokeAsync(CreateSubmission(), TestContext.Current.CancellationToken));

        Assert.Equal(2, transport.Requests.Count);
        Assert.EndsWith("/SolicitaDescargaService.svc", transport.Requests[1].Url);
    }

    [Fact]
    public async Task InvokeAsync_SignedPackageRequest_ReturnsOriginalResponseBytes()
    {
        using var rsa = RSA.Create(2048);
        using var certificate = CreateCertificate(rsa);
        byte[] bytes = [1, 2, 3, 4, 5];
        var response = new XElement(Soap + "Envelope",
            new XElement(Soap + "Header", new XElement(Sat + "respuesta", new XAttribute("CodEstatus", "5000"))),
            new XElement(Soap + "Body", new XElement(Sat + "RespuestaDescargaMasivaTercerosSalida",
                new XElement(Sat + "Paquete", Convert.ToBase64String(bytes)))));
        var transport = new StubHandler(response.ToString());
        using var http = new HttpClient(transport);
        var client = new SatDownloadSoapClient(http, certificate, SyntheticRfc, TimeProvider.System);

        var result = await client.InvokeAsync(
            new DownloadCommand("alpha", DownloadOperation.Package, "cfdi", PackageId: "example_01"),
            TestContext.Current.CancellationToken);

        Assert.Equal("5000", result.Code);
        Assert.Equal(bytes, result.Zip);
        var packageCall = transport.Requests[1];
        Assert.Equal("https://cfdidescargamasiva.clouda.sat.gob.mx/DescargaMasivaService.svc", packageCall.Url);
        var payload = Assert.Single(packageCall.Xml.Descendants(Sat + "peticionDescarga"));
        Assert.Equal("example_01", (string?)payload.Attribute("IdPaquete"));
        Assert.True(VerifyOperationSignature(payload, certificate));
    }

    private static X509Certificate2 CreateCertificate(RSA rsa)
    {
        var request = new CertificateRequest("CN=SAT MCP Synthetic Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return request.CreateSelfSigned(new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2035, 1, 1, 0, 0, 0, TimeSpan.Zero));
    }

    private static DownloadCommand CreateSubmission()
    {
        return new DownloadCommand("alpha", DownloadOperation.SubmitIssued, "cfdi",
            new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
    }

    private static bool VerifyOperationSignature(XElement element, X509Certificate2 certificate)
    {
        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        document.LoadXml(element.ToString(SaveOptions.DisableFormatting));
        var signature = (XmlElement)document.GetElementsByTagName("Signature", SignatureNamespace.NamespaceName)[0]!;
        var verifier = new SignedXml(document);
        verifier.LoadXml(signature);
        return verifier.CheckSignature(certificate, verifySignatureOnly: true);
    }

    private static string SatEnvelope(XElement body)
    {
        return new XElement(Soap + "Envelope",
        new XElement(Soap + "Body", body)).ToString();
    }

    private sealed class StubHandler(
        string operationResponse,
        HttpStatusCode authenticationStatus = HttpStatusCode.OK,
        string authenticationToken = Token,
        HttpStatusCode operationStatus = HttpStatusCode.OK,
        bool authenticationTimeout = false) : HttpMessageHandler
    {
        public List<(string Url, string Action, string? Authorization, XDocument Xml)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Headers.TryGetValues("Authorization", out var authorization);
            var text = await request.Content!.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.RequestUri!.AbsoluteUri, request.Headers.GetValues("SOAPAction").Single(),
                authorization?.Single(), XDocument.Parse(text)));
            var authenticating = Requests.Count == 1;
            if (authenticating && authenticationTimeout)
            {
                throw new TaskCanceledException("Synthetic authentication timeout.");
            }

            var response = authenticating
                ? SatEnvelope(new XElement(Auth + "AutenticaResponse", new XElement(Auth + "AutenticaResult", authenticationToken)))
                : operationResponse;
            return new HttpResponseMessage(authenticating ? authenticationStatus : operationStatus)
            {
                Content = new StringContent(response, Encoding.UTF8, "text/xml")
            };
        }
    }
}
