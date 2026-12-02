namespace Sat.Mcp.Cfdi;

internal sealed record ConsultaCfdiResult(
    string CodigoEstatus,
    string? Estado,
    string? EsCancelable,
    string? EstatusCancelacion,
    string? ValidacionEFOS);
