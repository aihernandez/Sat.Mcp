using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Sat.Mcp.Certificates;

namespace Sat.Mcp.Signer.Credentials;

internal static class WindowsCredentialStore
{
    [SupportedOSPlatform("windows")]
    public static X509Certificate2 Open(string rfc, string certificateHash, string issuerHash)
    {
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadOnly);

        var matches = store.Certificates;
        X509Certificate2? found = null;
        try
        {
            found = matches.Cast<X509Certificate2>().SingleOrDefault(
                item => item.GetCertHashString(HashAlgorithmName.SHA256) == certificateHash);
            if (found is null || !found.HasPrivateKey)
            {
                throw new CryptographicException("La e.firma no está disponible en el almacén del firmador.");
            }

            Validate(found, rfc, issuerHash, DateTimeOffset.UtcNow);
            return new X509Certificate2(found);
        }
        finally
        {
            foreach (var certificate in matches)
            {
                certificate.Dispose();
            }
        }
    }

    [SupportedOSPlatform("windows")]
    public static string Enroll(string publicCertificatePath, string encryptedKeyPath, string rfc, string issuerHash)
    {
        using var certificate = X509CertificateLoader.LoadCertificateFromFile(publicCertificatePath);
        Validate(certificate, rfc, issuerHash, DateTimeOffset.UtcNow);

        Span<char> password = stackalloc char[256];
        var keyBytes = File.ReadAllBytes(encryptedKeyPath);
        try
        {
            var count = ReadPassword(password);
            using var pair = BindEncryptedKey(certificate, keyBytes, password[..count]);
            var pfx = pair.Export(X509ContentType.Pkcs12);
            try
            {
                using var protectedPair = X509CertificateLoader.LoadPkcs12(pfx, (string?)null,
                    X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet);
                using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
                store.Open(OpenFlags.ReadWrite);
                store.Add(protectedPair);
                return protectedPair.GetCertHashString(HashAlgorithmName.SHA256);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(pfx);
            }
        }
        finally
        {
            password.Clear();
            CryptographicOperations.ZeroMemory(keyBytes);
        }
    }

    internal static X509Certificate2 BindEncryptedKey(
        X509Certificate2 certificate, ReadOnlySpan<byte> encryptedKey, ReadOnlySpan<char> password)
    {
        using var rsa = RSA.Create();
        rsa.ImportEncryptedPkcs8PrivateKey(password, encryptedKey, out var consumed);
        if (consumed != encryptedKey.Length)
        {
            throw new CryptographicException("Formato de llave privada inválido.");
        }

        return certificate.CopyWithPrivateKey(rsa);
    }

    internal static void Validate(X509Certificate2 certificate, string rfc, string issuerHash, DateTimeOffset now)
    {
        ValidateIdentity(certificate, rfc, now);
        using var chain = new X509Chain();
        chain.ChainPolicy.DisableCertificateDownloads = true;
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationTime = now.UtcDateTime;
        if (!chain.Build(certificate)
            || !chain.ChainElements.Cast<X509ChainElement>().Skip(1)
                .Any(item => item.Certificate.GetCertHashString(HashAlgorithmName.SHA256) == issuerHash))
        {
            throw new CryptographicException("La cadena local no coincide con la CA del SAT configurada para este perfil.");
        }
    }

    internal static void ValidateIdentity(X509Certificate2 certificate, string rfc, DateTimeOffset now)
    {
        if (!string.Equals(CertificateIdentity.ReadRfc(certificate), rfc, StringComparison.Ordinal)
            || now.UtcDateTime < certificate.NotBefore.ToUniversalTime()
            || now.UtcDateTime >= certificate.NotAfter.ToUniversalTime()
            || certificate.Extensions.OfType<X509KeyUsageExtension>().SingleOrDefault() is not { } usage
            || (usage.KeyUsages & X509KeyUsageFlags.NonRepudiation) == 0)
        {
            throw new CryptographicException("Certificado fiscal incompatible, vencido o de otro RFC.");
        }

    }

    private static int ReadPassword(Span<char> buffer)
    {
        if (Console.IsInputRedirected)
        {
            throw new InvalidOperationException("El alta requiere una consola local interactiva.");
        }

        Console.Error.Write("Contraseña de la llave privada: ");
        var length = 0;
        while (true)
        {
            var next = Console.ReadKey(intercept: true);
            if (next.Key == ConsoleKey.Enter)
            {
                Console.Error.WriteLine();
                return length;
            }

            if (next.Key == ConsoleKey.Backspace && length > 0)
            {
                buffer[--length] = '\0';
            }
            else if (next.KeyChar != '\0' && !char.IsControl(next.KeyChar))
            {
                if (length == buffer.Length)
                {
                    throw new ArgumentException("La contraseña excede el tamaño admitido por la consola.");
                }

                buffer[length++] = next.KeyChar;
            }
        }
    }
}
