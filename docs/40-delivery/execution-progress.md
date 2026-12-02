# Registro de ejecución de Sat.Mcp

## Adopción del 26 de noviembre de 2026

- **Límite:** [política de ejecución](../20-planning/execution-policy.md). Inicialización documental del proyecto existente.
- **Resultado:** Base de adopción, requisitos, releases y detalle documental del piloto disponibles. El piloto queda en Borrador y la feature en Pendiente mientras se valida la decisión de seguridad.
- **Actividad siguiente autorizada:** Revisar la propuesta y resolver la identidad Windows del firmador, administradores y canal de acceso con la autoridad arquitectónica.

| Etapa | Resultado y evidencia |
| --- | --- |
| Adopción | [Catálogo](../README.md), [perfil propuesto](../../sdlc.toml), [requisitos](../10-discovery/requirements.md), [releases](../20-planning/releases.md) y [plan de proyecto](../20-planning/project-plan.md). `profiles.py validate` y `resolve` comprobaron perfil `tool` y seguimiento completo. |
| Preparación de Spec Kit | CLI 1.0.12 configurada para Codex con scripts PowerShell. Se instaló el preset `sdlc-es` y `preset resolve spec-template` lo resolvió como fuente activa. Se instaló la extensión `bug` 1.0.0. [Constitución](../../.specify/memory/constitution.md) en borrador. |
| Specify | `status.py --ready 'Descargar CFDI con e.firma'` permitió crear la spec. `create-new-feature.ps1` generó la carpeta y el selector de feature. [Spec](../../specs/001-download-cfdi/spec.md) y [checklist](../../specs/001-download-cfdi/checklists/requirements.md). |
| Clarify | `check-prerequisites.ps1 -Json -PathsOnly` resolvió la carpeta. La revisión de fuentes identificó el alcance delimitado y conservó las [aclaraciones](../../specs/001-download-cfdi/spec.md#aclaraciones). |
| Plan | `setup-plan.ps1 -Json` generó la plantilla. [Plan técnico](../../specs/001-download-cfdi/plan.md), [investigación](../../specs/001-download-cfdi/research.md), [contrato](../../specs/001-download-cfdi/contracts/mcp-tools.md), [datos](../../specs/001-download-cfdi/data-model.md) y [guía de verificación](../../specs/001-download-cfdi/quickstart.md). El DER se generó desde DBML con el renderer local del paquete. |
| Tasks | `setup-tasks.ps1 -Json` localizó plantillas y artefactos. Las [19 tareas](../../specs/001-download-cfdi/tasks.md) permanecen sin ejecutar. |
| Analyze | `check-prerequisites.ps1 -Json -RequireSpec -RequireTasks -IncludeTasks` resolvió insumos. El [informe](../../specs/001-download-cfdi/analyze.md) registra revisión de cobertura, constitución y decisiones abiertas. |
| Línea base comprobada | [Evidencia previa de la consulta pública](baseline-public-cfdi.md), reutilizada para este trabajo. |
| Cierre documental | `status.py --check` y `status.py --write` terminaron correctamente. El [estado generado](../99-generated/status.json) registra 0 de 19 tareas del piloto. Se revisaron los enlaces locales y la trazabilidad de 21 requisitos, 21 historias de producto, 4 historias del piloto, 9 criterios de aceptación y 6 requisitos funcionales. |

## Decisiones abiertas

| Pregunta | Parte dependiente | Siguiente evidencia |
| --- | --- | --- |
| ¿Qué cuenta, administradores y canal local habilitan al firmador? | Diseño final de custodia y acceso a e.firma real. | Decisión revisada con el responsable y coherente con C2. |
| ¿Qué perfil autorizado se usará en la prueba con el SAT? | Comprobación real del piloto y tratamiento del resultado. | Perfil, operador y entorno designados. |
| ¿Qué volumen, retención y recuperación se esperan? | Selección física de persistencia, respaldo y operación. | Baseline operativo y política del responsable. |

## Cierre de esta ejecución

El [informe de análisis](../../specs/001-download-cfdi/analyze.md) fija el límite de la verificación documental. La clasificación se conserva propuesta para revisión. La release activa, las tareas de construcción y la integración autenticada quedan abiertas.

## Cambio de alcance del 27 de noviembre de 2026

La [política de ejecución](../20-planning/execution-policy.md) incorpora la instrucción de entregar una versión completa. La [especificación de producto](../30-design/product-spec.md) vincula 21 requisitos, 51 herramientas, ocho skills y recursos y prompts con su aceptación. El [plan](../20-planning/project-plan.md) ordena los módulos dentro de una sola versión.

La consulta pública mantiene su [evidencia](baseline-public-cfdi.md). El resto del alcance sigue abierto. La [spec de descarga CFDI](../../specs/001-download-cfdi/spec.md) se conserva como detalle técnico de un módulo y sus tareas pendientes continúan en el seguimiento. Las decisiones de acceso a SAT, PAC y canales sectoriales se aplican a los módulos correspondientes.

Se regeneró el [estado de la versión](../99-generated/status.json). La comprobación documental verificó una release activa, los 21 requisitos, la cobertura de las 51 herramientas y las ocho skills. Se adelantó la [revisión de fuentes públicas de T001](../../specs/001-download-cfdi/research.md#contratos-públicos-para-continuar-t001). T001 continúa con el contraste de los WSDL y T002 con la decisión sobre el firmador. El cierre de la versión requiere evidencia de aceptación operativa.

## Primera construcción del alcance de lectura

La [frontera de lectura fiscal](../30-design/read-only-boundary.md) se documentó antes de registrar herramientas. La construcción avanzó en H-006 y H-015. La autenticación y las descargas reales quedan pendientes de una credencial autorizada disponible en el entorno local y del adaptador de descarga.

| Comprobación | Qué demuestra y resultado |
| --- | --- |
| [Pruebas de lectura](../../tests/Sat.Mcp.UnitTests/Cfdi/CfdiXmlReaderTests.cs) | Se prueban mapeo de atributos, conservación de CFDI anteriores, rechazo de DTD, espacios de nombres ajenos y referencias externas a la bandeja. |
| [Pruebas del catálogo](../../tests/Sat.Mcp.UnitTests/Documents/SatDocumentCatalogTests.cs) | Acreditan las cuatro guías de recuperación y el rechazo de claves de escritura, publicación o apertura de notificaciones. |
| Compilación Release y ejecución del [proyecto xUnit](../../tests/Sat.Mcp.UnitTests/Sat.Mcp.UnitTests.csproj) | Compilaron la aplicación y las pruebas con cero errores y advertencias. La ejecución directa del ensamblado con MTP completó 14 casos exitosos. |
| MCP por stdio | El servidor anunció las tres herramientas con indicación de lectura. La llamada de 32-D devolvió la ficha oficial, la clave de notificación fue rechazada y se comprobó la lectura local de CFDI 4.0. |
| Consulta pública de un CFDI | El servidor usó los campos de verificación obtenidos del XML y recibió un acuse del SAT. El detalle fiscal permanece en el entorno local autorizado. |

### Revisión de efectos fiscales en pruebas

Se verificó en local el código de los 14 casos xUnit, los métodos que ejercitan, las tres herramientas MCP registradas y los 13 archivos `.http`. Las pruebas xUnit usan XML sintético y consultas en memoria al catálogo. La colección contiene una consulta pública y doce solicitudes de autenticación y recuperación de CFDI o retenciones con URL y acciones SOAP fijas; los valores sensibles se referencian por variable. Esta revisión no cargó llaves ni tokens y no envió ninguna de las solicitudes al SAT.

### Contrato SOAP de la consulta pública

Se contrastó el cliente con el [WSDL y el esquema del SAT](https://www.sat.gob.mx/minisitio/Factura/documentos/cancelacion/consulta_cfdi.pdf). La [prueba de solicitud](../../tests/Sat.Mcp.UnitTests/Cfdi/SatCfdiClientTests.cs) valida la URL, POST, `SOAPAction`, SOAP 1.1, `expresionImpresa` y el uso público sin autorización HTTP. Dos casos nuevos reprodujeron que `xsi:nil="true"` y `xsi:nil="1"` llegaban como texto vacío. Se corrigió el mapeo para devolver `null` y preservar los demás campos del acuse.

La compilación Release terminó con cero advertencias y errores. Los tres casos de `SatCfdiClientTests` pasaron con un transporte en memoria. Se reutilizó la evidencia anterior de la consulta real; esta comprobación no utilizó credenciales ni realizó llamadas al SAT.

## Construcción de la descarga y del archivo local

La [estructura de código y datos](local-operation.md) reúne el servidor, el firmador, SQLite, las herramientas, los recursos y los ocho [paquetes de skills](../../skills/README.md). El firmador usa una lista fija de operaciones SOAP de recuperación y la cuenta del operador se autoriza antes de acceder a solicitudes o archivos de un perfil.

| Área | Evidencia |
| --- | --- |
| Cliente SOAP y certificado | [Pruebas del firmador](../../tests/Sat.Mcp.Signer.UnitTests/Signing/SatDownloadSoapClientTests.cs) y [alta sintética](../../tests/Sat.Mcp.Signer.UnitTests/Credentials/CredentialIdentityTests.cs). Sirven para revisar las firmas, tipos de operación, rechazo de llaves ajenas y caducidad. |
| Solicitudes, paquetes y archivo | [Pruebas de SQLite y documentos](../../tests/Sat.Mcp.IntegrationTests/Cfdi/DownloadCoordinatorTests.cs) cubren reanudación, cortes, archivo íntegro, autorización cruzada, duplicados, conciliación y CSV. |
| Validación y datos públicos | Se instalaron cinco XSD oficiales y se comprobó la validación local de CFDI 4.0 con Timbre Fiscal Digital. Se comprobó la clave `03` del catálogo de formas de pago. El listado 69-B Bis se sincronizó por GET público y se consultó localmente con un RFC sintético. |
| Protocolo | La sesión stdio anunció 17 herramientas, tres prompts, un recurso fijo y cuatro plantillas. El servidor rechazó pedir una descarga con un perfil sin configurar. |
| Ejecución | Release compiló sin errores ni advertencias. Pasaron 19 casos unitarios del servidor, 11 de integración local y 10 del firmador. Ninguno utilizó claves fiscales reales. |

El flujo autenticado sigue pendiente de una credencial disponible en el entorno local, dos cuentas Windows designadas y una verificación operativa del canal. Quedan pendientes los adaptadores o contratos de los demás módulos autorizados del catálogo general, incluido el acceso programático a otros documentos de portal. Los flujos que producen efectos fiscales permanecen excluidos por la política del proyecto.
