# Guía de verificación operativa de descarga

Consulta el [manual de configuración y recuperación](../../docs/40-delivery/local-operation.md) para iniciar el servidor y el firmador bajo sus respectivas cuentas, enrolar o rotar la credencial y ubicar los ZIP del perfil.

**Estado** Procedimiento previsto. La [línea base](../../README.md) permite compilar y ejecutar la consulta pública actual. Los pasos siguientes usan capacidades propuestas, con datos sintéticos hasta que exista autorización para probar el proveedor real.

1. Preparar dos perfiles y un certificado sintético válido para el primero. Registrar el perfil mediante el canal local y comprobar el rechazo de un certificado que no corresponda.
2. Con el cliente conectado, pedir CFDI recibidos de un mes. Anotar `solicitudRef` y el ID SAT devuelto por el proveedor simulado.
3. Reabrir la sesión y retomar el estado. Cuando el resultado simulado ofrezca paquetes, solicitar la recuperación de uno.
4. Comprobar la referencia autorizada, la huella y la ubicación por perfil según el manifiesto. Repetir la recuperación y cotejar que sigue apuntando al archivo existente.
5. Intentar consultar la solicitud y abrir la referencia desde el segundo perfil. Observar denegación previa a la llamada externa y correlación en la bitácora.
6. En la fase real autorizada, repetir el recorrido con una e.firma administrada localmente, un periodo controlado y los endpoints confirmados. Guardar solo la evidencia necesaria según la política de datos.

Casos, criterios de aceptación y asignación de pruebas en el [plan](plan.md). La descarga real está pendiente hasta designar perfil y operador de prueba.
