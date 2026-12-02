# Releases de Sat.Mcp

La [política de ejecución](execution-policy.md) fija la entrega completa. La [especificación de producto](../30-design/product-spec.md) define el catálogo y la aceptación. La [consulta pública ya comprobada](../40-delivery/baseline-public-cfdi.md) cubre REQ-001 y forma parte de la versión.

## Release 1 — Versión completa de Sat.Mcp

- **Estado:** En curso
- **Alcance congelado:** 2026-11-27
- **Aceptación operativa:** Verificar las 51 herramientas, las ocho skills fiscales y los recursos y prompts del alcance, con evidencia por módulo e integración autorizada.
- **Auditoría de seguridad:** Pendiente
- **Notas de la release:** El trabajo se organiza por módulos de una misma versión.

| Feature | Resultado | Spec | Requisitos | Estado | Agregada | Evidencia |
| --- | --- | --- | --- | --- | --- | --- |
| Descargar CFDI con e.firma | El operador autorizado solicita, consulta y recupera los paquetes oficiales de CFDI desde su perfil local. | specs/001-download-cfdi | REQ-002, REQ-003, REQ-004, REQ-005 | En construcción | | [Pruebas locales y validación externa pendiente](../40-delivery/execution-progress.md#construcción-de-la-descarga-y-del-archivo-local) |
| Leer y validar comprobantes | El operador inspecciona XML, certificados públicos y catálogos normativos. | — | REQ-006, REQ-007 | Pendiente | | Lectura XML comprobada. [Evidencia parcial](../40-delivery/execution-progress.md#primera-construcción-del-alcance-de-lectura) |
| Recuperar comprobantes de retenciones | El titular recupera y localiza los paquetes de retenciones de su perfil. | — | REQ-008 | Pendiente | | |
| Buscar y conciliar comprobantes | El operador importa, filtra, compara y exporta resultados vinculados al UUID y a su fuente. | — | REQ-009, REQ-010 | Pendiente | | |
| Consultar referencias públicas | El operador busca en listados, registros e indicadores y distingue su origen y vigencia. | — | REQ-011 | Pendiente | | |
| Gestionar acceso y disponibilidad | El administrador diagnostica perfiles, conexión y vigencia, y actualiza referencias públicas. | — | REQ-012 | Pendiente | | |
| Descubrir recursos y guías MCP | El cliente compatible puede descubrir instrucciones y consultar referencias autorizadas. | — | REQ-021 | Pendiente | | |
| Operar facturación vía PAC | El emisor prepara, timbra, consulta relaciones y gestiona cancelaciones con confirmación y acuses. | — | REQ-013 | Pendiente | | |
| Operar como certificador autorizado | Un perfil habilitado presenta CFDI timbrados y actualiza los listados que su acceso permita. | — | REQ-014 | Pendiente | | |
| Asistir trámites de portal | El operador prepara insumos y archivos, localiza la ficha oficial y lee constancias o acuses aportados. | — | REQ-015 | Pendiente | | Cuatro guías oficiales de recuperación comprobadas. [Evidencia parcial](../40-delivery/execution-progress.md#primera-construcción-del-alcance-de-lectura) |
| Consultar certificados mediante OCSP | El operador habilitado verifica el estado de certificados e.firma por el canal autorizado. | — | REQ-016 | Pendiente | | |
| Operar integraciones sectoriales del SAT | Las instituciones y operadores habilitados validan, presentan o consultan operaciones en sus canales. | — | REQ-017, REQ-018, REQ-019 | Pendiente | | |
| Operar integraciones de comercio exterior | El operador habilitado presenta documentos y consulta estados o referencias en VUCEM o ANAM. | — | REQ-020 | Pendiente | | |

## Controles

| Control | Estado | Evidencia |
| --- | --- | --- |
| secrets-out-of-repo | Pendiente | Revisar el material que se empaquetará y versionará. |
| simulations-identified | Cumplido | Los [ejemplos de referencia](../ejemplos-mcp-sat.md) identifican los datos ficticios. |
| behavior-verified | Pendiente | [Evidencia previa](../40-delivery/baseline-public-cfdi.md) de la consulta pública. Resto del alcance en construcción o pendiente. |
| clean-install-verified | Pendiente | Verificar instalación limpia, configuración y recuperación según la especificación de producto. |
| personal-data-protection | Pendiente | Verificar aislamiento, custodia y retención fiscal antes de la aceptación. |

## Acciones bloqueadas

| Acción | Motivo | Siguiente paso |
| --- | --- | --- |
| Acreditar el acceso autenticado al SAT | Se requiere una e.firma vigente bajo custodia local y un perfil autorizado. | Designar contribuyente y operador para la comprobación real de CFDI y retenciones. |
| Acreditar facturación y operaciones de certificador | Faltan PAC, contratos y permisos del perfil correspondientes. | Seleccionar PAC y gestionar acceso de certificador separado para las operaciones reservadas. |
| Acreditar integraciones sectoriales y aduaneras | Faltan perfiles, permisos y contratos habilitados para cada canal. | Confirmar accesos OCSP, financieros, tabaco y juegos, VUCEM y ANAM según el módulo. |
