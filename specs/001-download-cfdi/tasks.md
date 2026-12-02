# Tareas de Descarga de CFDI con e.firma

**Origen** [Spec](spec.md) · [Plan](plan.md) · [Contrato MCP](contracts/mcp-tools.md)

Las casillas documentan implementación y comprobaciones locales terminadas. `US1` a `US4` corresponden a HU-01 a HU-04. `[P]` indica trabajo paralelizable una vez disponibles sus dependencias. La política del proyecto conserva el alcance de consulta y recuperación para las verificaciones externas.

## Fase 1. Preparación

- [ ] T001 Confirmar los WSDL de producción aplicables a CFDI, las operaciones y los campos SOAP de autenticación, solicitud, verificación y descarga. Registrar la versión y restricciones en `specs/001-download-cfdi/research.md`. FR-002 a FR-004.
- [ ] T002 [P] Cerrar con el responsable la identidad Windows, el canal administrativo, el acceso entre procesos y la política de datos. Actualizar a través de la autoridad de `docs/arquitectura/diseno-arquitectonico.md`. FR-001, FR-005, FR-006.
- [x] T003 [P] Preparar en `tests/fixtures/download-cfdi/` certificados sintéticos, respuestas SOAP ficticias y ZIP de prueba para los contratos confirmados. FR-001 a FR-006.

## Fase 2. Bases de seguridad y persistencia

- [x] T004 Implementar el modelo de perfil, permisos y resolución del principal en el módulo propuesto `Profiles/`. Evaluar permiso por operación y resolver el RFC en servidor. FR-005.
- [x] T005 [P] Implementar el registro durable de solicitudes y paquetes y sus claves de unicidad en el módulo propuesto `Storage/`, en concordancia con `docs/30-design/architecture/data-model.md`. FR-003, FR-004.
- [x] T006 [P] Incorporar correlación y proyección mínima para acciones autorizadas y denegadas en el módulo propuesto `Audit/`. Revisar las salidas y los errores con datos sintéticos. FR-006.
- [ ] T007 Integrar el proceso de firma y su canal restringido en el módulo propuesto `Signer/`, tras T002 y T004. Evitar operaciones fuera de la descarga permitida. FR-001, FR-005.

## Fase 3. Alta del perfil fiscal, HU-01

- [ ] T008 [US1] Incorporar el alta por canal administrativo local y el cotejo de tipo, fechas, RFC y par de llaves en `Profiles/` y `Signer/`. Preservar la credencial anterior al fallar. FR-001, AC01–AC02.
- [x] T009 [US1] Probar las reglas de alta con certificados sintéticos que coinciden, incompatibles y vencidos en `tests/`. FR-001, AC01–AC02.

## Fase 4. Solicitud y seguimiento, HU-02

- [x] T010 [US2] Implementar el cliente autenticado y la tool de solicitud por periodo y rol en `Cfdi/` y `Tools/`. Asociar intento y acuse sin duplicar una intención conocida. FR-002, FR-003, AC03.
- [x] T011 [US2] Implementar consultas por referencia, listado del perfil y transición incierta en `Cfdi/`, `Storage/` y `Tools/`. Conservar ID y estado al reiniciar. FR-003, AC04–AC05.
- [x] T012 [US2] Verificar ambos roles, reanudación y pérdida de respuesta con proveedor simulado y almacenamiento persistente en `tests/`. FR-002, FR-003, AC03–AC05.

## Fase 5. Paquetes oficiales, HU-03

- [x] T013 [US3] Implementar la recuperación de paquetes vinculados a la solicitud y la publicación tras guardado íntegro en `Cfdi/`, `Storage/` y `Tools/`. Registrar fecha y huella. FR-004, AC06–AC07.
- [x] T014 [US3] Verificar interrupción, paquete malformado y reutilización de uno finalizado en `tests/`. FR-004, AC06–AC07.

## Fase 6. Aislamiento y auditoría, HU-04

- [x] T015 [US4] Comprobar autorización de las referencias en la capa de acceso de `Storage/` y conectar la bitácora mínima con las operaciones de `Tools/`. FR-005, FR-006, AC08–AC09.
- [x] T016 [US4] Verificar dos perfiles, IDs cruzados, apertura denegada y registro sin secretos en `tests/`. FR-005, FR-006, AC08–AC09.

## Fase 7. Validación operativa de descarga

- [x] T017 Verificar descubrimiento de las tools nuevas y compatibilidad de `Tools/CfdiTools.cs` mediante una prueba focalizada del host si cambia `Program.cs`. FR-002 a FR-005.
- [ ] T018 Con aprobación del entorno y perfil, verificar autenticación, solicitud, verificación y recuperación reales. Guardar evidencia saneada en `docs/40-delivery/`. FR-001 a FR-006 y SC-001 a SC-004.
- [x] T019 Completar el runbook de alta, rotación, recuperación y tratamiento de vencidos desde `specs/001-download-cfdi/quickstart.md`. Registrar únicamente procedimientos ejecutados como evidencia para el cierre. FR-001, FR-003, FR-004, FR-006.

## Dependencias

T001 y T002 habilitan contrato y límites. T004–T007 preceden a las historias. El alta habilita el flujo autenticado y el registro durable permite retomar. La recuperación sigue a la verificación del SAT. Las pruebas de aislamiento complementan los controles aplicados en todas las historias. T018 requiere un perfil de prueba autorizado y una implementación comprobada con datos sintéticos.
