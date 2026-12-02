# Documentación de Sat.Mcp

Empieza por el [mapa del proyecto](00-overview/project-map.md). En la raíz, el [README](../README.md) indica qué puede ejecutarse y [AGENTS.md](../AGENTS.md) enruta el trabajo.

| Pregunta | Autoridad y alcance |
| --- | --- |
| ¿Qué necesidades se documentaron y cómo se comprueban? | [Requisitos e historias](10-discovery/requirements.md). Incluye la capacidad comprobada y la cobertura funcional propuesta. |
| ¿Qué trabajo está en alcance y cómo avanza? | [Releases](20-planning/releases.md) lleva los estados del producto. [Plan](20-planning/project-plan.md) ordena hitos y dependencias. |
| ¿Qué está autorizado en esta sesión? | [Política de ejecución](20-planning/execution-policy.md) delimita el trabajo. [Registro de ejecución](40-delivery/execution-progress.md) guarda el avance y la evidencia documental. |
| ¿Dónde vive la arquitectura? | [Architecture Engine](arquitectura/diseno-arquitectonico.md) es la autoridad de las fronteras y las cuatro vistas C4. |
| ¿Qué decisiones requieren seguimiento técnico? | [Diseño de seguridad e identidad](30-design/architecture/security-and-identity.md) y [modelo de datos](30-design/architecture/data-model.md), con su [fuente DBML](30-design/architecture/data-model.dbml). Usan la arquitectura como referencia. |
| ¿Qué abarca la versión y cómo se especifica la descarga? | [Especificación de producto](30-design/product-spec.md). Para descarga CFDI, [spec](../specs/001-download-cfdi/spec.md), [plan técnico](../specs/001-download-cfdi/plan.md), [tareas](../specs/001-download-cfdi/tasks.md) y [análisis](../specs/001-download-cfdi/analyze.md). |
| ¿Qué guía la construcción y la revisión? | [Constitución](../.specify/memory/constitution.md), [estándares C#](90-reference/standards/README.md) y [gobierno del repositorio](50-quality/repository-governance.md). |
| ¿Qué se comprobó en el producto existente? | [Evidencia histórica de la consulta pública](40-delivery/baseline-public-cfdi.md). |
| ¿Cómo se instala el servidor y se ubican los archivos? | [Estructura y operación local](40-delivery/local-operation.md) y [paquetes de skills](../skills/README.md). |
| ¿Dónde están los antecedentes y ejemplos? | [Diseño de capacidades](diseno-mcp.md), [51 ejemplos](ejemplos-mcp-sat.md) y [casos de uso y certificados](casos-de-uso-y-certificados.md). Son material de referencia. |
| ¿Dónde aparece el estado automatizado? | [Estado de releases](99-generated/status.json), generado por `status.py --write`. La consulta pública previa se acredita en la evidencia histórica. |

La planificación asigna cada requisito a una release sin duplicar el diseño. Los estados y
fuentes de evidencia prevalecen sobre los ejemplos. Todo cambio de una decisión arquitectónica
se registra con su impacto en la fuente propietaria.
