# Evidencia histórica de la consulta pública

El prototipo implementa `sat_consultar_cfdi` mediante stdio, con `ModelContextProtocol` 2.1.0 y .NET SDK 11.0.100. Las rutas observadas son [arranque](../../src/Sat.Mcp/Program.cs), [tool](../../src/Sat.Mcp/Tools/CfdiTools.cs) y [cliente SOAP](../../src/Sat.Mcp/Cfdi/SatCfdiClient.cs).

En la construcción previa de este mismo proyecto, `build --configuration Release` terminó con cero errores y cero advertencias. El cliente de prueba descubrió la herramienta por MCP, comprobó el rechazo de un total con coma decimal y consumió el servicio público del SAT con UUID ficticio y RFC genéricos. El SAT devolvió `N - 602` y `No Encontrado`. Los datos del ejemplo pueden consultarse en el [README](../../README.md).

La evidencia corresponde a consulta pública y se conserva como línea base histórica. Para la adopción documental se revisan archivos y trazabilidad. La descarga con e.firma requiere su propia evidencia en una fase de implementación autorizada.

La huella SHA-256 del ensamblado local `bin/Release/net11.0/Sat.Mcp.dll` coincide con la de la ejecución anterior, `D2D58311E978C75BBBDD70D9A9CEE8F2141E4D41344B4EE3C52CDDCFC3876A60`. La adopción documental reutilizó la evidencia de esa compilación.
