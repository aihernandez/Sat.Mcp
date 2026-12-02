# Construcción — C#, ASP.NET Core y EF Core

**Contenido:** Por qué esta referencia existe · 1. Qué está aquí y qué está en los skills de .NET · Diseño de tipos y archivos · 2. ASP.NET Core — los criterios · 3. EF Core — los criterios · 4. Revisión ejecutable · 5. Pruebas: FIRST · 6. Qué no hacer

## Por qué esta referencia existe

Una spec dice **qué** debe hacer el código y **cómo se comprueba**. No dice con qué criterios
se escribe. Ese hueco lo llena la constitución del proyecto, y este documento es el catálogo
del que la constitución elige cuando el componente es C#.

**Se lee junto con `principles.md`**, que trae lo que no depende del lenguaje —SOLID al
revisar, DRY, KISS, YAGNI, SoC, composición sobre herencia y retorno temprano— y no se repite
aquí.

> **Cómo se usa.** El proyecto declara en su constitución qué artículos adopta y cuáles no le
> aplican, con motivo —al redactar la constitución, cuando arranca el proyecto—. Durante la
> construcción, el **§4** se corre contra el diff.

---

## 1. Qué está aquí y qué está en los skills de .NET

Este documento tiene **criterio**: preguntas cerradas que se responden mirando un diff y que
sobreviven a las versiones del framework. La **mecánica** —cómo se escribe eso en la versión
actual, con ejemplos completos— vive en los skills oficiales de `dotnet/skills`, que se
actualizan con el framework y que este catálogo no intenta reescribir peor.

| Cuando toques… | Invocar | Qué trae que aquí no está |
| --- | --- | --- |
| Endpoints, DTO, OpenAPI, manejo de errores, capa de servicio | `dotnet-webapi` | Flujo completo en 8 pasos, 13 ejemplos de C#, archivo `.http`, *pitfalls* |
| Consultas EF Core lentas | `optimizing-ef-core-queries` | Cada arreglo con su ejemplo ❌/✅ y su paso de verificación del plan |
| Scaffolding de CRUD sobre EF Core | `create-datadriven-aspnetcore` | Generación de páginas, vistas y endpoints contra un `DbContext` |
| Telemetría | `configuring-opentelemetry-dotnet` | Trazas, métricas, exportadores OTLP, correlación |
| Subida de archivos en minimal APIs | `minimal-api-file-upload` | El caso completo |
| SDK local o versión reproducible | `setup-local-sdk` | Instalación sin tocar la del sistema |
| Escribir o revisar pruebas | `writing-mstest-tests`, `assertion-quality`, `test-anti-patterns`, `test-smell-detection`, `grade-tests` | Aserciones, *smells*, calificación |
| Buscar qué falta por probar | `find-untested-sources`, `test-gap-analysis`, `coverage-analysis`, `crap-score` | Cobertura real, huecos, riesgo |
| Código difícil de probar | `testability-obstacle`, `detect-static-dependencies`, `generate-testability-wrappers`, `migrate-static-to-wrapper` | Dependencias estáticas y su migración |
| Ejecutar la suite, crear proyecto de pruebas | `run-tests`, `scaffold-dotnet-test-project`, `platform-detection` | Mecánica de ejecución |
| Identidad o Key Vault **desde .NET** | `azure-identity-dotnet`, `azure-security-keyvault-keys-dotnet` | Credenciales y claves |

> **Regla de disponibilidad:** invocar sólo nombres presentes en el agente actual. Si falta
> uno, seguir este documento y la constitución; no instalarlo ni bloquear trabajo ordinario.

> **Los de Azure se invocan por tarea, no por asociación.** Usar Azure DevOps no significa
> hospedar en Azure. Sólo si el diff toca ese SDK.

## Formato legible del código

