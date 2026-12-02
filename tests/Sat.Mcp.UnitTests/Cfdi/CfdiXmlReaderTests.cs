using System.Xml;
using FluentAssertions;
using ModelContextProtocol;
using Sat.Mcp.Cfdi;
using Sat.Mcp.Tools.Cfdi;
using Xunit;

namespace Sat.Mcp.UnitTests.Cfdi;

public sealed class CfdiXmlReaderTests
{
    [Fact]
    public void Read_StampedCfdi40_ReturnsFiscalFields()
    {
        const string xml = """
            <cfdi:Comprobante xmlns:cfdi="http://www.sat.gob.mx/cfd/4"
                              xmlns:tfd="http://www.sat.gob.mx/TimbreFiscalDigital"
                              Version="4.0" Fecha="2026-10-08T09:30:00"
                              Sello="abcQWJjZA==" SubTotal="1000.00" Total="1160.00"
                              Moneda="MXN" TipoDeComprobante="I" FormaPago="03" MetodoPago="PUE">
              <cfdi:Emisor Rfc="XAXX010101000" />
              <cfdi:Receptor Rfc="XEXX010101000" />
              <cfdi:Conceptos><cfdi:Concepto ObjetoImp="02" /></cfdi:Conceptos>
              <cfdi:Impuestos>
                <cfdi:Traslados><cfdi:Traslado Impuesto="002" Importe="160.00" /></cfdi:Traslados>
              </cfdi:Impuestos>
              <cfdi:Complemento>
                <tfd:TimbreFiscalDigital UUID="28725b2b-220b-4e0a-8d17-1902fb9521a6" />
              </cfdi:Complemento>
            </cfdi:Comprobante>
            """;

        var result = CfdiXmlReader.Read(xml);

        result.Should().BeEquivalentTo(new
        {
            Version = "4.0",
            Uuid = "28725b2b-220b-4e0a-8d17-1902fb9521a6",
            RfcEmisor = "XAXX010101000",
            RfcReceptor = "XEXX010101000",
            FechaEmision = "2026-10-08T09:30:00",
            Subtotal = "1000.00",
            Iva = "160.00",
            Total = "1160.00",
            Moneda = "MXN",
            TipoComprobante = "I",
            ObjetoImp = "02",
            MetodoPago = "PUE",
            FormaPago = "03",
            UltimosOchoDelSello = "QWJjZA=="
        });
    }

    [Fact]
    public void Read_LegacyCfdi32_PreservesLegacyAttributeValues()
    {
        const string xml = """
            <c:Comprobante xmlns:c="http://www.sat.gob.mx/cfd/3" version="3.2" total="10.00">
              <c:Emisor rfc="XAXX010101000" />
            </c:Comprobante>
            """;

        var result = CfdiXmlReader.Read(xml);

        result.Should().BeEquivalentTo(new { Version = "3.2", Total = "10.00", RfcEmisor = "XAXX010101000" });
        result.Uuid.Should().BeNull();
    }

    [Fact]
    public void Read_ExternalDtd_RejectsDocument()
    {
        const string xml = """
            <!DOCTYPE x SYSTEM "file:///untrusted.dtd">
            <x />
            """;

        Assert.Throws<XmlException>(() => CfdiXmlReader.Read(xml));
    }

    [Fact]
    public void Read_CfdiLookalikeFromAnotherNamespace_RejectsDocument()
    {
        const string xml = """<Comprobante xmlns="urn:other" Version="4.0" />""";

        Assert.Throws<InvalidDataException>(() => CfdiXmlReader.Read(xml));
    }

    [Theory]
    [InlineData("sat://archivos/../invoice")]
    [InlineData("C:/private/invoice.xml")]
    public void Read_ReferenceOutsideInbox_RejectsInput(string reference)
    {
        var tools = new CfdiXmlTools();

        Assert.Throws<McpException>(() => tools.Read(archivo: reference));
    }
}
