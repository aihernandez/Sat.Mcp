# Sat.Mcp

![C#](https://img.shields.io/badge/C%23-512BD4?logo=dotnet&logoColor=white)
![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)
![MCP por stdio](https://img.shields.io/badge/MCP-stdio-1F6FEB)

Sat.Mcp es un servidor local del Model Context Protocol (MCP) para consultar el estado de
comprobantes fiscales digitales por Internet (CFDI) ante el SAT de México, leer y validar sus XML,
y recuperar y conciliar CFDI y retenciones de perfiles fiscales autorizados. Se ejecuta en Windows
y se conecta a Codex u otro cliente MCP mediante `stdio`.

La consulta pública funciona sin e.firma. La descarga masiva requiere un perfil autorizado
y un firmador local de Windows que administra la e.firma. Los ZIP, XML y reportes se conservan
en el equipo del operador. El alcance fiscal cubre consulta y recuperación de documentos existentes.
[Guía de operación local](docs/40-delivery/local-operation.md) · [Alcance de lectura](docs/30-design/read-only-boundary.md)

## Ejecutar y conectar

Desde la raíz del repositorio, compila con el SDK de .NET 11. El ejemplo usa el SDK local
en `.dotnet`. Si tienes el SDK instalado en el sistema, usa `dotnet`.

```powershell
.\.dotnet\dotnet.exe build --configuration Release
```

Para registrar el servidor en Codex, ejecuta estos comandos desde la misma carpeta y abre
una sesión nueva. Si usas el SDK del sistema, asigna `(Get-Command dotnet).Source` a `$dotnet`.
[Documentación de Codex MCP](https://developers.openai.com/codex/mcp)

```powershell
$dotnet = (Resolve-Path '.\.dotnet\dotnet.exe').Path
$server = (Resolve-Path '.\bin\Release\net11.0\Sat.Mcp.dll').Path
codex mcp add sat -- $dotnet $server
```

Para otro cliente MCP, configura `stdio` con la ruta absoluta a `dotnet` como comando
y la ruta absoluta a `Sat.Mcp.dll` como argumento. La consulta pública requiere salida HTTPS
al host `consultaqr.facturaelectronica.sat.gob.mx` por el puerto 443.

## Skills y herramientas MCP

Las ocho skills de Codex guían las tareas del operador. La tabla vincula cada skill con las
herramientas y recursos disponibles. El servidor registra 17 herramientas MCP. El catálogo de la
release contempla 51 y detalla la cobertura de los demás módulos.
[Índice de skills](skills/README.md) · [Catálogo de producto](docs/30-design/product-spec.md)

### Comprobantes fiscales

| Skill | Herramientas y uso |
| --- | --- |
| [Verificar comprobantes](.agents/skills/sat-verificar-comprobantes/SKILL.md) | `sat_consultar_cfdi` consulta estado y cancelación ante el SAT. `sat_leer_xml_cfdi` extrae datos. `sat_validar_estructura_cfdi` valida contra XSD. `sat_buscar_claves_catalogo` busca claves del XSD instalado. `sat_inspeccionar_certificado` revisa titular, RFC y vigencia de un certificado público. |
| [Recuperar comprobantes](.agents/skills/sat-recuperar-comprobantes/SKILL.md) | `sat_solicitar_descarga` abre una solicitud por periodo, `sat_listar_solicitudes` lista folios locales, `sat_consultar_descarga` verifica el estado y `sat_descargar_paquete` recupera el ZIP. |
| [Conciliar y reportar](.agents/skills/sat-conciliar-y-reportar/SKILL.md) | `sat_importar_paquete` incorpora XML al archivo privado, `sat_buscar_comprobantes` consulta ese archivo, `sat_conciliar_comprobantes` coteja registros y `sat_exportar_comprobantes` exporta diferencias en CSV. |
| [Operar facturación](.agents/skills/sat-operar-facturacion/SKILL.md) | Usa `sat_consultar_cfdi` para revisar el estado de una factura existente. La consulta de relaciones depende de la cobertura del canal. |

### RFC, trámites y canales sectoriales

| Skill | Herramientas y uso |
| --- | --- |
| [Revisar RFC y proveedores](.agents/skills/sat-revisar-rfc-y-proveedores/SKILL.md) | `sat_sincronizar_datos_publicos` actualiza la copia local de listados del SAT y `sat_consultar_listados_rfc` busca un RFC e informa el corte disponible. |
| [Asistir trámites](.agents/skills/sat-asistir-tramites/SKILL.md) | `sat_encontrar_tramite` indica el canal oficial para recuperar la Opinión 32-D, la Constancia de Situación Fiscal o los acuses de RFC y de declaraciones presentadas. |
| [Operar integraciones sectoriales](.agents/skills/sat-operar-integraciones-sectoriales/SKILL.md) | Consulta `sat://cobertura` para orientar la recuperación de acuses. El acceso depende del canal y del perfil habilitado. |

### Administración

| Skill | Herramientas y uso |
| --- | --- |
| [Administrar integración](.agents/skills/sat-administrar-integracion/SKILL.md) | Consulta `sat://cobertura` para conocer los perfiles y usa `sat_diagnosticar_integracion` para revisar su bitácora local autorizada. |

### Recursos y prompts

- **Recursos** `sat://cobertura`, `sat://tramites/{clave}`, `sat://catalogos/{catalogo}/{version}`, `sat://descargas/{id}/acuse` y `sat://descargas/{id}/paquetes/{package}`.
- **Prompts** `verificar_factura`, `conciliar_periodo` y `revisar_cancelacion`.

## Primera consulta

Llama a `sat_consultar_cfdi` con el UUID del timbre, los RFC de emisor y receptor, el total exacto
como texto con punto decimal y los últimos ocho caracteres del atributo `Sello`. Si tienes el XML,
puedes pasar su contenido a `sat_leer_xml_cfdi` o colocar `<UUID>.xml` en
`%LOCALAPPDATA%/Sat.Mcp/inbox/` y usar `sat://archivos/<UUID>` como referencia de archivo.

Ejemplo con un folio ficticio y RFC genéricos. El acuse esperado es `N - 602` con estado `No Encontrado`.

```json
{
  "uuid": "660bc9f1-e23b-43d4-adff-7cd2e348432c",
  "rfcEmisor": "XAXX010101000",
  "rfcReceptor": "XEXX010101000",
  "total": "25.50",
  "ultimosOchoDelSello": "QWJjZA=="
}
```

La respuesta conserva el código y estado que reporta el SAT, la información de cancelación
y `ValidacionEFOS` cuando esos campos vienen en el acuse.
[Contrato SOAP del SAT](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461175223997&ssbinary=true) · [Especificación del QR](https://wwwmat.sat.gob.mx/cs/Satellite?blobcol=urldata&blobkey=id&blobtable=MungoBlobs&blobwhere=1461176205015&ssbinary=true)

## Verificación y documentación

- **Consulta pública** comprobada contra el SOAP del SAT con datos ficticios. [Evidencia](docs/40-delivery/baseline-public-cfdi.md) · [Solicitudes `.http`](tests/http/sat/README.md)
- **Descarga autenticada** comprobada con pruebas locales y datos sintéticos. La comprobación con e.firma sigue pendiente. [Operación local](docs/40-delivery/local-operation.md#evidencia-y-acceso-real) · [Registro de ejecución](docs/40-delivery/execution-progress.md)
- **Desarrollo** y estado de la entrega. [Mapa documental](docs/README.md) · [Arquitectura C4](docs/arquitectura/diseno-arquitectonico.md) · [Requisitos](docs/10-discovery/requirements.md) · [Releases](docs/20-planning/releases.md)
