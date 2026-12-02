# Contrato MCP propuesto para descarga CFDI

El transporte se mantiene en stdio. El servidor obtiene la identidad efectiva del entorno local confiable y la verifica contra el perfil. Los campos de contraseña, token, ruta real y RFC solicitante quedan fuera del contrato del agente. Se conservan convenciones y alcance de [spec.md](../spec.md).

| Tool | Entrada | Salida y efecto |
| --- | --- | --- |
| `sat_solicitar_descarga` | `perfil`, `rol` (`emisor` o `receptor`), `fechaInicial`, `fechaFinal` en `AAAA-MM-DD`. `idOperacion` comunica la misma intención en un reintento explícito. | `solicitudRef`, `idSolicitudSat` si está disponible, código y estado. Persiste intención antes de emitir una nueva solicitud. |
| `sat_listar_solicitudes` | `perfil` y filtros opcionales por estado o periodo. | Solicitudes autorizadas del registro local. Devuelve ID y referencia mínima. |
| `sat_consultar_descarga` | `perfil` y `solicitudRef`. | `estadoLocal`, estado y código de SAT cuando los informa, fecha observada y `idsPaquetes` disponibles. Para un intento sin ID SAT, devuelve la situación local y su acción siguiente. |
| `sat_descargar_paquete` | `perfil`, `solicitudRef`, `idPaquete`. | Referencia protegida del ZIP finalizado, ID del paquete, hora y SHA-256. Registra el resultado de la descarga. |

El canal administrativo local previsto por C2 mantiene registro, comprobación y rotación de la e.firma. `sat_consultar_cfdi` conserva su contrato público existente. Autorizar también la apertura de las referencias devueltas por las tools.

## Ejemplo ficticio

```json
{
  "perfil": "empresa-demo",
  "rol": "receptor",
  "fechaInicial": "2026-10-01",
  "fechaFinal": "2026-10-31",
  "idOperacion": "a772c751-bacb-4d93-9a0a-1d6305c490ca"
}
```

```json
{
  "solicitudRef": "sol-demo-01",
  "idSolicitudSat": "b40af403-b1af-48e9-b8b1-13e84c0a98fe",
  "estadoLocal": "registrada",
  "codigoSat": "5000"
}
```

## Casos recuperables y de rechazo

| Condición | Respuesta visible |
| --- | --- |
| Intervalo inválido o perfil ajeno | Código local de entrada inválida o acceso denegado. La respuesta de permiso evita confirmar existencia de recursos privados. |
| Credencial no habilitada o autenticación rechazada | Código de credencial, acción para el administrador y correlación. |
| En proceso | Estado observado y referencia para seguimiento. |
| Fallo confirmado antes de enviar la solicitud de recuperación al SAT | Estado `no_enviada` y referencia local. Revisar la conexión o autenticación del firmador y volver a usar el mismo `idOperacion` con los mismos parámetros. |
| Envío incierto | `solicitudRef` local, estado `incierta` y acción de reconciliación. Reutilizar un `idOperacion` para parámetros distintos da conflicto. |
| Verificación sin un resultado válido | Una respuesta sin estado o código válido devuelve la última observación conservada y deja constancia del fallo en la bitácora. Un fallo de comunicación se registra y se comunica como error. |
| Paquete no disponible, parcial o inválido | El ZIP se valida antes de publicar, incluida la longitud y el CRC de las entradas. Un paquete guardado que supera la comprobación de huella, pero es inválido, puede recuperarse con la misma referencia si el SAT aún lo ofrece. |

Los códigos aquí mostrados como resultado local son diseño del MCP. Los códigos originales se toman de la familia de servicio correspondiente y se conservan de forma saneada. [Documentación del SAT](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175779527&ssbinary=true)
