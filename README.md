# MCP del SAT

Servidor MCP local en C# para consultar CFDI, leer XML y encontrar los canales oficiales de recuperación de documentos fiscales. Se generó con `mcpserver` del SDK .NET 11.0.100, que incluye `Microsoft.McpServer.ProjectTemplates.11.0` 11.0.0. El proyecto conserva las dependencias `ModelContextProtocol` 2.1.0 y `Microsoft.Extensions.Hosting` 11.0.0 del template.
[Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-11?view=aspnetcore-11.0) · [SDK de .NET 11](https://dotnet.microsoft.com/en-us/download/dotnet/latest) · [Template de NuGet](https://www.nuget.org/packages/Microsoft.McpServer.ProjectTemplates.11.0/11.0.0)

El [catálogo documental](docs/README.md) enlaza la [arquitectura C4](docs/arquitectura/diseno-arquitectonico.md), los [requisitos](docs/10-discovery/requirements.md), las [releases](docs/20-planning/releases.md) y la [especificación de la versión completa](docs/30-design/product-spec.md). Los ejemplos de descarga y operaciones fiscales ilustran el diseño. La evidencia ejecutada que sigue corresponde a la consulta pública.

La [estructura y operación local](docs/40-delivery/local-operation.md) explica los proyectos `src/Sat.Mcp` y `src/Sat.Mcp.Signer`, la configuración de perfiles, los XSD oficiales y el árbol privado de archivos. Los paquetes fiscales para Codex están en el [índice de skills](skills/README.md).

## Ejecutar y conectar

Desde la carpeta `Sat.Mcp`, compila con el SDK local de Windows. Si tienes .NET 11 instalado en el sistema, puedes usar `dotnet`.

```powershell
.\.dotnet\dotnet.exe build --configuration Release
```

El cliente MCP lanza el proceso con transporte `stdio`. Para registrarlo en Codex, ejecuta desde la misma carpeta el siguiente comando y abre una sesión nueva. El registro se aplica a tu configuración de Codex. [Documentación de Codex MCP](https://developers.openai.com/codex/mcp)

```powershell
$dotnet = (Resolve-Path '.\.dotnet\dotnet.exe').Path
$server = (Resolve-Path '.\bin\Release\net11.0\Sat.Mcp.dll').Path
codex mcp add sat -- $dotnet $server
```

Para otro cliente MCP compatible con `stdio`, usa la ruta absoluta al ejecutable `dotnet` como comando y la ruta absoluta a `Sat.Mcp.dll` como único argumento. El proceso necesita salida HTTPS al host `consultaqr.facturaelectronica.sat.gob.mx` por el puerto 443.

## Herramienta disponible

`sat_consultar_cfdi` recibe el UUID del timbre, los RFC del emisor y receptor, el total exacto como texto con punto decimal y los últimos ocho caracteres del atributo `Sello` del CFDI. El servidor envía estos datos al SAT y devuelve su código, estado, información de cancelación y `ValidacionEFOS` cuando el acuse contiene esos campos. La consulta funciona sin e.firma, CSD ni clave de API. [Contrato SOAP del SAT](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175223997&ssbinary=true) · [Especificación del QR](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461176205015&ssbinary=true)

Ejemplo con un folio ficticio y RFC genéricos. El acuse esperado es `N - 602` con estado `No Encontrado`.

```json
{
  "uuid": "660bc9f1-e23b-43d4-adff-7cd2e348432c",
  "rfcEmisor": "XAXX010101000",
  "rfcReceptor": "XEXX010101000",
  "total": "25.50",
  "ultimosOchoDelSello": "QWJjZA=="
}
```

### Verificación

Para comprobar los servicios del SAT directamente desde Visual Studio, abre la [colección de solicitudes `.http`](tests/http/sat/README.md). Tiene un archivo por operación para la consulta pública y la descarga masiva de CFDI y retenciones.

En Windows, con SDK 11.0.100, la compilación Release terminó sin advertencias ni errores en 45.56 segundos, incluida la restauración. Para verificar la integración nueva, un cliente MCP inició el servidor por `stdio` y comprobó que la herramienta se anunciara como de lectura. En la misma sesión, se rechazó `25,50` y el SOAP de producción devolvió el acuse `N - 602` del ejemplo en formato estructurado. La ejecución del cliente tardó 4.72 segundos y usó datos ficticios.

## Herramientas locales de lectura

| Herramienta | Uso |
| --- | --- |
| `sat_leer_xml_cfdi` | Lee los campos declarados en un CFDI que aportes en `xml` o mediante `archivo`. El resultado incluye versión, folio del timbre si está presente, RFC, importes y datos de impuestos. Para usar una referencia, coloca el XML como `<UUID>.xml` en `%LOCALAPPDATA%/Sat.Mcp/inbox/` y pasa `sat://archivos/<UUID>`. La bandeja pertenece al usuario local que inicia el MCP. |
| `sat_encontrar_tramite` | Devuelve el enlace y los pasos de recuperación para `opinion_cumplimiento_32d`, `constancia_situacion_fiscal`, `acuses_rfc` y `acuses_declaraciones_presentadas`. El titular obtiene el documento en el portal oficial. |

La [revisión de alcance de lectura](docs/30-design/read-only-boundary.md) documenta qué acciones fiscales quedan fuera de la ejecución. La evidencia de las herramientas nuevas y del proyecto xUnit está en el [registro de avance](docs/40-delivery/execution-progress.md#primera-construcción-del-alcance-de-lectura).

## Descarga e integraciones de lectura

| Módulo | Capacidad |
| --- | --- |
| Descarga de CFDI y retenciones | Solicitud por periodo, listado, verificación, recuperación de ZIP e inspección de la bitácora. Requiere configurar un perfil y un firmador local autorizado. |
| Archivo de CFDI | Importar los XML de un ZIP finalizado, buscar por RFC y UUID, conciliar por periodo y exportar diferencias en CSV privado. |
| Validación y certificados | Validar CFDI 3.3 y 4.0 contra los XSD instalados, buscar claves del catálogo XSD y consultar titular, RFC y vigencia por fechas de un certificado público. |
| Datos abiertos del SAT | Sincronizar y buscar por RFC en las listas 69-B, 69-B Bis y las categorías disponibles del artículo 69. La búsqueda se realiza localmente. |
| Protocolo MCP | Recursos de cobertura, trámites, catálogos, acuses y paquetes, más tres prompts de lectura. |

La [evidencia de construcción](docs/40-delivery/execution-progress.md#construcción-de-la-descarga-y-del-archivo-local) registra las 17 herramientas, los resultados comprobados y los accesos que siguen pendientes.

## Otros servicios que puede integrar el MCP

| Servicio | Qué permitiría | Qué necesita |
| --- | --- | --- |
| Descarga masiva de CFDI y retenciones | Recuperar XML o metadatos de comprobantes emitidos y recibidos. Permite conciliación, revisión de cancelados en metadatos y reportes por periodo. | RFC solicitante, e.firma vigente (`.cer`, `.key` y contraseña de la llave o equivalente en un almacén), firma de peticiones SOAP y token del SAT. El solicitante debe ser el emisor o receptor. [SAT](https://wwwmat.sat.gob.mx/consultas/42968/consulta-y-recuperacion-de-comprobantes-%28nuevo%29) |
| Catálogos y XSD de CFDI 4.0 | Buscar claves SAT y validar la estructura de XML localmente. | Archivos oficiales del Anexo 20 y una copia local actualizable. [SAT](https://wwwmat.sat.gob.mx/consultas/35025/formato-de-factura-electronica-%28anexo-20%29) |
| Datos abiertos del artículo 69-B | Consultar si un RFC figura en una publicación e informar su categoría y fecha. | Archivo publicado por el SAT. La consulta depende de la fecha de la copia. [SAT](https://www.sat.gob.mx/minisitio/DatosAbiertos/contribuyentes_publicados.html) |
| Validación de RFC en el padrón | Verificar la existencia del RFC. | El SAT documenta un trámite web con CAPTCHA. Su uso queda como flujo asistido en el portal. [SAT](https://www.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175429696&ssbinary=true) |
| Timbrado y cancelación | Certificar facturas o tramitar la cancelación por la integración de un PAC autorizado. | Cuenta y credenciales del PAC, CSD según la operación y el contrato del proveedor. [PAC autorizados](https://www.sat.gob.mx/portal/public/tramites/lista-de-proveedores-autorizados-de-certificacion-de-cfdi) · [Cancelación](https://www.sat.gob.mx/minisitio/Factura/cancela_procesocancelacion.htm) |

### Conexión para descarga masiva

El SAT publica cuatro operaciones SOAP para CFDI y cuatro equivalentes para retenciones. Los equipos que las consuman necesitan salida HTTPS a los hosts correspondientes.

1. **Autenticación.** El servidor firma con la e.firma y obtiene el token.
2. **Solicitud.** El servidor envía los filtros y el tipo de descarga (`Metadata` o `CFDI`) y recibe un identificador de solicitud.
3. **Verificación.** El servidor consulta el estado con ese identificador y obtiene los identificadores de paquetes cuando el SAT termina.
4. **Descarga.** El servidor obtiene los paquetes y puede extraer y resumir la información para el cliente MCP.

Para incorporar ese flujo, conservar la e.firma y el token en el entorno del servidor y exponer al cliente sólo los filtros, identificadores de solicitud y resultados necesarios.
[URLs productivas del SAT](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461174995058&ssbinary=true) · [Solicitud y autenticación](https://www.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175195160&ssbinary=true) · [Verificación](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175779527&ssbinary=true)
