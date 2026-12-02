using System.Text;
using Sat.Mcp.Cfdi;
using Xunit;

namespace Sat.Mcp.IntegrationTests.Cfdi;

public sealed class CfdiSchemaValidatorTests
{
    [Theory]
    [InlineData(" Total=\"20.00\"", true)]
    [InlineData("", false)]
    public void Validate_LocalSchema_ReportsRequiredAttributeWithoutNetwork(string total, bool expected)
    {
        var dir = Directory.CreateTempSubdirectory("sat-schema-");
        var path = Path.Combine(dir.FullName, "sitio_internet", "cfd", "4");
        Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, "cfdv40.xsd"), """
            <xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema" targetNamespace="http://www.sat.gob.mx/cfd/4">
              <xs:element name="Comprobante">
                <xs:complexType>
                  <xs:attribute name="Version" type="xs:string" use="required" />
                  <xs:attribute name="Total" type="xs:decimal" use="required" />
                </xs:complexType>
              </xs:element>
            </xs:schema>
            """);
        var input = $"<Comprobante xmlns=\"http://www.sat.gob.mx/cfd/4\" Version=\"4.0\"{total} />";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(input));

        var report = new CfdiSchemaValidator(dir.FullName).Validate(stream);

        Assert.Equal(expected, report.ValidoXsd);
        Assert.Equal("4.0", report.Version);
        if (!expected)
        {
            Assert.Contains(report.Incidencias, issue => issue.Tipo == "error" && issue.Linea > 0);
        }
    }
}
