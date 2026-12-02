# Sat.Mcp en pantalla

Simulación en texto con **51 llamadas individuales**, agrupadas por skill. Cada ejemplo muestra la entrada del MCP, la salida estructurada y el texto que leería el usuario. Nombres, RFC, UUID, folios, importes y resultados son ficticios. `sat_consultar_cfdi` usa la interfaz implementada. Los demás ejemplos muestran contratos propuestos.

Los resultados marcan su procedencia. `sat` contiene los campos del contrato oficial que interesa conservar. `estadoLocal`, referencias `sat://` y mensajes de pantalla son del MCP. Para PAC, VUCEM, ANAM y servicios sectoriales, los ejemplos usan salidas normalizadas y los adaptadores traducirían el contrato habilitado. Estas simulaciones no ejecutan altas, envíos ni descargas.

## Caso principal

> «Descarga mis facturas recibidas de octubre de 2026 y dime cuáles faltan en contabilidad».

`empresa-demo` es el perfil autorizado de Comercial Demo. El XML conserva el nombre del proveedor y el folio fiscal completo. La pantalla puede abreviar el UUID, y el reporte exportado incluye el folio completo.

| Fecha de emisión | Proveedor y RFC de ejemplo | Total MXN | Resultado del cruce |
| --- | --- | ---: | --- |
| 08 oct 2026 | Servicios Norte Demo · `PRV260101ZZ2` | $1,160.00 | Registrada |
| 20 oct 2026 | Insumos Demo · `INS260101ZZ3` | $580.00 | Falta en contabilidad |
| | **Total de los dos CFDI** | **$1,740.00** | **$580.00 por revisar** |

El recorrido del caso llama las herramientas **05 → 06 → 07 → 09 → 10 → 11 → 12**. La **08** permite volver al historial cuando ya hay una solicitud y se necesita reanudar. Las herramientas **01 a 04** también se pueden usar por separado al recibir un XML.

## Organización de archivos

**Propuesta.** Usar el perfil como primer nivel. Dentro del perfil, guardar comprobantes por **familia → emitidos o recibidos → año y mes de emisión**. Guardar los ZIP originales por **fecha de descarga → ID de solicitud**. Buscar por RFC de la contraparte y UUID en el índice.

| Criterio | Para qué sirve | Decisión |
| --- | --- | --- |
| Fecha de emisión, con año y mes | Localizar los CFDI del cierre mensual y conciliar un periodo. | Ruta principal de los XML. Se toma de `Fecha` del documento. |
| Fecha de descarga, con año, mes y día | Rastrear cuándo llegó cada ZIP y su solicitud. | Ruta de los ZIP, acuses de descarga y manifiesto. |
| RFC del proveedor o cliente | Consultar todas las operaciones con una contraparte, incluso en varios meses. | Filtro del índice y vista por proveedor. Mantiene un XML canónico por documento y perfil. |
| UUID del timbre | Abrir el comprobante exacto y detectar reimportaciones. | Nombre del XML, con familia y perfil como contexto. |
| Periodo del reporte | Recuperar las exportaciones de un cierre y conservar su versión. | Carpeta del reporte. El nombre lleva la fecha de generación. |

Ejemplo de árbol. La ejecución de octubre se descarga el **26 de noviembre**. El ZIP queda en noviembre y sus XML aparecen en octubre por la fecha de emisión.

```text
DatosSAT/
└── empresa-demo/
    ├── descargas/
    │   └── 2026/
    │       └── 11/
    │           └── 26/
    │               └── b40af403-b1af-48e9-b8b1-13e84c0a98fe/
    │                   ├── b40af403-b1af-48e9-b8b1-13e84c0a98fe_01.zip
    │                   ├── verificacion.json
    │                   └── manifiesto.json
    ├── cfdi/
    │   ├── recibidos/
    │   │   └── 2026/
    │   │       └── 10/
    │   │           ├── 28725b2b-220b-4e0a-8d17-1902fb9521a6.xml
    │   │           └── a73ab7e5-1453-47be-89b6-15f810507a2b.xml
    │   └── emitidos/
    │       └── 2026/
    │           └── 11/
    │               └── 1fd58e6c-aecb-42ee-836d-437bab6dc798.xml
    ├── retenciones/
    │   └── recibidos/
    │       └── 2026/
    │           └── 10/
    │               └── 278aab22-b304-4d0f-8a33-6f55532aa841.xml
    ├── insumos/
    │   └── contabilidad/
    │       └── 2026/
    │           └── 10/
    │               └── movimientos.csv
    └── reportes/
        └── cfdi/
            └── recibidos/
                └── 2026/
                    └── 10/
                        └── conciliacion_2026-11-26.csv
```

Los XML emitidos y de retenciones ilustran carpetas de otras operaciones. El ZIP de la pantalla contiene únicamente los dos CFDI de octubre. Para retenciones se conserva además el periodo declarado en el XML como campo consultable. El manifiesto enlaza solicitud, paquete, hora de descarga, huella del ZIP y UUID importados. El índice identifica duplicados por perfil, familia y UUID. Si un UUID llega con contenido diferente, conserva la incidencia para revisión.

