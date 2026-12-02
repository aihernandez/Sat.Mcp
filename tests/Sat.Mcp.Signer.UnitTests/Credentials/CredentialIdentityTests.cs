using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Sat.Mcp.Signer.Credentials;
using Xunit;

namespace Sat.Mcp.Signer.UnitTests.Credentials;

public sealed class CredentialIdentityTests
{
    private const string SubjectRfc = "XAXX010101000";

    [Fact]
    public void ValidateIdentity_MatchingRfcAndSigningUsage_AcceptsDateWindow()
    {
        using var key = RSA.Create(2048);
        using var certificate = Create(key, X509KeyUsageFlags.NonRepudiation);

        WindowsCredentialStore.ValidateIdentity(certificate, SubjectRfc, Date(2026));
    }

    [Theory]
    [InlineData("XEXX010101000", 2026, X509KeyUsageFlags.NonRepudiation)]
    [InlineData(SubjectRfc, 2030, X509KeyUsageFlags.NonRepudiation)]
    [InlineData(SubjectRfc, 2026, X509KeyUsageFlags.DigitalSignature)]
    public void ValidateIdentity_IncompatibleCertificate_RejectsBeforeEnrollment(
        string configuredRfc, int year, X509KeyUsageFlags usage)
    {
        using var key = RSA.Create(2048);
        using var certificate = Create(key, usage);

        Assert.Throws<CryptographicException>(() => WindowsCredentialStore.ValidateIdentity(certificate, configuredRfc, Date(year)));
    }

    [Fact]
    public void BindEncryptedKey_MatchingPair_ReturnsUsablePrivateKey()
    {
        using var original = RSA.Create(2048);
        using var certificate = Create(original, X509KeyUsageFlags.NonRepudiation);
        using var publicOnly = X509CertificateLoader.LoadCertificate(certificate.RawData);
        var encrypted = original.ExportEncryptedPkcs8PrivateKey("synthetic-pass",
            new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 1000));

        using var bound = WindowsCredentialStore.BindEncryptedKey(publicOnly, encrypted, "synthetic-pass");
        using var signingKey = bound.GetRSAPrivateKey();

        Assert.Equal(original.ExportParameters(false).Modulus, signingKey!.ExportParameters(false).Modulus);
    }

    [Fact]
    public void BindEncryptedKey_DifferentPrivateKey_RejectsEnrollment()
    {
        using var original = RSA.Create(2048);
        using var other = RSA.Create(2048);
        using var certificate = Create(original, X509KeyUsageFlags.NonRepudiation);
        using var publicOnly = X509CertificateLoader.LoadCertificate(certificate.RawData);
        var encrypted = other.ExportEncryptedPkcs8PrivateKey("synthetic-pass",
            new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 1000));

        Assert.Throws<ArgumentException>(() => WindowsCredentialStore.BindEncryptedKey(publicOnly, encrypted, "synthetic-pass"));
    }

    private static X509Certificate2 Create(RSA key, X509KeyUsageFlags usage)
    {
        var writer = new AsnWriter(AsnEncodingRules.DER);
        using (writer.PushSequence())
        using (writer.PushSetOf())
        using (writer.PushSequence())
        {
            writer.WriteObjectIdentifier("2.5.4.45");
            writer.WriteCharacterString(UniversalTagNumber.PrintableString, SubjectRfc);
        }

        var request = new CertificateRequest(new X500DistinguishedName(writer.Encode()),
            key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509KeyUsageExtension(usage, critical: true));
        return request.CreateSelfSigned(Date(2025), Date(2029));
    }

    private static DateTimeOffset Date(int year)
    {
        return new(year, 1, 1, 0, 0, 0, TimeSpan.Zero);
    }
}
