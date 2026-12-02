# Preset sdlc-es

Preset de Spec Kit que usa `sdlc-agent`. Reemplaza la plantilla de especificación
(`spec-template`) por una versión en español que:

- registra la release y los requisitos de origen de la feature;
- escribe las historias con el estándar del proyecto (título verbo + objeto, criterios con
  nombre AC01, AC02…);
- deja las historias P2 y posteriores en «Para después», para moverlas al parking lot.

## Instalar en un proyecto

```bash
specify preset add --dev <ruta de sdlc-agent>/presets/sdlc-es
specify preset resolve spec-template   # debe indicar que sale de sdlc-es
```

Probado con `specify-cli` 1.0.12.
