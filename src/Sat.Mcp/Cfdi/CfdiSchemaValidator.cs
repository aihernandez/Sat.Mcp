using System.Net;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;

namespace Sat.Mcp.Cfdi;

internal sealed class CfdiSchemaValidator(string root)
{
    private const string SourceRoot = "https://www.sat.gob.mx/sitio_internet/cfd/";
    private readonly LocalSchemaResolver resolver = new(root);

    public CatalogResult SearchCodes(string catalog, string? filter, int offset)
    {
        if (string.IsNullOrWhiteSpace(catalog) || catalog.Length > 100 || offset < 0)
        {
            throw new ArgumentException("Indica un catálogo y una posición de búsqueda válidos.");
        }

        const string source = SourceRoot + "catalogos/catCFDI.xsd";
        using var stream = resolver.OpenSchema(new Uri(source));
        using var reader = XmlReader.Create(stream, ReaderSettings());
        XNamespace schema = "http://www.w3.org/2001/XMLSchema";
        var type = XDocument.Load(reader).Root?.Elements(schema + "simpleType")
            .FirstOrDefault(item => (string?)item.Attribute("name") == catalog);
        if (type is null)
        {
            throw new InvalidDataException("El catálogo no está en el esquema local del SAT.");
        }

        var items = type.Descendants(schema + "enumeration")
            .Select(item => (string?)item.Attribute("value"))
            .OfType<string>()
            .Where(code => string.IsNullOrEmpty(filter) || code.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .Skip(offset).Take(51).ToArray();
        return new CatalogResult(catalog, source, items.Take(50).ToArray(), items.Length == 51 ? offset + 50 : null);
    }

    public SchemaReport Validate(Stream xml)
    {
        var summary = CfdiXmlReader.Read(xml);
        xml.Position = 0;
        var source = summary.Version switch
        {
            "4.0" => SourceRoot + "4/cfdv40.xsd",
            "3.3" => SourceRoot + "3/cfdv33.xsd",
            _ => throw new InvalidDataException("No hay un esquema XSD configurado para la versión del comprobante.")
        };
        var schemes = new XmlSchemaSet { XmlResolver = resolver };
        AddSchema(schemes, source);
        if (!string.IsNullOrWhiteSpace(summary.Uuid))
        {
            AddSchema(schemes, SourceRoot + "TimbreFiscalDigital/TimbreFiscalDigitalv11.xsd");
        }
        schemes.Compile();

        var issues = new List<SchemaIssue>();
        var hasError = false;
        var settings = ReaderSettings();
        settings.Schemas = schemes;
        settings.ValidationType = ValidationType.Schema;
        settings.ValidationFlags = XmlSchemaValidationFlags.ProcessIdentityConstraints
            | XmlSchemaValidationFlags.ReportValidationWarnings;
        settings.ValidationEventHandler += (_, args) =>
        {
            hasError |= args.Severity == XmlSeverityType.Error;
            if (issues.Count < 100)
            {
                // Validation messages may embed actual CFDI values. Surface only severity and location.
                issues.Add(new SchemaIssue(args.Severity == XmlSeverityType.Error ? "error" : "aviso",
                    args.Exception.LineNumber, args.Exception.LinePosition));
            }
        };
        using var document = XmlReader.Create(xml, settings);
        while (document.Read()) { }

        return new SchemaReport(summary.Version, !hasError, source, issues);
    }

    private static XmlReaderSettings ReaderSettings()
    {
        return new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = 16 * 1024 * 1024
    };
    }

    private void AddSchema(XmlSchemaSet schemes, string source)
    {
        using var schema = resolver.OpenSchema(new Uri(source));
        using var reader = XmlReader.Create(schema, ReaderSettings(), source);
        schemes.Add(null, reader);
    }

    private sealed class LocalSchemaResolver(string schemaRoot) : XmlResolver
    {
        private readonly string root = Path.GetFullPath(schemaRoot).TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        public override ICredentials? Credentials { set { } }

        public override object GetEntity(Uri absoluteUri, string? role, Type? ofObjectToReturn)
        {
            return OpenSchema(absoluteUri);
        }

        public Stream OpenSchema(Uri uri)
        {
            if (uri.Scheme is not ("http" or "https") || uri.Host != "www.sat.gob.mx"
                || !uri.IsDefaultPort || uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0
                || !uri.AbsolutePath.StartsWith("/sitio_internet/cfd/", StringComparison.Ordinal)
                || !uri.AbsolutePath.EndsWith(".xsd", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("El esquema referencia un origen fuera del catálogo local del SAT.");
            }

            var relative = Uri.UnescapeDataString(uri.AbsolutePath[1..]).Replace('/', Path.DirectorySeparatorChar);
            var file = Path.GetFullPath(Path.Combine(root, relative));
            if (!file.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
            {
                throw new InvalidDataException("Falta instalar el esquema oficial y sus dependencias en el catálogo local.");
            }

            return File.OpenRead(file);
        }
    }
}

internal sealed record SchemaReport(string Version, bool ValidoXsd, string Fuente, IReadOnlyList<SchemaIssue> Incidencias);
internal sealed record SchemaIssue(string Tipo, int Linea, int Columna);
internal sealed record CatalogResult(string Catalogo, string Fuente, IReadOnlyList<string> Claves, int? SiguientePosicion);
