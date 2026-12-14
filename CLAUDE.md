# TFM · Puesta en marcha virtual de la Learning Factory 4.0

Gemelo digital en Unity (6000.3.6f1, URP) de la Learning Factory 4.0 de Fischertechnik.
Objetivo (D013): el mismo código Python da el mismo resultado en la planta virtual y en la
maqueta real, estación a estación. Si no coincide, se corrige la planta virtual, no el código.
Lo del alumno (F4, F5, F6) es extra.

## Fuente de verdad
La wiki `02-DOCS/wiki` manda. Al empezar, leer en este orden:
index → `00 Contexto para Claude` → último diario → `proyecto/Plan de trabajo` → nota de la fase en curso.

## Reglas (resumen de `decisiones/D003 Forma de trabajo con Claude.md`)
- Mario decide y escribe el código central. Claude explica, propone y revisa; solo escribe
  código repetitivo, explicándolo.
- 🔧 La mecánica y el movimiento los diseña Mario: Claude pregunta y da opciones, no la solución.
- Cada cambio: qué y por qué → dónde (archivo, función, línea) → cómo comprobarlo.
- Pasos pequeños y verificables, **un commit por paso**. No tocar el repo sin que Mario lo pida.
- Mario es nuevo en Git: un comando cada vez, con la salida esperada (`guia/Rutina Git`).

## Repositorio (D005)
- **Nunca push**: lo hace siempre Mario. Nunca `push --force`, `reset --hard` ni `clean`.
- Rama `planta-virtual`. `main` es copia de la de Adrián: no se trabaja en ella.
- No tocar `upstream` ni lo de Adrián: solo `Unity/Assets/Scenes/PlantaVirtual.unity`,
  `Unity/Assets/Scripts/PlantaVirtual/` y `virtual/`. `ProjectSettings/` y `manifest.json`
  solo con permiso y en commit aparte.

## Al cerrar la sesión
Nota en `diario/AAAA-MM-DD.md`, y `00 Contexto para Claude` y `Plan de trabajo` al día.

Responde siempre en español.
