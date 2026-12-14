---
tags: [decisión, validación, SLD]
---

# D012 · Sensor de color virtual realista

- **Fecha:** 2026-11-17 (reducida al núcleo el 2026-11-18, por [[D013 Enfoque del TFM - puesta en marcha virtual]]) · **Estado:** 🟡 **Umbral aplicado** (2026-12-14); sensor realista (opción B) en propuesta

## Contexto
En la maqueta real ([[D011 Validación con la planta real]], [[2026-11-17]]):
- FactoryMain separa rojo y azul en **1460**: `set_calib_data_SLD()` (`vscode/lib/SLD.py:155-170`) ignora el archivo de calibración y fija ese valor.
- Las rojas reales leen **cerca del umbral, ≈ 1400-1460**, y varían de pieza a pieza. Con FactoryMain, 4 de 11 rojas se fueron a la azul por piezas que leían alto.
- `soluciones/nivel4.py` (umbral 1400): rojas 0/3 en la real. El mismo programa con 1460: rojas 3/3.

En la virtual, el sensor de color da un valor fijo por color: `tensionRoja = 1275 mV` (`Unity/Assets/Scripts/PlantaVirtual/ParametrosSLD.cs:100`, «valor de prueba, no medido»). Una roja virtual cae siempre en su rampa, con 1400 y con 1460. **El mismo código da un resultado distinto en las dos plantas**, justo lo que [[D013 Enfoque del TFM - puesta en marcha virtual]] no admite.

## Opciones
- A. **Dejar el sensor como está.** Un programa con un umbral mal puesto funciona en la virtual y falla en la real.
- B. **Sensor realista:** el sensor virtual da a las rojas valores como los reales (≈ 1400-1460), con ruido de pieza a pieza.

## Propuesta
**B.** Se corrige la planta virtual con medidas reales; el código de control no se toca.
- `ParametrosSLD.cs` / `SensorColorVirtual.cs`: rojas en ≈ 1400-1460 con ruido. Así, un programa con 1400 falla en la virtual con algunas rojas, igual que en la maqueta.
- Blanca y azul siguen igual hasta medirlas con la consola de ROBO Pro (`Color: …`).

## Por qué
- **Evidencia:** rojas 0/3 con 1400 y 3/3 con 1460 en la maqueta real; la virtual daría 3/3 en los dos casos.
- Es el criterio de [[D013 Enfoque del TFM - puesta en marcha virtual]]: mismo código → mismo resultado.

## Antes de aplicarla
- [x] Umbral: la virtual usa el 1460 de FactoryMain (2026-12-14, `fc414a9`): `run_virtual.py` carga la calibración de fábrica después de arrancar `thread_SLD`, como `FactoryMain.py:102`. Decidido por Mario.
- [ ] Sensor realista: Mario decide (B o A) cuando haya tensiones reales medidas (después de V5).
- [ ] Medir las tensiones reales por color: lanzar FactoryMain desde ROBO Pro Coding y apuntar los `Color: …` en `virtual/validacion/plantillas/real_consola.csv`.
- [ ] Decidir el modelo de ruido (rango y reparto) a partir de esas medidas.

## Fuera de esta decisión (extra)
Corregir el umbral 1400 de los ejercicios del alumno es un extra, no núcleo: [[Extras - ideas]].

Relacionado: [[D006 Protocolo vio]], [[D011 Validación con la planta real]], [[D013 Enfoque del TFM - puesta en marcha virtual]], [[SLD - Clasificadora]].
