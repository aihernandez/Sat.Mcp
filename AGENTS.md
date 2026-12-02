# Sat.Mcp — instrucciones para agentes

Servidor MCP local para consultar CFDI y, en entregas futuras, recuperar y organizar documentos fiscales de perfiles autorizados.

@MEMORY.md

| Trabajo | Fuente que debes abrir |
| --- | --- |
| Entender el proyecto y sus fuentes | [Catálogo documental](docs/README.md) y [memoria](MEMORY.md) |
| Elegir o reanudar trabajo | [Política de ejecución](docs/20-planning/execution-policy.md), [registro](docs/40-delivery/execution-progress.md) y [releases](docs/20-planning/releases.md) |
| Definir o revisar comportamiento | [Requisitos e historias](docs/10-discovery/requirements.md) y [especificación de producto](docs/30-design/product-spec.md) y [Spec Kit de descarga](specs/001-download-cfdi/spec.md) |
| Diseñar o cambiar una frontera | [Arquitectura de Architecture Engine](docs/arquitectura/diseno-arquitectonico.md), [seguridad](docs/30-design/architecture/security-and-identity.md) y [modelo de datos](docs/30-design/architecture/data-model.md) |
| Escribir o revisar C# | [Constitución](.specify/memory/constitution.md) y [estándares sellados](docs/90-reference/standards/README.md) |
| Versionar, abrir un PR o preparar una release | [Gobierno del repositorio](docs/50-quality/repository-governance.md) |

## Cómo se trabaja

- Consulta el alcance de la release activa antes de seleccionar una feature. Los módulos de la versión completa conservan su trazabilidad a requisitos y aceptación.
- Continúa la entrega dentro de la política de ejecución. Registra las decisiones reservadas y usa evidencia verificable para reportar cada etapa.
- Antes de crear una spec, usa `status.py --ready "<feature>"`. En Codex, el recorrido de especificación usa `$speckit-specify`, `$speckit-clarify`, `$speckit-plan`, `$speckit-tasks` y `$speckit-analyze`.
- Consulta el estándar de pruebas justificadas de `sdlc-agent`. Vincula cada comprobación al resultado que demuestra. Reutiliza evidencia vigente y registra por separado revisión documental, prueba simulada y comprobación real.
- Aplica el formato C# de `coding-standards` cuando un cambio autorizado toque código. Los diagramas canónicos tienen su fuente editable en Architecture Engine y su alcance en el documento de arquitectura.

## Comandos

En Windows, desde esta carpeta, con SDK .NET 11 local y las dependencias del proyecto disponibles:

```powershell
.\.dotnet\dotnet.exe build --configuration Release
```

El [README](README.md#ejecutar-y-conectar) contiene el registro en Codex y el caso de verificación de la consulta pública. Para seguimiento, desde la misma carpeta, con Python y el checkout SDLC instalado:

```powershell
$releaseTracking = Join-Path $env:USERPROFILE 'Documents/projects/agent/sdlc-agent/skills/release-tracking/scripts/status.py'
$python = Join-Path $env:USERPROFILE 'AppData/Local/Programs/Python/Python313/python.exe'
& $python $releaseTracking --check
& $python $releaseTracking --write
```

El estado generado se guarda en `docs/99-generated/status.json`. Su autoridad de entrada es [releases.md](docs/20-planning/releases.md).
