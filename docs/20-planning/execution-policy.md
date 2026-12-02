# Política de ejecución

- **Origen:** el 27 de noviembre de 2026 el usuario solicitó la versión completa de Sat.Mcp como objetivo de entrega. Esta instrucción sustituye el límite anterior de la adopción documental.
- **Entrega:** una versión operativa de [Sat.Mcp](releases.md#release-1--versión-completa-de-satmcp) con sus 21 requisitos, 51 herramientas, ocho skills y los recursos y prompts del catálogo. La [especificación de producto](../30-design/product-spec.md) fija la aceptación.
- **Secuencia interna:** elaborar contratos, construir y verificar módulos según sus dependencias. El módulo de descarga existente en Spec Kit se reutiliza dentro de la misma versión.
- **Operación inicial:** conservar Windows y stdio como entorno de trabajo definido. La exposición remota y su destino requieren una decisión de arquitectura. Las credenciales y perfiles se configuran mediante el canal autorizado.
- **Acceso y efectos externos:** una habilitación pendiente retrasa la comprobación de su operación. Continuar el trabajo independiente. Cada operación fiscal que produzca un efecto externo requiere el entorno, los permisos y la confirmación correspondientes.
- **Autorización actual:** el usuario pidió construir y operar el alcance de consulta y recuperación de sus datos. Se aplican las [fronteras de lectura fiscal](../30-design/read-only-boundary.md) al registro de herramientas y a las llamadas reales. Las operaciones de escritura del catálogo anterior quedan fuera de esta ejecución.
- **Evidencia de cierre:** verificar funcionalidad, instalación, operación y seguridad. Acreditar resultados de cada integración bajo el canal autorizado. El registro distingue evidencia real y pruebas automatizadas con datos sintéticos.
- **Autoridades:** [Architecture Engine](../arquitectura/diseno-arquitectonico.md) define los límites de diseño. [Releases](releases.md) registra el estado y [avance](../40-delivery/execution-progress.md) conserva evidencia y reanudación.
