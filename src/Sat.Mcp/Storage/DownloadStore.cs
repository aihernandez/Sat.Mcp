using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Sat.Mcp.Integrations.Sat;

namespace Sat.Mcp.Storage;

internal sealed record DownloadRequest(
    Guid Id,
    string Family,
    string Role,
    DateOnly From,
    DateOnly Through,
    string State,
    string? OfficialId,
    string? ProviderCode,
    string[] PackageIds);

internal sealed record SavedPackage(
    string Family,
    Guid RequestId,
    string PackageId,
    string Reference,
    string Sha256,
    DateTimeOffset SavedAt);

internal sealed record AuditEntry(
    string? Profile,
    string? Actor,
    string Operation,
    string Outcome,
    Guid Correlation,
    DateTimeOffset At);

internal sealed class DownloadStore
{
    private readonly string connectionString;

    public string Root { get; }

    public DownloadStore(string root)
    {
        Root = Path.GetFullPath(root);
        Directory.CreateDirectory(Root);
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(Root, "operations.db"),
            ForeignKeys = true
        }.ToString();
        using var connection = Open();
        using var schema = connection.CreateCommand();
        schema.CommandText = """
            PRAGMA journal_mode = WAL;
            CREATE TABLE IF NOT EXISTS requests(
                profile TEXT NOT NULL, local_id TEXT NOT NULL, operation_id TEXT NOT NULL, family TEXT NOT NULL,
                role TEXT NOT NULL, from_date TEXT NOT NULL, through_date TEXT NOT NULL, state TEXT NOT NULL,
                official_id TEXT NULL, provider_code TEXT NULL, packages TEXT NOT NULL DEFAULT '[]',
                PRIMARY KEY(profile, local_id), UNIQUE(profile, operation_id)
            );
            CREATE TABLE IF NOT EXISTS packages(
                profile TEXT NOT NULL, local_id TEXT NOT NULL, package_id TEXT NOT NULL,
                relative_file TEXT NOT NULL, sha256 TEXT NOT NULL, saved_at TEXT NOT NULL,
                PRIMARY KEY(profile, local_id, package_id),
                FOREIGN KEY(profile, local_id) REFERENCES requests(profile, local_id)
            );
            CREATE TABLE IF NOT EXISTS audit(
                sequence INTEGER PRIMARY KEY, profile TEXT, actor TEXT, operation TEXT NOT NULL,
                outcome TEXT NOT NULL, correlation TEXT NOT NULL, at TEXT NOT NULL
            );
            """;
        schema.ExecuteNonQuery();
    }

    public (DownloadRequest Request, bool CanSubmit) Reserve(
        string profile, Guid operation, string family, string role, DateOnly from, DateOnly through)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        var id = Guid.NewGuid();
        using var insert = Command(connection, """
            INSERT INTO requests(profile, local_id, operation_id, family, role, from_date, through_date, state)
            VALUES ($profile, $id, $operation, $family, $role, $from, $through, 'incierta')
            ON CONFLICT(profile, operation_id) DO UPDATE SET state = 'incierta'
            WHERE requests.state = 'no_enviada'
              AND requests.family = excluded.family AND requests.role = excluded.role
              AND requests.from_date = excluded.from_date AND requests.through_date = excluded.through_date;
            """, ("$profile", profile), ("$id", id.ToString("D")), ("$operation", operation.ToString("D")),
            ("$family", family), ("$role", role), ("$from", ToDate(from)), ("$through", ToDate(through)));
        insert.Transaction = transaction;
        var canSubmit = insert.ExecuteNonQuery() == 1;

        using var command = Command(connection,
            SelectRequests + " WHERE profile=$profile AND operation_id=$operation",
            ("$profile", profile), ("$operation", operation.ToString("D")));
        command.Transaction = transaction;
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("La solicitud no pudo registrarse.");
        }

        var request = ReadRequest(reader);
        reader.Close();
        transaction.Commit();
        if (request.Family != family || request.Role != role || request.From != from || request.Through != through)
        {
            throw new ArgumentException("El idOperacion ya corresponde a otra solicitud.");
        }

        return (request, canSubmit);
    }

    public DownloadRequest? Find(string profile, Guid id)
    {
        using var connection = Open();
        using var command = Command(connection, SelectRequests + " WHERE profile=$profile AND local_id=$id",
            ("$profile", profile), ("$id", id.ToString("D")));
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadRequest(reader) : null;
    }

    public IReadOnlyList<DownloadRequest> List(string profile, string? state, DateOnly? from, DateOnly? through)
    {
        using var connection = Open();
        using var command = Command(connection, SelectRequests + """
             WHERE profile=$profile AND ($state IS NULL OR state=$state)
              AND ($from IS NULL OR through_date >= $from) AND ($through IS NULL OR from_date <= $through)
             ORDER BY from_date DESC, through_date DESC, local_id LIMIT 100
            """, ("$profile", profile), ("$state", state), ("$from", from is null ? null : ToDate(from.Value)),
            ("$through", through is null ? null : ToDate(through.Value)));
        using var reader = command.ExecuteReader();
        var items = new List<DownloadRequest>();
        while (reader.Read())
        {
            items.Add(ReadRequest(reader));
        }

        return items;
    }

    public DownloadRequest MarkNotSent(string profile, DownloadRequest request)
    {
        using var connection = Open();
        using var command = Command(connection, """
            UPDATE requests SET state = 'no_enviada'
            WHERE profile = $profile AND local_id = $id AND state = 'incierta' AND official_id IS NULL
            """, ("$profile", profile), ("$id", request.Id.ToString("D")));
        if (command.ExecuteNonQuery() == 1)
        {
            return request with { State = "no_enviada" };
        }

        return Find(profile, request.Id) ?? throw new InvalidOperationException("La solicitud no está registrada.");
    }

    public DownloadRequest Record(string profile, DownloadRequest request, DownloadReply reply, string state)
    {
        using var connection = Open();
        using var command = Command(connection, """
            UPDATE requests
            SET state = $state, official_id = COALESCE(official_id, $official),
                provider_code = $code, packages = COALESCE($packages, packages)
            WHERE profile = $profile AND local_id = $id
              AND (state = $state OR state IN ('incierta', 'aceptada')
                   OR (state = 'en_proceso' AND $state <> 'aceptada')
                   OR (state = 'terminada' AND $state = 'vencida'))
            """, ("$state", state), ("$official", reply.OfficialId), ("$code", reply.Code),
            ("$packages", reply.PackageIds is { Length: > 0 } ? JsonSerializer.Serialize(reply.PackageIds) : null),
            ("$profile", profile), ("$id", request.Id.ToString("D")));
        command.ExecuteNonQuery();
        return Find(profile, request.Id) ?? throw new InvalidOperationException("La solicitud no está registrada.");
    }

    public (SavedPackage Receipt, string RelativeFile)? FindPackage(string profile, DownloadRequest request, string package)
    {
        using var connection = Open();
        using var command = Command(connection, """
            SELECT relative_file, sha256, saved_at FROM packages
            WHERE profile=$profile AND local_id=$id AND package_id=$package
            """, ("$profile", profile), ("$id", request.Id.ToString("D")), ("$package", package));
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var receipt = new SavedPackage(request.Family, request.Id, package,
            $"sat://descargas/{request.Id:D}/paquetes/{package}", reader.GetString(1),
            DateTimeOffset.Parse(reader.GetString(2), CultureInfo.InvariantCulture));
        return (receipt, reader.GetString(0));
    }

    public (SavedPackage Receipt, string RelativeFile) RecordPackage(
        string profile,
        DownloadRequest request,
        string package,
        string relative,
        string hash,
        DateTimeOffset saved,
        string? invalidHash = null)
    {
        using var connection = Open();
        using var command = Command(connection, """
            INSERT INTO packages(profile, local_id, package_id, relative_file, sha256, saved_at)
            VALUES ($profile, $id, $package, $file, $hash, $saved)
            ON CONFLICT(profile, local_id, package_id) DO UPDATE
            SET relative_file = excluded.relative_file, sha256 = excluded.sha256, saved_at = excluded.saved_at
            WHERE packages.sha256 = $invalidHash
            """, ("$profile", profile), ("$id", request.Id.ToString("D")), ("$package", package),
            ("$file", relative), ("$hash", hash), ("$saved", saved.ToString("O")), ("$invalidHash", invalidHash));
        command.ExecuteNonQuery();
        return FindPackage(profile, request, package)
            ?? throw new InvalidOperationException("El paquete no pudo registrarse.");
    }

    public void Audit(AuditEntry entry)
    {
        using var connection = Open();
        using var command = Command(connection, """
            INSERT INTO audit(profile, actor, operation, outcome, correlation, at)
            VALUES ($profile, $actor, $operation, $outcome, $correlation, $at)
            """, ("$profile", entry.Profile), ("$actor", entry.Actor), ("$operation", entry.Operation),
            ("$outcome", entry.Outcome), ("$correlation", entry.Correlation.ToString("D")), ("$at", entry.At.ToString("O")));
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<AuditEntry> RecentAudit(string profile)
    {
        using var connection = Open();
        using var command = Command(connection, """
            SELECT profile, actor, operation, outcome, correlation, at FROM audit
            WHERE profile=$profile ORDER BY sequence DESC LIMIT 20
            """, ("$profile", profile));
        using var reader = command.ExecuteReader();
        var entries = new List<AuditEntry>();
        while (reader.Read())
        {
            entries.Add(new AuditEntry(reader.GetString(0), OptionalString(reader, 1), reader.GetString(2),
                reader.GetString(3), Guid.Parse(reader.GetString(4)),
                DateTimeOffset.Parse(reader.GetString(5), CultureInfo.InvariantCulture)));
        }

        return entries;
    }

    private const string SelectRequests = """
        SELECT local_id, family, role, from_date, through_date, state, official_id, provider_code, packages FROM requests
        """;

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }

    private static SqliteCommand Command(SqliteConnection connection, string sql, params (string Name, string? Value)[] args)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in args)
        {
            command.Parameters.AddWithValue(name, (object?)value ?? DBNull.Value);
        }

        return command;
    }

    private static DownloadRequest ReadRequest(SqliteDataReader reader)
    {
        return new(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2),
            DateOnly.ParseExact(reader.GetString(3), "yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateOnly.ParseExact(reader.GetString(4), "yyyy-MM-dd", CultureInfo.InvariantCulture),
            reader.GetString(5),
            OptionalString(reader, 6),
            OptionalString(reader, 7),
            JsonSerializer.Deserialize<string[]>(reader.GetString(8)) ?? []);
    }

    private static string? OptionalString(SqliteDataReader reader, int index)
    {
        return reader.IsDBNull(index) ? null : reader.GetString(index);
    }

    private static string ToDate(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
