# Especificación: [NOMBRE DE LA FEATURE]

**Carpeta**: `specs/[###-nombre-feature]`

**Creada**: [FECHA]

**Estado**: Borrador

**Decisiones pendientes**: [Pregunta, fuente, impacto y parte bloqueada; ninguna si están resueltas]

**Autoridad arquitectónica**: [Enlace al documento propietario y mecanismo para tramitar cambios]

**Release**: [Release N, tal como aparece en docs/20-planning/releases.md]

**Requisitos de origen**: [REQ-nnn de docs/10-discovery/requirements.md]

**Entrada**: Descripción del usuario: "$ARGUMENTS"

<!--
  Escribir todo el contenido en español.

  Esta feature debe existir en la release activa de docs/20-planning/releases.md. Si no está,
  detenerse y decirlo: especificar una feature fuera de la release activa es un cambio de alcance.

  Solo las historias P1 entran en la release. Si al analizar aparecen historias P2 o P3,
  listarlas en la sección "Para después" en lugar de desarrollarlas; se moverán a PARKING_LOT.md.

  Crear este borrador no exige elección visual ni aceptación definitiva: registrar pendientes
  para clarify. No cerrar el plan dependiente ni declarar la spec lista para construir con
  aclaraciones críticas abiertas. En entrega documental, encadenar hasta analyze, guardar su
  informe y detenerse antes de implement; escribir tasks.md no ejecuta sus tareas.
-->

## Historias de usuario y pruebas *(obligatorio)*

<!--
  Cada historia es un recorrido del usuario que se puede desarrollar, probar y demostrar de
  forma independiente. Título: verbo + objeto. Criterios con nombre (AC01, AC02…) en formato
  Dado / cuando / entonces. No usar "Como desarrollador" para disfrazar trabajo técnico: eso va
  al plan y a las tareas.
-->

### Historia 1 - [Verbo + objeto] (Prioridad: P1)

**Requisito:** [REQ-nnn]

Como [rol concreto], quiero [acción], para [valor].

**Por qué esta prioridad**: [El valor y por qué es imprescindible para la release]

**Prueba independiente**: [Cómo se comprueba por sí sola, por ejemplo: "Se prueba haciendo [acción] y entrega [valor]"]

**Criterios de aceptación**:

1. **AC01 — [nombre].** **Dado** [estado inicial], **cuando** [acción], **entonces** [resultado esperado]
2. **AC02 — [nombre].** **Dado** [estado inicial], **cuando** [acción], **entonces** [resultado esperado]

---

[Agregar más historias P1 solo si la feature las necesita para cumplir su resultado]

### Casos límite

<!--
  ACCIÓN REQUERIDA: reemplazar con los casos límite reales.
-->

- ¿Qué pasa cuando [condición límite]?
- ¿Cómo responde el sistema ante [escenario de error]?

## Requisitos *(obligatorio)*

### Requisitos funcionales

- **FR-001**: El sistema DEBE [capacidad concreta]
- **FR-002**: El usuario DEBE poder [interacción clave]

*Ejemplo de requisito sin aclarar:*

- **FR-003**: El sistema DEBE autenticar con [NEEDS CLARIFICATION: método no especificado]

### Entidades clave *(si la feature maneja datos)*

- **[Entidad]**: [Qué representa y sus atributos clave, sin implementación; compatible con docs/30-design/architecture/data-model.md]

## Criterios de éxito *(obligatorio)*

### Resultados medibles

- **SC-001**: [Métrica medible, por ejemplo: "El usuario completa la búsqueda en menos de 1 minuto"]
- **SC-002**: [Métrica medible]

## Fuera de alcance

- [Lo que esta feature no hace, aunque se pueda confundir con ella]

## Para después

<!--
  Historias P2 o posteriores y otras ideas que surgieron al especificar. No se desarrollan en
  esta spec: se registran en PARKING_LOT.md salvo un cambio de alcance aprobado.
-->

- [Historia o idea, en una línea]

## Supuestos

- [Supuesto sobre usuarios, alcance, datos o dependencias, elegido porque la descripción no lo decía]
