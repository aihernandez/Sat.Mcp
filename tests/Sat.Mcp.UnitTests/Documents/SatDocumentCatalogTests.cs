using FluentAssertions;
using ModelContextProtocol;
using Sat.Mcp.Documents;
using Sat.Mcp.Tools.Documents;
using Xunit;

namespace Sat.Mcp.UnitTests.Documents;

public sealed class SatDocumentCatalogTests
{
    [Fact]
    public void Find_ComplianceOpinion_ReturnsOfficialOwnerPortal()
    {
        var result = SatDocumentCatalog.Find("OPINION_CUMPLIMIENTO_32D");

        result.Should().BeEquivalentTo(new
        {
            Clave = "opinion_cumplimiento_32d",
            Canal = "Portal SAT",
            Enlace = "https://ptsc32d.clouda.sat.gob.mx/?/reporteOpinion32DContribuyente"
        });
    }

    [Theory]
    [InlineData("constancia_situacion_fiscal", "1462228443824")]
    [InlineData("acuses_rfc", "1462228443824")]
    [InlineData("acuses_declaraciones_presentadas", "1462228877792")]
    public void Find_AllowedRecoveryDocument_ReturnsOfficialReadFlow(string key, string officialPageId)
    {
        var result = SatDocumentCatalog.Find(key);

        result.Should().NotBeNull();
        result!.Enlace.Should().StartWith("https://www").And.Contain(".sat.gob.mx/").And.Contain(officialPageId);
    }

    [Theory]
    [InlineData("cancelar_factura")]
    [InlineData("presentar_declaracion")]
    [InlineData("notificacion_buzon")]
    [InlineData("publicar_opinion_32d")]
    public void Find_OperationWithFiscalEffects_RejectsKey(string key)
    {
        var tools = new DocumentTools();

        Assert.Throws<McpException>(() => tools.Find(key));
    }
}
