using System.Formats.Asn1;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace Sat.Mcp.Certificates;

internal static partial class CertificateIdentity
{
    public static string? ReadRfc(X509Certificate2 certificate)
    {
        var sequence = new AsnReader(certificate.SubjectName.RawData, AsnEncodingRules.DER).ReadSequence();
        while (sequence.HasData)
        {
            var group = sequence.ReadSetOf();
            while (group.HasData)
            {
                var attribute = group.ReadSequence();
                if (attribute.ReadObjectIdentifier() != "2.5.4.45" || !attribute.HasData)
                {
                    continue;
                }

                var tag = attribute.PeekTag();
                if (tag.TagClass != TagClass.Universal
                    || (UniversalTagNumber)tag.TagValue is not (
                        UniversalTagNumber.UTF8String or UniversalTagNumber.PrintableString
                        or UniversalTagNumber.IA5String or UniversalTagNumber.BMPString
                        or UniversalTagNumber.T61String))
                {
                    continue;
                }

                var value = attribute.ReadCharacterString((UniversalTagNumber)tag.TagValue);
                var first = value.Split('/', 2)[0].Trim().ToUpperInvariant();
                if (Rfc().IsMatch(first))
                {
                    return first;
                }
            }
        }

        return null;
    }

    [GeneratedRegex(@"\A[A-ZÑ&]{3,4}[0-9]{6}[A-Z0-9]{3}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Rfc();
}
