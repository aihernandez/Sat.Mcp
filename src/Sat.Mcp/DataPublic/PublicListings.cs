using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
using Sat.Mcp.Storage;

namespace Sat.Mcp.DataPublic;

internal sealed class PublicListings(DownloadStore storage, HttpClient client, TimeProvider clock)
{
    private const long MaxPublishedFile = 192L * 1024 * 1024;
    private const string BaseAddress =
        "https://wu1agsprosta001.blob.core.windows.net/agsc-publicaciones/Datos_abiertos/";
    private const string SourceIndex = "https://www.sat.gob.mx/minisitio/DatosAbiertos/contribuyentes_publicados.html";

    private static readonly Dictionary<string, string> Sources = new(StringComparer.OrdinalIgnoreCase)
    {
        ["69-b"] = "Documents_AGAFF/Listado_completo_69-B.csv",
        ["69-b-bis"] = "Documents_AGGC/Listado_69_B_Bis_Completo.csv",
        ["exigibles"] = "Documents_AGR/Exigibles.csv",
        ["firmes"] = "Documents_AGR/Firmes.csv",
        ["no-localizados"] = "Documents_AGR/No_localizados.csv",
        ["csd-sin-efectos"] = "Documents_AGR/CSDsinefectos.csv"
    };

    public async Task<PublicationSnapshot> RefreshAsync(string list, CancellationToken token)
    {
        var source = Resolve(list);
        var directory = Path.Combine(storage.Root, "publicaciones");
        Directory.CreateDirectory(directory);
        var destination = FilePath(list);
        var temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using var response = await client.GetAsync(source, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength is > MaxPublishedFile)
            {
                throw new InvalidDataException("La publicación supera el tamaño admitido del caché local.");
            }

            await using var network = await response.Content.ReadAsStreamAsync(token);
            await using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[65536];
                var total = 0L;
                int read;
                while ((read = await network.ReadAsync(buffer, token)) != 0)
                {
                    total += read;
                    if (total > MaxPublishedFile)
                    {
                        throw new InvalidDataException("La publicación supera el tamaño admitido del caché local.");
                    }

                    await file.WriteAsync(buffer.AsMemory(0, read), token);
                }
                file.Flush(flushToDisk: true);
            }

            var observed = clock.GetUtcNow();
            var (_, cutoff) = Read(temp, null, token);
            File.SetLastWriteTimeUtc(temp, observed.UtcDateTime);
            File.Move(temp, destination, overwrite: true);
            return new PublicationSnapshot(list, source, SourceIndex, observed, cutoff);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    public LookupResult Lookup(string list, string rfc, CancellationToken token)
    {
        var source = Resolve(list);
        var key = rfc.Trim().ToUpperInvariant();
        if (!Regex.IsMatch(key, @"\A[A-ZÑ&]{3,4}[0-9]{6}[A-Z0-9]{3}\z", RegexOptions.CultureInvariant))
        {
            throw new ArgumentException("Indica un RFC de 12 o 13 caracteres.");
        }

        var path = FilePath(list);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException("Primero sincroniza el listado público del SAT.");
        }

