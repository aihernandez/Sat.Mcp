# Plan de implementación de la descarga CFDI con e.firma

**Estado** Borrador · **Preparado** 2026-11-26 · **Alcance** [Release 1](../../docs/20-planning/releases.md#release-1--versión-completa-de-satmcp)

## Resumen

Agregar a la línea base MCP el alta local de un perfil, la autorización por operación, el orquestador de solicitudes SAT, un firmador separado y el almacenamiento de ZIP con procedencia. Las cuatro historias viven en la [spec](spec.md). Este plan guía la implementación y la aceptación del módulo de recuperación de CFDI.

## Contexto técnico

| Dimensión | Base y propuesta | Pendiente |
| --- | --- | --- |
| Servidor | C# y .NET 11.0.100 ya instalados. `ModelContextProtocol` 2.1.0 y stdio, conservados para la consulta y las nuevas tools. | Acreditar el nuevo contrato con Codex una vez implementado. |
| Administración y firma | Extender la aplicación con un canal administrativo local y un proceso firmador de cuenta Windows dedicada. Usar DPAPI ligada a esa identidad como opción local. | Resolver IPC, identidad y operación autorizada en la arquitectura propietaria. |
| Integración SAT | Adaptador autenticado de CFDI por SOAP/HTTPS. Autenticar, solicitar, verificar y descargar. RFC y credencial resueltos por el servidor. | Confirmar el contrato productivo y los certificados admitidos de los endpoints necesarios antes de construir su adaptador. |
| Persistencia | Registro de solicitudes y paquetes transaccional y archivos bajo raíz privada por perfil. SQLite es candidato para el índice local. | Confirmar motor y política de retención tras revisar necesidad operativa y opciones con Architecture Engine. |
| Seguridad y escala | Windows local. Separación de secretos, datos fiscales y auditoría. | Perfil de prueba autorizado, operadores, tamaños y volumen operativo. |

## Comprobación de la constitución

| Principio | Aplicación en el plan | Evidencia prevista |
| --- | --- | --- |
| I. Alcance verificable | Una feature activa y REQ-002 a REQ-005. Las tareas se agrupan por HU P1. | [Análisis de trazabilidad](analyze.md). |
| II. Arquitectura y C# | Mantener C4 de Architecture Engine y consumirlo desde los puntos de diseño. | Cambios y supuestos devueltos como propuesta al documento propietario. |
| III. Credenciales | Validar principal y perfil antes del envío, firma o lectura. | Pares sintéticos, acceso cruzado y examen de salidas de herramientas y registros. |
| IV. Integridad | Guardar intención, resultado incierto y huella del paquete finalizado. | Simulación de reinicio, respuesta perdida y finalización interrumpida. |
| V. Evidencia proporcional | Validación local para reglas puras, integración para estado y límites, una comprobación productiva autorizada para SOAP. | [Matriz de pruebas](#validación-prevista). |

## Artefactos de diseño

- [Investigación y decisiones pendientes](research.md).
- [Contratos MCP de descarga](contracts/mcp-tools.md).
- [Datos y cambios de estado](data-model.md) con enlace a la fuente común y su DER.
- [Guía de verificación operativa](quickstart.md).
- [Modelo de identidad y amenazas](../../docs/30-design/architecture/security-and-identity.md).

## Fases y dependencias

1. **Preparar contratos y límites.** Alinear el WSDL oficial, códigos SAT y la definición de identidad; acordar los puntos abiertos del firmador y el perfil. Preparar datos sintéticos. Dependen de esta definición las piezas reales de custodia y firma.
2. **Construir alta y autorización.** Identificador de perfil, par X.509, custodia, operación permitida y auditoría mínima. Probar denegación con dos perfiles antes de habilitar llamadas al SAT.
3. **Construir solicitud y seguimiento.** Registrar intención de forma durable, devolver el ID oficial, consultar estado y recuperar información tras reiniciar. Un timeout de envío pasa a resultado incierto. Si el contrato no ofrece una consulta por intento sin ID, la resolución se realiza por referencia y evidencia operativa.
4. **Construir descarga y recuperación.** Validar que el paquete pertenezca a la solicitud del perfil, registrar huella y publicar la referencia después de finalizar. Reutilizar paquetes finalizados con identidad y huella verificadas.
5. **Validar el flujo del operador.** Verificar el contrato MCP, evaluar los casos seleccionados y verificar la integración SOAP en un entorno con e.firma autorizada. Documentar el procedimiento de baja, rotación y recuperación, y registrar los resultados.

La separación de proyectos y los nombres concretos de clases se deciden al empezar construcción después de resolver los límites pendientes. La [fuente C4](../../docs/arquitectura/diseno-arquitectonico.md) conserva la ubicación de los componentes propuestos y el código actualmente registrado.

## Validación prevista

| Qué se demuestra | Capa y motivo | Cambio que la justifica | Resultado de salida |
| --- | --- | --- | --- |
| Comparación de titular, par, vigencia y validación de intervalo | Unitaria con datos sintéticos. Las reglas son deterministas. | Registro de perfil y entradas nuevas. | AC01–AC03. Rechazos explícitos y perfil anterior preservado. |
| Aislamiento, persistencia y reingreso, incluidos intentos inciertos | Integración con proveedor simulado y almacén real de prueba. Comprueba fronteras entre procesos y estado persistido. | Conexión nueva entre tool, orquestador y almacenamiento. | AC04–AC05 y AC08–AC09. Reanuda con el mismo ID y el acceso cruzado ni firma ni lee. |
| Asociación, finalización y reutilización del ZIP | Integración de archivos con paquete sintético y fallo inyectado. | Publicación nueva de artefacto. | AC06–AC07. Una referencia autorizada por paquete finalizado. |
| Ruta pública existente y descubrimiento de las nuevas tools | Casos focalizados por MCP si cambia el registro del host. | Nuevas herramientas en el mismo host. | `sat_consultar_cfdi` conserva su contrato y las tools nuevas son descubribles. |
| Token, firma y operaciones del proveedor real | Integración SAT autorizada. El simulador no acredita que SAT acepte la firma. | Primer adaptador autenticado de este proyecto. | Perfil autorizado demuestra solicitud, verificación y recuperación; el expediente guarda códigos y huellas saneados. |

El plan de construcción y su validación real permanecen pendientes de autorización. No se fija un volumen de producción ni un tiempo de respuesta antes de contar con datos del entorno.
