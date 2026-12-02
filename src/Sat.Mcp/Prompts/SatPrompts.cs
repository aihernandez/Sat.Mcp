using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Sat.Mcp.Prompts;

[McpServerPromptType]
internal sealed class SatPrompts
{
    [McpServerPrompt(Name = "verificar_factura")]
    [Description("Guía al operador para verificar un comprobante existente.")]
    public string VerifyInvoice()
    {
        return "Si el usuario aportó un XML, lee sus datos con sat_leer_xml_cfdi. " +
        "Pide sólo los datos faltantes para sat_consultar_cfdi y presenta el estado comunicado por el SAT.";
    }

    [McpServerPrompt(Name = "conciliar_periodo")]
    [Description("Prepara el flujo de revisión de un periodo fiscal.")]
    public string ReconcilePeriod()
    {
        return "Confirma el perfil, la familia de comprobantes, el periodo y el registro de comparación. " +
        "Consulta sat://cobertura y utiliza únicamente herramientas de lectura disponibles.";
    }

    [McpServerPrompt(Name = "revisar_cancelacion")]
    [Description("Consulta el estado de cancelación de un CFDI existente.")]
    public string ReviewCancellation()
    {
        return "Consulta el CFDI mediante sat_consultar_cfdi. Informa por separado el estado, si es cancelable " +
        "y el estatus de cancelación que reporta el SAT. No solicites ni respondas cancelaciones.";
    }
}
