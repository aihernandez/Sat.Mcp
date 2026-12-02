using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.RegularExpressions;
using Sat.Mcp.Signer.Credentials;
using Sat.Mcp.Signer.Ipc;
using Sat.Mcp.Signer.Signing;

if (!OperatingSystem.IsWindows())
{
    Console.Error.WriteLine("El firmador requiere Windows.");
    return 1;
}

return await RunOnWindowsAsync(args);

[SupportedOSPlatform("windows")]
static async Task<int> RunOnWindowsAsync(string[] args)
{
    try
    {
        var rfc = Required("SAT_SIGNER_RFC").ToUpperInvariant();
        var issuerHash = RequireHash("SAT_SIGNER_CA_SHA256");
        if (args is ["enroll", var cert, var key])
        {
            var selectedHash = WindowsCredentialStore.Enroll(cert, key, rfc, issuerHash);
            Console.WriteLine(selectedHash);
            return 0;
        }

        if (args is not ["serve"])
        {
            Console.Error.WriteLine("Uso: serve o enroll <archivo.cer> <archivo.key>.");
            return 1;
        }

        var alias = LocalIdentifier("SAT_SIGNER_PROFILE");
        var pipe = LocalIdentifier("SAT_SIGNER_PIPE");
        var operatorSid = new SecurityIdentifier(Required("SAT_SIGNER_OPERATOR_SID"));
        using var certificate = WindowsCredentialStore.Open(rfc, RequireHash("SAT_SIGNER_CERT_SHA256"), issuerHash);
        using var http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromMinutes(1)
        };
        using var stop = new CancellationTokenSource();
        Console.CancelKeyPress += (_, evt) =>
        {
            evt.Cancel = true;
            stop.Cancel();
        };
        var client = new SatDownloadSoapClient(http, certificate, rfc, TimeProvider.System);
        await new SignerHost(alias, pipe, operatorSid, client).ListenAsync(stop.Token);
        return 0;
    }
    catch (OperationCanceledException)
    {
        return 0;
    }
    catch (Exception error) when (error is IOException or InvalidOperationException or ArgumentException
        or CryptographicException or UnauthorizedAccessException)
    {
        Console.Error.WriteLine("El firmador no pudo iniciar. Revisa la configuración y los permisos de la cuenta local.");
        return 1;
    }
}

static string Required(string variable)
{
    return Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value
    ? value.Trim()
    : throw new InvalidOperationException("Falta una variable del firmador.");
}

static string RequireHash(string variable)
{
    var value = Required(variable).ToUpperInvariant();
    return Regex.IsMatch(value, @"\A[0-9A-F]{64}\z") ? value : throw new ArgumentException("Huella SHA-256 inválida.");
}

static string LocalIdentifier(string variable)
{
    var value = Required(variable);
    return Regex.IsMatch(value, @"\A[A-Za-z0-9][A-Za-z0-9_-]{0,63}\z")
        ? value
        : throw new ArgumentException("Identificador local inválido.");
}
