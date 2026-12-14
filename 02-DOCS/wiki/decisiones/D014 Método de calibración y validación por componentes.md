---
tags: [decisión, validación, calibración, método]
---

# D014 · Método de calibración y validación por componentes

- **Fecha:** 2026-11-18 · **Estado:** 📝 **Propuesta** (decide Mario; no se aplica todavía)

## Contexto
[[D013 Enfoque del TFM - puesta en marcha virtual]] pide que el mismo código dé el mismo resultado en la planta virtual y en la real, **en las seis estaciones**. [[D011 Validación con la planta real]] fija cómo se mide «igual», pero con los datos y el método de la SLD no basta para escalar:
- `dt/*` muestrea cada **≥ 0,2 s** (hilo lento de `Digital_Twin.py:325`) y no trae **C1** (solo sale a `logging.DEBUG`, `SLD.py:92`) ni la **tensión del sensor de color**.
- Calibrar a mano cada estación (mirar trazas, ajustar a ojo) no escala a seis estaciones ni a una planta de fabricación real.
- Sin pruebas automáticas, un cambio en la planta virtual para el VGR puede romper la SLD sin que nadie lo vea.

## Propuesta: tres mejoras

### 1. Datos reales de más calidad: registrador de E/S en el TXT
- Un **hilo aparte** en el TXT que guarda **entradas, salidas y contadores a alta frecuencia**.
- **No toca la lógica de control:** corre al lado de FactoryMain o del programa que se valide.
- Cubre lo que falta en `dt/*`: resolución por debajo de 0,2 s, C1 y la tensión del sensor de color.
- **Preparado antes de la sesión de maqueta de toda la fábrica** ([[Plan de trabajo]], nov–dic).

### 2. Calibración a partir de datos
- Cada **tipo de componente** es un modelo con parámetros: motor con encoder, barrera, cilindro, sensor de color…
- Los parámetros se **ajustan automáticamente desde las trazas reales**. Ejemplo: velocidad de la cinta = distancia entre sensores / tiempo entre sus flancos.
- El mismo modelo se repite en las 6 estaciones → **escala**: una estación nueva reutiliza los modelos y solo aporta sus trazas y su geometría.
- En la memoria: **«identificación de parámetros»**.

### 3. Validación automática
- Las trazas reales grabadas forman un **banco de pruebas**.
- **Cada cambio en la planta virtual se compara solo contra ellas**, con los criterios de [[D011 Validación con la planta real]].
- Evita regresiones entre estaciones: un cambio para el VGR que rompa la SLD salta en el banco.

### Nota: variación entre pasadas
La planta real **varía de pasada en pasada** (p. ej. las rojas leen ≈ 1400-1460 según la pieza, [[D012 Sensor de color virtual realista]]). La virtual debe reproducir **esa variación razonable**, no solo la media: los modelos de la mejora 2 ajustan también la dispersión, y el banco de la mejora 3 compara distribuciones, no solo medias.

## Por qué
- Sin C1 ni la tensión de color, y con 0,2 s de muestreo, hay tramos que no se pueden calibrar ni validar (ver D011, criterios de tiempos).
- Un método por componentes, y no por estación, es lo que hace que el trabajo de la SLD sirva para las otras cinco y para una planta real.
- Validación automática: el núcleo del TFM es que la planta virtual sea fiable; sin banco de pruebas, cada estación nueva pone en riesgo las anteriores.

## Antes de aplicarla
- [ ] Mario decide.
- [ ] Registrador: qué se graba, a qué frecuencia y dónde se guarda en el TXT; comprobar que no retrasa el control.
- [ ] Lista de tipos de componente y sus parámetros 🔧.
- [ ] Formato del banco de pruebas (a partir de `virtual/validacion/`).

Relacionado: [[D001 Sustituir el hardware, no la lógica]], [[D011 Validación con la planta real]], [[D012 Sensor de color virtual realista]], [[D013 Enfoque del TFM - puesta en marcha virtual]], [[Plan de trabajo]], [[Motor con encoder]].
