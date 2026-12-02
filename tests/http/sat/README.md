# Comprobaciones HTTP individuales del SAT

Cada archivo contiene una solicitud SOAP para enviar manualmente desde el editor `.http` de Visual Studio. Los archivos comprueban el contrato y la respuesta del SAT directamente. La prueba automatizada con xUnit cubre el comportamiento del cliente MCP con respuestas controladas. [Formato .http de Visual Studio](https://learn.microsoft.com/en-us/aspnet/core/test/http-files)

**Uso con credenciales reales.** La suite xUnit usa entradas sintéticas y se ejecuta independientemente de estos archivos. Los doce archivos autenticados se reservan para recuperación operativa autorizada de comprobantes existentes. Envía sólo la solicitud elegida para el perfil y propósito autorizados. Autenticar puede emitir un token. Solicitar una recuperación puede crear un folio de descarga y descargar un paquete puede consumir los límites del servicio. Usa sobres firmados y tokens únicamente en la sesión local que se destine a esa recuperación.

## Consulta pública

Abre [query-cfdi.http](public/query-cfdi.http) y elige **Send Request**. Envía un UUID ficticio con RFC genéricos. El resultado esperado es una respuesta SOAP con código `N - 602` y estado `No Encontrado`. Para esta comprobación, revisa tanto el código HTTP como los dos datos del acuse. La solicitud corresponde a la herramienta `sat_consultar_cfdi`. [Contrato SAT](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175223997&ssbinary=true)

## CFDI y retenciones

| Método SOAP | CFDI | Retenciones | Qué revisar en la respuesta |
| --- | --- | --- | --- |
| `Autentica` | [authenticate](cfdi/authenticate.http) | [authenticate](withholdings/authenticate.http) | `AutenticaResult` contiene un token. |
| `SolicitaDescargaEmitidos` | [request-issued](cfdi/request-issued.http) | [request-issued](withholdings/request-issued.http) | El resultado indica si se aceptó y, cuando aplica, incluye `IdSolicitud`. |
| `SolicitaDescargaRecibidos` | [request-received](cfdi/request-received.http) | [request-received](withholdings/request-received.http) | El resultado indica si se aceptó y, cuando aplica, incluye `IdSolicitud`. |
| `SolicitaDescargaFolio` | [request-by-uuid](cfdi/request-by-uuid.http) | [request-by-uuid](withholdings/request-by-uuid.http) | Verifica el resultado de la solicitud para el UUID seleccionado. |
| `VerificaSolicitudDescarga` | [verify-request](cfdi/verify-request.http) | [verify-request](withholdings/verify-request.http) | `CodEstatus`, `EstadoSolicitud` y `IdsPaquetes` disponibles. |
| `Descargar` | [download-package](cfdi/download-package.http) | [download-package](withholdings/download-package.http) | Código de la operación y `Paquete` en base64 si la descarga se autorizó y se completó. |

Las tres variantes de solicitud son métodos distintos. Ejecuta únicamente la que corresponda al comprobante que se quiere recuperar. Verificación y descarga reutilizan el ID generado en la misma familia y perfil. [URL productivas](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461174995058&ssbinary=true) · [Verificación](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175779527&ssbinary=true) · [Descarga](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461174995026&ssbinary=true)

### Preparar una solicitud autenticada

1. Genera el **sobre SOAP completo ya firmado** con el firmador autorizado para el perfil. La autenticación requiere su sobre WS-Security. Las operaciones posteriores requieren su sobre firmado y el token de la misma familia. En esta etapa el repositorio cuenta con la consulta pública. Para los archivos autenticados debes aportar el sobre desde una herramienta de firma autorizada.
2. En la sesión de PowerShell que iniciará el editor, carga el sobre en la variable que aparece en el cuerpo del archivo `.http`. Por ejemplo, para CFDI asigna `$env:SAT_CFDI_AUTHENTICATE_SOAP = Get-Content -LiteralPath $signedSoapPath -Raw`, con `$signedSoapPath` apuntando al sobre local. Abre Visual Studio desde esa sesión para que herede las variables.
3. Después de autenticar, habilita `SAT_CFDI_ACCESS_TOKEN` o `SAT_WITHHOLDINGS_ACCESS_TOKEN` para las operaciones siguientes. Usa el valor completo de `AutenticaResult`. Las cabeceras de los archivos ya aportan el formato `WRAP access_token`. Si cambias variables al avanzar, inicia una sesión nueva del editor desde PowerShell para que se apliquen al proceso.
4. Envía la solicitud individual y revisa el resultado SOAP. Conserva en la evidencia el código de respuesta y los estados pertinentes. Los tokens, los sobres firmados y los documentos fiscales quedan en el entorno local autorizado.

`SAT_CFDI_…_SOAP` y `SAT_WITHHOLDINGS_…_SOAP` apuntan al XML correspondiente a cada operación. Conserva el sobre tal como lo emitió el firmador. La carpeta `private/` está excluida de Git para los archivos privados que se necesiten durante una comprobación local.

### Evidencia de esta colección

Se envió el contenido de [query-cfdi.http](public/query-cfdi.http) con PowerShell a la URL pública en HTTPS. Devolvió HTTP 200, `N - 602` y `No Encontrado` en 428 ms. El envío verifica la solicitud pública del archivo. Los archivos autenticados se contrastaron con el contrato publicado y su ejecución queda pendiente de un perfil autorizado. Para `Descargar` de CFDI se usó el manual oficial de descarga junto con la URL publicada, ya que el endpoint devolvió HTTP 400 al pedir sus metadatos WSDL.

La [prueba xUnit del contrato público](../../Sat.Mcp.UnitTests/Cfdi/SatCfdiClientTests.cs) captura la solicitud del cliente en memoria. Comprueba la URL HTTPS, POST, `SOAPAction`, el sobre y `expresionImpresa`, y que la consulta pública prescinda de una cabecera de autorización. Los acuses sintéticos comprueban el tratamiento de `xsi:nil` y la conservación de los estados. [WSDL y esquema publicados por el SAT](https://www.sat.gob.mx/minisitio/Factura/documentos/cancelacion/consulta_cfdi.pdf)
