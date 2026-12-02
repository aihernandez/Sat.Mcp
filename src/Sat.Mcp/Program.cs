using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sat.Mcp.Cfdi;
using Sat.Mcp.Cfdi.Downloads;
using Sat.Mcp.DataPublic;
using Sat.Mcp.Documents.Archive;
using Sat.Mcp.Integrations.Sat;
using Sat.Mcp.Profiles;
using Sat.Mcp.Prompts;
using Sat.Mcp.Resources;
using Sat.Mcp.Storage;
using Sat.Mcp.Tools;
using Sat.Mcp.Tools.Cfdi;
using Sat.Mcp.Tools.Certificates;
using Sat.Mcp.Tools.Documents;
using Sat.Mcp.Tools.DataPublic;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services.AddSingleton(_ => new HttpClient(new SocketsHttpHandler
{
    AllowAutoRedirect = false,
    PooledConnectionLifetime = TimeSpan.FromMinutes(5)
})
{
    Timeout = TimeSpan.FromSeconds(20),
    MaxResponseContentBufferSize = 64 * 1024
});
builder.Services.AddSingleton<SatCfdiClient>();
builder.Services.AddSingleton(FiscalProfiles.Load(builder.Configuration));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IDownloadGateway, PipeDownloadGateway>();
builder.Services.AddSingleton(_ => new DownloadStore(builder.Configuration["SatMcp:DataDirectory"]
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sat.Mcp", "data")));
builder.Services.AddSingleton<DownloadCoordinator>();
builder.Services.AddSingleton<InvoiceArchive>();
builder.Services.AddSingleton<PublicListings>();
builder.Services.AddSingleton(_ => new CfdiSchemaValidator(builder.Configuration["SatMcp:SchemaDirectory"]
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sat.Mcp", "schemas")));

builder.Services.AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<CfdiTools>()
    .WithTools<CfdiXmlTools>()
    .WithTools<SchemaTools>()
    .WithTools<DocumentTools>()
    .WithTools<CertificateTools>()
    .WithTools<DownloadTools>()
    .WithTools<ArchiveTools>()
    .WithTools<PublicDataTools>()
    .WithResources<SatResources>()
    .WithPrompts<SatPrompts>();

await builder.Build().RunAsync();
