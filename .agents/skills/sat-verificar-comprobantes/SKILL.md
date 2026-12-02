---
name: sat-verificar-comprobantes
description: Verifica un CFDI aportado o consulta su estado público ante el SAT.
---

# Verifica un CFDI aportado o consulta su estado público ante el SAT

Lee el comprobante con `sat_leer_xml_cfdi` si el operador aportó un XML. Obtén UUID, RFC emisor y receptor, total y los ocho caracteres finales del sello. Llama `sat_consultar_cfdi` con esos datos y conserva por separado el estado reportado, la condición de cancelación y los campos leídos del XML. Consulta la cobertura para validaciones adicionales.

Consulta [los límites de lectura](../../../docs/30-design/read-only-boundary.md) y comunica los accesos que falten.
