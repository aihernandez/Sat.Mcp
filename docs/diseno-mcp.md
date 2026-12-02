# Diseño de Sat.Mcp

Diseño para aprovechar los servicios SAT, los archivos oficiales y las integraciones de socios documentadas. El servidor `stdio` publica las herramientas descritas en la [evidencia de construcción](40-delivery/execution-progress.md#construcción-de-la-descarga-y-del-archivo-local). La ejecución actual se rige por la [frontera de lectura fiscal](30-design/read-only-boundary.md).

Las [cuatro vistas C4 y los documentos pendientes de diseño](arquitectura/diseno-arquitectonico.md) muestran cómo se organizan estas capacidades y dónde se controla el acceso a la e.firma.

## 1. Herramientas MCP por dominio

### 1.1. Consulta de comprobantes y validación local

- **`sat_consultar_cfdi`**. Consulta un CFDI en el SOAP público del SAT y devuelve el código y estado del comprobante, junto con la información de cancelación disponible. Implementada. [Contrato SAT](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175223997&ssbinary=true)
- **`sat_leer_xml_cfdi`**. Lee un XML aportado por el usuario o recuperado previamente y extrae UUID, RFC, fecha, moneda, total, impuestos y complementos.
- **`sat_validar_estructura_cfdi`**. Valida el XML contra el XSD y catálogos de la versión aplicable. Devuelve las incidencias de estructura; `sat_consultar_cfdi` acredita el estado que reporta el SAT.
- **`sat_buscar_claves_catalogo`**. Busca claves por catálogo, texto y fecha de vigencia. Devuelve fuente oficial y versión. [Catálogos y Anexo 20](https://wwwmat.sat.gob.mx/consultas/35025/formato-de-factura-electronica-%28anexo-20%29)

### 1.2. Descarga masiva de CFDI y retenciones

Las herramientas comparten un parámetro `familia` para seleccionar CFDI o retenciones. El adaptador usa los endpoints y filtros aplicables. El servidor firma y administra el token con la e.firma del perfil autorizado. [Recuperación de comprobantes](https://wwwmat.sat.gob.mx/consultas/42968/consulta-y-recuperacion-de-comprobantes-%28nuevo%29) · [Endpoints SAT](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461174995058&ssbinary=true)

- **`sat_solicitar_descarga`**. Envía los filtros por periodo o folio, rol de emisor o receptor y tipo de entrega disponible. Devuelve el identificador de solicitud y acuse.
- **`sat_consultar_descarga`**. Consulta el avance de una solicitud y devuelve su estado, cantidad y los identificadores de paquetes disponibles.
- **`sat_descargar_paquete`**. Recupera un paquete autorizado, lo guarda en el almacén de documentos y devuelve una referencia y un resumen de los archivos.
- **`sat_listar_solicitudes`**. Recupera identificadores y estados registrados por el MCP para retomar solicitudes de un perfil autorizado.
- **`sat_importar_paquete`**. Lee un paquete descargado por el MCP o aportado por el usuario, valida su contenido e indexa los comprobantes.
- **`sat_buscar_comprobantes`**. Consulta el índice por periodo, RFC, UUID, tipo o estado registrado. Devuelve resultados paginados y la fecha del último dato disponible.
- **`sat_conciliar_comprobantes`**. Cruza comprobantes con registros aportados por el usuario y devuelve coincidencias, faltantes y diferencias por UUID.
- **`sat_exportar_comprobantes`**. Genera un archivo autorizado de resultados como CSV o un reporte por periodo. Devuelve una referencia al archivo.

### 1.3. Datos públicos y debida diligencia

- **`sat_consultar_listados_rfc`**. Busca un RFC en publicaciones de los artículos 69, 69-B y 69-B Bis. Devuelve categoría, fecha de corte y fuente de cada coincidencia. [Listados SAT](https://www.sat.gob.mx/minisitio/DatosAbiertos/contribuyentes_publicados.html)
- **`sat_buscar_registro_publico`**. Busca en directorios de PAC, donatarias y padrones sectoriales publicados. Incluye fecha de corte y referencia oficial. [PAC](https://www.sat.gob.mx/portal/public/tramites/lista-de-proveedores-autorizados-de-certificacion-de-cfdi) · [Donatarias](https://www.sat.gob.mx/minisitio/DonatariasAutorizadas/padron_directorio.html) · [Padrones de comercio exterior](https://www.sat.gob.mx/minisitio/PadronImportadoresExportadores/material_adicional.html)
- **`sat_consultar_indicadores`**. Consulta series agregadas de padrón, recaudación, facturación, devoluciones o auditoría por periodo. [Datos abiertos SAT](https://www.sat.gob.mx/minisitio/DatosAbiertos/index.html)

### 1.4. Facturación operativa mediante PAC

Disponible al configurar un PAC autorizado y habilitar las operaciones para el perfil. Los actos fiscales de escritura requieren autorización del servidor y confirmación de la operación concreta. [PAC autorizados](https://www.sat.gob.mx/portal/public/tramites/lista-de-proveedores-autorizados-de-certificacion-de-cfdi) · [Cancelación](https://www.sat.gob.mx/minisitio/Factura/cancela_procesocancelacion.htm)

- **`sat_preparar_cfdi`**. Genera un borrador y valida datos y catálogos antes de emitir.
- **`sat_timbrar_cfdi`**. Envía el borrador confirmado al PAC y registra UUID, XML timbrado y acuse.
- **`sat_solicitar_cancelacion`**. Envía los folios, motivos y sustitutos que correspondan. Registra el acuse del PAC.
- **`sat_listar_cancelaciones_pendientes`**. Recupera las solicitudes pendientes del receptor desde el canal habilitado.
- **`sat_responder_cancelacion`**. Envía una aceptación o rechazo confirmado y registra el acuse.
- **`sat_consultar_cfdi_relacionados`**. Recupera las relaciones reportadas para un folio mediante el contrato habilitado.
- **`sat_pac_enviar_cfdi_timbrados`**, **`sat_pac_sincronizar_listas`**. Recepción y sincronización de LCO, LRFC y L_CNE exclusivamente para un despliegue que opere como certificador autorizado. [Anexo 29](https://www.sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/anexos/SegundaModificacion_Anexo29_DOF-06112026.pdf)

### 1.5. Certificados y servicios sectoriales

- **`sat_inspeccionar_certificado`** y **`sat_consultar_estado_efirma`**. La primera lee datos y vigencia de un certificado público aportado. La segunda consulta su estado en OCSP para una integración autorizada. [Acceso OCSP](https://wwwmat.sat.gob.mx/tramites/03180/como-innovar-en-tu-empresa-con-la-e.firma)
- **`sat_finanzas_validar_reporte`**, **`sat_finanzas_transmitir_reporte`** y **`sat_finanzas_consultar_acuse`**. Validan y transmiten archivos FATCA o CRS y recuperan el acuse cuando lo admite el canal institucional habilitado. [Canales SAT](https://www.sat.gob.mx/minisitio/IntercambiodeInformacionFinanciera/b/cto_canales_com.html)
- **`sat_tabaco_solicitar_codigos`**, **`sat_tabaco_consultar_solicitud`**, **`sat_tabaco_descargar_codigos`**, **`sat_tabaco_consultar_disponibilidad`** y **`sat_tabaco_reportar_produccion`**. Operan los códigos de seguridad mediante la API sectorial y con autorización. [Contrato REST del SAT](https://www.sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2025/rmf/anexos/Anexo26_RMFpara2025_DOF-03112025.pdf)
- **`sat_hidrocarburos_validar_reporte`**. Comprueba los formatos XML o JSON de controles volumétricos y prepara el archivo para presentar en portal. [SAT](https://www.sat.gob.mx/minisitio/ControlesVolumetricos/contribuyentes_obligados.html)
- **`sat_juegos_validar_reporte`** y **`sat_juegos_transmitir_reporte`**. Preparan y transmiten datos de apuestas, caja o efectivo cuando el esquema del operador contempla transmisión programática. [Anexo 17](https://sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/anexos/Anexo_17_RMF2026-13012026.pdf)
- **`vucem_transmitir_cove`**, **`vucem_consultar_acuse`**, **`vucem_digitalizar_documento`**, **`vucem_consultar_pedimento`**, **`vucem_transmitir_manifiesto`** y **`vucem_presentar_manifestacion_valor`**. Preparan o ejecutan operaciones por módulo y perfil habilitado en VUCEM. [Contratos VUCEM](https://www.ventanillaunica.gob.mx/vucem/descargas.html)
- **`anam_gestionar_doda`** y **`anam_gestionar_aviso_cruce`**. Gestionan un número de integración o aviso de cruce conforme a las operaciones y permisos de ANAM. [DODA/PITA](https://anam.gob.mx/wp-content/uploads/2021/09/Boletin2021_10.pdf) · [Aviso de Cruce](https://anam.gob.mx/wp-content/uploads/2022/07/Manual-de-servicio-web-para-Aviso-de-Cruce.pdf)

### 1.6. Asistencia para trámites de portal

- **`sat_preparar_validacion_rfc`**. Genera el archivo de validación por lote. Una skill guía al operador al portal y explica cómo interpretar el resultado. [Validación SAT](https://wwwmat.sat.gob.mx/aplicacion/79615/valida-en-linea-rfc%C2%B4s-uno-a-uno-o-de-manera-masiva-hasta-5-mil-registros)
- **`sat_preparar_diot`** y **`sat_validar_contabilidad_electronica`**. Generan o validan archivos para su entrega en el canal oficial. [DIOT](https://wwwmatnp.sat.gob.mx/declaracion/74295/presenta-tu-declaracion-informativa-de-operaciones-con-terceros-%28diot%29-) · [Contabilidad](https://wwwmatnp.sat.gob.mx/aplicacion/42150/envia-tu-contabilidad-electronica)
- **`sat_leer_acuse_o_constancia`**. Extrae campos y referencias del documento entregado por el usuario. La procedencia y el estado verificado se registran por separado.
- **`sat_encontrar_tramite`**. Devuelve ficha oficial, requisitos y enlace para retenciones o Carta Porte puntual, marbetes, constancia, opinión 32-D, Buzón, declaraciones, adeudos, devolución, CertiSAT o trámites especializados. Para una tarea que sólo necesita instrucciones, basta el recurso `sat://tramites/{clave}`. [Servicios del Buzón](https://sat.gob.mx/minisitio/BuzonTributario/servicios_disponibles.html) · [Declaraciones](https://sat.gob.mx/portal/public/tramites/declaraciones-pm)

### 1.7. Gestión de la integración

- **`sat_diagnosticar_integracion`**. Indica qué servicios están habilitados para el perfil, el estado de la última conexión conocida y si la credencial está configurada y vigente. Devuelve estados y referencias de diagnóstico aptos para el operador.
- **`sat_sincronizar_datos_publicos`**. Actualiza catálogos y listados desde fuentes registradas. Valida los archivos antes de activar la versión nueva y registra la fecha de corte. Requiere permiso de administración.

## 2. Skills

### 2.1. Skills fiscales que crearíamos

| Skill | Responsabilidad |
| --- | --- |
| `sat-verificar-comprobantes` | Pedir los datos mínimos o extraerlos de un XML, validar estructura, consultar al SAT e interpretar el acuse. |
| `sat-recuperar-comprobantes` | Elegir familia, perfil, periodo y formato. Solicitar, retomar por ID y descargar cuando el SAT termine. |
| `sat-conciliar-y-reportar` | Importar, cruzar por UUID, revisar diferencias, explicar el corte y producir un reporte. |
| `sat-revisar-rfc-y-proveedores` | Combinar directorios, listados, vigencia y fecha de corte. Explicar qué significa cada coincidencia. |
| `sat-operar-facturacion` | Guiar borrador, timbrado, cancelación y respuesta por PAC. Presentar al usuario los datos concretos que requieren confirmación. |
| `sat-asistir-tramites` | Preparar insumos, enlazar al trámite y guiar al operador en las acciones que requieren portal, autenticación o CAPTCHA. |
| `sat-operar-integraciones-sectoriales` | Seleccionar el adaptador sectorial habilitado y usar el procedimiento aplicable. Mantener referencias independientes por sector. |
| `sat-administrar-integracion` | Revisar vigencia de certificados, disponibilidad, solicitudes pendientes, errores recuperables y vigencia de catálogos. Usa perfiles configurados y recursos de diagnóstico. |

Las skills se empaquetan como `SKILL.md` con referencias y ejemplos. En Codex se puede declarar la dependencia del servidor en `agents/openai.yaml`. [Skills en Codex](https://learn.chatgpt.com/docs/build-skills)

### 2.2. Skills de construcción y gestión del proyecto

| Skills disponibles | Responsabilidad |
| --- | --- |
| `mcp-builder`, `agent-skills:api-and-interface-design` y `sdlc-agent:coding-standards` | Definir el catálogo de tools, los contratos de entrada y salida y la implementación C#. |
| `agent-skills:security-and-hardening` y `agent-skills:observability-and-instrumentation` | Revisar custodia y uso de certificados, autorizaciones, trazabilidad, fallos y métricas del servicio. |
| `project-delivery` y `sdlc-agent:release-tracking` | Organizar entregas por capacidad, registrar bloqueos de acceso externo y cerrar historias con evidencia verificable. |
| `dotnet-test:run-tests` | Seleccionar la ejecución .NET que corresponda al cambio. La evidencia de una simulación y la de una llamada real al proveedor se registran por separado. |

## 3. Capacidades del protocolo

| Componente | Aplicación para Sat.Mcp |
| --- | --- |
| **Resources y resource templates** | `sat://catalogos/{catalogo}/{version}`, `sat://tramites/{clave}`, `sat://descargas/{id}/acuse` y `sat://cobertura`. Sirven para leer referencias, acuses y estado de cobertura. El acceso a recursos privados usa el mismo perfil y permisos que las tools. |
| **Prompts MCP** | Plantillas invocables como `verificar_factura`, `conciliar_periodo` y `revisar_cancelacion`. Piden los argumentos necesarios e inician la conversación. Las skills llevan el procedimiento completo. |
| **Instrucciones del servidor y salida estructurada** | Comunican convenciones comunes y devuelven esquemas JSON para estados, identificadores, errores y referencias. Los recursos enlazados permiten consultar resultados grandes bajo demanda. |
| **Elicitation** | Pide datos no sensibles durante la interacción, por ejemplo, aclarar el periodo o el rol de emisor o receptor. Depende del cliente que negocia la capacidad. La e.firma se configura en el servidor. |
| **Progress y suscripciones** | Muestran avance de una descarga o importación en curso y pueden avisar de cambios en recursos si el cliente los admite. El identificador de descarga permite reanudar desde otro proceso. |
| **Tasks** | Extensión opcional para seguir importaciones o exportaciones asíncronas. El ID del SAT sigue siendo la referencia de una solicitud SAT. El SDK C# ofrece un paquete específico y el cliente debe negociar la extensión. |
| **MCP Apps** | Vista interactiva de conciliación, descargas y revisión de lotes dentro de un cliente compatible. Las herramientas siguen entregando resultados estructurados. |
| **Extensión MCP Skills** | Puede distribuir skills desde el servidor a clientes compatibles mediante el protocolo. SEP-2640. El SDK de C# incorporó soporte experimental en 2.4.0 mediante `ModelContextProtocol.Extensions.Skills`. El prototipo usa 2.1.0; la distribución requiere actualizar y verificar la compatibilidad del cliente. |

[Especificación MCP](https://modelcontextprotocol.io/specification/2026-07-28) · [Tasks en C#](https://github.com/modelcontextprotocol/csharp-sdk/blob/main/docs/concepts/tasks/tasks.md) · [MCP Apps](https://github.com/modelcontextprotocol/ext-apps) · [Extensión Skills](https://modelcontextprotocol.io/seps/2640-skills-extension) · [SDK C# 2.4.0](https://github.com/modelcontextprotocol/csharp-sdk/releases/tag/v2.4.0)

## 4. Componentes del servicio y orden de integración

1. **Servidor MCP**. Mantener el arranque local por `stdio`. Registrar herramientas y recursos según las integraciones habilitadas. Para un despliegue compartido, usar Streamable HTTP y agregar identidad y autorización por perfil.
2. **Adaptadores por proveedor**. Aislar el SOAP público, la descarga masiva autenticada, el PAC, la sincronización de datos públicos y los contratos sectoriales. Cada adaptador traduce códigos y resultados del proveedor al contrato del MCP.
3. **Perfiles y credenciales**. Vincular cada identidad a los RFC y operaciones permitidos. El servicio de firma obtiene las llaves y tokens del almacén configurado. Las capacidades de lectura, escritura y administración se verifican en el servidor.
4. **Operaciones y documentos**. Guardar IDs de solicitud, acuses y estados para reanudar. Guardar archivos con acceso por perfil. Las escrituras externas registran la intención y el acuse; un resultado incierto se concilia antes de reintentar.
5. **Versiones y diagnóstico**. Mantener fecha de corte, versión de catálogos y contratos, estado de integraciones y correlación de operaciones. Exponer diagnósticos aptos para el operador y mantener secretos y datos fiscales fuera de la telemetría.

**Orden propuesto.** Completar verificación desde XML y catálogos. Incorporar la descarga autenticada de CFDI y retenciones con reanudación. Añadir búsqueda pública, conciliación y exportación. Activar PAC y módulos sectoriales al disponer del acceso correspondiente. Recursos, prompts y skills acompañan a cada entrega; Tasks y MCP Apps se incorporan cuando el cliente elegido los admita.