        var (matches, cutoff) = Read(path, key, token);
        var retrieved = new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero);
        return new LookupResult(key, new PublicationSnapshot(list, source, SourceIndex, retrieved, cutoff), matches);
    }

    private string FilePath(string list)
    {
        return Path.Combine(storage.Root, "publicaciones", list.ToLowerInvariant() + ".csv");
    }

    private static string Resolve(string list)
    {
        return Sources.TryGetValue(list, out var path)
        ? BaseAddress + path
        : throw new ArgumentException("Selecciona 69-b, 69-b-bis, exigibles, firmes, no-localizados o csd-sin-efectos.");
    }

    private static (IReadOnlyList<PublicMatch> Matches, DateOnly? Cutoff) Read(string file, string? rfc, CancellationToken token)
    {
        try
        {
            return ReadCsv(file, rfc, token);
        }
        catch (Exception error) when (error is MalformedLineException or DecoderFallbackException)
        {
            throw new InvalidDataException("La publicación contiene datos CSV malformados.", error);
        }
    }

    private static (IReadOnlyList<PublicMatch> Matches, DateOnly? Cutoff) ReadCsv(
        string file,
        string? rfc,
        CancellationToken token)
    {
        using var stream = File.OpenRead(file);
        Span<byte> sample = stackalloc byte[4096];
        var size = stream.Read(sample);
        stream.Position = 0;
        var encoding = DetectEncoding(sample[..size]);
        using var csv = new TextFieldParser(stream, encoding, detectEncoding: true)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = true
        };
        csv.SetDelimiters(",");
        var rfcColumn = -1;
        var nameColumn = -1;
        var statusColumn = -1;
        DateOnly? cutoff = null;
        for (var row = 0; row < 20 && !csv.EndOfData; row++)
        {
            token.ThrowIfCancellationRequested();
            var fields = csv.ReadFields() ?? [];
            rfcColumn = Array.FindIndex(fields, value => Normalize(value) == "rfc");
            if (rfcColumn >= 0)
            {
                nameColumn = Array.FindIndex(fields, value => Normalize(value).Contains("nombre", StringComparison.Ordinal));
                statusColumn = Array.FindIndex(fields, value => Normalize(value).Contains("situacion", StringComparison.Ordinal));
                break;
            }

            foreach (var field in fields)
            {
                cutoff ??= ExtractDate(field);
            }
        }

        if (rfcColumn < 0)
        {
            throw new InvalidDataException("La publicación no contiene una cabecera RFC reconocida.");
        }

        var results = new List<PublicMatch>();
        while (!csv.EndOfData && results.Count < 100)
        {
            token.ThrowIfCancellationRequested();
            var row = csv.ReadFields() ?? [];
            if (rfcColumn >= row.Length || string.IsNullOrWhiteSpace(row[rfcColumn]))
            {
                throw new InvalidDataException("La publicación contiene una fila sin RFC.");
            }

            if (rfc is not null && string.Equals(row[rfcColumn], rfc, StringComparison.OrdinalIgnoreCase))
            {
                results.Add(new PublicMatch(Field(row, nameColumn), Field(row, statusColumn)));
            }
        }

        return (results, cutoff);
    }

    private static string? Field(string[] row, int index)
    {
        return index >= 0 && index < row.Length ? row[index] : null;
    }

    private static Encoding DetectEncoding(ReadOnlySpan<byte> sample)
    {
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        Span<char> chars = stackalloc char[4096];
        try
        {
            utf8.GetDecoder().Convert(sample, chars, flush: false, out _, out _, out _);
            return utf8;
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1;
        }
    }

    private static string Normalize(string value)
    {
        return string.Concat(value.Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark))
            .Trim('\uFEFF', ' ', '.').ToLowerInvariant();
    }

    private static DateOnly? ExtractDate(string text)
    {
        var labelled = Normalize(text);
        if (!labelled.Contains("actualiz", StringComparison.Ordinal) && !labelled.Contains("corte", StringComparison.Ordinal))
        {
            return null;
        }

        var date = Regex.Match(text, @"\d{4}-\d{2}-\d{2}|\d{1,2}[/-]\d{1,2}[/-]\d{4}|\d{1,2}\s+de\s+[a-záéíóú]+\s+de\s+\d{4}",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return date.Success && DateOnly.TryParse(date.Value, CultureInfo.GetCultureInfo("es-MX"), DateTimeStyles.None,
            out var parsed) ? parsed : null;
    }
}

internal sealed record PublicationSnapshot(string Listado, string Fuente, string IndiceOficial, DateTimeOffset RecuperadaUtc, DateOnly? CortePublicado);
internal sealed record PublicMatch(string? Nombre, string? SituacionPublicada);
internal sealed record LookupResult(string Rfc, PublicationSnapshot Publicacion, IReadOnlyList<PublicMatch> Coincidencias);
