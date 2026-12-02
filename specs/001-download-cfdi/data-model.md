# Modelo de datos de descarga CFDI

La definición se mantiene en el [modelo lógico de Sat.Mcp](../../docs/30-design/architecture/data-model.md), con [fuente DBML](../../docs/30-design/architecture/data-model.dbml) y [DER](../../docs/30-design/architecture/data-model.png). Este módulo utiliza Perfil fiscal, Permiso, Solicitud, Paquete y Evento de auditoría.

| Transición | Qué se conserva |
| --- | --- |
| Intención registrada → enviada | ID local, perfil, parámetros normalizados y referencia de operación. |
| Intención registrada → no enviada | El fallo ocurrió antes de entregar el comando al firmador o durante la preparación y autenticación previa al envío de recuperación al SAT. El mismo ID de operación puede reservarse una vez por intento con los mismos parámetros, conservando el ID local. |
| Enviada → acuse recibido | ID SAT, código observado y estado. La aplicación conserva el valor del proveedor junto al estado local. |
| Enviada → incierta | Intento y referencia local. Si existe ID oficial, puede verificarse con ese ID. |
| Solicitud terminada → paquete identificado | Perfil y relación con la solicitud. La referencia de archivo permanece ausente hasta finalizar. |
| Paquete descargando → finalizado | Huella, referencia, hora de recepción y metadatos del paquete. |

Leer la autorización por perfil al resolver cada objeto. Los secretos quedan fuera del modelo. El índice lógico de CFDI y la reconciliación de XML corresponden a otra feature.
