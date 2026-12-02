using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace Sat.Mcp.Cfdi;

internal static class CfdiXmlReader
{
    internal const int MaxDocumentSize = 4 * 1024 * 1024;
    private static readonly XNamespace StampNamespace = "http://www.sat.gob.mx/TimbreFiscalDigital";

    private static XmlReaderSettings ReaderSettings => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = MaxDocumentSize
    };

    public static CfdiSummary Read(string xml)
    {
        using var source = new StringReader(xml);
        using var reader = XmlReader.Create(source, ReaderSettings);
        return ReadDocument(reader);
    }

    public static CfdiSummary Read(Stream source)
    {
        using var reader = XmlReader.Create(source, ReaderSettings);
        return ReadDocument(reader);
    }

    private static CfdiSummary ReadDocument(XmlReader reader)
    {
        var root = XDocument.Load(reader).Root
            ?? throw new InvalidDataException("El archivo XML no contiene un comprobante.");
        var version = Attribute(root, "Version", "version");
        XNamespace ns = version switch
        {
            "4.0" => "http://www.sat.gob.mx/cfd/4",
            "3.3" or "3.2" => "http://www.sat.gob.mx/cfd/3",
            "3.0" => "http://www.sat.gob.mx/cfd/3",
            "2.2" or "2.0" => "http://www.sat.gob.mx/cfd/2",
            _ => throw new InvalidDataException("Versión de CFDI no admitida para lectura.")
        };

        if (root.Name != ns + "Comprobante")
        {
            throw new InvalidDataException("La raíz no corresponde al espacio de nombres del comprobante.");
        }

        var stamp = root.Elements(ns + "Complemento")
            .Elements(StampNamespace + "TimbreFiscalDigital")
            .FirstOrDefault();
        var issuer = root.Element(ns + "Emisor");
        var receiver = root.Element(ns + "Receptor");
        var seal = Attribute(root, "Sello", "sello");
        var transfers = root.Element(ns + "Impuestos")?
            .Element(ns + "Traslados")?
            .Elements(ns + "Traslado")
            .Select(transfer => new CfdiTransfer(
                Attribute(transfer, "Impuesto", "impuesto"),
                Attribute(transfer, "Importe", "importe")))
            .ToArray() ?? [];
        var transferredTax = SingleValue(transfers.Select(transfer => transfer.Impuesto));
        var taxObject = SingleValue(root.Element(ns + "Conceptos")?
            .Elements(ns + "Concepto")
            .Select(item => (string?)item.Attribute("ObjetoImp")) ?? []);

        return new CfdiSummary(
            version!,
            (string?)stamp?.Attribute("UUID"),
            Attribute(issuer, "Rfc", "rfc"),
            Attribute(receiver, "Rfc", "rfc"),
            Attribute(root, "Fecha", "fecha"),
            Attribute(root, "SubTotal", "subTotal"),
            ReadVat(transfers),
            Attribute(root, "Total", "total"),
            (string?)root.Attribute("Moneda"),
            Attribute(root, "TipoDeComprobante", "tipoDeComprobante"),
            transferredTax,
            taxObject,
            Attribute(root, "MetodoPago", "metodoDePago"),
            Attribute(root, "FormaPago", "formaDePago"),
            seal is { Length: >= 8 } ? seal[^8..] : null,
            transfers);
    }

    private static string? ReadVat(IReadOnlyList<CfdiTransfer> transfers)
    {
        decimal vat = 0;
        var found = false;

        foreach (var transfer in transfers)
        {
            if (transfer.Impuesto is not ("002" or "IVA"))
            {
                continue;
            }

            if (transfer.Importe is null)
            {
                continue;
            }

            if (!decimal.TryParse(transfer.Importe, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
                || decimal.MaxValue - vat < amount)
            {
                throw new InvalidDataException("El importe de IVA del comprobante es inválido.");
            }

            vat += amount;
            found = true;
        }

        return found ? vat.ToString(CultureInfo.InvariantCulture) : null;
    }

    private static string? SingleValue(IEnumerable<string?> values)
    {
        var distinct = values.Where(value => value is not null).Distinct().Take(2).ToArray();
        return distinct.Length == 1 ? distinct[0] : null;
    }

    private static string? Attribute(XElement? element, string currentName, string legacyName)
    {
        return (string?)element?.Attribute(currentName) ?? (string?)element?.Attribute(legacyName);
    }
}

internal sealed record CfdiTransfer(string? Impuesto, string? Importe);

internal sealed record CfdiSummary(
    string Version,
    string? Uuid,
    string? RfcEmisor,
    string? RfcReceptor,
    string? FechaEmision,
    string? Subtotal,
    string? Iva,
    string? Total,
    string? Moneda,
    string? TipoComprobante,
    string? ImpuestoTrasladado,
    string? ObjetoImp,
    string? MetodoPago,
    string? FormaPago,
    string? UltimosOchoDelSello,
    IReadOnlyList<CfdiTransfer> ImpuestosTrasladados);
