---
type: project-map
status: active
authority: navigational
last_verified: 2026-11-27
---

# Mapa del proyecto Sat.Mcp

Un operador fiscal consulta documentos del SAT desde su cliente MCP. La [versión completa](../30-design/product-spec.md) incluye el catálogo de herramientas, skills y recursos.

| Pregunta | Respuesta |
| --- | --- |
| ¿Qué puede usarse hoy? | Consulta de estado de un CFDI mediante `sat_consultar_cfdi`. [Comandos y ejemplo](../../README.md#herramienta-disponible) |
| ¿Cómo se unen el cliente, Sat.Mcp y el SAT? | Las [vistas de Architecture Engine](../arquitectura/diseno-arquitectonico.md#2-vistas-c4) ubican transporte, firmador, perfil y almacenes. |
| ¿Dónde se detalla la descarga de CFDI? | [Descargar CFDI con e.firma](../../specs/001-download-cfdi/spec.md). Su fuente de alcance es [Release 1](../20-planning/releases.md#release-1--versión-completa-de-satmcp). |
| ¿Qué pasos seguirían? | Credencial local y autorización → solicitud, seguimiento y descarga → análisis y conciliación → operaciones fiscales habilitadas. [Plan del proyecto](../20-planning/project-plan.md) |
| ¿Cómo se reanuda esta entrega? | [Política](../20-planning/execution-policy.md) y [registro de ejecución](../40-delivery/execution-progress.md). |

El [catálogo documental](../README.md) enlaza los requisitos, decisiones y evidencias que gobiernan cada vista.
