# Operación local de Sat.Mcp

## Archivos y procesos

```text
Sat.Mcp/
├── Sat.Mcp.csproj                      Proyecto del servidor y salida bin/Release/net11.0
├── src/
│   ├── Sat.Mcp/
│   │   ├── Program.cs
│   │   ├── Tools/
│   │   │   ├── Cfdi/
│   │   │   ├── Certificates/
│   │   │   └── Documents/
│   │   ├── Cfdi/Downloads/             Orquestación y validación de paquetes
│   │   ├── Profiles/                   Resolución del operador Windows
│   │   ├── Integrations/Sat/           Cliente del firmador y protocolo local
│   │   ├── Storage/                    SQLite, archivos y bitácora
│   │   ├── DataPublic/                 Sincronización y búsqueda local
│   │   ├── Resources/                  Cobertura, guías, acuses y ZIP
│   │   └── Prompts/
│   └── Sat.Mcp.Signer/
│       ├── Credentials/
│       ├── Ipc/
│       └── Signing/
├── .agents/skills/                    Ocho skills fiscales y Spec Kit
├── skills/README.md                    Índice del paquete
├── tests/                              xUnit e inspección manual .http
├── scripts/                            Instalador de XSD oficiales
├── specs/001-download-cfdi/
└── appsettings.example.json
```

Los datos de operación quedan en `%LOCALAPPDATA%/Sat.Mcp/data/` para la cuenta que inicia el MCP, o en la carpeta local privada definida por `SatMcp__DataDirectory`. La base `operations.db` conserva solicitudes, acuses mínimos y auditoría. Un paquete finalizado queda en `profiles/<perfil>/descargas/<año>/<mes>/<día>/<solicitud>/<paquete>.zip`. El nombre del paquete se valida antes de guardarlo. La referencia MCP aplica el permiso del operador y comprueba la huella del ZIP al leerlo.

## Instalar y configurar el perfil

1. Compila el servidor desde `Sat.Mcp.csproj` y el firmador desde `src/Sat.Mcp.Signer/Sat.Mcp.Signer.csproj`. El [arranque stdio](../../README.md#ejecutar-y-conectar) conserva la ruta anterior.
2. Designa la cuenta Windows que ejecuta Codex y una cuenta Windows distinta para el firmador. Obtén los SID localmente. Configura el alias, los SID y el nombre de la canalización como en [appsettings.example.json](../../appsettings.example.json), o usa variables como `SatMcp__Profiles__empresa__OperatorSid` bajo la cuenta del operador. Usa un nombre de canalización distinto por perfil.
3. En la cuenta del firmador, configura `SAT_SIGNER_PROFILE`, `SAT_SIGNER_PIPE`, `SAT_SIGNER_OPERATOR_SID`, `SAT_SIGNER_RFC` y `SAT_SIGNER_CA_SHA256`. La huella SHA-256 debe corresponder a una CA verificada de la cadena oficial. La cadena debe estar instalada y ser confiable para esa cuenta. Conserva `.cer` y `.key` en el canal administrativo local.
4. En una consola interactiva de la cuenta del firmador, ejecuta el ensamblado del firmador con `enroll <archivo.cer> <archivo.key>`. El programa toma la contraseña por entrada oculta y devuelve la huella del certificado para `SAT_SIGNER_CERT_SHA256`. La llave queda persistida en el almacén de certificados de esa cuenta. Para rotar, enrola el par nuevo y configura la huella sólo tras el alta exitosa.
5. Ejecuta el ensamblado del firmador con `serve` en esa cuenta y arranca Sat.Mcp bajo la cuenta del operador. El servidor comprueba que la canalización pertenezca al SID esperado y el firmador autoriza el SID del cliente antes de iniciar una operación SOAP.

## Solicitar y recuperar

- Usa `sat://cobertura` para ver los perfiles configurados del operador. Pasa un `idOperacion` nuevo para una consulta nueva. Reutiliza ese mismo ID al retomar la misma intención.
- Si el estado queda `incierta`, conserva el folio local y reconcilia el resultado antes de abrir otro intento. La bitácora se consulta mediante `sat_diagnosticar_integracion`.
- Con un folio SAT registrado, usa `sat_consultar_descarga`. Cuando existan paquetes de una solicitud terminada, usa `sat_descargar_paquete` y su recurso autorizado. Las dos familias usan el valor `familia` confirmado en la solicitud.
- Para respaldar, detén primero el servidor MCP y copia su carpeta de datos privada como unidad. La restauración requiere la misma política de permisos y comprobar los ZIP recuperados con su huella.
- Trata los folios vencidos como estados de operación. Inicia una nueva solicitud sólo para un periodo que el operador todavía quiera recuperar.

## Validar XML y consultar publicaciones

- Ejecuta [Install-SatSchemas.ps1](../../scripts/Install-SatSchemas.ps1) para instalar los XSD y el esquema del Timbre Fiscal Digital. Usa `SatMcp__SchemaDirectory` si seleccionas una carpeta distinta.
- `sat_validar_estructura_cfdi` usa la instalación local. `sat_buscar_claves_catalogo` consulta las claves enumeradas y devuelve la fuente XSD. Para vigencia por fecha y descripciones se necesitan las publicaciones del catálogo que aporten esos campos. [Anexo 20 del SAT](https://wwwmat.sat.gob.mx/consultas/35025/formato-de-factura-electronica-%28anexo-20%29)
- `sat_sincronizar_datos_publicos` admite `69-b`, `69-b-bis`, `exigibles`, `firmes`, `no-localizados` y `csd-sin-efectos`. `sat_consultar_listados_rfc` usa esa copia e informa la fecha de recuperación y el corte publicado cuando está presente. [Publicaciones oficiales](https://www.sat.gob.mx/minisitio/DatosAbiertos/contribuyentes_publicados.html)

## Evidencia y acceso real

Las pruebas del cliente SOAP, la reanudación, SQLite y los ZIP usan datos sintéticos. Quedan por acreditar la cadena local con la CA que corresponda, la comunicación entre las cuentas Windows designadas y el recorrido autenticado con el perfil autorizado. La política de conservación y respaldo debe fijarse para la operación real. El [límite de lectura](../30-design/read-only-boundary.md) aplica también a esas comprobaciones.
