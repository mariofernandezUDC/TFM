---
tags: [decisión, alcance]
---

# D013 · Enfoque del TFM: puesta en marcha virtual

- **Fecha:** 2026-11-17 · **Estado:** ✅ Aceptada

## Contexto
En la reunión del 2026-11-17 ([[Reunión tutor 2026-11-17 - Acta]]), Javier (tutor) aclaró el objetivo del TFM. Hasta entonces el trabajo se había ido hacia el alumno (F5: modo programador, lanzador, dashboard), y la validación con la maqueta estaba al final del plan (F7).

## Decisión

### 1. Objetivo principal: puesta en marcha virtual
- **El mismo código Python** que controla una estación, y después la fábrica entera, **da el mismo resultado** en la planta virtual y en la maqueta real.
- En **todas** las estaciones: SLD, HBW, VGR, MPO, DPS y SSC.
- Pensado para **escalar a una planta de fabricación real**: el método (modelar, validar, corregir) tiene que valer fuera de la maqueta.

### 2. Criterio: mismo código → mismo resultado
- Donde no coincida, **se corrige la planta virtual con medidas reales**. El código de control no se toca.
- Cómo se mide «igual»: [[D011 Validación con la planta real]].

### 3. Lo del alumno es extra
- Modo programador, dashboard, retos, inyección de fallos y empaquetado son **extras**. Javier los considera un añadido para cuando la planta virtual sea fiable.
- F5 (ya hecho en parte) queda como **extra adelantado**. No se invierte más en él hasta cerrar el núcleo.
- Ideas guardadas para después: [[Extras - ideas]].

### 4. La validación va dentro de cada estación
- Cada estación sigue el ciclo **modelar → validar con la maqueta → corregir**.
- La validación no es una fase final: una estación no está cerrada hasta que da el mismo resultado que la real.

## Por qué
- Es lo que pide el tutor: si el mismo código funciona en las dos plantas, el trabajo está «medio hecho».
- Encaja con [[D001 Sustituir el hardware, no la lógica]]: la lógica original no cambia, solo el hardware.
- La prueba del 2026-11-17 ya lo demuestra a pequeña escala: el umbral de color hacía que un programa correcto en la virtual fallara en la real ([[D012 Sensor de color virtual realista]]).
- Validar al final deja los errores del modelo para cuando ya no hay tiempo de corregirlos.

## Consecuencias
- El [[Plan de trabajo]] se reordena por estaciones, cada una con su validación.
- Las sesiones de maqueta pasan a ser el recurso crítico: se reservan con antelación.
- F4 (inyección de fallos), F5 ampliado y F6 (empaquetado) solo si sobra tiempo.
- Método propuesto para calibrar y validar todas las estaciones: [[D014 Método de calibración y validación por componentes]].

Relacionado: [[D001 Sustituir el hardware, no la lógica]], [[D011 Validación con la planta real]], [[D012 Sensor de color virtual realista]], [[Reunión tutor 2026-11-17 - Acta]], [[Objetivo y alcance]].
