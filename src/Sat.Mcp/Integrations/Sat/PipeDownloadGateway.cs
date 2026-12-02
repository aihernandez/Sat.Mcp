using System.IO.Pipes;
using System.Runtime.Versioning;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using Sat.Mcp.Profiles;

namespace Sat.Mcp.Integrations.Sat;

internal interface IDownloadGateway
{
    Task<DownloadReply> InvokeAsync(FiscalProfile profile, DownloadCommand command, CancellationToken token);
}

internal sealed class DownloadNotSentException(Exception cause)
    : IOException("No se pudo enviar la solicitud al firmador local.", cause);

internal sealed class PipeDownloadGateway : IDownloadGateway
{
    public Task<DownloadReply> InvokeAsync(FiscalProfile profile, DownloadCommand command, CancellationToken token)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new InvalidOperationException("El firmador local requiere Windows.");
        }

        return InvokeOnWindowsAsync(profile, command, token);
    }

    [SupportedOSPlatform("windows")]
    private static async Task<DownloadReply> InvokeOnWindowsAsync(
        FiscalProfile profile, DownloadCommand command, CancellationToken token)
    {
        await using var pipe = new NamedPipeClientStream(
            ".",
            profile.PipeName,
            PipeAccessRights.ReadWrite | PipeAccessRights.ReadPermissions,
            PipeOptions.Asynchronous,
            TokenImpersonationLevel.Identification,
            HandleInheritability.None);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(2));

        try
        {
            await pipe.ConnectAsync(TimeSpan.FromSeconds(4), timeout.Token);
            var owner = pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
            if (!string.Equals(owner?.Value, profile.SignerSid, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("La identidad del firmador no coincide.");
            }

            timeout.Token.ThrowIfCancellationRequested();
        }
        catch (Exception error) when (
            command.Operation is DownloadOperation.SubmitIssued or DownloadOperation.SubmitReceived
            && error is IOException or TimeoutException or UnauthorizedAccessException or OperationCanceledException)
        {
            throw new DownloadNotSentException(error);
        }

        await DownloadProtocol.WriteAsync(pipe, command, DownloadProtocol.MaxRequestFrame, timeout.Token);
        return await DownloadProtocol.ReadAsync<DownloadReply>(pipe, DownloadProtocol.MaxResponseFrame, timeout.Token);
    }
}
