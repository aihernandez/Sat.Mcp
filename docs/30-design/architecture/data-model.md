# Modelo de datos de descarga CFDI

**Estado** Propuesto. Este documento desarrolla la persistencia de la [arquitectura de Sat.Mcp](../../arquitectura/diseno-arquitectonico.md). La [fuente DBML](data-model.dbml) describe el modelo lógico. El [DER](data-model.png) es su vista de lectura.

| Entidad | Identidad y relación | Uso |
| --- | --- | --- |
| Perfil fiscal | ID interno, alias y RFC canónico. Un perfil tiene cero o más permisos y solicitudes. | Vincula el RFC solicitante a la credencial administrada por el firmador. |
| Permiso de perfil | Perfil, identidad Windows y operación. | Autoriza el acceso al perfil por operación. |
| Solicitud de descarga | ID local obligatorio. ID SAT disponible después de un acuse que lo incluya. | Conserva rol, periodo, tipo de entrega, estado local y datos del resultado SAT. |
| Paquete de descarga | Pertenece a una solicitud. ID SAT del paquete único en esa solicitud. | Registra el original, su huella y su preparación para lectura. |
| Evento de auditoría | Cada intento auditado tiene ID propio. Un intento denegado puede carecer de perfil propio de lectura. | Registra actor, operación, momento, resultado y correlación sin incorporar documentos ni secretos. |

## Reglas de consistencia

- Cada operación filtra por el perfil autorizado. Un ID SAT o una referencia opaca identifica un objeto, y el permiso se verifica al resolverlo.
- Registrar la intención antes de solicitar al SAT. La unicidad de la intención es por perfil y clave de operación. Asociar al intento el ID SAT cuando exista. Ante un resultado incierto, conservarlo para trazabilidad y reconciliación antes de volver a solicitar.
- Una solicitud en proceso conserva sus referencias. Cuando el SAT ofrezca paquetes, registrar sus identificadores y disponibilidades. Adaptar los códigos del SAT sin sustituir el estado local con el estado remoto.
- Guardar el ZIP original en `descargas/<año>/<mes>/<día>/<id-solicitud>/` dentro de la raíz autorizada del perfil. Calcular su SHA-256 y presentar referencia solo después de finalizar la escritura y registrar su estado. La fecha de emisión gobierna el índice de XML en la feature futura de importación.
- El manifiesto enlaza ID de solicitud, ID de paquete, fecha, huella y referencia. La copia parcial y su recuperación se manejan dentro del mismo perfil. Límites de tamaño, retención y motor físico de persistencia se afinan con el operador y el volumen observado.
- La llave, su contraseña y el token de autenticación tienen custodia independiente. Este modelo guarda un identificador de credencial gestionada por el firmador. [Seguridad e identidad](security-and-identity.md)
