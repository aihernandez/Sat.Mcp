# Especificación de la versión completa de Sat.Mcp

**Alcance solicitado** 27 de noviembre de 2026.\
**Fuentes** [Requisitos e historias](../10-discovery/requirements.md), [catálogo de herramientas y skills](../diseno-mcp.md) y [arquitectura C4](../arquitectura/diseno-arquitectonico.md).

La construcción y las comprobaciones actualmente autorizadas siguen la [frontera de lectura fiscal](read-only-boundary.md). El catálogo histórico documenta las operaciones con efectos fiscales para distinguirlas de las consultas que sí se habilitan.

## Alcance funcional y aceptación

La versión 1.0 comprende los 21 requisitos de producto, las 51 herramientas del catálogo, las ocho skills fiscales y los recursos y prompts definidos en REQ-021. Los números en la tabla identifican las herramientas en el [índice de llamadas](../ejemplos-mcp-sat.md). Las herramientas con varias operaciones o familias se verifican por modalidad aplicable. El inventario define el alcance de producto y los requisitos de cierre definen la evidencia de la versión.

| Módulo | Requisitos y herramientas | Resultado exigido para cerrar |
| --- | --- | --- |
| Consulta y validación | REQ-001, REQ-006, REQ-007 · 01–03 y 24 | Leer XML y certificados, validar la versión aplicable y consultar el estado ante el SAT. Distinguir fecha, titular y RFC leídos, comprobación del sello y estado fiscal reportado. |
| Perfiles y descarga masiva | REQ-002 a REQ-005, REQ-008 · 05–08 | Alta y custodia local, autorización de emisor o receptor, CFDI y retenciones por modalidades admitidas, seguimiento tras reinicio y recuperación íntegra de ZIP. Verificar aislamiento, auditoría y acceso a los acuses por perfil. [Contrato base de descarga](../../specs/001-download-cfdi/contracts/mcp-tools.md). |
| Archivo y conciliación | REQ-009, REQ-010 · 09–12 | Importar ZIP/XML, evitar duplicados, buscar por UUID y filtros, documentar cambios observados y exportar conciliaciones con fuente y totales por moneda. |
| Datos públicos | REQ-011 · 04 y 13–15 | Obtener catálogos, listados, registros e indicadores desde publicaciones oficiales, con versión, fecha de corte y enlace. |
| Gestión y operación MCP | REQ-012, REQ-021 · 50–51, skills, recursos y prompts | Diagnosticar conexión y vigencia, rotar o deshabilitar credenciales desde el canal administrativo, actualizar referencias, descubrir recursos y usar prompts. Los recursos privados aplican las autorizaciones de las herramientas. Las ocho skills se instalan y ejecutan con el cliente objetivo y los contratos publicados. |
| Facturación | REQ-013, REQ-014 · 16–23 | Preparar, timbrar, cancelar, listar, responder y consultar relaciones con un PAC habilitado. Los envíos de lotes y de sincronización de listas requieren un perfil real de certificador. Las acciones con efectos fiscales quedan vinculadas a su confirmación y acuse. |
| Trámites de portal | REQ-015 · 45–49 | Generar lotes RFC y DIOT, validar archivos, extraer referencias de constancias o acuses y orientar al trámite oficial. Cuando el trámite exige presentación humana, el operador completa la autenticación o el envío en el canal oficial. La aceptación comprueba el archivo o resultado que el MCP prepara y el paso de entrega aplicable. |
| Certificados y reportes financieros | REQ-016, REQ-017 · 25–28 | Consultar OCSP mediante acceso habilitado y validar, transmitir y recuperar acuses FATCA o CRS en el canal institucional que admita cada operación. |
| Tabaco, volumétricos y juegos | REQ-018, REQ-019 · 29–36 | Operar códigos de seguridad con los permisos del sector, validar formatos volumétricos y de juegos y acreditar transmisiones programáticas admitidas. |
| Comercio exterior | REQ-020 · 37–44 | Ejecutar las operaciones previstas de COVE, acuses, digitalización, pedimentos, manifiestos y manifestación de valor en VUCEM, y DODA y aviso de cruce en ANAM, con número de operación o acuse cuando corresponda. |

[Distribución de archivos y casos de uso](../ejemplos-mcp-sat.md#organización-de-archivos). El diseño de persistencia debe fijar recuperación, retención y respaldo antes de cerrar el módulo que los utiliza.

## Criterios de entrega

1. **Operación:** instalar la versión en el entorno Windows objetivo y comprobar el descubrimiento y los contratos MCP, incluidas las acciones administrativas y los permisos por perfil. Entregar instrucciones de instalación, configuración, rotación, diagnóstico, respaldo y restauración.
2. **Integración:** cada fuente o proveedor que se publica como operativo tiene evidencia de su fuente oficial o del resultado aceptado en un entorno real autorizado. Registrar la indisponibilidad y los accesos pendientes en el [seguimiento](../20-planning/releases.md). Los dobles se usan en las pruebas automatizadas del código y sus resultados se registran como tales.
3. **Seguridad:** comprobar separación de perfiles y de secretos, la recuperación segura, la gestión de respuestas inciertas antes de reintentar y la confirmación de las acciones fiscales. La evidencia conserva referencias saneadas sin llave privada, contraseña, token ni comprobantes completos.
4. **Compatibilidad:** usar el catálogo de herramientas, recursos, prompts y skills con el cliente objetivo. Las extensiones negociadas, como MCP Apps, Tasks y distribución de skills por protocolo, conservan la condición de compatibilidad descrita en el [diseño MCP](../diseno-mcp.md#3-capacidades-del-protocolo).
5. **Cierre:** completar los módulos y sus verificaciones en la misma versión. Un acceso externo pendiente impide acreditar el módulo afectado y, por tanto, cerrar el alcance completo. Los restantes módulos pueden construirse en paralelo con la gestión de acceso.
