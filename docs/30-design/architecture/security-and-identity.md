# Seguridad e identidad para la descarga CFDI

**Estado** Propuesto. Detalle de la [arquitectura de Architecture Engine](../../arquitectura/diseno-arquitectonico.md). Este diseño de seguridad aborda la consulta y recuperación de documentos en Windows, con un cliente MCP local y perfiles fiscales autorizados.

| Operación | Quién puede iniciarla | Dónde se comprueba |
| --- | --- | --- |
| Alta, validación y rotación | Administrador designado del perfil | Canal administrativo local y firmador. Verificar confianza, vigencia por fechas, tipo e integridad del par `.cer` y `.key`, y RFC del titular. |
| Solicitar, seguir y descargar | Operador con permiso explícito sobre el perfil | Servidor MCP y firmador antes de usar el servicio SAT. Derivar el RFC del perfil en servidor. |
| Abrir ZIP o acuse | Operador con alcance sobre el objeto de su perfil | Resolver referencias mediante el registro autorizado. Las rutas de archivos son privadas del servidor. |
| Diagnosticar | Operador autorizado o administrador según el contenido | Vista mínima por perfil. El proceso de firma mantiene su cuenta de Windows y su almacén separados. |

| Riesgo | Control y comprobación prevista |
| --- | --- |
| Usar la e.firma de otro RFC | Comparar el RFC del certificado y la correspondencia criptográfica con la llave al dar de alta. Verificar rechazo con un par sintético que no coincide. |
| Enumerar solicitudes de otro usuario | Filtrar solicitudes, paquetes y referencias por identidad y permiso. Probar dos perfiles y consultar con identificadores cruzados. |
| Exponer material fiscal en el agente | Limitar resultados a estado, folios autorizados y referencias. Evitar renderizar ZIP, token, sello o bytes de llave en el chat o en la bitácora. |
| Firmar operaciones fuera del alcance | Canal de firma con operaciones SAT permitidas. Posponer cualquier habilitación de PAC para un alcance distinto. |
| Aceptar un paquete corrupto o fuera del destino | Acotar tamaños, validar contenido y aplicar rutas administradas. Finalizar el paquete antes de entregarlo como descargado. |
| Confundir una operación incierta con rechazo | Registrar el intento y su correlación. Evitar el reenvío automático de la solicitud que pudo producir un efecto. |

La propuesta local conserva DPAPI bajo la cuenta del firmador y permisos específicos entre procesos. La elección de IPC y la política operativa de revocación se contrastarán con el propietario de arquitectura. El certificado público de un CFDI puede inspeccionarse como documento. El alta fiscal usa una e.firma configurada expresamente en el equipo.