Convención predeterminada solicitada por el usuario. La estructura de minimal APIs sigue los
ejemplos de `dotnet-webapi`, con parámetros largos distribuidos para facilitar su lectura.
Aplicarla a C# nuevo y revisado; una reescritura global requiere alcance autorizado.

- Cuatro espacios, sin tabulaciones. Respetar el ancho declarado por el proyecto.
- Mantener `MapGet("ruta", async (` y los argumentos iniciales juntos cuando caben.
- Una firma larga usa un parámetro completo por línea y cierra con el último parámetro:
  `CancellationToken token) =>`. Los genéricos conservan sus argumentos en una línea si caben.
- Las lambdas con instrucciones usan un bloque con llaves en líneas propias. Conservar `})`
  o `});` juntos al cerrar el bloque y su llamada.
- Una cadena de configuración o LINQ extensa usa una operación por línea y sangría constante.
  Mantener el receptor unido a la primera operación cuando cabe.
- Una llamada breve queda en una línea. Una llamada extensa puede separar argumentos completos;
  evitar una línea exclusiva para un paréntesis de cierre sin necesidad.
- Las propiedades automáticas y expresiones breves pueden ser compactas. Los cuerpos con varias
  instrucciones conservan sus bloques; no cambiar métodos, lambdas o tipos para acortar líneas.
- Conservar saltos y comentarios que expresen una agrupación útil. La longitud por sí sola no
  decide dónde dividir; no sustituir bloques por métodos auxiliares para satisfacer el formato.

Ejemplo de endpoint; el contenido es ilustrativo y no impone cambiar rutas ni contratos:

```csharp
public void MapEndpoint(IEndpointRouteBuilder app) =>
    app.MapGet("auth/external/challenge/{flowId:guid}", async (
        Guid flowId,
        HttpContext http,
        ICommandHandler<ChallengeExternalProviderRequest, ExternalProviderChallenge> handler,
        CancellationToken token) =>
    {
        http.Response.Headers.CacheControl = "no-store";
        Result<ExternalProviderChallenge> result = await handler.Handle(
            new ChallengeExternalProviderRequest(flowId),
            token);
        return result.Match(challenge =>
            TypedResults.Challenge(challenge.Properties, [challenge.Scheme]),
            CustomResults.Problem);
    })
    .AllowAnonymous()
    .WithTags("Authentication")
    .RequireRateLimiting(RateLimitingPolicies.Authentication)
    .Produces(302)
    .ProducesProblem(400);
```

Ejemplo de consulta, sin cambiar sus operadores para obtener el formato:

```csharp
var documents = await database.LegalDocuments
    .AsNoTracking()
    .Where(document => document.Language == locale
        && document.Approved)
    .Select(document => new DocumentSummary(document.Code, document.Version))
    .OrderBy(document => document.Code)
    .ToArrayAsync(token);
```

La herramienta se elige después de comprobar su salida con los ejemplos de endpoints,
genéricos y LINQ. Una comprobación automática aprobada no acredita por sí sola esta convención.
Usar modos de formato sin limpieza semántica; comprobar que no cambiaron tokens ni comentarios
y que una segunda ejecución no produce diferencias. Reutilizar pruebas de comportamiento
vigentes cuando sólo cambie el espacio en blanco.

## Diseño de tipos y archivos en C#

- **Crear un tipo con nombre cuando tenga una responsabilidad o un contrato reconocible.** Para
  una agrupación temporal de valores sin comportamiento, considerar una tupla; si los datos
  necesitan nombre y semántica de valor, considerar un `record`. Elegir `class` cuando importen
  el comportamiento, el estado mutable o la identidad de la instancia. No crear una clase sólo
  para reducir la longitud de otra.
- **Dar archivo propio a un tipo que se use o cambie de forma independiente.** Organizar los
  archivos relacionados en una carpeta o namespace que permita encontrarlos. Una clase auxiliar
  usada sólo para implementar el tipo principal puede compartir archivo; `file` restringe su
  visibilidad a ese archivo cuando la versión de C# lo permite. Si empieza a usarse fuera de él,
  reconsiderar su ubicación.
