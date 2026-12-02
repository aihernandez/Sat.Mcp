# Constitución de Sat.Mcp

**Versión** 1.0.0 · **Estado** Borrador para revisión · **Preparada** 2026-11-26

## I. Alcance verificable

Toda feature de la release activa enlaza su requisito, sus criterios, sus tareas y su evidencia. Los resultados de pruebas con datos sintéticos acreditan únicamente el comportamiento observado en esas pruebas. La entrega de la versión requiere aceptación operativa conforme a su especificación. La fuente del alcance es [releases.md](../../docs/20-planning/releases.md).

## II. Arquitectura y C# legible

La [arquitectura de Architecture Engine](../../docs/arquitectura/diseno-arquitectonico.md) es la autoridad para límites de proceso y dependencias. Las herramientas MCP validan el contrato de entrada y las operaciones fiscales y de almacenamiento se aíslan en sus componentes. Aplicar el catálogo de C# [sellado en el proyecto](../../docs/90-reference/standards/README.md) al revisar código. Una decisión que cambie los límites de arquitectura se registra como propuesta para revisión en su documento propietario.

## III. Credenciales fuera del canal MCP

La identidad del operador y el permiso por perfil y operación se comprueban en el servidor. El RFC de la solicitud se toma del perfil autorizado. El firmador es el único proceso con acceso a la llave. Los secretos, tokens, XML completos y respuestas SOAP sin filtrar se mantienen fuera del chat y de la telemetría. El alta y la rotación usan el canal de administración local. Las acciones con efectos fiscales usan permisos específicos y confirmación cuando se habiliten.

## IV. Integridad y recuperación

Cada cambio en estado o documento conserva su procedencia. Un resultado incierto de una solicitud externa se distingue de un rechazo y se reconcilia antes de repetir el efecto. Los paquetes parciales quedan fuera de las operaciones de lectura. Los errores esperados tienen código, contexto autorizado y acción siguiente.

## V. Evidencia proporcional

Antes de probar se identifica qué se demuestra, por qué esa capa, qué cambio justifica la ejecución y qué resultado permite cerrar. Se reutiliza evidencia vigente. Una simulación demuestra el comportamiento frente a su contrato y una prueba real demuestra la integración en su entorno autorizado. Los objetivos cuantitativos se documentan y acuerdan antes de exigirlos.

## Gobierno

Una enmienda indica fecha, motivo e impacto y consigna quién la aprueba. Las versiones mayores cambian principios vigentes, las menores agregan reglas compatibles y las de parche corrigen redacción. El registro de ejecución conserva evidencia de las revisiones aplicadas.
