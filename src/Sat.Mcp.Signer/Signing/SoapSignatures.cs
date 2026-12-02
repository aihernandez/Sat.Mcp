using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;
using System.Xml.Linq;

namespace Sat.Mcp.Signer.Signing;

internal static class SoapSignatures
{
    internal const string SoapNamespace = "http://schemas.xmlsoap.org/soap/envelope/";
    internal const string AuthNamespace = "http://DescargaMasivaTerceros.gob.mx";
    internal const string ServiceNamespace = "http://DescargaMasivaTerceros.sat.gob.mx";

    private const string Wsu = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd";
    private const string Wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";
    private const string CertificateType =
        "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-x509-token-profile-1.0#X509v3";
    private const string TokenEncoding =
        "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-soap-message-security-1.0#Base64Binary";

    public static string Authenticate(X509Certificate2 certificate, DateTimeOffset now)
    {
        XNamespace soap = SoapNamespace;
        XNamespace utility = Wsu;
        XNamespace security = Wsse;
        var timestamp = "timestamp-" + Guid.NewGuid().ToString("N");
        var certificateId = "certificate-" + Guid.NewGuid().ToString("N");
        var envelope = new XElement(soap + "Envelope",
            new XAttribute(XNamespace.Xmlns + "s", soap),
            new XAttribute(XNamespace.Xmlns + "u", utility),
            new XAttribute(XNamespace.Xmlns + "o", security),
            new XElement(soap + "Header",
                new XElement(security + "Security",
                    new XAttribute(soap + "mustUnderstand", "1"),
                    new XElement(utility + "Timestamp",
                        new XAttribute(utility + "Id", timestamp),
                        new XElement(utility + "Created", FormatTimestamp(now)),
                        new XElement(utility + "Expires", FormatTimestamp(now.AddMinutes(5)))),
                    new XElement(security + "BinarySecurityToken",
                        new XAttribute(utility + "Id", certificateId),
                        new XAttribute("ValueType", CertificateType),
                        new XAttribute("EncodingType", TokenEncoding),
                        Convert.ToBase64String(certificate.RawData)))),
            new XElement(soap + "Body", new XElement(XName.Get("Autentica", AuthNamespace))));

        var document = Load(envelope);
        var header = (XmlElement)document.GetElementsByTagName("Security", Wsse)[0]!;
        var target = (XmlElement)document.GetElementsByTagName("Timestamp", Wsu)[0]!;
        using var key = RequireKey(certificate);
        var signature = new TimestampSignature(document, target, timestamp) { SigningKey = key };
        SetAlgorithms(signature, SignedXml.XmlDsigExcC14NTransformUrl);
        var reference = new Reference("#" + timestamp) { DigestMethod = SignedXml.XmlDsigSHA1Url };
        reference.AddTransform(new XmlDsigExcC14NTransform());
        signature.AddReference(reference);
        var keyReference = document.CreateElement("o", "SecurityTokenReference", Wsse);
        var token = document.CreateElement("o", "Reference", Wsse);
        token.SetAttribute("URI", "#" + certificateId);
        token.SetAttribute("ValueType", CertificateType);
        keyReference.AppendChild(token);
        signature.KeyInfo.AddClause(new KeyInfoNode(keyReference));
        signature.ComputeSignature();
        header.AppendChild(document.ImportNode(signature.GetXml(), deep: true));
        return document.OuterXml;
    }

    public static string Operation(string method, XElement request, X509Certificate2 certificate)
    {
        var document = Load(request);
        using var key = RequireKey(certificate);
        var signature = new SignedXml(document) { SigningKey = key };
        SetAlgorithms(signature, SignedXml.XmlDsigC14NTransformUrl);
        var reference = new Reference("") { DigestMethod = SignedXml.XmlDsigSHA1Url };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        signature.AddReference(reference);
        var certificateData = new KeyInfoX509Data(certificate);
        var serial = new BigInteger(certificate.GetSerialNumber(), isUnsigned: true).ToString(CultureInfo.InvariantCulture);
        certificateData.AddIssuerSerial(certificate.Issuer, serial);
        signature.KeyInfo.AddClause(certificateData);
        signature.ComputeSignature();
        document.DocumentElement!.AppendChild(document.ImportNode(signature.GetXml(), deep: true));

        XNamespace soap = SoapNamespace;
        var envelope = Load(new XElement(soap + "Envelope",
            new XAttribute(XNamespace.Xmlns + "s", soap),
            new XElement(soap + "Header"),
            new XElement(soap + "Body", new XElement(XName.Get(method, ServiceNamespace)))));
        var methodElement = envelope.DocumentElement!.LastChild!.FirstChild!;
        methodElement.AppendChild(envelope.ImportNode(document.DocumentElement, deep: true));
        return envelope.OuterXml;
    }

    private static XmlDocument Load(XElement element)
    {
        var document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
        document.LoadXml(element.ToString(SaveOptions.DisableFormatting));
        return document;
    }

    private static RSA RequireKey(X509Certificate2 certificate)
    {
        return certificate.GetRSAPrivateKey()
        ?? throw new CryptographicException("La cuenta del firmador no tiene acceso a la llave privada RSA.");
    }

    private static void SetAlgorithms(SignedXml signature, string canonicalization)
    {
        signature.SignedInfo!.CanonicalizationMethod = canonicalization;
        signature.SignedInfo.SignatureMethod = SignedXml.XmlDsigRSASHA1Url;
    }

    private static string FormatTimestamp(DateTimeOffset time)
    {
        return time.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
    }

    private sealed class TimestampSignature(XmlDocument document, XmlElement target, string expectedId) : SignedXml(document)
    {
        public override XmlElement? GetIdElement(XmlDocument? document, string idValue)
        {
            return idValue == expectedId ? target : null;
        }
    }
}
