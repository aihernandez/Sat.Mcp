# Análisis de consistencia del módulo de descarga CFDI

**Fecha** 2026-11-26 · **Revisión** Agente. Análisis de [spec](spec.md), [plan](plan.md), [tareas](tasks.md), [contratos](contracts/mcp-tools.md) y [constitución](../../.specify/memory/constitution.md), siguiendo la skill de Spec Kit `speckit-analyze`. Se ejecutó el comprobador instalado de prerrequisitos con `-RequireSpec -RequireTasks -IncludeTasks` y localizó la carpeta y sus artefactos.

## Hallazgos

| ID | Categoría | Severidad | Ubicación | Resultado y condición para retomar |
| --- | --- | --- | --- | --- |
| A-01 | Identidad y custodia | Alta | Spec, aclaraciones. Plan, contexto técnico. T002 y T007. | Falta validar con el responsable la cuenta Windows, el operador administrativo y el canal de acceso al firmador. El diagrama C2 define el límite de proceso. Esta decisión bloquea habilitar credenciales reales y cerrar el detalle de seguridad. |
| A-02 | Evidencia de proveedor | Alta | Plan, validación prevista. T001 y T018. | Los ejemplos y contratos documentados permiten preparar el adaptador. Hace falta designar el entorno y perfil autorizado para confirmar firma, autenticación y recuperación reales. |
| A-03 | Datos operativos | Media | Modelo de datos y plan. T002 y T019. | Retención, volumen y respaldo siguen abiertos. El modelo lógico funciona como diseño preliminar. La selección física y el runbook requieren estos datos. |

## Cobertura

| Fuente y requisito de origen | Historia y aceptación | Requisito funcional | Tareas que desarrollan o comprueban | Evidencia o pendiente |
| --- | --- | --- | --- | --- |
| REQ-002 · [Alta local del certificado](../../docs/casos-de-uso-y-certificados.md#ejemplo-b-alta-local-de-efirma-para-descargar-facturas) | HU-01 · AC01–AC02 | FR-001 | T002, T003, T007, T008, T009 | Modelo de identidad definido como propuesta. Pruebas futuras. |
| REQ-003 · [Solicitud SAT](research.md#decisiones-de-trabajo) | HU-02 · AC03 | FR-002 | T001, T003, T010, T012, T017 | Contrato de entrada y rol enlazados. Validación futura. |
| REQ-003 · [Seguimiento y continuidad](data-model.md) | HU-02 · AC04–AC05 | FR-003 | T005, T010, T011, T012, T019 | Transición de envío incierto y reingreso cubiertas. |
| REQ-004 · [Rutas y trazabilidad](../../docs/30-design/architecture/data-model.md#reglas-de-consistencia) | HU-03 · AC06–AC07 | FR-004 | T005, T013, T014, T019 | Publicación del ZIP y huella especificadas. |
| REQ-005 · [Aislamiento de acceso](../../docs/30-design/architecture/security-and-identity.md) | HU-04 · AC08 | FR-005 | T004, T007, T015, T016 | Caso cruzado con dos perfiles definido. |
| REQ-005 · [Auditoría mínima](../../docs/30-design/architecture/security-and-identity.md) | HU-04 · AC09 | FR-006 | T006, T015, T016, T019 | Contrato y criterios de exclusión de secretos definidos. |

## Conclusión

Los **6 requisitos funcionales, 9 criterios de aceptación y 4 criterios de éxito** tienen tareas asociadas o un caso de validación identificado. Las **19 tareas de construcción y verificación de software** quedan abiertas. No se observó una contradicción con la constitución en los artefactos revisados. El análisis comprueba cobertura documental y deja la especificación en **Borrador** por A-01, con la integración real pendiente por A-02.

La siguiente actividad documental es resolver las identidades y la custodia con el responsable, y actualizar las partes dependientes. La comprobación de firma ante el SAT corresponde a la implementación posterior y a su entorno autorizado.
