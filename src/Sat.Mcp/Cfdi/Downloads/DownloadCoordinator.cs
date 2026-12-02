using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Sat.Mcp.Integrations.Sat;
using Sat.Mcp.Profiles;
using Sat.Mcp.Storage;

namespace Sat.Mcp.Cfdi.Downloads;

internal sealed partial class DownloadCoordinator(
    FiscalProfiles profiles, DownloadStore store, IDownloadGateway gateway, TimeProvider clock)
{
    public async Task<DownloadRequest> SubmitAsync(
        string alias, string role, DateOnly from, DateOnly through, Guid operation, string family, CancellationToken token)
    {
        var profile = RequireProfile(alias, "solicitar");
        if (role is not ("emisor" or "receptor") || family is not ("cfdi" or "retenciones")
            || from > through || operation == Guid.Empty)
        {
            throw new ArgumentException("Indica familia, rol, periodo válido e identificador de operación.");
        }

        token.ThrowIfCancellationRequested();
        var (request, canSubmit) = store.Reserve(profile.Alias, operation, family, role, from, through);
        if (!canSubmit)
        {
            return request;
        }

        var action = role == "emisor" ? DownloadOperation.SubmitIssued : DownloadOperation.SubmitReceived;
        DownloadReply reply;
        try
        {
            var command = new DownloadCommand(profile.Alias, action, family, from, through);
            reply = await gateway.InvokeAsync(profile, command, token);
        }
        catch (DownloadNotSentException)
        {
            reply = new DownloadReply("desconocido", NotSubmitted: true);
        }
        catch (Exception error) when (GatewayFailure(error, token))
        {
            Record(profile, "solicitar", "incierta");
            return request;
        }

        if (reply is { NotSubmitted: true, Code: "desconocido", OfficialId: null })
        {
            var notSent = store.MarkNotSent(profile.Alias, request);
            Record(profile, "solicitar", "no_enviada");
            token.ThrowIfCancellationRequested();
            return notSent;
        }

        var officialId = Guid.TryParse(reply.OfficialId, out var parsedId) && parsedId != Guid.Empty
            ? parsedId.ToString("D")
            : null;
        reply = reply with { OfficialId = officialId, Code = SanitizeCode(reply.Code), PackageIds = null };
        var state = reply.Code switch
        {
            "5000" when officialId is not null => "aceptada",
            "5000" or "desconocido" => "incierta",
            _ => "rechazada"
        };
        var updated = store.Record(profile.Alias, request, reply, state);
        Record(profile, "solicitar", updated.State);
        return updated;
    }

    public IReadOnlyList<DownloadRequest> List(string alias, string? state, DateOnly? from, DateOnly? through)
    {
        var profile = RequireProfile(alias, "listar");
        var result = store.List(profile.Alias, state, from, through);
        Record(profile, "listar", "autorizada");
        return result;
    }

    public async Task<DownloadRequest> VerifyAsync(string alias, Guid id, CancellationToken token)
    {
        var profile = RequireProfile(alias, "verificar");
        var request = RequireRequest(profile, id, "verificar");
        if (request.OfficialId is null)
        {
            Record(profile, "verificar", "estado_local");
            return request;
        }

        var command = new DownloadCommand(profile.Alias, DownloadOperation.Verify, request.Family, OfficialId: request.OfficialId);
        DownloadReply reply;
        try
        {
            reply = await gateway.InvokeAsync(profile, command, token);
        }
        catch (Exception error) when (GatewayFailure(error, token))
        {
            Record(profile, "verificar", "fallo_comunicacion");
            throw;
        }

        var state = reply.Status switch
        {
            1 => "aceptada",
            2 => "en_proceso",
            3 => "terminada",
            4 => "error",
            5 => "rechazada",
            6 => "vencida",
            _ => null
        };

        var code = SanitizeCode(reply.Code);
        if (state is null || code == "desconocido")
        {
            Record(profile, "verificar", "sin_estado_sat");
            return RequireRequest(profile, id, "verificar");
        }

        var packageIds = reply.Status == 3
            ? (reply.PackageIds ?? []).Where(id => PackageIdentifier().IsMatch(id)).Distinct(StringComparer.Ordinal).ToArray()
            : null;
        var update = reply with { OfficialId = null, Code = code, PackageIds = packageIds };
        var updated = store.Record(profile.Alias, request, update, state);
        Record(profile, "verificar", updated.State);
        return updated;
    }

    public async Task<SavedPackage> DownloadAsync(string alias, Guid id, string package, CancellationToken token)
    {
        var profile = RequireProfile(alias, "descargar");
        var request = RequireRequest(profile, id, "descargar");
        if (!PackageIdentifier().IsMatch(package) || !request.PackageIds.Contains(package, StringComparer.Ordinal))
        {
            Record(profile, "descargar", "denegada");
            throw new UnauthorizedAccessException("El paquete no está disponible para este perfil.");
        }

        var existing = store.FindPackage(profile.Alias, request, package);
        (SavedPackage Receipt, string RelativeFile)? invalid = null;
        if (existing is { } saved && File.Exists(Path.Combine(store.Root, saved.RelativeFile)))
        {
            await using var file = File.OpenRead(Path.Combine(store.Root, saved.RelativeFile));
            await VerifyFileAsync(file, saved.Receipt.Sha256, token);
            file.Position = 0;

            try
            {
                await PackageArchive.ValidateAsync(file, token);
                Record(profile, "descargar", "reutilizada");
                return saved.Receipt;
            }
            catch (InvalidDataException)
            {
                invalid = saved;
                Record(profile, "descargar", "archivo_invalido");
            }
        }

        if (request.State != "terminada")
        {
            throw new InvalidDataException("La solicitud aún no ofrece paquetes para descarga.");
        }

        var command = new DownloadCommand(profile.Alias, DownloadOperation.Package, request.Family, PackageId: package);
        var reply = await gateway.InvokeAsync(profile, command, token);
        if (reply.Code != "5000" || reply.Zip is null)
        {
            Record(profile, "descargar", "no_disponible");
            throw new InvalidDataException("El SAT no devolvió un paquete disponible.");
        }

        using var content = new MemoryStream(reply.Zip, writable: false);
        await PackageArchive.ValidateAsync(content, token);
        var hash = Convert.ToHexString(SHA256.HashData(reply.Zip));
        var savedAt = clock.GetUtcNow();
        var date = savedAt.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
        var relative = Path.Combine("profiles", profile.Alias, "descargas", date, id.ToString("D"), $"{package}.zip");
        if (invalid is { } replaced)
        {
            relative = Path.ChangeExtension(replaced.RelativeFile, $"{hash}.zip");
            // Publish the replacement before changing the reference in SQLite.
            await PublishPackageAsync(relative, reply.Zip, hash, token);
        }

        var allocated = store.RecordPackage(profile.Alias, request, package, relative, hash, savedAt, invalid?.Receipt.Sha256);

        if (!string.Equals(allocated.Receipt.Sha256, hash, StringComparison.Ordinal))
        {
            throw new InvalidDataException("El paquete tiene una huella distinta de la registrada.");
        }

        if (invalid is null)
        {
            await PublishPackageAsync(allocated.RelativeFile, reply.Zip, hash, token);
        }

        Record(profile, "descargar", invalid is null ? "guardada" : "reparada");
        return allocated.Receipt;
    }

    public DownloadRequest GetLocalReceipt(Guid id)
    {
        var (profile, request) = FindOwnedRequest(id, "leer_acuse");
        Record(profile, "leer_acuse", "autorizada");
        return request;
    }

    public async Task<byte[]> ReadSavedPackageAsync(Guid id, string package, CancellationToken token)
    {
        var (profile, request) = FindOwnedRequest(id, "leer_paquete");
        return await ReadPackageAsync(profile, request, package, token);
    }

    public async Task<(DownloadRequest Request, byte[] Bytes)> ReadProfilePackageAsync(
        string alias, Guid id, string package, CancellationToken token)
    {
        var profile = RequireProfile(alias, "leer_paquete");
        var request = RequireRequest(profile, id, "leer_paquete");
        return (request, await ReadPackageAsync(profile, request, package, token));
    }

    private async Task<byte[]> ReadPackageAsync(
        FiscalProfile profile, DownloadRequest request, string package, CancellationToken token)
    {
        var found = PackageIdentifier().IsMatch(package) ? store.FindPackage(profile.Alias, request, package) : null;
        if (found is not { } saved)
        {
            Record(profile, "leer_paquete", "denegada");
            throw new UnauthorizedAccessException("El paquete no está disponible para este perfil.");
        }

        var fullPath = Path.Combine(store.Root, saved.RelativeFile);
        await using var stream = File.OpenRead(fullPath);
        if (stream.Length is <= 0 or > DownloadProtocol.MaxPackageSize)
        {
            throw new InvalidDataException("El paquete guardado tiene un tamaño inválido.");
        }

        var result = new byte[(int)stream.Length];
        await stream.ReadExactlyAsync(result, token);
        var hash = Convert.ToHexString(SHA256.HashData(result));
        if (!string.Equals(saved.Receipt.Sha256, hash, StringComparison.Ordinal))
        {
            throw new InvalidDataException("La huella del paquete guardado no coincide.");
        }

        using var content = new MemoryStream(result, writable: false);
        await PackageArchive.ValidateAsync(content, token);
        Record(profile, "leer_paquete", "autorizada");
        return result;
    }

    private (FiscalProfile Profile, DownloadRequest Request) FindOwnedRequest(Guid id, string operation)
    {
        foreach (var profile in profiles.AuthorizedProfiles())
        {
            var request = store.Find(profile.Alias, id);
            if (request is not null)
            {
                return (profile, request);
            }
        }

        Record(null, operation, "denegada");
        throw new UnauthorizedAccessException("La solicitud no está disponible para este perfil.");
    }

    public IReadOnlyList<AuditEntry> GetAudit(string alias)
    {
        var profile = RequireProfile(alias, "auditoria");
        return store.RecentAudit(profile.Alias);
    }

    private FiscalProfile RequireProfile(string alias, string operation)
    {
        var profile = profiles.FindAuthorized(alias);
        if (profile is null)
        {
            store.Audit(new AuditEntry(profiles.KnownAlias(alias), profiles.CurrentSid(), operation, "denegada",
                Guid.NewGuid(), clock.GetUtcNow()));
            throw new UnauthorizedAccessException("El perfil no está habilitado para este operador.");
        }

        return profile;
    }

    private DownloadRequest RequireRequest(FiscalProfile profile, Guid id, string operation)
    {
        var request = store.Find(profile.Alias, id);
        if (request is null)
        {
            Record(profile, operation, "denegada");
            throw new UnauthorizedAccessException("La solicitud no está disponible para este perfil.");
        }

        return request;
    }

    private void Record(FiscalProfile? profile, string operation, string outcome)
    {
        store.Audit(new AuditEntry(profile?.Alias, profiles.CurrentSid(), operation, outcome, Guid.NewGuid(), clock.GetUtcNow()));
    }

    private static bool GatewayFailure(Exception error, CancellationToken token)
    {
        return error is IOException or InvalidDataException or UnauthorizedAccessException or TimeoutException
            or InvalidOperationException or System.Text.Json.JsonException
            || (error is OperationCanceledException && !token.IsCancellationRequested);
    }

    private static string SanitizeCode(string? code)
    {
        return code is not null && ProviderCode().IsMatch(code) ? code : "desconocido";
    }

    private async Task PublishPackageAsync(string relativeFile, byte[] bytes, string hash, CancellationToken token)
    {
        var path = Path.Combine(store.Root, relativeFile);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await AtomicFile.WriteIfMissingAsync(path, bytes, token);
        await using var file = File.OpenRead(path);
        await VerifyFileAsync(file, hash, token);
    }

    private static async Task VerifyFileAsync(Stream file, string hash, CancellationToken token)
    {
        var actual = Convert.ToHexString(await SHA256.HashDataAsync(file, token));
        if (!string.Equals(hash, actual, StringComparison.Ordinal))
        {
            throw new InvalidDataException("La huella del paquete guardado no coincide.");
        }
    }

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9_-]{0,127}\z", RegexOptions.CultureInvariant)]
    private static partial Regex PackageIdentifier();

    [GeneratedRegex(@"\A[0-9]{3,5}\z", RegexOptions.CultureInvariant)]
    private static partial Regex ProviderCode();
}
