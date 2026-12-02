# Casos de uso e identidad de certificados en Sat.Mcp

Guía en texto para recorrer las capacidades del diseño y entender qué identifica cada certificado. Los nombres, RFC, importes y folios de esta guía son ficticios. El catálogo incluye [51 ejemplos individuales de entrada y salida](ejemplos-mcp-sat.md#llamadas-una-por-una). En el servidor actual está implementada la consulta pública `sat_consultar_cfdi`.

## 1. Casos de uso

Las consultas de este catálogo se pueden combinar mediante las skills descritas en el [diseño](diseno-mcp.md). Los accesos indicados corresponden al servicio o al perfil que ejecutaría la operación.

| Ejemplo de petición | Qué haría el MCP y qué mostraría | Acceso |
| --- | --- | --- |
| «Abre este ZIP y dime de qué es la factura» | Lee el XML, extrae emisor, receptor, UUID, fecha, total, moneda, tipo y complementos. Muestra una ficha y una referencia al XML aportado. | Archivo local y permiso para leerlo. |
| «¿Sigue vigente esta factura?» | Envía UUID, RFC de ambas partes, total y el sufijo del sello a `sat_consultar_cfdi`. Muestra el estado que reporta el SAT y la información de cancelación disponible. | Consulta SOAP pública. No requiere e.firma. [Contrato SAT](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175223997&ssbinary=true) |
| «¿El XML está bien formado y a quién pertenece el certificado?» | Valida Anexo 20 y catálogos. Lee el sujeto y serie del certificado público y los compara con el emisor y `NoCertificado`. Muestra incidencias de estructura y coincidencias de identidad. | Archivos locales y catálogos. [Anexo 20](https://wwwmat.sat.gob.mx/consultas/35025/formato-de-factura-electronica-%28anexo-20%29) |
| «¿El sello del XML corresponde a su contenido?» | Una validación criptográfica propuesta generaría la cadena original con el XSLT oficial, verificaría el sello con la clave pública del CSD y reportaría por separado la validación del timbre y de la cadena de confianza. | XML, artefactos oficiales para la versión, certificados y validación de confianza del SAT. [Anexo 20](https://wwwmat.sat.gob.mx/consultas/35025/formato-de-factura-electronica-%28anexo-20%29) · [Anexo 29](https://sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/anexos/Anexo_29_RMF2026-09012026.pdf) |
| «¿Qué significa E48? ¿Qué CFDI corresponde a Pago o Nómina?» | Busca claves y descripciones de catálogos, muestra fuente y vigencia y maneja filtros por tipo de comprobante. | Catálogos oficiales, con fecha de consulta. [Anexo 20](https://wwwmat.sat.gob.mx/consultas/35025/formato-de-factura-electronica-%28anexo-20%29) |
| «Descarga mis facturas recibidas de octubre» | Solicita XML como receptor, devuelve el ID SAT, consulta hasta que corresponda y guarda los ZIP. Muestra cuántos comprobantes y paquetes están disponibles. | Perfil autorizado con e.firma vigente del receptor. [Recuperación SAT](https://wwwmat.sat.gob.mx/consultas/42968/consulta-y-recuperacion-de-comprobantes-%28nuevo%29) |
| «Descarga la nómina que emití en septiembre» | Solicita los CFDI del perfil emisor con filtro de nómina cuando el contrato lo admite. Guarda los resultados y limita la vista a los campos autorizados. | e.firma del emisor y permiso específico del perfil para nómina. [Solicitud SOAP](https://www.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175195160&ssbinary=true) |
| «Quiero la lista de septiembre, con canceladas» | Solicita `Metadata`, indexa el listado y muestra folio, partes, fechas, efecto, total y estado según el contenido recibido. | e.firma del emisor o receptor y permisos del perfil. [Metadatos SAT](https://wwwmat.sat.gob.mx/consultas/42968/consulta-y-recuperacion-de-comprobantes-%28nuevo%29) |
| «Recupera mis comprobantes de retenciones» | Usa la familia `retenciones`, solicita, verifica y guarda el paquete. La vista muestra folio y campos identificados para ese tipo de documento. | e.firma del perfil y endpoints de retenciones. [URLs productivas SAT](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461174995058&ssbinary=true) |
| «Retoma la descarga que pedí ayer» | Ubica la solicitud en el historial del perfil, consulta su estado y enseña los paquetes que siguen disponibles. | ID de solicitud y acceso al perfil que la creó. [Verificación SOAP](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175779527&ssbinary=true) |
| «Importa los XML que ya descargué» | Valida el paquete, revisa duplicados por UUID e indexa. Muestra nuevos, duplicados e incidencias con referencia a los archivos originales. | Almacén local y permiso de importación. |
| «Encuentra la factura de este folio» | `sat_obtener_comprobante`, propuesto, busca por UUID dentro del perfil y devuelve monto, emisor, receptor, fecha y referencia protegida al XML. | Índice y acceso al documento. |
| «Dame las facturas de este proveedor y cuánto suman» | Filtra por RFC y periodo y devuelve una lista paginada con resumen por moneda. Ejemplo: 1 factura por $1,160.00 MXN para el proveedor Servicios Norte Demo. | Índice local. |
| «Dime cuáles faltan en mi contabilidad y genera CSV» | Compara el índice SAT con un archivo contable por UUID. Ejemplo: 1 coincide y 1 falta por $580.00 MXN. Genera el CSV y guarda referencia. | Índice y movimientos aportados. |
| «¿Qué facturas cambiaron a Cancelado desde el cierre pasado?» | `sat_detectar_cambios_estado`, propuesto, compara estados de ambos cortes y muestra UUID, estado anterior, estado nuevo, fuente y hora de consulta. | Estados previos y nueva consulta de estado o metadatos, según el caso. |
| «Busca este proveedor en listas SAT» | Consulta artículos 69, 69-B y 69-B Bis por RFC. Devuelve categoría, publicación y fecha de corte. | Archivos públicos. [Listados SAT](https://www.sat.gob.mx/minisitio/DatosAbiertos/contribuyentes_publicados.html) |
| «¿Está en el directorio de donatarias? ¿Qué PAC aparecen autorizados?» | Busca en el directorio o padrón público seleccionado. Devuelve coincidencia, ejercicio o fecha de corte y fuente. | Directorios públicos. [Donatarias](https://www.sat.gob.mx/minisitio/DonatariasAutorizadas/padron_directorio.html) · [PAC](https://www.sat.gob.mx/portal/public/tramites/lista-de-proveedores-autorizados-de-certificacion-de-cfdi) |
| «Compara la evolución de contribuyentes registrados en dos estados» | Consulta series agregadas, muestra periodo, unidad, valores y fuente de cada serie. | Datos abiertos. [Padrón](https://www.sat.gob.mx/minisitio/DatosAbiertos/padron.html) |
| «Prepara y timbra una factura por el servicio de este mes» | Prepara un borrador con conceptos y totales. Con autorización y confirmación, llama al PAC y muestra UUID, XML timbrado y acuse. | Perfil emisor con PAC y CSD habilitados. [PAC autorizados](https://www.sat.gob.mx/portal/public/tramites/lista-de-proveedores-autorizados-de-certificacion-de-cfdi) |
| «Cancela este CFDI porque lo sustituí» | Verifica folios, prepara motivo `01` y UUID sustituto. Con confirmación, solicita cancelación y muestra el acuse de recepción. El cambio de estado se verifica en una consulta posterior. | Canal de cancelación habilitado. [Proceso SAT](https://www.sat.gob.mx/minisitio/Factura/cancela_procesocancelacion.htm) |
| «Lista las cancelaciones pendientes, rechaza ésta y revisa sus CFDI relacionados» | Lista peticiones del perfil receptor, muestra la elegida para confirmar el rechazo y devuelve acuse. Consulta relaciones de folios con el canal habilitado. | Permisos de receptor y canal PAC según la operación. [Cancelación y relacionados](https://wwwmat.sat.gob.mx/consultas/91447/nuevo-esquema-de-cancelacion) |
| «Envía el lote timbrado y actualiza las listas del certificador» | En un despliegue de PAC, registra recepción de CFDI ya timbrados y sincroniza LCO, LRFC y L_CNE según acceso. Muestra estado y fecha de actualización. | Certificador autorizado. [Anexo 29 vigente](https://www.sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/anexos/SegundaModificacion_Anexo29_DOF-06112026.pdf) |
| «Identifica este .cer y revisa si la e.firma está revocada» | Primero muestra datos X.509 leídos localmente. Luego, si el perfil tiene acceso OCSP autorizado, muestra el estado y la hora de consulta. | `.cer` público para inspección y acceso OCSP del SAT para estado en línea. [Servicio OCSP](https://wwwmat.sat.gob.mx/tramites/03180/como-innovar-en-tu-empresa-con-la-e.firma) |
| «¿Qué falta para habilitar mi perfil?» | Diagnostica credencial, vigencia por fechas, estado de la conexión, permisos y solicitudes activas. El administrador registra, valida, rota o deshabilita desde `satctl`, propuesto. | Gestión local y permisos del administrador. |
| «Actualiza los catálogos y el listado 69-B» | Descarga versiones de fuentes registradas, valida e indexa, y devuelve la fecha de corte y la fecha de sincronización. | Permiso de mantenimiento. [Datos abiertos](https://www.sat.gob.mx/minisitio/DatosAbiertos/index.html) |

### Portal y operaciones sectoriales

| Petición de ejemplo | Resultado | Canal |
| --- | --- | --- |
| «Prepara este lote de RFC para validar» | TXT listo, cantidad de registros y enlace. El operador completa el CAPTCHA y recupera el resultado del padrón. | [Validación RFC SAT](https://www.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175429696&ssbinary=true) |
| «Prepara la DIOT y revisa la balanza» | TXT DIOT a partir de operaciones aportadas e incidencias de formato de la balanza XML. La presentación se inicia en el portal correspondiente. | [DIOT](https://wwwmatnp.sat.gob.mx/declaracion/74295/presenta-tu-declaracion-informativa-de-operaciones-con-terceros-%28diot%29-) · [Anexo 24](https://www.sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/anexos/Anexo_24_RMF2026-13012026.pdf) |
| «Lee la constancia o el acuse que te entregué» | Extrae campos seleccionados, identifica el documento como aportado y muestra el enlace oficial de validación cuando corresponda. | Archivo local y [constancia SAT](https://sat.gob.mx/portal/public/tramites/constancia-de-situacion-fiscal) o [verificación de opinión vía QR](https://wwwmat.sat.gob.mx/consulta/20957/valida-la-autenticidad-de-la-informacion-de-tu-opinion-del-cumplimiento-de-obligaciones-fiscales). |
| «Ayúdame a revisar mi Buzón, presentar una declaración, ver adeudos o seguir una devolución» | Identifica el trámite, detalla insumos y pasos, y ayuda a leer el acuse que entregue el operador. | Portal SAT. [Buzón](https://sat.gob.mx/minisitio/BuzonTributario/servicios_disponibles.html) · [Declaraciones PM](https://sat.gob.mx/portal/public/tramites/declaraciones-pm) · [Devoluciones](https://wwwmat.sat.gob.mx/tramites/24016/solicita-tu-devolucion) |
| «Verifica esta Carta Porte o retención por folio» | Recupera la ficha y guía al operador al verificador correspondiente. | Portal. [Carta Porte](https://wwwmat.sat.gob.mx/aplicacion/76691/verifica-el-complemento-carta-porte) · [Retenciones](https://wwwmat.sat.gob.mx/aplicacion/65987/verifica-el-folio-fiscal-de-las-facturas-electronicas-de-retenciones-e-informacion-de-pagos) |
| «¿Dónde reporto una factura que el proveedor no me entregó?» | Enlaza la ficha de conciliación fiscal y muestra los datos requeridos. | [Conciliación de factura SAT](https://www.sat.gob.mx/minisitio/Factura/conciliacion_factura.htm) |
| «Valida y transmite este reporte FATCA o CRS» | Valida el archivo, transmite cuando el perfil está habilitado y recupera el acuse por folio. | [Canal autorizado de intercambio financiero](https://www.sat.gob.mx/minisitio/IntercambiodeInformacionFinanciera/b/cto_canales_com.html) |
| «Solicita códigos de tabaco y reporta el lote producido» | Registra solicitud, consulta folio y disponibilidad, guarda códigos mediante referencia protegida y transmite la retroalimentación autorizada. | [API sectorial](https://www.sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2025/rmf/anexos/Anexo26_RMFpara2025_DOF-03112025.pdf) |
| «Revisa el marbete o prepara la solicitud de folios» | Guía la verificación pública por QR o folio y enlaza el trámite sectorial para folios de impresión. | [Verificador](https://wwwmat.sat.gob.mx/aplicacion/47297/verificador-de-marbetes) · [Solicitud de folios](https://wwwmat.sat.gob.mx/tramites/77229/solicitud-para-obtener-folios-electronicos-para-la-impresion-digital-de-marbetes) |
| «Valida el reporte mensual de controles volumétricos» | Revisa el XML o JSON y enumera errores antes de que el operador lo presente. | [Portal de reportes SAT](https://wwwmat.sat.gob.mx/tramites/01116/envia-tus-reportes-de-controles-volumetricos) |
| «Envía el reporte de sorteos y conserva el acuse» | Valida el archivo y transmite en el esquema programático que corresponda al operador habilitado. | [Juegos y sorteos, Anexo 17](https://www.sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/anexos/Anexo_17_RMF2026-13012026.pdf) |
| «Transmite un COVE, consulta el pedimento o digitaliza este documento» | Usa el módulo de VUCEM correspondiente y muestra número de operación, acuse de valor, resultado de consulta o e-document según el avance. También cubre manifiestos y manifestación de valor cuando el perfil lo admite. | [Contratos VUCEM](https://www.ventanillaunica.gob.mx/vucem/descargas.html) |
| «Consulta el DODA o el Aviso de Cruce» | Consulta un número de integración o folio y presenta detalle y estado disponibles. | [DODA/PITA](https://anam.gob.mx/wp-content/uploads/2021/09/Boletin2021_10.pdf) · [Aviso de Cruce](https://www.anam.gob.mx/wp-content/uploads/2022/11/manual_de_servicio_web_para_aviso_de_cruce_v2.pdf) |

## 2. Cómo reconocer a quién pertenece un certificado

| Dato | Dónde se lee | Para qué se usa |
| --- | --- | --- |
| Nombre o razón social | `Subject` del X.509. Leer campos estructurados como `CN` (`2.5.4.3`) u `O` (`2.5.4.10`) cuando existan. | Mostrar el nombre al operador autorizado. |
| RFC del titular | En el certificado SAT del ejemplo se lee de `x500UniqueIdentifier` (`2.5.4.45`) según el formato del emisor. | Enlazar al perfil después de comprobar coincidencia. Si el campo tiene datos adicionales, validar el formato y distinguir los identificadores. Si falta el RFC o hay ambigüedad, pedir revisión al operador. |
| Emisor del certificado | `Issuer` y cadena X.509. | Determinar la autoridad contra una cadena de confianza verificable. En el XML, `cfdi:Emisor` es el contribuyente que expidió la factura. |
| Serie | Serie X.509, normalizada al formato SAT que corresponda. | Compararla con `NoCertificado` para el certificado incluido en el XML y registrar la credencial activa del perfil. |
| Fechas y revocación | `NotBefore`, `NotAfter` y, en su caso, el mecanismo de estado habilitado por el SAT. | Mostrar fechas y resultado de revocación como comprobaciones distintas. |

En C# se carga el `.cer` con `X509CertificateLoader`. Para un CFDI, se decodifica primero `Comprobante/@Certificado` desde Base64. Se leen los atributos X.500 por OID y se valida la cadena con los anclajes correspondientes. Los datos leídos del `Subject` se tratan como declarados hasta completar la validación. [Lectura de campos X.500 en .NET](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.x509certificates.x500distinguishedname.enumeraterelativedistinguishednames) · [Validación de cadena X.509](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.x509certificates.x509chain) · [Validaciones de certificados del SAT](https://sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/anexos/Anexo_29_RMF2026-09012026.pdf)

### Ejemplo A. Certificado público que viene en una factura

```text
Documento                CFDI 4.0
Certificado leído        Sello del emisor, incluido en el XML
RFC del titular          PRV***ZZ2
Coincide con Emisor.Rfc  Sí
Coincide con serie XML   Sí
Cadena y sello           Pendientes de validación criptográfica
Estado en el SAT         Pendiente de consulta
```

El certificado permite vincular los datos leídos con el **emisor de la factura**. Para conocer al receptor se lee `Receptor/@Rfc`. La vigencia del CFDI se consulta como operación separada usando el contrato público del SAT. [Consulta pública SAT](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175223997&ssbinary=true)

### Ejemplo B. Alta local de e.firma para descargar facturas

1. El operador inicia el alta del perfil `empresa-demo`, abre el `.cer` y selecciona la `.key` localmente. La contraseña se introduce en el asistente local.
2. El servidor lee e identifica el titular del `.cer`, comprueba el RFC del perfil, la cadena de confianza, las fechas y el tipo aplicable. Verifica que la clave pública derivada de `.key` coincida con la de `.cer`.
3. El administrador vincula la credencial al perfil con permisos explícitos. Cuando alguien llama una herramienta de descarga, el servidor compara la identidad autenticada con los permisos del perfil y toma el RFC solicitante de esa configuración.
4. Con las comprobaciones satisfechas, el firmador usa la llave dentro del almacén local y obtiene el token del SAT. El agente recibe referencias de perfil y resultados mínimos.
   [Vigencia de e.firma](https://wwwmat.sat.gob.mx/tramites/19941/valida-la-vigencia-de-tu-e.firma-%28antes-firma-electronica%29) · [Autenticación y firma de peticiones SAT](https://www.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175195160&ssbinary=true)

| Caso simulado | Mensaje del operador | Efecto |
| --- | --- | --- |
| RFC y par criptográfico coinciden | «Credencial de `DEM***ZZ1` validada para `empresa-demo`». | Guardar la asociación y permitir una prueba de autenticación al administrador. |
| La llave no corresponde al certificado | «El certificado y la llave privada pertenecen a pares distintos». | Rechazar el alta y conservar la configuración anterior. |
| El certificado pertenece a otro RFC | «El RFC del certificado no coincide con el perfil seleccionado». | Rechazar la asociación. |
| El usuario de Codex carece de permiso para el perfil | «Acceso denegado para ese perfil». | Impedir uso de la llave, recuperación de solicitudes y lectura de documentos. |

El servidor mantiene tres datos separados en su configuración: **identidad de la sesión**, **perfil fiscal autorizado** y **credencial del SAT**. Así, dos operadores pueden tener permisos distintos sobre las facturas de un mismo RFC, y un operador que gestiona dos RFC sólo usa el perfil que se le autorizó para esa operación.
