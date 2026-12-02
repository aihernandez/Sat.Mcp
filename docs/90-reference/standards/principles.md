# Construcción — principios, independientes del lenguaje

## Por qué esta referencia existe

Lo que vale igual en C#, en Python y en TypeScript, escrito **una sola vez**. Antes vivía
duplicado en cada catálogo de lenguaje, con dos redacciones distintas de la misma regla — que
es justo lo que DRY prohíbe.

> **Se lee siempre**, junto con el catálogo del lenguaje que se está tocando. Este documento
> explica **por qué** existe cada pregunta; la lista de revisión ejecutable vive en el catálogo
> del lenguaje, completa, y es la que se corre contra el diff.

---

## 1. SOLID, en lo que significa al revisar

| Letra | Qué se busca en el diff |
| --- | --- |
| **S** — responsabilidad única | ¿Por cuántos motivos distintos habría que tocar esta unidad? Más de uno, se parte |
| **O** — abierto/cerrado | ¿Añadir un caso nuevo obliga a editar un `switch` o una cadena de `if` existente? Ese `switch` es el punto de extensión que falta |
| **L** — sustitución de Liskov | ¿Alguna implementación lanza "no soportado"? Entonces no era la misma abstracción |
| **I** — segregación de interfaces | ¿Algún consumidor recibe un contrato del que usa dos métodos de nueve? |
| **D** — inversión de dependencias | ¿El dominio conoce la base de datos, el cliente HTTP o **el reloj**? El tiempo también es una dependencia, y es la que más se olvida |

**SOLID no es una meta.** Cinco abstracciones para tres casos cuestan más que el `switch` que
evitan. Se aplica cuando el segundo caso llega, no cuando se imagina.

## 2. Los otros cinco

- **DRY** — duplicación de **conocimiento**, no de texto. Dos reglas que hoy se parecen y
  cambian por motivos distintos deben seguir separadas: unificarlas acopla dos motivos de
  cambio, y el día que uno cambie habrá que desacoplarlas con el código ya escrito encima.
- **KISS** — la solución más simple que resuelva lo pedido. Un patrón que no elimina un
  problema concreto es ceremonia.
- **YAGNI** — nada especulativo. Una capa "por si mañana cambiamos de base de datos" se paga
  hoy y casi nunca se cobra. Lo que "puede que haga falta" va al roadmap, no al código.
- **SoC** — separación de intereses: transporte, orquestación, dominio y persistencia son
  cuatro cosas. El borde no valida reglas de negocio, el dominio no sabe de HTTP, el
  repositorio no decide.
- **Composición sobre herencia** — la herencia se reserva para sustitución real. Para
  reutilizar comportamiento, se compone o se delega.

## Formato legible por defecto

Aplicar estas preferencias del usuario al escribir o revisar código, aunque no invoque el
skill. En un proyecto con un contrato de estilo explícito diferente, resolver la diferencia
con el alcance autorizado antes de una migración global.

- Agrupar elementos relacionados: nombre de llamada y argumentos breves en la misma línea.
- En listas largas, separar por argumento o parámetro completo. Conservar juntos su tipo y
  nombre; un genérico que cabe no se fragmenta por cada argumento de tipo.
- Usar sangría uniforme por estructura, una instrucción por línea y bloques reconocibles.
- En cadenas extensas, una operación por línea. Los cierres de una llamada acompañan a su
  último argumento o bloque cuando no perjudica la lectura.
- Dividir condiciones y expresiones largas por sus operadores o unidades de significado.
- Adaptar estas reglas a la sintaxis y herramientas del lenguaje. La configuración debe
  reproducir los ejemplos acordados antes de aplicarse a todo el proyecto.

Una petición de formato conserva tokens, comentarios, literales, contratos y lógica. Las
refactorizaciones y cambios de comportamiento se justifican aparte. El código generado se
mantiene bajo las reglas de su generador.

## 3. Retorno temprano

Las guardas van al principio y salen; el camino feliz queda al nivel de indentación cero.

```text
si la entrada es inválida        → salir
si el recurso no existe          → salir
si no hay permiso                → salir
camino feliz, sin anidar
```

Un método que termina con tres llaves de cierre seguidas —o con tres niveles de indentación en
Python— casi siempre es un método que podía haber salido antes.

## 4. Lo que decide una discusión de diseño

Cuando dos opciones parecen igual de buenas, estas tres preguntas suelen desempatar:

1. **¿Qué cambia junto?** Lo que cambia por el mismo motivo vive junto; lo que cambia por
   motivos distintos, separado. Es el criterio detrás de SOLID-S, de DRY y de dónde va cada
   módulo.
2. **¿Qué se descubre tarde si me equivoco?** Un error de nombres se ve en la revisión; uno de
   fronteras, seis meses después. Se invierte donde el error es caro de descubrir.
3. **¿Esto lo pidió alguien?** Si no, es YAGNI aunque sea elegante.

## 5. Qué no hacer, en cualquier lenguaje

- **Capturar el error para que "no truene".** Un fallo silenciado se descubre en producción,
  con menos información y más tarde. Si el `catch` no cambia el flujo, no hacía falta.
- **Crear una abstracción solo para poder simular en pruebas.** Si la única implementación es
  la real y la única razón es el doble de prueba, el diseño está pidiendo otra cosa.
- **Un módulo `utils`.** Todo lo que cae ahí es algo a lo que no se le encontró casa; en seis
  meses nadie sabe qué contiene.
- **Dos formas de hacer lo mismo en la misma base de código.** Sobra una. Cuál, se decide en
  la constitución, no en cada revisión.

---

## Catálogos por lenguaje

| Lenguaje | Referencia | Lista ejecutable |
| --- | --- | --- |
| C#, ASP.NET Core, EF Core | `csharp.md` | §4 |
| Python | `python.md` | §6 |
| TypeScript | *pendiente* | — |
