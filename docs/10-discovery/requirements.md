# Requisitos de Sat.Mcp

**Levantamiento:** 26 de noviembre de 2026. **Estado:** propuesta de adopción para revisión.
La [release](../20-planning/releases.md) manda sobre el corte y el estado del producto. Los
criterios describen comportamientos observables. La [especificación de producto](../30-design/product-spec.md) enlaza la aceptación de la versión con estos requisitos.

## Encuadre

Sat.Mcp permite a operadores fiscales consultar comprobantes del SAT desde un cliente MCP.
La línea base es un servidor C#/.NET 11 con transporte stdio y una consulta pública verificada
con un folio ficticio. La versión completa incorpora el catálogo de integraciones y la gestión de perfiles autorizados en Windows. Los datos fiscales y las credenciales son sensibles.
La interfaz disponible es el cliente MCP. El proyecto puede ofrecer MCP Apps más adelante si
el cliente seleccionado lo admite y se acuerda su alcance. La [arquitectura de Architecture
Engine](../arquitectura/diseno-arquitectonico.md) es la referencia técnica vigente.

## Requisitos

| ID | Necesidad observable | MoSCoW | Release | Origen |
| --- | --- | --- | --- | --- |
| REQ-001 | Consultar el estado de un CFDI con los identificadores del comprobante. | Base comprobada | Previa | [Consulta pública y casos de uso](../casos-de-uso-y-certificados.md) · [evidencia histórica](../40-delivery/baseline-public-cfdi.md) |
| REQ-002 | Dar de alta un perfil fiscal local con e.firma vigente y correspondiente al titular, mediante un operador autorizado. | Must | 1 | [Identidad y alta de e.firma](../casos-de-uso-y-certificados.md#ejemplo-b-alta-local-de-efirma-para-descargar-facturas) · [límites de acceso](../arquitectura/diseno-arquitectonico.md) |
| REQ-003 | Solicitar CFDI emitidos o recibidos por periodo, conservar el folio y conocer el estado tras reabrir la sesión. | Must | 1 | [Descarga masiva y ejemplos](../ejemplos-mcp-sat.md#solicitar-consultar-y-descargar-comprobantes) |
| REQ-004 | Recuperar los ZIP oficiales disponibles y conservar la asociación perfil–solicitud–paquete con evidencia de guardado. | Must | 1 | [Organización de archivos](../ejemplos-mcp-sat.md#organización-de-archivos) |
| REQ-005 | Impedir el uso o lectura cruzada de perfiles y poder revisar las operaciones mediante un registro sin secretos. | Must | 1 | [Arquitectura y custodia](../arquitectura/diseno-arquitectonico.md#3-decisiones-propuestas) · [perfiles](../casos-de-uso-y-certificados.md#2-cómo-reconocer-a-quién-pertenece-un-certificado) |
| REQ-006 | Leer un XML aportado, presentar los datos del emisor, receptor, UUID e importes y clasificar la validación estructural. | Must | 1 | [Verificación documental](../diseno-mcp.md#11-consulta-de-comprobantes-y-validación-local) |
| REQ-007 | Inspeccionar fechas, titular, RFC y serie de un certificado público y contrastar el sello y catálogos aplicables al CFDI. | Must | 1 | [Lectura X.509 y validación](../casos-de-uso-y-certificados.md#2-cómo-reconocer-a-quién-pertenece-un-certificado) |
| REQ-008 | Recuperar por los endpoints habilitados los paquetes de retenciones del perfil fiscal. | Must | 1 | [Flujo CFDI y retenciones](../diseno-mcp.md#12-descarga-masiva-de-cfdi-y-retenciones) |
| REQ-009 | Importar ZIP y XML, detectar duplicados, recuperar por UUID y buscar por periodo, RFC y tipo. | Must | 1 | [Importación y búsqueda](../ejemplos-mcp-sat.md#importar-buscar-conciliar-y-exportar) |
| REQ-010 | Resumir importes por moneda, detectar cambios observados de estado, conciliar por UUID y exportar resultados. | Must | 1 | [Conciliación y exportación](../ejemplos-mcp-sat.md#importar-buscar-conciliar-y-exportar) |
| REQ-011 | Consultar catálogos, listados por RFC, donatarias, PAC, padrones e indicadores con fuente y corte. | Must | 1 | [Datos públicos](../diseno-mcp.md#13-datos-públicos-y-debida-diligencia) |
| REQ-012 | Diagnosticar perfiles y conexiones, vigilar vencimiento, rotar o deshabilitar perfiles y actualizar referencias con auditoría. | Must | 1 | [Gestión de la integración](../diseno-mcp.md#17-gestión-de-la-integración) |
| REQ-013 | Preparar y timbrar CFDI, solicitar cancelación, listar y responder peticiones y consultar relacionados mediante PAC habilitado. | Must | 1 | [Facturación PAC](../diseno-mcp.md#14-facturación-operativa-mediante-pac) |
| REQ-014 | Presentar lotes de CFDI ya timbrados y sincronizar LCO, LRFC o L_CNE mediante un perfil de certificador habilitado. | Must | 1 | [Anexo 29 y acceso reservado](../diseno-mcp.md#14-facturación-operativa-mediante-pac) |
| REQ-015 | Preparar lotes RFC y DIOT, validar contabilidad electrónica, leer documentos aportados y guiar trámites por el portal correspondiente. | Must | 1 | [Asistencia para trámites](../diseno-mcp.md#16-asistencia-para-trámites-de-portal) |
| REQ-016 | Consultar el estado de una e.firma con el acceso OCSP habilitado e indicar la fecha de consulta. | Must | 1 | [Certificados y OCSP](../diseno-mcp.md#15-certificados-y-servicios-sectoriales) |
| REQ-017 | Validar, transmitir y recuperar acuses para FATCA o CRS si el perfil tiene canal habilitado. | Must | 1 | [Reportes financieros](../diseno-mcp.md#15-certificados-y-servicios-sectoriales) |
| REQ-018 | Solicitar y recuperar códigos de seguridad y reportar lotes dentro del canal de tabaco autorizado. | Must | 1 | [Tabaco y marbetes](../casos-de-uso-y-certificados.md#portal-y-operaciones-sectoriales) |
| REQ-019 | Validar reportes de controles volumétricos y de juegos o sorteos y transmitir cuando el canal lo permita. | Must | 1 | [Operaciones sectoriales](../diseno-mcp.md#15-certificados-y-servicios-sectoriales) |
| REQ-020 | Presentar o consultar COVE, pedimentos, documentos, manifiestos y avisos habilitados de VUCEM o ANAM y recuperar referencias. | Must | 1 | [Comercio exterior](../casos-de-uso-y-certificados.md#portal-y-operaciones-sectoriales) |
| REQ-021 | Ofrecer recursos y prompts MCP que hagan descubribles la cobertura, los trámites y las referencias autorizadas. | Must | 1 | [Capacidades MCP](../diseno-mcp.md#3-capacidades-del-protocolo) |

Los requisitos forman parte de la misma versión y la verificación de cada integración depende del acceso que indica su fuente. Las capacidades del cliente como elicitation, Tasks, distribución de Skills y
MCP Apps requieren evaluación de compatibilidad cuando exista una necesidad de usuario
concreta. Los detalles de protocolo viven en el diseño MCP.

## Historias y aceptación funcional

| Historia | Requisito | Resultado que permite comprobarla |
| --- | --- | --- |
| H-001 · Verificar un folio | REQ-001 | Como operador fiscal, quiero conocer el estado de un CFDI. Dado un folio con sus datos, la herramienta devuelve la respuesta estructurada de consulta e informa errores de entrada. |
| H-002 · Registrar el perfil fiscal | REQ-002 | Como administrador, quiero completar el alta para que el perfil autorizado pueda recuperar CFDI. Un certificado vigente y una llave correspondiente permiten el alta. Un RFC ajeno, una llave no coincidente o un certificado no válido impiden completarla. |
| H-003 · Retomar una solicitud | REQ-003 | Como operador fiscal, quiero identificar mis solicitudes por rol y periodo. Una solicitud aceptada devuelve su folio y puede retomarse en otra sesión de ese perfil. Una consulta pendiente o terminal muestra su estado y permite decidir el siguiente paso. |
| H-004 · Recuperar los ZIP del perfil | REQ-004 | Como operador fiscal, quiero conservar los paquetes correspondientes a mi solicitud. El servidor guarda los ZIP disponibles y devuelve referencias con su relación al folio. Las recuperaciones repetidas preservan la trazabilidad. |
| H-005 · Operar dentro del perfil autorizado | REQ-005 | Como responsable fiscal, quiero limitar y rastrear el acceso. Un operador ajeno al perfil no puede iniciar la solicitud, consultar sus folios ni abrir sus archivos. El registro distingue acción y resultado sin material de e.firma ni token. |
| H-006 · Inspeccionar un XML | REQ-006 | La lectura devuelve los campos de un XML aportado y distingue archivos inválidos y comprobantes estructuralmente válidos. |
| H-007 · Entender el certificado y el sello | REQ-007 | La ficha compara titular y serie con el comprobante e informa por separado coincidencia, estructura, firma o confianza según las comprobaciones efectuadas. |
| H-008 · Recuperar retenciones | REQ-008 | Una solicitud autorizada devuelve exclusivamente paquetes de la familia de retenciones del perfil. |
| H-009 · Organizar y encontrar comprobantes | REQ-009 | La importación cuenta nuevos, duplicados e incidencias. El operador encuentra cada comprobante por sus filtros y puede consultar la referencia del original. |
| H-010 · Revisar y exportar diferencias | REQ-010 | Se muestran totales por moneda, cambios con sus fechas y diferencias por UUID. La exportación conserva el UUID completo y la fuente. |
| H-011 · Entender una referencia pública | REQ-011 | El resultado muestra la fuente oficial y la fecha de corte, y distingue categoría publicada de interpretación del operador. |
| H-012 · Mantener la integración local | REQ-012 | El administrador puede conocer vigencia y conexión, gestionar el acceso y revisar qué referencias se actualizaron, con evidencia de cada operación. |
| H-013 · Gestionar facturación con PAC | REQ-013 | Un borrador permite revisar importe y destinatario. Las operaciones autorizadas devuelven acuse y distinguen solicitud recibida de estado final. |
| H-014 · Gestionar un lote del certificador | REQ-014 | El perfil autorizado recupera el acuse del lote o la actualización de listas. Un perfil sin habilitación recibe una denegación. |
| H-015 · Preparar un trámite de portal | REQ-015 | El usuario recibe el insumo o resultado de validación correspondiente y su canal oficial. Los acuses aportados indican su procedencia. |
| H-016 · Consultar el estado de una e.firma | REQ-016 | El operador habilitado ve el estado de OCSP y la fecha de consulta. El dato leído del certificado se presenta por separado. |
| H-017 · Presentar un reporte financiero | REQ-017 | El resultado distingue validación, recepción y aceptación por folio. |
| H-018 · Recuperar códigos y reportar producción | REQ-018 | El operador habilitado recupera folio, disponibilidad, referencia protegida y acuse según la operación. |
| H-019 · Preparar o presentar un reporte sectorial | REQ-019 | Se muestran las incidencias de validación y el acuse únicamente cuando se hizo un envío autorizado. |
| H-020 · Recuperar evidencia de comercio exterior | REQ-020 | La gestión habilitada devuelve número de operación, referencia o acuse y el estado que el prestador reporte. |
| H-021 · Descubrir instrucciones y referencias MCP | REQ-021 | Un cliente compatible obtiene prompts y recursos previstos. El servidor aplica los mismos permisos al leer referencias de un perfil. |

## Límites y pendientes

- El módulo de descarga cubre CFDI emitidos y recibidos por un perfil local, su alta mínima, solicitud,
  seguimiento y descarga de ZIP. Importación, conciliación, retenciones y operaciones de
  escritura fiscal tienen su lugar en las releases futuras.
- La consulta pública usa los campos de verificación del CFDI. La e.firma de cada perfil se
  configura directamente en el equipo y se prueba solo en un entorno autorizado.
- **DUDA(2026-11-26)** Responsable del perfil autorizado de prueba, restricciones de custodia,
  plazo de retención y procedimiento de respaldo. Afectan las partes dependientes de validar
  seguridad e integración real. El plan conserva las acciones que pueden diseñarse sin esos datos.
- **DUDA(2026-11-26)** ¿Qué proveedores y canales estarán habilitados para PAC, OCSP, VUCEM, ANAM
  y sectores? Confirma alcance externo antes de sus releases.
