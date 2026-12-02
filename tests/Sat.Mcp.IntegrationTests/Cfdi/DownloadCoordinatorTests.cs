using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using Sat.Mcp.Cfdi.Downloads;
using Sat.Mcp.Documents.Archive;
using Sat.Mcp.Integrations.Sat;
using Sat.Mcp.Profiles;
using Sat.Mcp.Storage;
using Xunit;

namespace Sat.Mcp.IntegrationTests.Cfdi;

public sealed class DownloadCoordinatorTests
{
    private static readonly Guid OfficialId = Guid.Parse("4e80345d-917f-40bb-a98f-4a73939343c5");
    private static readonly DateOnly From = new(2026, 1, 1);
    private static readonly DateOnly Through = new(2026, 1, 31);
    private const string Operator = "S-1-5-21-100";
    private const string PackageId = "example_01";

    [Theory]
    [InlineData("emisor", "cfdi", 1)]
    [InlineData("receptor", "retenciones", 2)]
    public async Task Submit_ExistingOperationAfterRestart_UsesSameIdAndDoesNotResubmit(
        string role, string family, int expectedOperation)
    {
        var root = Directory.CreateTempSubdirectory("sat-submit-");
        var gateway = new StubGateway(command =>
        {
            Assert.Equal((DownloadOperation)expectedOperation, command.Operation);
            Assert.Equal(family, command.Family);
            Assert.Equal(From, command.From);
            Assert.Equal(Through, command.Through);
            return new DownloadReply("5000", OfficialId.ToString());
        });
        var operation = Guid.NewGuid();

        var first = await Coordinator(root, gateway).SubmitAsync("alpha", role, From, Through, operation, family, Token);
        var restarted = Coordinator(root, gateway);

        var second = await restarted.SubmitAsync("alpha", role, From, Through, operation, family, Token);

        Assert.Equal(OfficialId.ToString(), first.OfficialId);
        Assert.Equal("aceptada", first.State);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.Id, Assert.Single(restarted.List("alpha", "aceptada", From, Through)).Id);
        Assert.Single(gateway.Calls);
    }

    [Fact]
    public async Task Submit_LostReply_PreservesUncertainStateAndNeverResendsTheSameOperation()
    {
        var root = Directory.CreateTempSubdirectory("sat-uncertain-");
        var gateway = new StubGateway(_ => throw new IOException("Synthetic lost reply."));
        var operation = Guid.NewGuid();
        var first = await Coordinator(root, gateway).SubmitAsync("alpha", "emisor", From, Through, operation, "cfdi", Token);
        var restarted = Coordinator(root, gateway);

        var verified = await restarted.VerifyAsync("alpha", first.Id, Token);
        var retried = await restarted.SubmitAsync("alpha", "emisor", From, Through, operation, "cfdi", Token);

        Assert.Equal("incierta", verified.State);
        Assert.Null(retried.OfficialId);
        Assert.Equal(first.Id, retried.Id);
        Assert.Single(gateway.Calls);
        await Assert.ThrowsAsync<ArgumentException>(() => restarted.SubmitAsync(
            "alpha", "receptor", From, Through, operation, "cfdi", Token));
    }

    [Fact(Skip = "Windows named pipes are required.", SkipUnless = nameof(IsWindows))]
    public async Task Submit_UnavailablePipe_AllowsOneRetryWithSameOperationAndReceipt()
    {
        var root = Directory.CreateTempSubdirectory("sat-missing-pipe-");
        var pipeName = $"test-missing-{Guid.NewGuid():N}";
        var unavailable = Coordinator(root, new PipeDownloadGateway(), pipeName: pipeName);
        var operation = Guid.NewGuid();

        var failed = await unavailable.SubmitAsync("alpha", "emisor", From, Through, operation, "cfdi", Token);

        Assert.Equal("no_enviada", failed.State);
        Assert.Null(failed.OfficialId);
        Assert.Contains(unavailable.GetAudit("alpha"), entry =>
            entry is { Operation: "solicitar", Outcome: "no_enviada" });

        var response = new TaskCompletionSource<DownloadReply>(TaskCreationOptions.RunContinuationsAsynchronously);
        var submissions = 0;
        var available = new StubGateway((command, token) =>
        {
            Assert.Equal(DownloadOperation.SubmitIssued, command.Operation);
            Assert.Equal(1, Interlocked.Increment(ref submissions));
            return response.Task.WaitAsync(token);
        });
        var restarted = Coordinator(root, available);
        await Assert.ThrowsAsync<ArgumentException>(() => restarted.SubmitAsync(
            "alpha", "receptor", From, Through, operation, "cfdi", Token));

        var pending = restarted.SubmitAsync("alpha", "emisor", From, Through, operation, "cfdi", Token);
        var overlapping = await Coordinator(root, available).SubmitAsync(
            "alpha", "emisor", From, Through, operation, "cfdi", Token);
        response.SetResult(new DownloadReply("5000", OfficialId.ToString()));
        var accepted = await pending;

        Assert.Equal("incierta", overlapping.State);
        Assert.Equal(failed.Id, overlapping.Id);
        Assert.Equal(failed.Id, accepted.Id);
        Assert.Equal(OfficialId.ToString(), accepted.OfficialId);
        Assert.Equal("aceptada", accepted.State);
        Assert.Single(available.Calls);
    }

    [Fact]
    public async Task Submit_SignerConfirmsNoSubmission_RetriesTheSameOperation()
    {
        var root = Directory.CreateTempSubdirectory("sat-auth-retry-");
        var attempts = 0;
        var gateway = new StubGateway(async (command, token) =>
        {
            Assert.Equal(DownloadOperation.SubmitIssued, command.Operation);
            var reply = ++attempts == 1
                ? new DownloadReply("desconocido", NotSubmitted: true)
                : new DownloadReply("5000", OfficialId.ToString());
            using var message = new MemoryStream();
            await DownloadProtocol.WriteAsync(message, reply, DownloadProtocol.MaxResponseFrame, token);
            message.Position = 0;
            return await DownloadProtocol.ReadAsync<DownloadReply>(message, DownloadProtocol.MaxResponseFrame, token);
        });
        var operation = Guid.NewGuid();

        var first = await Coordinator(root, gateway).SubmitAsync("alpha", "emisor", From, Through, operation, "cfdi", Token);
        var second = await Coordinator(root, gateway).SubmitAsync("alpha", "emisor", From, Through, operation, "cfdi", Token);

        Assert.Equal("no_enviada", first.State);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal("aceptada", second.State);
        Assert.Equal(OfficialId.ToString(), second.OfficialId);
        Assert.Equal(2, gateway.Calls.Count);
    }

    [Fact]
    public async Task Verify_ProgressArrivesAfterCompletion_LeavesFinishedStateAndPackages()
    {
        var root = Directory.CreateTempSubdirectory("sat-out-of-order-");
        var progress = new TaskCompletionSource<DownloadReply>(TaskCreationOptions.RunContinuationsAsynchronously);
        var verifications = 0;
        var gateway = new StubGateway((command, token) =>
        {
            if (command.Operation == DownloadOperation.SubmitIssued)
            {
                return Task.FromResult(new DownloadReply("5000", OfficialId.ToString()));
            }

            Assert.Equal(DownloadOperation.Verify, command.Operation);
            return Interlocked.Increment(ref verifications) switch
            {
                1 => progress.Task.WaitAsync(token),
                2 => Task.FromResult(new DownloadReply("5000", Status: 3, PackageIds: [PackageId])),
                _ => Task.FromResult(new DownloadReply("5000", Status: 6))
            };
        });
        var coordinator = Coordinator(root, gateway);
        var submitted = await coordinator.SubmitAsync("alpha", "emisor", From, Through, Guid.NewGuid(), "cfdi", Token);

        var pending = coordinator.VerifyAsync("alpha", submitted.Id, Token);
        var completed = await Coordinator(root, gateway).VerifyAsync("alpha", submitted.Id, Token);
        progress.SetResult(new DownloadReply("5000", Status: 2));
        var late = await pending;

        Assert.Equal("terminada", completed.State);
        Assert.Equal("terminada", late.State);
        Assert.Equal(PackageId, Assert.Single(late.PackageIds));
        var persisted = Coordinator(root, gateway).GetLocalReceipt(submitted.Id);
        Assert.Equal("terminada", persisted.State);
        Assert.Equal(PackageId, Assert.Single(persisted.PackageIds));

        var expired = await coordinator.VerifyAsync("alpha", submitted.Id, Token);
        Assert.Equal("vencida", expired.State);
    }

    [Theory]
    [InlineData(null, "desconocido")]
    [InlineData(3, "desconocido")]
    [InlineData(9, "5001")]
    public async Task Verify_InvalidReply_PreservesLastObservationAndAuditsFailure(int? status, string code)
    {
        var root = Directory.CreateTempSubdirectory("sat-unknown-status-");
        var pendingReply = new TaskCompletionSource<DownloadReply>(TaskCreationOptions.RunContinuationsAsynchronously);
        var verifications = 0;
        var gateway = new StubGateway((command, token) =>
        {
            if (command.Operation == DownloadOperation.SubmitIssued)
            {
                return Task.FromResult(new DownloadReply("5000", OfficialId.ToString()));
            }

            return ++verifications == 1
                ? pendingReply.Task.WaitAsync(token)
                : Task.FromResult(new DownloadReply("5000", Status: 3, PackageIds: [PackageId]));
        });
        var coordinator = Coordinator(root, gateway);
        var request = await coordinator.SubmitAsync("alpha", "emisor", From, Through, Guid.NewGuid(), "cfdi", Token);

        var pending = coordinator.VerifyAsync("alpha", request.Id, Token);
        await Coordinator(root, gateway).VerifyAsync("alpha", request.Id, Token);
        pendingReply.SetResult(new DownloadReply(code, Status: status));
        var observed = await pending;

        Assert.Equal("terminada", observed.State);
        Assert.Equal("5000", observed.ProviderCode);
        Assert.Equal(PackageId, Assert.Single(observed.PackageIds));
        Assert.Equal("5000", Coordinator(root, gateway).GetLocalReceipt(request.Id).ProviderCode);
        Assert.Contains(coordinator.GetAudit("alpha"), entry =>
            entry is { Operation: "verificar", Outcome: "sin_estado_sat" });
    }

    [Fact]
    public async Task Verify_DisconnectedGateway_AuditsFailureWithoutChangingReceipt()
    {
        var root = Directory.CreateTempSubdirectory("sat-verification-outage-");
        var gateway = new StubGateway(command => command.Operation switch
        {
            DownloadOperation.SubmitIssued => new DownloadReply("5000", OfficialId.ToString()),
            DownloadOperation.Verify => throw new IOException("Synthetic pipe disconnection."),
            _ => throw new InvalidOperationException()
        });
        var coordinator = Coordinator(root, gateway);
        var request = await coordinator.SubmitAsync("alpha", "emisor", From, Through, Guid.NewGuid(), "cfdi", Token);

        await Assert.ThrowsAsync<IOException>(() => coordinator.VerifyAsync("alpha", request.Id, Token));

        var persisted = coordinator.GetLocalReceipt(request.Id);
        Assert.Equal("aceptada", persisted.State);
        Assert.Equal("5000", persisted.ProviderCode);
        Assert.Contains(coordinator.GetAudit("alpha"), entry =>
            entry is { Operation: "verificar", Outcome: "fallo_comunicacion" });
    }

    [Fact]
    public async Task Download_FinalizedPackage_PersistsOriginalZipAndReturnsSameReceipt()
    {
        var root = Directory.CreateTempSubdirectory("sat-package-");
        var bytes = MakeZip();
        var gateway = new StubGateway(command => command.Operation switch
        {
            DownloadOperation.SubmitIssued => new DownloadReply("5000", OfficialId.ToString()),
            DownloadOperation.Verify => new DownloadReply("5000", Status: 3, PackageIds: [PackageId]),
            DownloadOperation.Package => new DownloadReply("5000", Zip: bytes),
            _ => throw new InvalidOperationException()
        });
        var coordinator = Coordinator(root, gateway);
        var submitted = await coordinator.SubmitAsync("alpha", "emisor", From, Through, Guid.NewGuid(), "cfdi", Token);
        var verified = await coordinator.VerifyAsync("alpha", submitted.Id, Token);

        var saved = await coordinator.DownloadAsync("alpha", submitted.Id, PackageId, Token);
        var reopened = await Coordinator(root, gateway).DownloadAsync("alpha", submitted.Id, PackageId, Token);

        Assert.Equal("terminada", verified.State);
        Assert.Equal(saved, reopened);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), saved.Sha256);
        var savedFile = Assert.Single(root.GetFiles("*.zip", SearchOption.AllDirectories));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(savedFile.FullName, Token));
        Assert.Equal(bytes, await coordinator.ReadSavedPackageAsync(submitted.Id, PackageId, Token));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Coordinator(root, gateway, "S-1-5-21-200").ReadSavedPackageAsync(submitted.Id, PackageId, Token));
        Assert.Single(gateway.Calls, call => call.Operation == DownloadOperation.Package);
    }

    [Theory]
    [InlineData("structure")]
    [InlineData("header")]
    [InlineData("checksum")]
    [InlineData("declaredLength")]
    [InlineData("expandedLimit")]
    [InlineData("directoryOnly")]
    public async Task Download_InvalidZip_DoesNotPublishFileOrReference(string damage)
    {
        var root = Directory.CreateTempSubdirectory("sat-invalid-package-");
        var packageAttempts = 0;
        var gateway = new StubGateway(command => command.Operation switch
        {
            DownloadOperation.SubmitIssued => new DownloadReply("5000", OfficialId.ToString()),
            DownloadOperation.Verify => new DownloadReply("5000", Status: 3, PackageIds: [PackageId]),
            DownloadOperation.Package => new DownloadReply("5000", Zip: ++packageAttempts == 1 ? MakeInvalidZip(damage) : MakeZip()),
            _ => throw new InvalidOperationException()
        });
        var coordinator = Coordinator(root, gateway);
        var submitted = await coordinator.SubmitAsync("alpha", "emisor", From, Through, Guid.NewGuid(), "cfdi", Token);
        await coordinator.VerifyAsync("alpha", submitted.Id, Token);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => coordinator.DownloadAsync("alpha", submitted.Id, PackageId, Token));

        Assert.Empty(root.GetFiles("*.zip", SearchOption.AllDirectories));
        Assert.Null(new DownloadStore(root.FullName).FindPackage("alpha", submitted, PackageId));

        var receipt = await coordinator.DownloadAsync("alpha", submitted.Id, PackageId, Token);
        Assert.Equal(PackageId, receipt.PackageId);
        Assert.Single(root.GetFiles("*.zip", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Download_LegacyCorruptPackage_RecoversOriginalReferenceWithValidContents()
    {
        var root = Directory.CreateTempSubdirectory("sat-legacy-package-");
        var bytes = MakeZip();
        var gateway = new StubGateway(command => command.Operation switch
        {
            DownloadOperation.SubmitIssued => new DownloadReply("5000", OfficialId.ToString()),
            DownloadOperation.Verify => new DownloadReply("5000", Status: 3, PackageIds: [PackageId]),
            DownloadOperation.Package => new DownloadReply("5000", Zip: bytes),
            _ => throw new InvalidOperationException()
        });
        var coordinator = Coordinator(root, gateway);
        var submitted = await coordinator.SubmitAsync("alpha", "emisor", From, Through, Guid.NewGuid(), "cfdi", Token);
        await coordinator.VerifyAsync("alpha", submitted.Id, Token);

        var invalid = MakeInvalidZip("checksum");
        var store = new DownloadStore(root.FullName);
        const string legacyFile = "legacy.zip";
        await File.WriteAllBytesAsync(Path.Combine(root.FullName, legacyFile), invalid, Token);
        var previous = store.RecordPackage("alpha", submitted, PackageId, legacyFile,
            Convert.ToHexString(SHA256.HashData(invalid)), DateTimeOffset.UtcNow);
        await Assert.ThrowsAsync<InvalidDataException>(() => coordinator.ReadSavedPackageAsync(submitted.Id, PackageId, Token));

        var repaired = await coordinator.DownloadAsync("alpha", submitted.Id, PackageId, Token);

        Assert.Equal(previous.Receipt.Reference, repaired.Reference);
        Assert.Equal(bytes, await coordinator.ReadSavedPackageAsync(submitted.Id, PackageId, Token));
        Assert.Equal(repaired, await coordinator.DownloadAsync("alpha", submitted.Id, PackageId, Token));
        Assert.Single(gateway.Calls, call => call.Operation == DownloadOperation.Package);
    }

    [Fact]
    public async Task Download_InterruptedWrite_LeavesNoPublicFileAndCanResume()
    {
        var root = Directory.CreateTempSubdirectory("sat-interrupted-package-");
        var bytes = MakeZip();
        using var cut = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var interrupted = false;
        var gateway = new StubGateway(command =>
        {
            if (command.Operation == DownloadOperation.SubmitIssued)
            {
                return new DownloadReply("5000", OfficialId.ToString());
            }
            if (command.Operation == DownloadOperation.Verify)
            {
                return new DownloadReply("5000", Status: 3, PackageIds: [PackageId]);
            }

            if (!interrupted)
            {
                interrupted = true;
                cut.Cancel();
            }
            return new DownloadReply("5000", Zip: bytes);
        });
        var coordinator = Coordinator(root, gateway);
        var submitted = await coordinator.SubmitAsync("alpha", "emisor", From, Through, Guid.NewGuid(), "cfdi", Token);
        await coordinator.VerifyAsync("alpha", submitted.Id, Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            coordinator.DownloadAsync("alpha", submitted.Id, PackageId, cut.Token));
        Assert.Empty(root.GetFiles("*.zip", SearchOption.AllDirectories));
        Assert.Empty(root.GetFiles("*.tmp", SearchOption.AllDirectories));

        var restarted = Coordinator(root, gateway);
        var saved = await restarted.DownloadAsync("alpha", submitted.Id, PackageId, Token);
        Assert.Equal(bytes, await restarted.ReadSavedPackageAsync(saved.RequestId, saved.PackageId, Token));
        Assert.Single(root.GetFiles("*.zip", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Verify_CrossedProfile_RejectsBeforeSendingAndKeepsAudit()
    {
        var root = Directory.CreateTempSubdirectory("sat-profile-");
        var gateway = new StubGateway(_ => new DownloadReply("5000", OfficialId.ToString()));
        var holder = Coordinator(root, gateway);
        var submitted = await holder.SubmitAsync("alpha", "emisor", From, Through, Guid.NewGuid(), "cfdi", Token);
        var other = Coordinator(root, gateway, "S-1-5-21-200");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => other.VerifyAsync("alpha", submitted.Id, Token));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => other.VerifyAsync("beta", submitted.Id, Token));
        Assert.Throws<UnauthorizedAccessException>(() => other.GetLocalReceipt(submitted.Id));
        Assert.Single(gateway.Calls);
        Assert.Contains(holder.GetAudit("alpha"), entry => entry is
            { Operation: "verificar", Outcome: "denegada", Actor: "S-1-5-21-200" });
    }

    [Fact]
    public async Task Archive_DownloadedInvoice_DeduplicatesSearchesAndExportsDifferencesPerProfile()
    {
        const string stamped = """
            <cfdi:Comprobante xmlns:cfdi="http://www.sat.gob.mx/cfd/4"
                              xmlns:tfd="http://www.sat.gob.mx/TimbreFiscalDigital"
                              Version="4.0" Fecha="2026-01-12T09:00:00" Total="20.00" Moneda="MXN" TipoDeComprobante="I">
              <cfdi:Emisor Rfc="XAXX010101000" />
              <cfdi:Receptor Rfc="XEXX010101000" />
              <cfdi:Complemento><tfd:TimbreFiscalDigital UUID="28725b2b-220b-4e0a-8d17-1902fb9521a6" /></cfdi:Complemento>
            </cfdi:Comprobante>
            """;
        var root = Directory.CreateTempSubdirectory("sat-archive-");
        var bytes = MakeZip(stamped);
        var gateway = new StubGateway(command => command.Operation switch
        {
            DownloadOperation.SubmitIssued => new DownloadReply("5000", OfficialId.ToString()),
            DownloadOperation.Verify => new DownloadReply("5000", Status: 3, PackageIds: [PackageId]),
            DownloadOperation.Package => new DownloadReply("5000", Zip: bytes),
            _ => throw new InvalidOperationException()
        });
        var coordinator = Coordinator(root, gateway);
        var store = new DownloadStore(root.FullName);
        var archive = new InvoiceArchive(Profiles(Operator), store, coordinator);
        var submitted = await coordinator.SubmitAsync("alpha", "emisor", From, Through, Guid.NewGuid(), "cfdi", Token);
        await coordinator.VerifyAsync("alpha", submitted.Id, Token);
        var receipt = await coordinator.DownloadAsync("alpha", submitted.Id, PackageId, Token);

        Assert.Equal(1, (await archive.ImportAsync("alpha", receipt.Reference, Token)).Nuevos);
        Assert.Equal(1, (await archive.ImportAsync("alpha", receipt.Reference, Token)).Duplicados);
        var uuid = Guid.Parse("28725b2b-220b-4e0a-8d17-1902fb9521a6");
        var invoice = Assert.Single(archive.Search("alpha", From, Through, "XEXX010101000", uuid, "I", 0).Comprobantes);
        Assert.Equal("20.00", invoice.Total);
        Assert.Equal(receipt.Reference, invoice.Fuente);
        var reconciliation = archive.Reconcile("alpha", From, Through, [new LedgerLine(uuid, "MXN", 25)]);
        Assert.Equal("diferencia", Assert.Single(reconciliation.Diferencias).Estado);
        var report = await archive.ExportAsync("alpha", reconciliation.ResultadoId, Token);
        Assert.Contains("\"20.00\",\"25\"", await File.ReadAllTextAsync(Path.Combine(root.FullName, report.RutaRelativa), Token));
        var other = new InvoiceArchive(Profiles("S-1-5-21-200"), store, Coordinator(root, gateway, "S-1-5-21-200"));
        Assert.Empty(other.Search("beta", From, Through, null, uuid, null, 0).Comprobantes);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => other.ExportAsync("beta", reconciliation.ResultadoId, Token));
    }

    public static bool IsWindows => OperatingSystem.IsWindows();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DownloadCoordinator Coordinator(
        DirectoryInfo root,
        IDownloadGateway gateway,
        string sid = Operator,
        string pipeName = "test-alpha")
    {
        return new(Profiles(sid, pipeName), new DownloadStore(root.FullName), gateway, TimeProvider.System);
    }

    private static FiscalProfiles Profiles(string sid, string pipeName = "test-alpha")
    {
        return new FiscalProfiles(
            [new("alpha", Operator, "S-1-5-21-300", pipeName),
             new("beta", "S-1-5-21-200", "S-1-5-21-301", "test-beta")],
            () => sid);
    }

    private static byte[] MakeZip(string xml = "<Comprobante />", string entryName = "example.xml")
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = new StreamWriter(archive.CreateEntry(entryName).Open());
            entry.Write(xml);
        }

        return stream.ToArray();
    }

    private static byte[] MakeInvalidZip(string damage)
    {
        if (damage == "structure")
        {
            return [1, 2, 3];
        }

        if (damage == "directoryOnly")
        {
            return MakeZip("", "folder/");
        }

        var bytes = MakeZip();
        var directory = bytes.AsSpan().IndexOf(new byte[] { 0x50, 0x4b, 0x01, 0x02 });
        Assert.True(directory > 0);
        switch (damage)
        {
            case "header":
                bytes[0] = 0;
                break;
            case "checksum":
                bytes[directory + 16] ^= 1;
                break;
            case "declaredLength":
                BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(directory + 24), 1);
                break;
            case "expandedLimit":
                BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(directory + 24), (uint)PackageArchive.MaxExpandedBytes + 1);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(damage));
        }

        return bytes;
    }

    private sealed class StubGateway(Func<DownloadCommand, CancellationToken, Task<DownloadReply>> reply) : IDownloadGateway
    {
        public StubGateway(Func<DownloadCommand, DownloadReply> reply)
            : this((command, _) => Task.FromResult(reply(command)))
        {
        }

        public List<DownloadCommand> Calls { get; } = [];

        public Task<DownloadReply> InvokeAsync(FiscalProfile profile, DownloadCommand command, CancellationToken token)
        {
            Calls.Add(command);
            return reply(command, token);
        }
    }
}
