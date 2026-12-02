using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Sat.Mcp.Documents;

namespace Sat.Mcp.Tools.Documents;

[McpServerToolType]
internal sealed class DocumentTools
{
    [McpServerTool(Name = "sat_encontrar_tramite", ReadOnly = true, UseStructuredContent = true)]
    [Description("Indica dónde obtener documentos fiscales del titular. Admite opinion_cumplimiento_32d, constancia_situacion_fiscal, acuses_rfc y acuses_declaraciones_presentadas.")]
    public SatDocumentGuide Find(
        [Description("Clave del documento fiscal que se quiere obtener.")] string clave)
    {
        return SatDocumentCatalog.Find(clave)
            ?? throw new McpException("Elige una clave de recuperación admitida. Consulta la descripción de la herramienta.");
    }
}
