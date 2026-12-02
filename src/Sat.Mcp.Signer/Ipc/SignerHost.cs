using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Sat.Mcp.Integrations.Sat;
using Sat.Mcp.Signer.Signing;

namespace Sat.Mcp.Signer.Ipc;

[SupportedOSPlatform("windows")]
internal sealed class SignerHost(string alias, string pipeName, SecurityIdentifier allowedOperator, SatDownloadSoapClient client)
{
    public async Task ListenAsync(CancellationToken token)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var serviceSid = identity.User ?? throw new InvalidOperationException("Identidad del firmador no disponible.");
        if (serviceSid.Equals(allowedOperator))
        {
            throw new InvalidOperationException("El firmador requiere una cuenta distinta de la cuenta del operador.");
        }

        var security = new PipeSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.SetOwner(serviceSid);
        security.AddAccessRule(new PipeAccessRule(serviceSid, PipeAccessRights.FullControl,
            System.Security.AccessControl.AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(allowedOperator, PipeAccessRights.ReadWrite | PipeAccessRights.ReadPermissions,
            System.Security.AccessControl.AccessControlType.Allow));

        while (!token.IsCancellationRequested)
        {
            await using var pipe = NamedPipeServerStreamAcl.Create(pipeName, PipeDirection.InOut, 1,
                PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, security);
            await pipe.WaitForConnectionAsync(token);
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(TimeSpan.FromMinutes(2));
            await HandleAsync(pipe, deadline.Token);
        }
    }

    private async Task HandleAsync(NamedPipeServerStream pipe, CancellationToken token)
    {
        try
        {
            var computer = new StringBuilder(256);
            if (!GetNamedPipeClientComputerName(pipe.SafePipeHandle, computer, (uint)computer.Capacity)
                || !string.Equals(computer.ToString().TrimStart('\\'), Environment.MachineName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var command = await DownloadProtocol.ReadAsync<DownloadCommand>(pipe, DownloadProtocol.MaxRequestFrame, token);
            SecurityIdentifier? caller = null;
            pipe.RunAsClient(() =>
            {
                using var current = WindowsIdentity.GetCurrent(ifImpersonating: true);
                caller = current?.User;
            });
            if (caller is null || !allowedOperator.Equals(caller) || !string.Equals(command.Profile, alias, StringComparison.Ordinal))
            {
                return;
            }

            DownloadReply result;
            try
            {
                result = await client.InvokeAsync(command, token);
            }
            catch (Exception error) when (error is HttpRequestException or IOException or InvalidDataException or InvalidOperationException
                or System.Xml.XmlException or CryptographicException or ArgumentException or FormatException)
            {
                result = new DownloadReply("desconocido");
            }

            await DownloadProtocol.WriteAsync(pipe, result, DownloadProtocol.MaxResponseFrame, token);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException
            or JsonException or OperationCanceledException)
        {
            // A disconnected or invalid peer must not stop the local service.
        }
    }

    [DllImport("kernel32.dll", EntryPoint = "GetNamedPipeClientComputerNameW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeClientComputerName(
        Microsoft.Win32.SafeHandles.SafePipeHandle pipe, StringBuilder name, uint size);
}
