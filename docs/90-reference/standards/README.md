# Estandares de construccion - copia sellada

**Esto es una copia derivada. No se edita aqui.** Una correccion se hace en el origen y se
resincroniza; editar esta copia crea una regla que ningun otro proyecto hereda y que la
proxima sincronizacion borra sin avisar.

| | |
| --- | --- |
| Origen | `skills/coding-standards/references` del checkout de `sdlc-agent` |
| Sincronizado | 2026-11-26 |

| Archivo | SHA-256 |
| --- | --- |
| `csharp.md` | 356c01f5bc02c2ce5f8365d76aaf958a7ebd892c3a243798d60d1d0491355951 |
| `principles.md` | 9657496395c56df3d46264a65f82efaff46bbdb2dc6d3ad3ce1b7e979fd175ed |

## Resincronizar y comprobar

```powershell
$seal = Join-Path $env:USERPROFILE 'Documents/projects/agent/sdlc-agent/skills/coding-standards/scripts/seal.py'

# Actualiza la copia y vuelve a sellar
python $seal --destino docs/90-reference/standards --lenguajes csharp

# Comprueba sin escribir: falla si la copia y el origen difieren (para CI)
python $seal --destino docs/90-reference/standards --lenguajes csharp --check
```

`--check` sale con codigo 1 si un archivo cambio en el origen, si le falta un archivo a la
copia, o si alguien edito la copia a mano. Los tres casos son la misma senal: la copia dejo
de valer como referencia y hay que resincronizar.
