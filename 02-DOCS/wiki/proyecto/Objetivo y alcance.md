---
tags: [proyecto]
---

# Objetivo y alcance

Enfoque fijado con el tutor el 2026-11-17: [[D013 Enfoque del TFM - puesta en marcha virtual]].

## Objetivo
**Puesta en marcha virtual** ([[Puesta en marcha virtual]]) de la Learning Factory 4.0: convertir el gemelo digital existente ([[Gemelo en Unity]]), que hoy **necesita la planta física**, en una **planta virtual** en la que **el mismo código Python** que controla una estación, y después la fábrica entera, **da el mismo resultado que en la maqueta real**.
- En **todas** las estaciones: SLD, HBW, VGR, MPO, DPS y SSC.
- Pensado para **escalar a una planta de fabricación real**.

## Criterio: mismo código → mismo resultado
- Se mide con los criterios de [[D011 Validación con la planta real]].
- Donde no coincida, **se corrige la planta virtual con medidas reales**, no el código de control.
- La validación va **dentro de cada estación**: modelar → validar con la maqueta → corregir. No es una fase final.

## Principio rector
Se sustituye el hardware, no la lógica: [[D001 Sustituir el hardware, no la lógica]].

## Qué NO es
- No es un simulador físico de alta fidelidad: basta con un comportamiento a nivel de E/S que dé el mismo resultado que la maqueta ([[Imagen de E-S]]).
- No es otro reproductor de grabaciones: eso ya existe ([[Modo simulación actual]]).

## Alcance
- **Núcleo:** las seis estaciones validadas una a una y FactoryMain entero con el mismo resultado en las dos plantas. Calendario: [[Plan de trabajo]].
- **Extras, solo si sobra tiempo:** lo del alumno (modo programador, dashboard, retos; [[D002 Modo operador y modo programador]]), inyección de fallos y empaquetado ([[D004 Paquete autónomo para el alumno]]). F5, ya hecho en parte, queda como extra adelantado. Ideas: [[Extras - ideas]].
