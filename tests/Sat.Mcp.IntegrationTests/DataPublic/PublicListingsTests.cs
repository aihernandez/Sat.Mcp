using System.Net;
using System.Text;
using ModelContextProtocol;
using Sat.Mcp.DataPublic;
using Sat.Mcp.Storage;
using Sat.Mcp.Tools.DataPublic;
using Xunit;

namespace Sat.Mcp.IntegrationTests.DataPublic;

public sealed class PublicListingsTests
{
    [Fact]
    public async Task Refresh_OfficialCsv_FindsOnlyExactRfcAndPreservesDateAndSource()
    {
        const string csv = """
            Información actualizada al 1 de octubre de 2026

            Número,RFC,Nombre del Contribuyente,Situación del contribuyente
            1,XAXX010101000,"Contribuyente, Núñez de prueba",Definitivo
            2,XEXX010101000,Otra fila,Presunto
            """;
        var root = Directory.CreateTempSubdirectory("sat-published-list-");
        var handler = new PublicationHandler(csv);
        using var client = new HttpClient(handler);
        var listings = new PublicListings(new DownloadStore(root.FullName), client, TimeProvider.System);

        await listings.RefreshAsync("69-b", TestContext.Current.CancellationToken);
        var result = listings.Lookup("69-b", "xaxx010101000", TestContext.Current.CancellationToken);

        var match = Assert.Single(result.Coincidencias);
        Assert.Equal("Contribuyente, Núñez de prueba", match.Nombre);
        Assert.Equal("Definitivo", match.SituacionPublicada);
        Assert.Equal(new DateOnly(2026, 10, 1), result.Publicacion.CortePublicado);
        Assert.Contains("Listado_completo_69-B.csv", result.Publicacion.Fuente);
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData("2,XEXX010101000,\"Comillas sin cierre,Presunto")]
    [InlineData("2")]
    [InlineData("2,  ,Nombre sin RFC,Presunto")]
    public async Task Refresh_MalformedDataRow_KeepsPreviousSnapshot(string malformedRow)
    {
        const string valid = """
            Número,RFC,Nombre del Contribuyente,Situación del contribuyente
            1,XAXX010101000,Nombre original,Definitivo
            """;
        var invalid = $"""
            Número,RFC,Nombre del Contribuyente,Situación del contribuyente
            1,XAXX010101000,Nombre reemplazado,Presunto
            {malformedRow}
            """;
        var token = TestContext.Current.CancellationToken;
        var root = Directory.CreateTempSubdirectory("sat-invalid-list-");
        var handler = new PublicationHandler(valid);
        using var client = new HttpClient(handler);
        var listings = new PublicListings(new DownloadStore(root.FullName), client, TimeProvider.System);
        await listings.RefreshAsync("69-b", token);
        handler.Csv = invalid;

        var error = await Assert.ThrowsAsync<McpException>(() => new PublicDataTools(listings).RefreshAsync("69-b", token));

        Assert.Contains("El archivo recibido no se publicó", error.Message);
        var original = Assert.Single(listings.Lookup("69-b", "XAXX010101000", token).Coincidencias);
        Assert.Equal("Nombre original", original.Nombre);
        Assert.Equal("Definitivo", original.SituacionPublicada);
        Assert.Empty(root.GetFiles("*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Refresh_HeaderWithoutData_PublishesEmptyList()
    {
        var token = TestContext.Current.CancellationToken;
        var root = Directory.CreateTempSubdirectory("sat-empty-list-");
        using var client = new HttpClient(new PublicationHandler("Número,RFC,Nombre del Contribuyente"));
        var listings = new PublicListings(new DownloadStore(root.FullName), client, TimeProvider.System);

        await listings.RefreshAsync("69-b", token);

        Assert.Empty(listings.Lookup("69-b", "XAXX010101000", token).Coincidencias);
    }

    private sealed class PublicationHandler(string csv) : HttpMessageHandler
    {
        public string Csv { get; set; } = csv;

        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("wu1agsprosta001.blob.core.windows.net", request.RequestUri?.Host);
            Assert.DoesNotContain("XAXX010101000", request.RequestUri!.AbsoluteUri);
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(Csv, Encoding.UTF8, "text/csv")
            });
        }
    }
}