- **Anidar sólo detalles de implementación ligados al tipo contenedor.** No usar clases
  anidadas públicas para agrupar nombres. Tampoco imponer una clase por archivo ni un máximo de
  clases o líneas: revisar responsabilidad, alcance y facilidad de navegación.

Estas son decisiones de organización del proyecto, no una cuota impuesta por C#. Microsoft
describe [cómo elegir el tipo](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/types/),
muestra [auxiliares locales al archivo](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/file)
y [tipos independientes en archivos agrupados por carpeta](https://learn.microsoft.com/en-us/dotnet/core/tutorials/testing-with-cli).
Para tipos anidados expuestos, véase [CA1034](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1034).

## 2. ASP.NET Core — los criterios

Lo que se comprueba en el diff. La mecánica está en `dotnet-webapi`.

- **Un estilo de API por proyecto.** Si ya hay controllers o minimal APIs, se conserva; en uno
  nuevo sin restricción, minimal APIs.
- **`TypedResults`, no `Results`:** el tipo del retorno queda en la firma, y de ahí sale el
  contrato de OpenAPI sin anotaciones adicionales.
- **DTO separados de entidades.** Requests y responses inmutables; fechas públicas con
  `DateTimeOffset`; enums como texto salvo contrato contrario. **No exponer entidades EF.**
- **Semántica HTTP completa.** Un `POST` de creación devuelve `201` y `Location`; toda
  operación asíncrona recibe y propaga `CancellationToken`.
- **Un solo formato de error.** Problem Details (RFC 7807) para todo lo que no traiga cuerpo
  propio. Un API que responde errores en tres formatos obliga a cada cliente a adivinar.
- **La validación de entrada no es la regla de negocio.** Que un campo venga con formato
  correcto lo decide el borde; que la operación sea legal lo decide el dominio.
- **OpenAPI nativo en .NET 9+.** No añadir Swashbuckle a una aplicación nueva.

### Tres que `dotnet-webapi` no cubre, y por eso viven aquí

- **Agrupar endpoints con `MapGroup`.** El prefijo, la autorización y los metadatos se declaran
  una vez para el grupo en vez de repetirse endpoint por endpoint.
- **La trampa del middleware con servicio `Scoped`.** Inyectado **por constructor** en un
  middleware, lanza excepción en tiempo de ejecución, porque lo forzaría a comportarse como
  singleton. Se inyecta en `InvokeAsync`, o se usa middleware por fábrica.
- **El generador de `AddValidation()` solo descubre los tipos del ensamblado donde se llama.**
  Si los endpoints viven en otro, hay que llamarlo ahí. Y `DisableValidation()` existe para el
  endpoint que necesite validar a mano. Son dos tardes perdidas si no se saben.

## 3. EF Core — los criterios

Lo que se comprueba en el diff. Cada arreglo, con su ejemplo y su verificación, está en
`optimizing-ef-core-queries`.

- **Medir antes de cambiar.** Capturar el SQL generado, la cantidad de sentencias y de filas;
  `TagWith` para reconocer la operación y comparar antes y después.
- **`AsNoTracking()` en toda lectura que no vaya a guardarse.** El seguimiento de cambios se
  paga en memoria y en tiempo, y en una consulta de solo lectura no compra nada.
- **Proyectar, no traer la entidad completa** para usar dos campos.
- **Predicados sargables:** no envolver una columna indexada en una función ni en aritmética.
- **El N+1 es el defecto más caro y el más fácil de escribir:** tocar una propiedad de
  navegación dentro de un bucle dispara una consulta por fila.
- **Consultas divididas cuando el `Include` multiplica filas** — decisión por consulta y con
  medición, nunca una bandera global.
- **Paginar por clave en listas profundas.** `Skip` degrada con la profundidad.
- **`EF.CompileQuery` solo con medición delante.** Es optimización de ruta caliente, no valor
  por defecto.
- **Migraciones explícitas.** Se generan y se revisan junto al código. No ejecutar
  `database update`, `EnsureCreated` ni migrar al arrancar en producción sin operación
  autorizada, respaldo y estrategia de reversión.
- **El `DbContext` no es hilo-seguro** y su vida es la de la petición. Capturarlo en un
  singleton o compartirlo entre tareas paralelas produce fallos que no se reproducen.
- **Dónde EF deja de ser la herramienta.** Para lecturas con requisitos de latencia declarados,
  SQL directo suele ser más simple y más rápido que pelear con el traductor. Escritura y
  migraciones con EF; lectura exigente con SQL. **Eso es decisión de arquitectura y se escribe
  como ADR**, no se improvisa por consulta.

## 4. Revisión ejecutable

Contra el diff, en orden. Cada punto con la firma que delata la violación —reconocer un
patrón es más rápido que interpretar una viñeta— y, donde exista, el comando que lo
encuentra.

**Antes de correr esta lista, comprobar que los guardarraíles están puestos**
(`guardrails.md`): `.Result`, la propagación de `CancellationToken`, los nombres y la
nulabilidad ya no se revisan a mano porque el build los rechaza. Si el proyecto no los
tiene, esas cuatro cosas vuelven a ser trabajo de esta lista.

| # | Pregunta | Se ve así | Detección |
| --- | --- | --- | --- |
| 1 | ¿El camino feliz está anidado en vez de tener guardas al principio? | `if (ok) { if (ok2) { if (ok3) { ...` | juicio |
| 2 | ¿La clase cambiaría por más de un motivo? | Un servicio que valida, persiste y notifica | juicio |
| 3 | ¿El dominio conoce EF Core, HTTP, el reloj o el disco? | `DateTime.Now` / `_db` / `HttpClient` dentro del dominio | comando 3 |
| 4 | ¿Hay una abstracción nueva con una sola implementación y ningún segundo caso? | `IFooService` + `FooService`, y nada más | juicio |
| 5 | ¿Alguna lectura sin `AsNoTracking`, o que trae la entidad entera para dos campos? | `_db.X.Where(...).ToList()` y luego `.Name` | juicio |
| 6 | ¿Se toca una propiedad de navegación dentro de un bucle? | `foreach (var p in pedidos) ... p.Cliente.Nombre` | juicio |
| 7 | ¿Los errores salen como Problem Details, o cada endpoint inventa su forma? | `return BadRequest("texto suelto")` | comando 7 |
| 8 | ¿Hay un `catch` que registra y sigue como si nada? | `catch (Exception e) { _log.Error(e); }` | comando 8 |
| 9 | ¿Hay `async void` fuera de un manejador de eventos? | `public async void Guardar()` | comando 9 |
| 10 | ¿Cada criterio de aceptación tiene su prueba, **incluidos los de error o permiso**? | Tres criterios en la historia, dos pruebas | juicio |
| 11 | ¿Alguna prueba depende de la hora, del orden o de otra prueba? | `DateTime.Now`, `Guid.NewGuid()`, campo estático compartido | comando 11 |
| 12 | ¿Hay un tipo nuevo sin responsabilidad propia o uno independiente escondido en un archivo ajeno? | Clase para dos valores locales; dos tipos públicos con usos distintos en `Foo.cs` | juicio |

Los comandos, fuera de la tabla porque una celda no admite un `|` sin escaparlo y un
comando escapado no se puede copiar. **El `.` final no es adorno:** sin ruta explícita `rg`
se queda leyendo la entrada estándar y el comando parece colgado. Probados contra código
con los defectos plantados (2026-09-11):

```bash
# 3 — dependencias que el dominio no debería conocer (ajustar la ruta del dominio)
rg -n --glob 'src/**/Dominio/**/*.cs' 'DateTime\.(Now|UtcNow)|HttpClient|DbContext' .

# 7 — errores que no salen como Problem Details
rg -n --glob '*.cs' '(BadRequest|NotFound|Conflict)\("' .

# 8 — catch que traga: registra y sigue
rg -n -U --glob '*.cs' 'catch\s*\(\s*Exception[^)]*\)\s*\{[^}]*\}' .

# 9 — async void
rg -n --glob '*.cs' -w 'async\s+void' .

# 11 — pruebas que dependen de la hora o del azar
rg -n --glob '**/*Tests*/**/*.cs' 'DateTime\.(Now|UtcNow)|Guid\.NewGuid\(\)' .
```

**"juicio" no es un hueco que haya que rellenar.** Siete de los doce no se pueden grepear
porque preguntan por intención, no por sintaxis, y fingir un comando para ellos produciría
ruido que enseña a ignorar la lista entera. Marcarlos es lo que mantiene honesta la
distinción entre lo que la herramienta hace y lo que hace la persona.

> `async void` entró aquí en 2026-09-11: estaba en §6 como "qué no hacer" y por tanto fuera
> de lo único que se corre contra el diff. `.Result` y `.Wait()` hicieron el camino
> contrario —a `CA1849` en el `.editorconfig`—, que es donde un defecto mecánico rinde más.

## 5. Pruebas: FIRST

| Letra | Qué exige | Qué la rompe |
| --- | --- | --- |
| **F**ast | La suite unitaria corre en segundos | Tocar disco, red o base de datos real |
| **I**ndependent | Cualquier orden, cualquier subconjunto | Estado compartido, o una prueba que prepara a la siguiente |
| **R**epeatable | Mismo resultado en cualquier máquina y a cualquier hora | `DateTime.Now`, `Guid.NewGuid()`, cultura o zona horaria |
| **S**elf-validating | Pasa o falla, sin que nadie lea la salida | Aserciones que solo imprimen |
| **T**imely | Se escribe con el código, no después | "Las pruebas van al final del sprint" |

Complementos que evitan discusiones repetidas:

- **Una prueba por criterio de aceptación.** La spec ya los escribió en `Dado/Cuando/Entonces`;
  el nombre de la prueba puede ser ese criterio, y así la trazabilidad no hay que inventarla.
- **El camino de error también.** Los criterios de error o permiso de la historia, cuando los tiene, existen para esto.
- **Integración contra la base de datos real**, no contra una en memoria: el proveedor en
  memoria no reproduce ni las restricciones ni el SQL que se va a ejecutar de verdad.
- **Todo bug corregido empieza por la prueba que lo reproduce.** Sin ella no hay forma de saber
  que se arregló ni de impedir que vuelva.

> **Cuando FIRST choca con validar contra un sistema externo**, la salida no es relajar la F:
> es declarar en la constitución que hay más de una suite, cuál corre en CI y contra qué. Una
> suite de referencia contra un dataset congelado cumple F, I, R y S.

## 6. Qué no hacer

Lo agnóstico está en `principles.md` §5. Lo específico de C#:

- **Repositorio genérico sobre EF Core.** `IRepository<T>` con `IQueryable` expuesto no aísla
  nada y esconde lo que la consulta hace de verdad.
- **`async void`** fuera de un manejador de eventos: la excepción no se puede capturar y el
  proceso se cae.
- **`.Result` y `.Wait()`** sobre una tarea: bloquean el hilo y en algunos contextos producen
  interbloqueo.
- **Capturar `Exception` para registrar y volver a lanzar sin añadir nada.** Solo añade ruido
  al registro y una traza más larga.

---

Lo específico de ASP.NET Core y EF Core está verificado contra la documentación de Microsoft
para **.NET 10** (2026-09-06). Lo que cambie de versión se vuelve a verificar con `ctx7` o el
conector de Microsoft Learn, no de memoria.
