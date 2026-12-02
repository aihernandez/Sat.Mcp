namespace Sat.Mcp.Documents;

internal static class SatDocumentCatalog
{
    private const string Portal = "Portal SAT";
    private static readonly Dictionary<string, SatDocumentGuide> Guides = new(StringComparer.OrdinalIgnoreCase)
    {
        ["opinion_cumplimiento_32d"] = new(
            "opinion_cumplimiento_32d",
            "Opinión del cumplimiento de obligaciones fiscales (32-D)",
            Portal,
            "https://ptsc32d.clouda.sat.gob.mx/?/reporteOpinion32DContribuyente",
            ["RFC y Contraseña o e.firma vigente", "CAPTCHA si el portal lo solicita"],
            "El titular obtiene y guarda la opinión desde el portal.",
            "https://sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/compiladas/Compilado_PrimeraModificacion_Anexo2_RMF2026-17072026.pdf"),
        ["constancia_situacion_fiscal"] = new(
            "constancia_situacion_fiscal",
            "Constancia de Situación Fiscal con Cédula de Identificación Fiscal",
            Portal,
            "https://wwwmat.sat.gob.mx/cs/Satellite?c=SATAplicacion&childpagename=SatTyR%2FSATAplicacion%2FSAT_LandingFichaAplicacionLayout&cid=1462228443824&packedargs=d%3DTouch&pagename=TySWrapper",
            ["RFC y Contraseña o e.firma vigente"],
            "El titular elige Generar constancia en el servicio oficial."),
        ["acuses_rfc"] = new(
            "acuses_rfc",
            "Reimpresión de acuses de avisos del RFC",
            Portal,
            "https://wwwmat.sat.gob.mx/cs/Satellite?c=SATAplicacion&childpagename=SatTyR%2FSATAplicacion%2FSAT_LandingFichaAplicacionLayout&cid=1462228443824&packedargs=d%3DTouch&pagename=TySWrapper",
            ["RFC y Contraseña o e.firma vigente", "Datos del aviso ya presentado"],
            "El titular usa Buscar para recuperar un acuse existente."),
        ["acuses_declaraciones_presentadas"] = new(
            "acuses_declaraciones_presentadas",
            "Reimpresión de acuses de declaraciones presentadas",
            Portal,
            "https://www.sat.gob.mx/cs/Satellite?c=SATAplicacion&childpagename=SatTyR%2FSATAplicacion%2FSAT_LandingFichaAplicacionLayout&cid=1462228877792&pagename=TySWrapper",
            ["RFC y Contraseña o e.firma vigente", "Datos de la declaración ya presentada"],
            "El titular elige la reimpresión y guarda el acuse existente.")
    };

    public static SatDocumentGuide? Find(string? key)
    {
        return key is not null && Guides.TryGetValue(key.Trim(), out var guide) ? guide : null;
    }
}

internal sealed record SatDocumentGuide(
    string Clave,
    string Titulo,
    string Canal,
    string Enlace,
    IReadOnlyList<string> DatosHabituales,
    string Paso,
    string? FuenteOficial = null);
