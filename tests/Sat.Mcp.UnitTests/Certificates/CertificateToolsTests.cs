using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using FluentAssertions;
using ModelContextProtocol;
using Sat.Mcp.Tools.Certificates;
using Xunit;

namespace Sat.Mcp.UnitTests.Certificates;

public sealed class CertificateToolsTests
{
    [Fact]
    public void Inspect_PublicCertificate_ReturnsRfcFromItsSubjectAndDateStatus()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(CreateSubject(), rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero));
        var tools = new CertificateTools(new FixedClock());

        var info = tools.Inspect(Convert.ToBase64String(certificate.RawData));

        info.Should().BeEquivalentTo(new { Titular = "Synthetic Operator", Rfc = "XAXX010101000", VigentePorFechas = true });
    }

    [Fact]
    public void Inspect_InvalidCertificate_RejectsInput()
    {
        var tools = new CertificateTools(new FixedClock());

        Assert.Throws<McpException>(() => tools.Inspect("AQID"));
    }

    private static X500DistinguishedName CreateSubject()
    {
        var sequence = new AsnWriter(AsnEncodingRules.DER);
        using (sequence.PushSequence())
        {
            AppendAttribute(sequence, "2.5.4.3", "Synthetic Operator");
            AppendAttribute(sequence, "2.5.4.45", "XAXX010101000 / SYNTHETIC");
        }

        return new X500DistinguishedName(sequence.Encode());
    }

    private static void AppendAttribute(AsnWriter writer, string oid, string value)
    {
        using (writer.PushSetOf())
        using (writer.PushSequence())
        {
            writer.WriteObjectIdentifier(oid);
            writer.WriteCharacterString(UniversalTagNumber.UTF8String, value);
        }
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        }
    }
}
