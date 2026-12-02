# Gobierno del repositorio

Sat.Mcp se versiona en el repositorio local con `main` como rama base. El destino
remoto y las condiciones de publicación quedan pendientes de decisión.

| Aspecto | Convención propuesta |
| --- | --- |
| Autoridad de alcance | [Releases](../20-planning/releases.md), requisitos y la spec del trabajo. |
| Ramas | `main` como base. Ramas cortas `feat/…`, `fix/…` y `docs/…` con enlace al requisito o spec. |
| Commits y PR | Conventional Commits en español. Revisar cambios y enlazar comprobaciones pertinentes. Un PR sensible debe explicar impacto y reversión. |
| Seguimiento | Reusar un solo tablero si se selecciona proveedor. Hasta entonces, el registro de ejecución y la evidencia local identifican el trabajo. |
| Entornos y publicación | Mapeo pendiente de hosting y proveedor. La primera operación local se revisa contra requisitos y evidencia de aceptación operativa. |
| Evidencia y secretos | Revisar el índice de Git antes de cada commit. Guardar credenciales, tokens, documentos fiscales reales y metadatos del equipo en local. Los casos reproducibles usan datos ficticios. |
| Controles remotos | Remoto, proveedor, protecciones, plantillas aplicables y CI quedan para cuando exista un repositorio habilitado. |

La validación documental de la adopción se registra en el [registro de ejecución](../40-delivery/execution-progress.md).
