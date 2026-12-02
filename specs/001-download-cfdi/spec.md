# Especificación de Descarga de CFDI con e.firma

**Carpeta** `specs/001-download-cfdi` · **Creada** 2026-11-26 · **Estado** En construcción, validación operativa pendiente

**Release** [Release 1 — Versión completa de Sat.Mcp](../../docs/20-planning/releases.md#release-1--versión-completa-de-satmcp)

**Requisitos de origen** [REQ-002, REQ-003, REQ-004 y REQ-005](../../docs/10-discovery/requirements.md#requisitos)

**Autoridad arquitectónica** [Sat.Mcp en Architecture Engine](../../docs/arquitectura/diseno-arquitectonico.md). Los cambios en límites de proceso y custodia se revisan con esa autoridad.

**Entrada** El operador autorizado debe poder pedir sus CFDI emitidos o recibidos por periodo, retomar la solicitud y recuperar paquetes oficiales desde el perfil local.

## Historias de usuario y pruebas

### HU-01. Registrar un perfil fiscal (P1)

Como administrador fiscal, quiero vincular la e.firma del titular a su perfil para habilitar la descarga de sus CFDI. **Origen** REQ-002. **Prueba independiente** Alta con un par de prueba válido y comparación contra pares no coincidentes.

- **AC01.** Dado un administrador autorizado, un certificado vigente del tipo aplicable y su llave correspondiente, cuando registra el perfil, entonces el servidor muestra un identificador de perfil, titular enmascarado y fechas de vigencia, y deja disponible el perfil para autenticación.
- **AC02.** Dado un RFC distinto, un par no coincidente o un certificado vencido o inválido, cuando se intenta vincular, entonces el alta se rechaza y la credencial anterior, si existe, conserva su estado.

### HU-02. Solicitar y retomar CFDI por periodo (P1)

Como operador fiscal, quiero solicitar CFDI emitidos o recibidos y consultar su progreso desde otra sesión para dar continuidad al trámite. **Origen** REQ-003. **Prueba independiente** Solicitar con un proveedor simulado y reiniciar el servidor antes de retomar el ID.

- **AC03.** Dado permiso sobre el perfil y un periodo válido, cuando el operador solicita CFDI emitidos o recibidos, entonces la respuesta incluye el resultado y, si el SAT la acepta y lo proporciona, el ID oficial asociado con el rol y el periodo.
- **AC04.** Dado un ID conocido, cuando se reabre el cliente y se consulta con el mismo perfil autorizado, entonces se recupera la misma solicitud. El resultado diferencia aceptada, en proceso, terminada, error, rechazada o vencida, según la fuente que lo informa.
- **AC05.** Dado un corte de red después de un envío que pudo generar solicitud, cuando el operador retoma la operación, entonces ve el estado incierto y la referencia local. El servidor conserva el intento para reconciliarlo antes de repetir el efecto.

### HU-03. Recuperar los paquetes oficiales (P1)

Como operador fiscal, quiero conservar los ZIP de mi solicitud para recuperarlos con su origen y evidencia de guardado. **Origen** REQ-004. **Prueba independiente** Usar el paquete documentado por un SAT simulado, interrumpir una escritura y repetir sobre uno finalizado.

- **AC06.** Dada una solicitud autorizada con IDs de paquetes, cuando el operador descarga un paquete disponible, entonces recibe una referencia protegida al ZIP finalizado y los datos de procedencia de solicitud, paquete, fecha y huella.
- **AC07.** Dado un ZIP parcial, no válido o vencido, cuando se intenta recuperarlo, entonces el sistema muestra la condición y conserva la trazabilidad. Un reingreso para el mismo paquete finalizado devuelve su referencia vigente.

### HU-04. Limitar y auditar el acceso fiscal (P1)

Como responsable fiscal, quiero que cada operador acceda solo a los perfiles y documentos habilitados para poder explicar qué operaciones se ejecutaron. **Origen** REQ-005. **Prueba independiente** Preparar dos perfiles y cruzar sus IDs y referencias.

- **AC08.** Dado un perfil ajeno, cuando alguien intenta registrar su credencial, iniciar una solicitud, consultar su ID, descargar su ZIP o abrir una referencia, entonces la operación queda denegada antes de llamar al SAT o entregar datos privados.
- **AC09.** Dadas una operación autorizada y una denegada, cuando se consulta la bitácora con permiso, entonces muestra actor, operación, fecha, resultado y referencia de correlación. Las respuestas y registros excluyen contraseñas, llaves, tokens y contenido fiscal completo.

## Requisitos

- **FR-001** Vincular un perfil fiscal con una e.firma válida tras comprobar tipo, vigencia, titular y par de llaves. REQ-002, HU-01, AC01–AC02.
- **FR-002** Solicitar CFDI emitidos o recibidos por un intervalo válido. Derivar el RFC solicitante de la configuración autorizada. REQ-003, HU-02, AC03.
- **FR-003** Conservar intención, ID oficial disponible y estado de cada solicitud de forma reanudable. Distinguir resultado incierto y evitar duplicar su efecto. REQ-003, HU-02, AC04–AC05.
- **FR-004** Recuperar los ZIP oficiales que el SAT ofrezca y devolver referencias solo a paquetes finalizados y trazables. REQ-004, HU-03, AC06–AC07.
- **FR-005** Verificar la autorización de cada operación y objeto bajo su perfil. REQ-005, HU-04, AC08.
- **FR-006** Mantener registro de acciones y resultados con salida mínima y sin secretos. REQ-005, HU-04, AC09.

### Casos límite

- Periodo vacío o invertido, perfil deshabilitado, certificado incorrecto y expiración de credencial o token durante una operación.
- Respuesta aceptada sin paquetes todavía, terminada sin paquetes disponibles, rechazo fiscal, folio vencido, error de proveedor y resultado indeterminado tras pérdida de comunicación.
- Solicitud o paquete repetido, respuesta ausente, ZIP parcial o no válido e intento de leer un objeto de otro perfil.

### Entidades clave

Perfil fiscal, permiso, solicitud de descarga, paquete y evento de auditoría. Sus relaciones viven en el [modelo de datos](../../docs/30-design/architecture/data-model.md).

## Criterios de éxito

- **SC-001** Los casos positivo y negativos de alta dejan el estado observable indicado en AC01 y AC02.
- **SC-002** Un operador autorizado completa una solicitud como emisor y otra como receptor, y puede recuperar sus IDs tras reabrir el cliente.
- **SC-003** Una descarga interrumpida conserva su trazabilidad y una recuperación repetida del mismo paquete finalizado devuelve una sola referencia publicada.
- **SC-004** Los casos de acceso cruzado no producen llamadas al SAT ni entregas privadas. La bitácora conserva el resultado sin secretos.

## Fuera de alcance

Timbrado, cancelación, retenciones, carga de portal, descarga por folio individual, importación de XML al índice, conciliación, reportes y operación remota. El primer alcance entrega ZIP oficiales de CFDI por periodo. Las demás capacidades de la versión pertenecen a los módulos de la [especificación de producto](../../docs/30-design/product-spec.md).

## Módulos relacionados

Incorporar la familia retenciones y el análisis de comprobantes mediante sus features de la misma versión. El catálogo documenta también opciones de metadatos y búsqueda futura. Esta spec no cambia la consulta pública de la línea base.

## Supuestos

Primera entrega en un equipo Windows con Codex por stdio. Perfil de prueba real, volumen operativo y política de conservación aún pendientes. Las pruebas simuladas usan datos sintéticos.

## Aclaraciones

### Sesión 2026-11-26

- **Resuelto por fuentes:** módulo de recuperación de CFDI, roles emisor y receptor, periodo, ZIP original y recuperación por identificador. El registro, la autorización y el vínculo con el certificado derivan de REQ-002 a REQ-005 y de los C4.
- **Resuelto como regla propuesta:** una solicitud cuyo envío es incierto conserva su referencia y pasa a conciliación operativa. La verificación de una solicitud SAT exige su ID oficial. El diseño contempla resolver un intento sin ID por evidencia del operador antes de crear otro.
- **Pendiente para decisión de seguridad:** designar identidad Windows del firmador, administradores y mecanismo de comunicación autorizado. Bloquea la habilitación de credenciales reales y los pasos técnicos de acceso entre procesos. Se mantiene el límite de proceso de C2.
- **Pendiente para verificación y operación:** entorno y perfil autorizado de prueba, tamaño esperado y política de retención. Bloquea la comprobación real y el cierre operativo. Permite completar contratos, fixtures y diseño preliminar.
