# Fixtures sintéticos de descarga

Las [pruebas del firmador](../../Sat.Mcp.Signer.UnitTests/Signing/SatDownloadSoapClientTests.cs) generan un par X.509 temporal y acuses SOAP controlados. Las [pruebas del orquestador](../../Sat.Mcp.IntegrationTests/Cfdi/DownloadCoordinatorTests.cs) generan ZIP en memoria y bases SQLite temporales. El código de cada prueba conserva la procedencia de los valores esperados.
