# Arquitectura de Sat.Mcp

Diseño preliminar con Architecture Engine para consultar CFDI, recuperar comprobantes con e.firma y conciliar documentos por perfil. Las vistas siguen los niveles del [modelo C4 de Simon Brown](https://c4model.com/introduction). La presentación adopta las tarjetas y conexiones del ejemplo local de [Architecture Engine](../../../../ArchitectureEngine/demo/assets/components.png). Las vistas propuestas sirven para revisar límites, contratos y decisiones.

## 1. Alcance y fuentes

| ID | Fuente | Contribución y estado |
| --- | --- | --- |
| `SRC-SATMCP-CODIGO` | [Inicio del servidor](../../src/Sat.Mcp/Program.cs), [tool](../../src/Sat.Mcp/Tools/CfdiTools.cs), [cliente SOAP](../../src/Sat.Mcp/Cfdi/SatCfdiClient.cs) y [resultado](../../src/Sat.Mcp/Cfdi/ConsultaCfdiResult.cs) | Evidencia directa de la aplicación .NET, transporte stdio y consulta pública. |
| `SRC-SATMCP-DISENO` | [Inventario de herramientas, skills y recursos](../diseno-mcp.md) · [Casos de uso y certificados](../casos-de-uso-y-certificados.md) | Requisitos y propuestas de perfiles, firmador, recuperación, documentos y conciliación. |
| `SRC-C4` | [Modelo C4](https://c4model.com/introduction) | Método para delimitar y ampliar el modelo en cada vista. |
| `SRC-OWNER-DIAGRAM-STYLE` | [Referencia de componentes](../../../../ArchitectureEngine/demo/diagrams/components.drawio) · [Exportación de referencia](../../../../ArchitectureEngine/demo/assets/components.png) | Presentación reutilizada. Sus sistemas, tecnologías y decisiones pertenecen a su propio caso. |
| `SRC-SAT-SOAP` | [Consulta pública](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175223997&ssbinary=true) · [Solicitud y autenticación](https://www.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175195160&ssbinary=true) · [Verificación](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175779527&ssbinary=true) | Base para las operaciones del adaptador público y del flujo autenticado propuesto. |

El escenario de diseño es **un equipo Windows y un cliente MCP local**. Puede contener varios perfiles fiscales autorizados. El proceso firmador cuenta como contenedor propuesto porque su identidad Windows y el acceso a llaves constituyen un límite de proceso. La disponibilidad, el volumen de CFDI, la retención obligatoria y el eventual acceso multiusuario siguen abiertos. La integración con PAC, VUCEM, ANAM y otros servicios sectoriales se considera una ampliación del catálogo cuando exista habilitación y alcance propios.

## 2. Vistas C4

El [modelo semántico](diagrams/model.yaml) es la fuente de elementos y relaciones. Cada fuente draw.io es editable y define la presentación de su vista. PNG y SVG derivan de draw.io. Azul continuo indica una relación existente. Morado y verde discontinuos indican relaciones propuestas, con verde para persistencia. El C4 documenta las clases observadas de la consulta pública.

| Nivel | Pregunta que responde | Editable y exportaciones |
| --- | --- | --- |
| **C1 · Contexto** | ¿Quién usa Sat.Mcp y qué servicios del SAT cruza? | [draw.io](diagrams/c1-contexto.drawio) · [PNG](assets/c1-contexto.png) · [SVG](assets/c1-contexto.svg) |
| **C2 · Contenedores** | ¿Qué procesos y almacenes conforman los límites técnicos y de credenciales? | [draw.io](diagrams/c2-contenedores.drawio) · [PNG](assets/c2-contenedores.png) · [SVG](assets/c2-contenedores.svg) |
| **C3 · Componentes** | ¿Cómo colaboran las responsabilidades dentro del servidor Sat.Mcp? | [draw.io](diagrams/c3-componentes.drawio) · [PNG](assets/c3-componentes.png) · [SVG](assets/c3-componentes.svg) |
| **C4 · Código** | ¿Qué clases existentes implementan la consulta pública? | [draw.io](diagrams/c4-codigo.drawio) · [PNG](assets/c4-codigo.png) · [SVG](assets/c4-codigo.svg) |

## 3. Decisiones propuestas

| Decisión | Alternativas y criterio | Dato que podría cambiarla |
| --- | --- | --- |
| **Transporte local** | Mantener MCP por stdio en la primera etapa. Streamable HTTP sirve cuando operadores remotos necesitan sesiones e identidad propias. | Acceso simultáneo, operación desde otros equipos o cliente que requiera HTTP. |
| **Aislamiento de e.firma** | Separar el firmador y el administrador del proceso que atiende al agente. Custodiar la llave con protección Windows bajo la cuenta del firmador y autorizar operaciones concretas de SAT. Una librería dentro del host reduce piezas, pero comparte la identidad de proceso con el cliente que lo lanza. | Política de custodia, gestión de cuentas Windows, requisito de firma remota o servicio administrado. |
| **Persistencia de descargas** | Conservar ZIP original por fecha e ID de solicitud. Indexar por perfil, familia, rol, mes de emisión y UUID. Evaluar índice embebido frente a una base compartida con volumen y concurrencia medidos. | Volumen de XML, procesamiento concurrente y plazo de retención o recuperación. |

### Flujo crítico propuesto

**Operador → Codex → Entrada MCP → comprobación de perfil → Orquestador de descargas → Firmador SAT → SAT.** El servidor guarda el ID oficial y conserva estado y metadatos por perfil. Cuando el SAT devuelve los IDs de paquete, el firmador recupera el contenido autorizado. El MCP guarda el original, importa XML y abre resultados mediante referencias con permisos. Si un intento de solicitud termina con resultado incierto, el orquestador conserva el intento y reconcilia lo ocurrido antes de iniciar otro.

## 4. Documentos necesarios para completar el diseño

| Prioridad | Documento | Contenido para Sat.Mcp | Qué falta decidir o comprobar |
| --- | --- | --- | --- |
| 1 | **Requisitos y escenarios de calidad** | Alcance del primer incremento, roles, flujos y criterios verificables. Incluir aislamiento fiscal, reanudación, recuperación y límites. | Número de perfiles y operadores, volumen de comprobantes, retención, respaldo y recuperación. |
| 1 | **Contratos MCP y SAT** | Esquemas JSON, catálogo de errores y permisos por operación. Especificaciones SOAP para autenticación, solicitud, verificación y descarga de CFDI y retenciones. | Contratos vigentes por familia, versiones MCP de clientes objetivo y respuesta ante estado incierto. |
| 1 | **Diseño de seguridad e identidad** | Modelo de amenazas y matriz operador → perfil → operación. Custodia, alta, rotación, revocación, firma restringida y auditoría. | Cuenta del firmador, mecanismo local de IPC, acceso del administrador y requisitos de revocación. |
| 1 | **Modelo de datos, archivos y ciclo de descarga** | Entidades de perfil, solicitud, paquete, comprobante y evento. Máquina de estados SAT, reanudación, duplicados, manifiestos y rutas por perfil. | Tamaño y frecuencia de paquetes, índices requeridos y retención de originales y exportes. |
| 2 | **Registro de decisiones arquitectónicas (ADR)** | Formalizar el transporte, aislamiento del firmador y persistencia con alternativas y criterios de revisión. | Aceptación de las decisiones propuestas en este documento. |
| 2 | **Plan de pruebas y evidencia** | Pruebas focalizadas de validación X.509, permisos cruzados, reanudación, importación idempotente y contrato SOAP. Reservar la prueba con e.firma autorizada para la integración necesaria. | Entorno y credencial de prueba autorizados, resultados esperados y condiciones de seguridad. |
| 2 | **Runbook de operación local** | Instalación, diagnóstico, alta y rotación de e.firma, restauración de almacenamiento y tratamiento de solicitudes vencidas. | Operador responsable, política de respaldos y procedimiento de recuperación aprobado. |
| **Si se comparte el servicio** | **Despliegue, operación y costos** | Topología por ambiente, identidad, almacenamiento, telemetría y estimación. En un perfil Azure, evaluar los artefactos exigidos por Architecture Engine. | Plataforma, región, carga común y requisitos de disponibilidad. |

## 5. Estado de revisión

Este paquete cubre las cuatro vistas estructurales y el mapa de documentos. Las decisiones y los componentes nuevos son propuestas. La validación de diagramas comprueba el modelo, los conectores, las etiquetas y la integridad de las exportaciones. La aceptación operativa de la descarga autenticada y las pruebas con e.firma corresponden a la siguiente implementación.