Para una descarga de `Metadata`, se conserva el TXT original dentro de su propio ZIP y se indexan sus campos. La consulta del SAT describe el archivo de metadatos delimitado por `~` y documenta folio, emisor, receptor, fechas, total, efecto y estado del comprobante. El CSV de conciliación se genera localmente. [Descarga y metadatos SAT](https://wwwmat.sat.gob.mx/consultas/42968/consulta-y-recuperacion-de-comprobantes-%28nuevo%29)

El cliente ve referencias `sat://archivos/...`. El servidor resuelve cada referencia con los permisos del perfil. La custodia de e.firma, CSD, contraseñas y tokens pertenece al almacén de credenciales, fuera del árbol de documentos. Para una consulta por proveedor, la interfaz puede mostrar la siguiente vista en texto a partir del índice.

```text
Facturas recibidas / 2026 / 10 / por proveedor
├── PRV260101ZZ2 · Servicios Norte Demo
│   └── 08 oct · $1,160.00 MXN · 28725b2b… · Registrada
└── INS260101ZZ3 · Insumos Demo
    └── 20 oct · $580.00 MXN · a73ab7e5… · Falta en contabilidad
```

## Llamadas una por una

### Verificar comprobantes y consultar catálogos

**Skill:** `sat-verificar-comprobantes`. [Contrato SOAP de consulta](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175223997&ssbinary=true) · [Anexo 20 y catálogos](https://wwwmat.sat.gob.mx/consultas/35025/formato-de-factura-electronica-%28anexo-20%29) · [Clave E48 en documentación SAT](https://www.sat.gob.mx/gobmx/Paginas/SAT_07_009.html)

#### 01. `sat_leer_xml_cfdi`

**Entrada MCP**

```json
{"archivo":"sat://archivos/xml-001"}
```

**Salida de ejemplo**

```json
{
  "version": "4.0",
  "uuid": "28725b2b-220b-4e0a-8d17-1902fb9521a6",
  "rfcEmisor": "PRV260101ZZ2",
  "fechaEmision": "2026-10-08T09:30:00",
  "subtotal": "1000.00",
  "iva": "160.00",
  "total": "1160.00",
  "moneda": "MXN",
  "rfcReceptor": "DEM260101ZZ1",
  "tipoComprobante": "I",
  "impuestoTrasladado": "002",
  "objetoImp": "02",
  "metodoPago": "PUE",
  "formaPago": "03",
  "ultimosOchoDelSello": "QWJjZA=="
}
```

**En pantalla.** Factura de Servicios Norte Demo, emitida el 8 de octubre. Subtotal $1,000.00, IVA $160.00 y total $1,160.00 MXN.

#### 02. `sat_validar_estructura_cfdi`

**Entrada MCP**

```json
{"archivo":"sat://archivos/xml-001"}
```

**Salida de ejemplo**

```json
{
  "version": "4.0",
  "validoXsd": true,
  "clavesRevisadas": [
    "c_Moneda:MXN",
    "c_TipoDeComprobante:I",
    "c_Impuesto:002"
  ],
  "incidencias": []
}
```

**En pantalla.** La estructura XML pasa la validación local. La vigencia se obtiene con la consulta siguiente.

#### 03. `sat_consultar_cfdi`

**Entrada MCP**

```json
{
  "uuid": "28725b2b-220b-4e0a-8d17-1902fb9521a6",
  "rfcEmisor": "PRV260101ZZ2",
  "rfcReceptor": "DEM260101ZZ1",
  "total": "1160.00",
  "ultimosOchoDelSello": "QWJjZA=="
}
```

**Salida de ejemplo**

```json
{
  "codigoEstatus": "S - Comprobante obtenido satisfactoriamente.",
  "estado": "Vigente",
  "esCancelable": "Cancelable sin aceptación",
  "estatusCancelacion": "",
  "validacionEFOS": "200"
}
```

**En pantalla.** Estado que mostraría el acuse simulado: Vigente. El campo de cancelabilidad describe una condición, no una cancelación realizada.

La prueba previa del programa, usando otro UUID ficticio y los RFC genéricos del ejemplo del README, devolvió `N - 602` y `No Encontrado`. Aquí se simula el caso positivo con la misma forma de respuesta.

#### 04. `sat_buscar_claves_catalogo`

**Entrada MCP**

```json
{"catalogo":"c_ClaveUnidad","clave":"E48","vigenteAl":"2026-10-08"}
```

**Salida de ejemplo**

```json
{
  "coincidencias": [
    {
      "clave": "E48",
      "descripcion": "Unidad de servicio"
    }
  ],
  "vigenteAl": "2026-10-08",
  "fuente": "SAT · Anexo 20"
}
```

**En pantalla.** E48 · Unidad de servicio.

### Solicitar, consultar y descargar comprobantes

**Skill:** `sat-recuperar-comprobantes`. [Recuperación de comprobantes](https://wwwmat.sat.gob.mx/consultas/42968/consulta-y-recuperacion-de-comprobantes-%28nuevo%29) · [Solicitud y autenticación](https://www.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175195160&ssbinary=true) · [Verificación SOAP](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175779527&ssbinary=true) · [Endpoints de CFDI y retenciones](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461174995058&ssbinary=true)

#### 05. `sat_solicitar_descarga`

**Entrada MCP**

```json
{
  "perfil": "empresa-demo",
  "familia": "cfdi",
  "rol": "receptor",
  "fechaInicial": "2026-10-01",
  "fechaFinal": "2026-10-31",
  "tipoEntrega": "CFDI"
}
```

**Salida de ejemplo**

```json
{
  "idSolicitud": "b40af403-b1af-48e9-b8b1-13e84c0a98fe",
  "sat": {
    "CodEstatus": "5000"
  },
  "estadoLocal": "solicitada"
}
```

**En pantalla.** El SAT aceptó la solicitud simulada de XML recibidos de octubre. Guarda el ID para continuar.

`CFDI` solicita XML en esta llamada. Se puede volver a solicitar con `tipoEntrega: "Metadata"` para un listado. Para usar retenciones, la skill cambia `familia` a `retenciones` y usa sus endpoints. La autenticación se realiza en el servidor con la e.firma del perfil.

#### 06. `sat_consultar_descarga`

**Entrada MCP**

```json
{
  "perfil": "empresa-demo",
  "familia": "cfdi",
  "idSolicitud": "b40af403-b1af-48e9-b8b1-13e84c0a98fe"
}
```

**Salida de ejemplo**

```json
{
  "idSolicitud": "b40af403-b1af-48e9-b8b1-13e84c0a98fe",
  "sat": {
    "CodEstatus": "5000",
    "EstadoSolicitud": 3,
    "CodigoEstadoSolicitud": "5000",
    "NumeroCFDIs": 2,
    "IdsPaquetes": [
      "b40af403-b1af-48e9-b8b1-13e84c0a98fe_01"
    ]
  },
  "estado": "Terminada"
}
```

**En pantalla.** Solicitud terminada. Dos comprobantes y un paquete listo.

Si el SAT devuelve `EstadoSolicitud: 2`, la pantalla muestra «En proceso» y conserva el ID. `EstadoSolicitud: 3` significa «Terminada». `IdsPaquetes` se toma del resultado cuando corresponde. Un `CodEstatus` exitoso describe la petición de consulta y el campo `EstadoSolicitud` describe el avance de la descarga.

#### 07. `sat_descargar_paquete`

**Entrada MCP**

```json
{
  "perfil": "empresa-demo",
  "familia": "cfdi",
  "idSolicitud": "b40af403-b1af-48e9-b8b1-13e84c0a98fe",
  "idPaquete": "b40af403-b1af-48e9-b8b1-13e84c0a98fe_01"
}
```

**Salida de ejemplo**

```json
{
  "paquete": "sat://archivos/zip-001",
  "rutaRelativa": "empresa-demo/descargas/2026/11/26/b40af403-b1af-48e9-b8b1-13e84c0a98fe/b40af403-b1af-48e9-b8b1-13e84c0a98fe_01.zip",
  "formato": "ZIP",
  "entradasXml": 2,
  "estadoLocal": "guardado"
}
```

**En pantalla.** Paquete guardado. Contiene dos XML. Los XML quedan disponibles para importar.

#### 08. `sat_listar_solicitudes`

**Entrada MCP**

```json
{"perfil":"empresa-demo","periodoConsultado":"2026-10"}
```

**Salida de ejemplo**

```json
{
  "solicitudes": [
    {
      "idSolicitud": "b40af403-b1af-48e9-b8b1-13e84c0a98fe",
      "familia": "cfdi",
      "rol": "receptor",
      "estado": "Paquete descargado",
      "paquetesGuardados": 1,
      "actualizadoEn": "2026-11-26T10:20:00-06:00"
    }
  ]
}
```

**En pantalla.** Una solicitud de octubre en el historial del MCP. Se puede reanudar o abrir su paquete.

### Importar, buscar, conciliar y exportar

**Skill:** `sat-conciliar-y-reportar`. [Campos de comprobantes y metadatos del SAT](https://wwwmat.sat.gob.mx/consultas/42968/consulta-y-recuperacion-de-comprobantes-%28nuevo%29)

#### 09. `sat_importar_paquete`

**Entrada MCP**

```json
{"perfil":"empresa-demo","paquete":"sat://archivos/zip-001"}
```

**Salida de ejemplo**

```json
{
  "importacion": "imp-001",
  "insertados": 2,
  "duplicados": 0,
  "incidencias": 0,
  "xml": [
    {
      "uuid": "28725b2b-220b-4e0a-8d17-1902fb9521a6",
      "archivo": "sat://archivos/xml-001"
    },
    {
      "uuid": "a73ab7e5-1453-47be-89b6-15f810507a2b",
      "archivo": "sat://archivos/xml-002"
    }
  ]
}
```

**En pantalla.** Se indexaron dos facturas de octubre. Cada XML conservó su UUID y el vínculo con su ZIP original.

#### 10. `sat_buscar_comprobantes`

**Entrada MCP**

```json
{
  "perfil": "empresa-demo",
  "familia": "cfdi",
  "rol": "receptor",
  "periodo": "2026-10",
  "limite": 20
}
```

**Salida de ejemplo**

```json
{
  "registros": [
    {
      "uuid": "28725b2b-220b-4e0a-8d17-1902fb9521a6",
      "rfcEmisor": "PRV260101ZZ2",
      "fechaEmision": "2026-10-08T09:30:00",
      "total": "1160.00",
      "moneda": "MXN"
    },
    {
      "uuid": "a73ab7e5-1453-47be-89b6-15f810507a2b",
      "rfcEmisor": "INS260101ZZ3",
      "fechaEmision": "2026-10-20T14:15:00",
      "total": "580.00",
      "moneda": "MXN"
    }
  ],
  "siguienteCursor": null,
  "fuente": "indice_local",
  "corte": "2026-11-26T10:30:00-06:00"
}
```

**En pantalla.** Encontré dos facturas recibidas, por $1,740.00 MXN en total.

#### 11. `sat_conciliar_comprobantes`

**Entrada MCP**

```json
{
  "perfil": "empresa-demo",
  "periodo": "2026-10",
  "fuenteContable": "sat://archivos/conta-001",
  "criterio": "uuid"
}
```

**Salida de ejemplo**

```json
{
  "conciliacion": "conc-001",
  "coincidencias": 1,
  "soloEnSat": 1,
  "soloEnContabilidad": 0,
  "diferenciasDeImporte": 0,
  "totalCfdi": "1740.00",
  "totalContabilidad": "1160.00",
  "moneda": "MXN",
  "pendientes": [
    {
      "uuid": "a73ab7e5-1453-47be-89b6-15f810507a2b",
      "total": "580.00",
      "motivo": "sin_registro_contable"
    }
  ]
}
```

**En pantalla.** Hay una factura que coincide y una pendiente de registrar por $580.00 MXN. La conciliación es un cruce local de archivos.

#### 12. `sat_exportar_comprobantes`

**Entrada MCP**

```json
{"perfil":"empresa-demo","resultadoId":"conc-001","formato":"csv"}
```

**Salida de ejemplo**

```json
{
  "archivo": "sat://archivos/reporte-001",
  "rutaRelativa": "empresa-demo/reportes/cfdi/recibidos/2026/10/conciliacion_2026-11-26.csv",
  "filas": 2,
  "formato": "CSV UTF-8",
  "esquema": [
    "uuid",
    "rfcEmisor",
    "total",
    "moneda",
    "resultadoConciliacion"
  ]
}
```

**En pantalla.** CSV listo con dos filas. Puedes descargarlo desde el vínculo del cliente.

Contenido del CSV local de ejemplo.

```csv
uuid,rfcEmisor,total,moneda,resultadoConciliacion
28725b2b-220b-4e0a-8d17-1902fb9521a6,PRV260101ZZ2,1160.00,MXN,coincide
a73ab7e5-1453-47be-89b6-15f810507a2b,INS260101ZZ3,580.00,MXN,falta_en_contabilidad
```

### Consultar listados, registros e indicadores públicos

**Skill:** `sat-revisar-rfc-y-proveedores`. [Listados 69, 69-B y 69-B Bis](https://www.sat.gob.mx/minisitio/DatosAbiertos/contribuyentes_publicados.html) · [Donatarias SAT](https://www.sat.gob.mx/minisitio/DonatariasAutorizadas/padron_directorio.html) · [Padrón agregado](https://www.sat.gob.mx/minisitio/DatosAbiertos/padron.html)

#### 13. `sat_consultar_listados_rfc`

**Entrada MCP**

```json
{"rfc":"FIC260101ZZ5","articulos":["69-B"],"incluirHistorico":true}
```

**Salida de ejemplo**

```json
{
  "corteFuente": "2026-10-31",
  "coincidencias": [
    {
      "articulo": "69-B",
      "situacion": "Presunto",
      "fechaPublicacion": "2026-10-12",
      "fuente": "SAT · Listado completo"
    }
  ]
}
```

**En pantalla.** RFC ficticio con una publicación de ejemplo en categoría Presunto. La categoría se muestra tal como se clasifica en el listado.

#### 14. `sat_buscar_registro_publico`

**Entrada MCP**

```json
{"registro":"donatarias","ejercicio":2026,"texto":"Fundación Ejemplo Demo"}
```

**Salida de ejemplo**

```json
{
  "coincidencias": [
    {
      "rfc": "FUN260101ZZ6",
      "nombre": "Fundación Ejemplo Demo",
      "ejercicio": 2026
    }
  ],
  "fuente": "SAT · Directorio de donatarias",
  "fechaCorte": "2026-10-31"
}
```

**En pantalla.** Una coincidencia de ejemplo en el directorio del ejercicio 2026.

#### 15. `sat_consultar_indicadores`

**Entrada MCP**

```json
{"serie":"padron_por_entidad","entidad":"Jalisco","periodo":"2026-10"}
```

**Salida de ejemplo**

```json
{
  "serie": "Padrón de contribuyentes",
  "entidad": "Jalisco",
  "periodo": "2026-10",
  "valor": 3250000,
  "unidad": "contribuyentes",
  "datoInventado": true
}
```

**En pantalla.** Ejemplo de una serie agregada por entidad. La cifra es ficticia.

### Preparar, timbrar y cancelar con un PAC

**Skill:** `sat-operar-facturacion`. [Esquema de cancelación 2026](https://www.sat.gob.mx/minisitio/Factura/documentos/Esquema_de_cancelacion_de_CFDI_2026.pdf) · [Códigos de respuesta, Anexo 29](https://www.sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/anexos/SegundaModificacion_Anexo29_DOF-06112026.pdf) · [Anexo 20](https://wwwmat.sat.gob.mx/consultas/35025/formato-de-factura-electronica-%28anexo-20%29) · [Solicitud de aceptación o rechazo](https://www.sat.gob.mx/minisitio/Factura/documentos/cancelacion/aceptacion_rechazo.pdf)

#### 16. `sat_preparar_cfdi`

**Entrada MCP**

```json
{
  "perfil": "empresa-demo",
  "fecha": "2026-11-26",
  "cliente": "cliente-demo",
  "tipo": "I",
  "moneda": "MXN",
  "concepto": {
    "descripcion": "Renta mensual de oficina",
    "cantidad": 1,
    "claveUnidad": "E48",
    "valorUnitario": "5000.00",
    "claveProdServ": "80131500"
  },
  "relacion": {
    "tipo": "04",
    "uuid": "b13d40e8-b099-482f-a2b8-356541b417b7"
  },
  "metodoPago": "PUE",
  "formaPago": "03"
}
```

**Salida de ejemplo**

```json
{
  "borradorId": "bor-001",
  "version": "4.0",
  "rfcEmisor": "DEM260101ZZ1",
  "rfcReceptor": "CLI260101ZZ4",
  "subtotal": "5000.00",
  "iva": "800.00",
  "total": "5800.00",
  "moneda": "MXN",
  "estado": "Borrador",
  "revision": "Datos de demostración"
}
```

**En pantalla.** Borrador de ingreso por $5,800.00 MXN. Se revisa el receptor y el UUID que sustituye antes del timbrado.

#### 17. `sat_timbrar_cfdi`

**Entrada MCP**

```json
{"perfil":"empresa-demo","borradorId":"bor-001","confirmacionId":"conf-timbrar-001"}
```

**Salida de ejemplo**

```json
{
  "uuid": "1fd58e6c-aecb-42ee-836d-437bab6dc798",
  "fechaTimbrado": "2026-11-26T11:00:00",
  "xml": "sat://archivos/xml-emitido-001",
  "acuse": "sat://archivos/acuse-pac-001",
  "estado": "Timbrado"
}
```

**En pantalla.** El PAC simuló el timbrado del CFDI sustituto. Se puede abrir el XML firmado.

#### 18. `sat_solicitar_cancelacion`

**Entrada MCP**

```json
{
  "perfil": "empresa-demo",
  "uuid": "b13d40e8-b099-482f-a2b8-356541b417b7",
  "motivo": "01",
  "folioSustitucion": "1fd58e6c-aecb-42ee-836d-437bab6dc798",
  "confirmacionId": "conf-cancelar-001"
}
```

**Salida de ejemplo**

```json
{
  "uuid": "b13d40e8-b099-482f-a2b8-356541b417b7",
  "sat": {
    "EstatusUUID": "201"
  },
  "estado": "Solicitud recibida",
  "acuse": "sat://archivos/acuse-cancelacion-001"
}
```

**En pantalla.** El acuse simulado registra la recepción de la solicitud. Consulta después el estado final del CFDI.

#### 19. `sat_listar_cancelaciones_pendientes`

**Entrada MCP**

```json
{"perfil":"empresa-demo","limite":10}
```

**Salida de ejemplo**

```json
{
  "solicitudes": [
    {
      "uuid": "8a00a0f7-40e7-4fea-9402-f5c366352a91",
      "rfcEmisor": "PRV260101ZZ2",
      "fechaConsulta": "2026-11-26",
      "estado": "Pendiente de respuesta"
    }
  ]
}
```

**En pantalla.** Una solicitud pendiente para una factura recibida distinta del ejemplo de octubre.

#### 20. `sat_responder_cancelacion`

**Entrada MCP**

```json
{
  "perfil": "empresa-demo",
  "uuid": "8a00a0f7-40e7-4fea-9402-f5c366352a91",
  "respuesta": "rechazo",
  "confirmacionId": "conf-rechazar-001"
}
```

**Salida de ejemplo**

```json
{
  "uuid": "8a00a0f7-40e7-4fea-9402-f5c366352a91",
  "respuesta": "Rechazo enviado",
  "acuse": "sat://archivos/acuse-respuesta-001"
}
```

**En pantalla.** Se registró el rechazo simulado de la solicitud del proveedor.

#### 21. `sat_consultar_cfdi_relacionados`

**Entrada MCP**

```json
{"perfil":"empresa-demo","uuid":"1fd58e6c-aecb-42ee-836d-437bab6dc798","rol":"emisor"}
```

**Salida de ejemplo**

```json
{
  "uuidConsultado": "1fd58e6c-aecb-42ee-836d-437bab6dc798",
  "relacionados": [
    {
      "uuid": "b13d40e8-b099-482f-a2b8-356541b417b7",
      "tipoRelacion": "04",
      "descripcion": "Sustitución de los CFDI previos"
    }
  ]
}
```

**En pantalla.** El CFDI sustituto está relacionado con el comprobante anterior por la clave 04.

#### 22. `sat_pac_enviar_cfdi_timbrados`

**Entrada MCP**

```json
{
  "perfil": "certificador-demo",
  "lote": "sat://archivos/lote-pac-001",
  "confirmacionId": "conf-pac-lote-001"
}
```

**Salida de ejemplo**

```json
{
  "lote": "lote-pac-001",
  "foliosEnviados": 2,
  "acuse": "sat://archivos/acuse-recepcion-pac-001",
  "estado": "Recepción registrada"
}
```

**En pantalla.** El certificador simuló el envío de dos CFDI ya timbrados a recepción SAT.

#### 23. `sat_pac_sincronizar_listas`

**Entrada MCP**

```json
{"perfil":"certificador-demo","listas":["LCO","LRFC","L_CNE"]}
```

**Salida de ejemplo**

```json
{
  "listas": [
    {
      "nombre": "LCO",
      "resultado": "Actualizada"
    },
    {
      "nombre": "LRFC",
      "resultado": "Actualizada"
    },
    {
      "nombre": "L_CNE",
      "resultado": "Actualizada"
    }
  ],
  "corte": "2026-11-26",
  "fuente": "SAT"
}
```

**En pantalla.** Se actualizaron las tres listas habilitadas para el certificador simulado.

### Certificados y reportes FATCA o CRS

**Skill:** `sat-operar-integraciones-sectoriales`. [Autorización OCSP](https://wwwmat.sat.gob.mx/tramites/03180/como-innovar-en-tu-empresa-con-la-e.firma) · [Canales de intercambio](https://www.sat.gob.mx/minisitio/IntercambiodeInformacionFinanciera/b/cto_canales_com.html) · [Guía FATCA](https://www.sat.gob.mx/minisitio/IntercambiodeInformacionFinanciera/documentos/GuiaUsuarioInstitucionesFinancierasFATCA.pdf)

#### 24. `sat_inspeccionar_certificado`

**Entrada MCP**

```json
{"archivo":"sat://archivos/certificado-publico-001"}
```

**Salida de ejemplo**

```json
{
  "numeroSerie": "00001000009900000001",
  "tipo": "e.firma",
  "validoDesde": "2024-02-28T00:00:00Z",
  "validoHasta": "2028-02-28T23:59:59Z",
  "fuente": "certificado_X509"
}
```

**En pantalla.** Número de serie y fechas leídos del certificado público de ejemplo. El estado de revocación se consulta aparte.

#### 25. `sat_consultar_estado_efirma`

**Entrada MCP**

```json
{"perfil":"ocsp-demo","certificado":"sat://archivos/certificado-publico-001"}
```

**Salida de ejemplo**

```json
{
  "numeroSerie": "00001000009900000001",
  "estadoOcsp": "good",
  "consultadoEn": "2026-11-26T10:35:00-06:00",
  "fuente": "OCSP SAT simulado"
}
```

**En pantalla.** El respondedor simulado devuelve good para el certificado consultado.

#### 26. `sat_finanzas_validar_reporte`

**Entrada MCP**

```json
{"esquema":"FATCA","ejercicio":2025,"archivo":"sat://archivos/reporte-financiero-001"}
```

**Salida de ejemplo**

```json
{"validoXsd":true,"ejercicio":2025,"registros":2,"incidencias":[]}
```

**En pantalla.** El XML de dos registros pasa la validación local del esquema FATCA.

#### 27. `sat_finanzas_transmitir_reporte`

**Entrada MCP**

```json
{
  "perfil": "financiera-demo",
  "esquema": "FATCA",
  "archivo": "sat://archivos/reporte-financiero-001",
  "confirmacionId": "conf-fatca-001"
}
```

**Salida de ejemplo**

```json
{"folioRecepcion":"FATCA-DEMO-0001","estado":"Recibido para validación"}
```

**En pantalla.** El canal simulado asignó un folio de recepción. La aceptación se consulta con ese folio.

#### 28. `sat_finanzas_consultar_acuse`

**Entrada MCP**

```json
{"perfil":"financiera-demo","esquema":"FATCA","folioRecepcion":"FATCA-DEMO-0001"}
```

**Salida de ejemplo**

```json
{
  "folioRecepcion": "FATCA-DEMO-0001",
  "estado": "Aceptado",
  "acuse": "sat://archivos/acuse-fatca-001"
}
```

**En pantalla.** El folio simulado aparece aceptado. El acuse queda disponible como documento.

### Tabaco, controles volumétricos, juegos y sorteos

**Skill:** `sat-operar-integraciones-sectoriales`. [Especificación REST de códigos de seguridad](https://www.sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2025/rmf/anexos/Anexo26_RMFpara2025_DOF-03112025.pdf) · [Controles volumétricos](https://wwwmat.sat.gob.mx/tramites/01116/envia-tus-reportes-de-controles-volumetricos) · [Juegos y sorteos, Anexo 17](https://www.sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/anexos/Anexo_17_RMF2026-13012026.pdf)

#### 29. `sat_tabaco_solicitar_codigos`

**Entrada MCP**

```json
{
  "perfil": "tabaco-demo",
  "cantidad": 100000,
  "referencia": "lote-demo-001",
  "confirmacionId": "conf-tabaco-001"
}
```

**Salida de ejemplo**

```json
{
  "folioSolicitud": "TAB-DEMO-0001",
  "cantidadSolicitada": 100000,
  "estado": "Solicitud registrada"
}
```

**En pantalla.** Se registró una solicitud de ejemplo por 100,000 códigos. El folio permite darle seguimiento.

#### 30. `sat_tabaco_consultar_solicitud`

**Entrada MCP**

```json
{"perfil":"tabaco-demo","folioSolicitud":"TAB-DEMO-0001"}
```

**Salida de ejemplo**

```json
{"folioSolicitud":"TAB-DEMO-0001","estado":"Disponible para descarga"}
```

**En pantalla.** El lote simulado está disponible para descargar.

#### 31. `sat_tabaco_descargar_codigos`

**Entrada MCP**

```json
{"perfil":"tabaco-demo","folioSolicitud":"TAB-DEMO-0001"}
```

**Salida de ejemplo**

```json
{
  "folioSolicitud": "TAB-DEMO-0001",
  "cantidad": 100000,
  "archivo": "sat://archivos/codigos-tabaco-001"
}
```

**En pantalla.** Se guardó la referencia protegida del lote. La pantalla muestra el folio y la cantidad.

#### 32. `sat_tabaco_consultar_disponibilidad`

**Entrada MCP**

```json
{"perfil":"tabaco-demo"}
```

**Salida de ejemplo**

```json
{
  "servicio": "codigos_de_seguridad",
  "activo": true,
  "consultadoEn": "2026-11-26T10:40:00-06:00"
}
```

**En pantalla.** El servicio simulado reporta que está activo.

#### 33. `sat_tabaco_reportar_produccion`

**Entrada MCP**

```json
{
  "perfil": "tabaco-demo",
  "folioSolicitud": "TAB-DEMO-0001",
  "archivo": "sat://archivos/produccion-tabaco-001",
  "confirmacionId": "conf-produccion-001"
}
```

**Salida de ejemplo**

```json
{"estado":"Retroalimentación recibida","acuse":"sat://archivos/acuse-tabaco-001"}
```

**En pantalla.** El canal simulado recibió el archivo con datos de producción.

#### 34. `sat_hidrocarburos_validar_reporte`

**Entrada MCP**

```json
{
  "perfil": "combustibles-demo",
  "periodo": "2026-10",
  "formato": "JSON",
  "archivo": "sat://archivos/volumetrico-001"
}
```

**Salida de ejemplo**

```json
{
  "validacionLocal": "Aprobada",
  "periodo": "2026-10",
  "incidencias": [],
  "presentacion": "Portal SAT"
}
```

**En pantalla.** El archivo de octubre pasa las revisiones locales del esquema y queda listo para presentar en portal.

#### 35. `sat_juegos_validar_reporte`

**Entrada MCP**

```json
{
  "perfil": "operador-demo",
  "periodo": "2026-10",
  "tipo": "sorteos",
  "archivo": "sat://archivos/sorteos-001"
}
```

**Salida de ejemplo**

```json
{"validacionLocal":"Aprobada","eventos":2,"incidencias":[]}
```

**En pantalla.** Se validaron los dos sorteos de ejemplo contra el formato del esquema habilitado.

#### 36. `sat_juegos_transmitir_reporte`

**Entrada MCP**

```json
{
  "perfil": "operador-demo",
  "archivo": "sat://archivos/sorteos-001",
  "confirmacionId": "conf-sorteos-001"
}
```

**Salida de ejemplo**

```json
{
  "referencia": "JUE-DEMO-0001",
  "estado": "Entregado al canal habilitado",
  "acuse": "sat://archivos/acuse-juegos-001"
}
```

**En pantalla.** El canal sectorial simulado registró la recepción. El acuse acredita la entrega del ejemplo.

### Operaciones de VUCEM y ANAM

**Skill:** `sat-operar-integraciones-sectoriales`. [Contratos y diccionarios VUCEM](https://www.ventanillaunica.gob.mx/vucem/descargas.html) · [DODA/PITA](https://anam.gob.mx/wp-content/uploads/2021/09/Boletin2021_10.pdf) · [Manual del Aviso de Cruce](https://www.anam.gob.mx/wp-content/uploads/2022/11/manual_de_servicio_web_para_aviso_de_cruce_v2.pdf)

#### 37. `vucem_transmitir_cove`

**Entrada MCP**

```json
{
  "perfil": "comercio-exterior-demo",
  "archivo": "sat://archivos/factura-comercial-001",
  "confirmacionId": "conf-cove-001"
}
```

**Salida de ejemplo**

```json
{"numeroOperacion":"COVE-OP-DEMO-0001","estado":"En procesamiento"}
```

**En pantalla.** VUCEM recibió la factura comercial de ejemplo para obtener un COVE. Se conserva el número de operación.

#### 38. `vucem_consultar_acuse`

**Entrada MCP**

```json
{"perfil":"comercio-exterior-demo","modulo":"COVE","numeroOperacion":"COVE-OP-DEMO-0001"}
```

**Salida de ejemplo**

```json
{
  "numeroOperacion": "COVE-OP-DEMO-0001",
  "acuseValor": "COVE-DEMO-0001",
  "estado": "Procesado",
  "acuse": "sat://archivos/acuse-cove-001"
}
```

**En pantalla.** El COVE simulado ya tiene acuse de valor.

#### 39. `vucem_digitalizar_documento`

**Entrada MCP**

```json
{
  "perfil": "comercio-exterior-demo",
  "archivo": "sat://archivos/documento-aduanero-001",
  "tipo": "documento_adjunto",
  "confirmacionId": "conf-edoc-001"
}
```

**Salida de ejemplo**

```json
{
  "numeroOperacion": "DOC-OP-DEMO-0001",
  "estado": "Recibido para procesamiento",
  "siguienteAccion": "Consultar el resultado y recuperar el e-document"
}
```

**En pantalla.** Se recibió el PDF de ejemplo. El e-document se recupera cuando se procese la operación.

#### 40. `vucem_consultar_pedimento`

**Entrada MCP**

```json
{
  "perfil": "comercio-exterior-demo",
  "ejercicio": 2026,
  "aduana": "47",
  "patente": "1234",
  "numero": "6000123"
}
```

**Salida de ejemplo**

```json
{
  "pedimento": {
    "ejercicio": 2026,
    "aduana": "47",
    "patente": "1234",
    "numero": "6000123"
  },
  "estadoNormalizado": "Pagado",
  "observadoEn": "2026-11-26T09:20:00-06:00"
}
```

**En pantalla.** Estado reportado en la consulta simulada de ese pedimento. Se muestran aduana, patente, número y fecha de consulta.

#### 41. `vucem_transmitir_manifiesto`

**Entrada MCP**

```json
{
  "perfil": "transportista-demo",
  "modalidad": "ferroviaria",
  "archivo": "sat://archivos/manifiesto-001",
  "confirmacionId": "conf-manifiesto-001"
}
```

**Salida de ejemplo**

```json
{
  "numeroOperacion": "MAN-DEMO-0001",
  "estado": "Presentación recibida",
  "acuse": "sat://archivos/acuse-manifiesto-001"
}
```

**En pantalla.** El canal simulado recibió el manifiesto ferroviario.

#### 42. `vucem_presentar_manifestacion_valor`

**Entrada MCP**

```json
{
  "perfil": "comercio-exterior-demo",
  "archivo": "sat://archivos/manifestacion-valor-001",
  "confirmacionId": "conf-valor-001"
}
```

**Salida de ejemplo**

```json
{
  "numeroOperacion": "MV-DEMO-0001",
  "estado": "Presentación registrada",
  "acuse": "sat://archivos/acuse-valor-001"
}
```

**En pantalla.** Se registró la presentación simulada de la Manifestación de Valor en su módulo.

#### 43. `anam_gestionar_doda`

**Entrada MCP**

```json
{"perfil":"comercio-exterior-demo","accion":"consultar","numeroIntegracion":"9000123456"}
```

**Salida de ejemplo**

```json
{"numeroIntegracion":"9000123456","estadoNormalizado":"Encontrado","pedimentos":1}
```

**En pantalla.** ANAM devolvió el número de integración simulado con un pedimento asociado.

#### 44. `anam_gestionar_aviso_cruce`

**Entrada MCP**

```json
{
  "perfil": "comercio-exterior-demo",
  "accion": "consultar",
  "folioAvc": "AVC0126112026000000000001"
}
```

**Salida de ejemplo**

```json
{
  "folioAvc": "AVC0126112026000000000001",
  "estadoNormalizado": "Encontrado",
  "detalle": "sat://archivos/avc-001"
}
```

**En pantalla.** ANAM devolvió el detalle del aviso de cruce simulado.

### Preparar y revisar trámites de portal

**Skill:** `sat-asistir-tramites`. [Validación de RFC por lote](https://www.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175429696&ssbinary=true) · [DIOT](https://wwwmatnp.sat.gob.mx/declaracion/74295/presenta-tu-declaracion-informativa-de-operaciones-con-terceros-%28diot%29-) · [Anexo 24](https://www.sat.gob.mx/minisitio/NormatividadRMFyRGCE/documentos2026/rmf/anexos/Anexo_24_RMF2026-13012026.pdf) · [Constancia de Situación Fiscal](https://sat.gob.mx/portal/public/tramites/constancia-de-situacion-fiscal) · [Conciliación de factura ante el SAT](https://www.sat.gob.mx/minisitio/Factura/conciliacion_factura.htm)

#### 45. `sat_preparar_validacion_rfc`

**Entrada MCP**

```json
{"rfcs":["PRV260101ZZ2","INS260101ZZ3"]}
```

**Salida de ejemplo**

```json
{
  "archivo": "sat://archivos/rfc-lote-001",
  "formato": "TXT",
  "registros": 2,
  "estado": "Preparado",
  "requiereCaptcha": true
}
```

**En pantalla.** Archivo de dos RFC listo para cargar en el portal. El formato se revisó localmente y la consulta al padrón se hace en el portal.

#### 46. `sat_preparar_diot`

**Entrada MCP**

```json
{
  "perfil": "empresa-demo",
  "periodo": "2026-10",
  "archivoOperaciones": "sat://archivos/operaciones-iva-001",
  "layout": "oficial_configurado_para_el_ejercicio"
}
```

**Salida de ejemplo**

```json
{
  "archivo": "sat://archivos/diot-001",
  "formato": "TXT",
  "registros": 2,
  "estado": "Borrador para revisión y carga"
}
```

**En pantalla.** Se prepararon dos registros de operaciones con terceros para revisión. El ejemplo parte de operaciones de IVA aportadas, con sus datos de pago.

#### 47. `sat_validar_contabilidad_electronica`

**Entrada MCP**

```json
{
  "perfil": "empresa-demo",
  "periodo": "2026-10",
  "tipo": "balanza",
  "archivo": "sat://archivos/balanza-001"
}
```

**Salida de ejemplo**

```json
{"validacionLocal":"Aprobada","cuentas":3,"incidencias":[],"presentacion":"Portal SAT"}
```

**En pantalla.** La balanza XML de tres cuentas pasa las verificaciones locales del formato.

#### 48. `sat_leer_acuse_o_constancia`

**Entrada MCP**

```json
{"archivo":"sat://archivos/constancia-001","tipo":"constancia_situacion_fiscal"}
```

**Salida de ejemplo**

```json
{
  "extraido": {
    "rfc": "DEM260101ZZ1",
    "nombre": "Comercial Demo",
    "fechaEmision": "2026-11-26"
  },
  "procedencia": "PDF aportado por el usuario",
  "verificacionExterna": "pendiente"
}
```

**En pantalla.** Del PDF de ejemplo se extrajeron RFC, nombre y fecha. La verificación externa sigue pendiente.

#### 49. `sat_encontrar_tramite`

**Entrada MCP**

```json
{"clave":"conciliacion_factura_sat"}
```

**Salida de ejemplo**

```json
{
  "titulo": "Solicitudes de conciliación de factura",
  "canal": "Portal SAT",
  "enlace": "https://wwwmat.sat.gob.mx/aplicacion/87088/solicitudes-por-la-no-emision-de-factura",
  "datosHabituales": [
    "contacto",
    "descripción",
    "folio cuando corresponde"
  ]
}
```

**En pantalla.** Abre la ficha oficial para reportar una factura faltante, no reconocida o una cancelación. Es el trámite fiscal de conciliación.

### Diagnosticar y mantener la integración

**Skill:** `sat-administrar-integracion`. [Catálogos SAT](https://wwwmat.sat.gob.mx/consultas/35025/formato-de-factura-electronica-%28anexo-20%29) · [Listados públicos SAT](https://www.sat.gob.mx/minisitio/DatosAbiertos/contribuyentes_publicados.html)

#### 50. `sat_diagnosticar_integracion`

**Entrada MCP**

```json
{"perfil":"empresa-demo"}
```

**Salida de ejemplo**

```json
{
  "servicios": [
    {
      "nombre": "consulta_cfdi",
      "habilitado": true,
      "ultimaConexion": "2026-11-26T10:10:00-06:00"
    },
    {
      "nombre": "descarga_masiva",
      "habilitado": true,
      "efirmaConfigurada": true,
      "vigenteHasta": "2028-02-28"
    },
    {
      "nombre": "pac",
      "habilitado": true,
      "proveedor": "PAC Demo"
    }
  ],
  "solicitudesPendientes": 0
}
```

**En pantalla.** El perfil simulado tiene habilitadas la consulta, la descarga y la facturación por un PAC. La pantalla muestra vigencia y última conexión.

#### 51. `sat_sincronizar_datos_publicos`

**Entrada MCP**

```json
{"conjuntos":["catalogos_cfdi","listado_69b"],"modo":"actualizar"}
```

**Salida de ejemplo**

```json
{
  "ejecucion": "sync-001",
  "resultado": "Aplicado",
  "versiones": [
    {
      "conjunto": "catalogos_cfdi",
      "versionLocal": "2026-11-26"
    },
    {
      "conjunto": "listado_69b",
      "corteFuente": "2026-10-31"
    }
  ]
}
```

**En pantalla.** Se actualizaron los archivos de referencia. La fecha de instalación y el corte de la publicación se muestran en campos distintos.
