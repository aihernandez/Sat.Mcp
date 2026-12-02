# Memoria de Sat.Mcp

- **2026-11-26.** El proyecto usa C# y .NET 11. El arranque local es por stdio y la consulta pública de CFDI se comunica por SOAP/HTTPS. El README contiene las rutas y comandos.
- **2026-11-26.** Architecture Engine es la referencia del diseño arquitectónico. El proyecto conserva un escenario inicial local en Windows. La exposición remota requiere revisión de arquitectura y alcance.
- **2026-11-26.** El operador de Codex, el perfil fiscal y el titular del certificado representan identidades distintas. La e.firma se configura en el equipo responsable de firmar. El certificado público de un CFDI sirve para inspección, no para autenticar descargas.
- **2026-11-26.** Los ejemplos fiscales, folios de demostración y salidas ilustradas del catálogo son ficticios. La evidencia de una respuesta pública real del SAT usó un folio ficticio y RFC genéricos.
- **2026-11-26.** El usuario pide pruebas justificadas por resultado, riesgo o aceptación. Se reutiliza evidencia vigente sin atribuir esfuerzo ni cerrar tareas sin comprobación.
- **2026-11-27.** El usuario pidió la versión completa de Sat.Mcp en una sola entrega operativa. La descarga CFDI es un módulo del catálogo de 51 herramientas. El [alcance y aceptación](docs/30-design/product-spec.md) prevalecen sobre el corte documental del 26 de noviembre.
- **Construcción.** Usar xUnit y nombres en inglés para código interno y pruebas. Conservar los nombres que forman parte de los contratos fiscales y MCP. La operación autorizada se limita a [consulta y recuperación](docs/30-design/read-only-boundary.md).
