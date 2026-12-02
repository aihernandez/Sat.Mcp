using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using Microsoft.Data.Sqlite;
using Sat.Mcp.Cfdi;
using Sat.Mcp.Cfdi.Downloads;
using Sat.Mcp.Profiles;
using Sat.Mcp.Storage;

namespace Sat.Mcp.Documents.Archive;

internal sealed class InvoiceArchive(FiscalProfiles profiles, DownloadStore downloads, DownloadCoordinator coordinator)
{
    public async Task<ImportResult> ImportAsync(string alias, string packageReference, CancellationToken token)
    {
        var profile = Authorize(alias);
        const string prefix = "sat://descargas/";
        if (!packageReference.StartsWith(prefix, StringComparison.Ordinal)
            || packageReference[prefix.Length..].Split('/') is not [var id, "paquetes", var package]
            || !Guid.TryParseExact(id, "D", out var requestId))
        {
            throw new ArgumentException("Indica la referencia de un paquete de descarga finalizado.");
        }

        var (request, bytes) = await coordinator.ReadProfilePackageAsync(alias, requestId, package, token);
        if (request.Family != "cfdi")
        {
            throw new InvalidDataException("El archivo de retenciones requiere su lector de documentos.");
        }

        using var zip = new ZipArchive(new MemoryStream(bytes, writable: false), ZipArchiveMode.Read);
        using var connection = Open();
        var added = 0;
        var duplicate = 0;
        var issues = 0;

        // Limit decompression work without ever using an entry name as a disk path.
        long expanded = 0;
        foreach (var entry in zip.Entries.Where(item => item.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
        {
            token.ThrowIfCancellationRequested();
            if (entry.Length is <= 0 or > CfdiXmlReader.MaxDocumentSize
                || expanded + entry.Length > PackageArchive.MaxExpandedBytes)
            {
                issues++;
                continue;
            }

            expanded += entry.Length;
            try
            {
                await using var source = entry.Open();
                var original = new byte[(int)entry.Length];
                await source.ReadExactlyAsync(original, token);
                using var content = new MemoryStream(original, writable: false);
                var summary = CfdiXmlReader.Read(content);
                if (!Guid.TryParse(summary.Uuid, out var uuid) || !TryEmissionDate(summary.FechaEmision, out var date))
                {
                    issues++;
                    continue;
                }

                var hash = Convert.ToHexString(SHA256.HashData(original));
                var outcome = await ImportDocumentAsync(connection, profile, uuid, date, request.Role, summary,
                    packageReference, hash, original, token);
                added += outcome == "new" ? 1 : 0;
                duplicate += outcome == "duplicate" ? 1 : 0;
                issues += outcome == "conflict" ? 1 : 0;
            }
            catch (Exception error) when (error is InvalidDataException or XmlException or EndOfStreamException)
            {
                issues++;
            }
        }

        return new ImportResult(added, duplicate, issues, packageReference);
    }

    public SearchResult Search(string alias, DateOnly? from, DateOnly? through, string? rfc, Guid? uuid, string? type, int offset)
    {
        var profile = Authorize(alias);
        if (offset < 0 || (from is not null && through is not null && from > through))
        {
            throw new ArgumentException("Indica un intervalo y una posición de búsqueda válidos.");
        }

        using var connection = Open();
        var documents = ReadDocuments(connection, profile.Alias, from, through, rfc, uuid, type, offset, 101);
        return new SearchResult(documents.Take(100).ToArray(), documents.Count == 101 ? offset + 100 : null);
    }

    public ReconciliationResult Reconcile(string alias, DateOnly from, DateOnly through, IReadOnlyList<LedgerLine> ledger)
    {
        var profile = Authorize(alias);
        if (from > through || ledger.Count > 10_000)
        {
            throw new ArgumentException("Indica un periodo válido y hasta 10 000 filas de comparación.");
        }

        var submitted = new Dictionary<Guid, LedgerLine>();
        foreach (var line in ledger)
        {
            if (line.Uuid == Guid.Empty || string.IsNullOrWhiteSpace(line.Moneda) || line.Total < 0
                || !submitted.TryAdd(line.Uuid, line))
            {
                throw new ArgumentException("La comparación contiene filas inválidas o UUID repetidos.");
            }
        }

        using var connection = Open();
        var archived = ReadDocuments(connection, profile.Alias, from, through, null, null, null, 0, 10_001);
        if (archived.Count > 10_000)
        {
            throw new ArgumentException("Acota el periodo para comparar hasta 10 000 comprobantes.");
        }

        var matches = 0;
        var differences = new List<ReconciliationLine>();
        foreach (var item in archived)
        {
            var id = Guid.Parse(item.Uuid);
            if (!submitted.Remove(id, out var line))
            {
                differences.Add(new ReconciliationLine(item.Uuid, "faltante_en_contabilidad", item.Moneda, item.Total, null));
                continue;
            }

            if (!decimal.TryParse(item.Total, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var total)
                || total != line.Total || !string.Equals(item.Moneda, line.Moneda, StringComparison.OrdinalIgnoreCase))
            {
                differences.Add(new ReconciliationLine(item.Uuid, "diferencia", item.Moneda, item.Total, line.Total));
                continue;
            }

            matches++;
        }

        differences.AddRange(submitted.Values.Select(line => new ReconciliationLine(
            line.Uuid.ToString("D"), "faltante_en_archivo", line.Moneda, null, line.Total)));
        var result = new ReconciliationResult(Guid.NewGuid(), matches, differences);
        using var insert = Command(connection, """
            INSERT INTO reconciliations(profile, id, from_date, through_date, result)
            VALUES ($profile,$id,$from,$through,$result)
            """, ("$profile", profile.Alias), ("$id", result.ResultadoId.ToString("D")),
            ("$from", DateText(from)), ("$through", DateText(through)), ("$result", JsonSerializer.Serialize(result)));
        insert.ExecuteNonQuery();
        return result;
    }

    public async Task<ExportResult> ExportAsync(string alias, Guid resultId, CancellationToken token)
    {
        var profile = Authorize(alias);
        using var connection = Open();
        using var select = Command(connection, "SELECT result FROM reconciliations WHERE profile=$profile AND id=$id",
            ("$profile", profile.Alias), ("$id", resultId.ToString("D")));
        if (select.ExecuteScalar() is not string serialized
            || JsonSerializer.Deserialize<ReconciliationResult>(serialized) is not { } result)
        {
            throw new UnauthorizedAccessException("La conciliación no está disponible para este perfil.");
        }

        var relative = Path.Combine("profiles", profile.Alias, "reportes", $"conciliacion-{resultId:D}.csv");
        var path = Path.Combine(downloads.Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var csv = new StringBuilder("UUID,Estado,Moneda,TotalCFDI,TotalRegistro\r\n");
        foreach (var line in result.Diferencias)
        {
            csv.AppendJoin(',', Csv(line.Uuid), Csv(line.Estado), Csv(line.Moneda), Csv(line.TotalCfdi),
                Csv(line.TotalRegistro?.ToString(CultureInfo.InvariantCulture))).Append("\r\n");
        }

        await AtomicFile.WriteIfMissingAsync(path, Encoding.UTF8.GetBytes(csv.ToString()), token);
        return new ExportResult(relative.Replace('\\', '/'), result.Diferencias.Count);
    }

    private async Task<string> ImportDocumentAsync(
        SqliteConnection connection, FiscalProfile profile, Guid id, DateOnly date, string role, CfdiSummary summary,
        string origin, string hash, byte[] original, CancellationToken token)
    {
        var uuid = id.ToString("D");
        using var query = Command(connection, "SELECT sha256 FROM documents WHERE profile=$profile AND uuid=$id",
            ("$profile", profile.Alias), ("$id", uuid));
        if (query.ExecuteScalar() is string known)
        {
            return known == hash ? "duplicate" : "conflict";
        }

        var directory = Path.Combine(downloads.Root, "profiles", profile.Alias, "cfdi",
            role == "emisor" ? "emitidos" : "recibidos",
            date.ToString("yyyy/MM", CultureInfo.InvariantCulture));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{uuid}.xml");
        await AtomicFile.WriteIfMissingAsync(path, original, token);
        await using var stored = File.OpenRead(path);
        if (Convert.ToHexString(await SHA256.HashDataAsync(stored, token)) != hash)
        {
            return "conflict";
        }

        using var insert = Command(connection, """
            INSERT INTO documents(profile,uuid,emission,issuer,recipient,total,currency,type,origin,sha256)
            VALUES($profile,$uuid,$date,$issuer,$recipient,$total,$currency,$type,$origin,$hash)
            ON CONFLICT(profile,uuid) DO NOTHING
            """, ("$profile", profile.Alias), ("$uuid", uuid), ("$date", DateText(date)), ("$issuer", summary.RfcEmisor),
            ("$recipient", summary.RfcReceptor), ("$total", summary.Total), ("$currency", summary.Moneda),
            ("$type", summary.TipoComprobante), ("$origin", origin), ("$hash", hash));
        if (insert.ExecuteNonQuery() > 0)
        {
            return "new";
        }

        return string.Equals(query.ExecuteScalar() as string, hash, StringComparison.Ordinal) ? "duplicate" : "conflict";
    }

    private static IReadOnlyList<ArchivedInvoice> ReadDocuments(SqliteConnection connection, string profile,
        DateOnly? from, DateOnly? through, string? rfc, Guid? uuid, string? type, int offset, int count)
    {
        using var command = Command(connection, """
            SELECT uuid, emission, issuer, recipient, total, currency, type, origin FROM documents
            WHERE profile=$profile AND ($from IS NULL OR emission >= $from) AND ($through IS NULL OR emission <= $through)
              AND ($rfc IS NULL OR issuer=$rfc OR recipient=$rfc) AND ($uuid IS NULL OR uuid=$uuid)
              AND ($type IS NULL OR type=$type) ORDER BY emission DESC, uuid LIMIT $count OFFSET $offset
            """, ("$profile", profile), ("$from", from is null ? null : DateText(from.Value)),
            ("$through", through is null ? null : DateText(through.Value)), ("$rfc", rfc?.Trim().ToUpperInvariant()),
            ("$uuid", uuid?.ToString("D")), ("$type", type), ("$count", count), ("$offset", offset));
        using var reader = command.ExecuteReader();
        var list = new List<ArchivedInvoice>();
        while (reader.Read())
        {
            list.Add(new ArchivedInvoice(reader.GetString(0), reader.GetString(1), Text(reader, 2), Text(reader, 3),
                Text(reader, 4), Text(reader, 5), Text(reader, 6), reader.GetString(7)));
        }

        return list;
    }

    private FiscalProfile Authorize(string alias)
    {
        return profiles.FindAuthorized(alias)
        ?? throw new UnauthorizedAccessException("El perfil no está habilitado.");
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(downloads.Root, "documents.db")
        }.ToString());
        try
        {
            connection.Open();
            using var schema = connection.CreateCommand();
            schema.CommandText = """
                CREATE TABLE IF NOT EXISTS documents(profile TEXT NOT NULL, uuid TEXT NOT NULL, emission TEXT NOT NULL,
                    issuer TEXT, recipient TEXT, total TEXT, currency TEXT, type TEXT, origin TEXT NOT NULL, sha256 TEXT NOT NULL,
                    PRIMARY KEY(profile, uuid));
                CREATE INDEX IF NOT EXISTS documents_period ON documents(profile, emission);
                CREATE TABLE IF NOT EXISTS reconciliations(profile TEXT NOT NULL, id TEXT NOT NULL, from_date TEXT NOT NULL,
                    through_date TEXT NOT NULL, result TEXT NOT NULL, PRIMARY KEY(profile,id));
                """;
            schema.ExecuteNonQuery();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static SqliteCommand Command(SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        return command;
    }

    private static bool TryEmissionDate(string? value, out DateOnly date)
    {
        return DateOnly.TryParseExact(value is { Length: >= 10 } ? value[..10] : null, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static string DateText(DateOnly value)
    {
        return value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
    private static string? Text(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    private static string Csv(string? value)
    {
        value ??= "";
        if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n')
        {
            value = "'" + value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}

internal sealed record ArchivedInvoice(string Uuid, string FechaEmision, string? RfcEmisor, string? RfcReceptor,
    string? Total, string? Moneda, string? Tipo, string Fuente);
internal sealed record ImportResult(int Nuevos, int Duplicados, int Incidencias, string Fuente);
internal sealed record SearchResult(IReadOnlyList<ArchivedInvoice> Comprobantes, int? SiguientePosicion);
internal sealed record LedgerLine(Guid Uuid, string Moneda, decimal Total);
internal sealed record ReconciliationLine(string Uuid, string Estado, string? Moneda, string? TotalCfdi, decimal? TotalRegistro);
internal sealed record ReconciliationResult(Guid ResultadoId, int Coincidencias, IReadOnlyList<ReconciliationLine> Diferencias);
internal sealed record ExportResult(string RutaRelativa, int Filas);
