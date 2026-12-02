# Plan de construcción de Sat.Mcp 1.0

**Revisado** 27 de noviembre de 2026. La [versión completa](releases.md#release-1--versión-completa-de-satmcp) se construye en módulos internos. Consultar la [especificación de producto](../30-design/product-spec.md) para los criterios de cada capacidad.

## Orden del trabajo

| Bloque | Construcción | Dependencias y evidencia exigida |
| --- | --- | --- |
| A · Base local y contratos | Mantener el servidor MCP y la consulta pública. Revisar contratos oficiales, decidir cuenta Windows y canal de firma, resolver acceso por perfil y fijar almacenamiento, auditoría y configuración. | Definición por canal y diseño de custodia. Verificar que un perfil ajeno queda denegado antes de firmar o leer. |
| B · Documentos fiscales | Construir descarga de CFDI y retenciones, lectura y validación, archivo, índice, búsquedas, conciliación y exportación. | Base de perfiles y contratos de cada familia. Reanudar solicitudes, recuperar ZIP e indexar archivos sin duplicarlos. Verificar ambas familias con accesos autorizados. |
| C · Fuentes y trámites | Construir catálogos, registros, indicadores, preparación de archivos, lectura de constancias y guías de trámites. | Fuentes, formatos y catálogos oficiales. Acreditar corte, versión, resultado y canal de presentación que corresponda. Puede avanzar durante A y B. |
| D · Operación fiscal | Construir PAC y certificación, OCSP, reportes financieros, tabaco, volumétricos, juegos y conectores VUCEM y ANAM. | Contratos y accesos por proveedor y rol. Las escrituras conservan confirmación, procedencia y acuse. La obtención de accesos puede avanzar desde A. |
| E · Experiencia MCP y administración | Completar diagnósticos, rotación, sincronización, recursos, prompts y las ocho skills fiscales. | Contratos de las herramientas y cliente objetivo. Comprobar descubrimiento y permisos de herramientas, recursos y flujos de skills. |
| F · Aceptación de la versión | Empaquetar, instalar en limpio, revisar seguridad, verificar restauración y reunir evidencia de todos los módulos. | Resultados de A–E, credenciales autorizadas y evidencia real por integración aplicable. |

## Dependencias abiertas

| Dependencia | Parte condicionada |
| --- | --- |
| Cuenta de servicio Windows, operador, canal local y permisos | Custodia, firma y operaciones que desbloquean la credencial. |
| e.firma y operador autorizados, contratos de descarga SAT | Comprobación real de solicitud, verificación y recuperación de CFDI y retenciones. |
| Volumen, motor de persistencia, retención y respaldo | Seguimiento, archivo fiscal y comprobación de recuperación. |
| PAC y perfiles de certificación, sectoriales y aduaneros | Validación operativa de cada adaptador. La selección de un PAC no otorga facultades de certificador. |

El primer paquete de trabajo reutiliza [las tareas de descarga](../../specs/001-download-cfdi/tasks.md) para confirmar el contrato y cerrar el diseño de custodia. El [registro de avance](../40-delivery/execution-progress.md) conserva el punto de reanudación y las tareas comprobadas.
