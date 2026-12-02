using System.ComponentModel;
using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Sat.Mcp.Certificates;

namespace Sat.Mcp.Tools.Certificates;

[McpServerToolType]
internal sealed class CertificateTools(TimeProvider clock)
{
    [McpServerTool(Name = "sat_inspeccionar_certificado", ReadOnly = true, UseStructuredContent = true)]
    [Description("Lee fechas, titular y RFC del certificado público .cer entregado en Base64. Evalúa la vigencia por fechas.")]
    public PublicCertificateResult Inspect(
        [Description("Contenido DER del certificado público .cer, codificado como Base64.")] string certificado)
    {
        if (string.IsNullOrWhiteSpace(certificado) || certificado.Length > 256 * 1024)
        {
            throw new McpException("Indica un certificado público .cer en Base64.");
        }

        try
        {
            using var certificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(certificado));
            var from = new DateTimeOffset(certificate.NotBefore).ToUniversalTime();
            var through = new DateTimeOffset(certificate.NotAfter).ToUniversalTime();
            var now = clock.GetUtcNow();
            return new PublicCertificateResult(
                certificate.GetNameInfo(X509NameType.SimpleName, forIssuer: false),
                CertificateIdentity.ReadRfc(certificate),
                certificate.GetNameInfo(X509NameType.SimpleName, forIssuer: true),
                certificate.SerialNumber, from, through, now >= from && now < through);
        }
        catch (Exception error) when (error is FormatException or CryptographicException or AsnContentException)
        {
            throw new McpException("El contenido no corresponde a un certificado público .cer admitido.");
        }
    }
}

internal sealed record PublicCertificateResult(
    string Titular,
    string? Rfc,
    string Emisor,
    string SerieHex,
    DateTimeOffset VigenteDesde,
    DateTimeOffset VigenteHasta,
    bool VigentePorFechas);
