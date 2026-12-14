---
tags: [proyecto, SLD, validación, informe]
---

# Informe SLD · Después de calibrar (esbozo)

> **Estado:** ⏳ esbozo. Se rellena después de la [[Sesión de maqueta - Cerrar la SLD]], con V6 hecho (planta virtual calibrada) y V3 y V5 repetidos.
> Es la prueba de que la SLD está **cerrada** según [[D013 Enfoque del TFM - puesta en marcha virtual]]: el mismo código da el mismo resultado en las dos plantas, con los criterios de [[D011 Validación con la planta real]]. Sirve de base para el capítulo de la SLD en la memoria ([[Estructura de la memoria]]).

## 0. Dónde va cada informe
`comparar_trazas.py --salida` escribe siempre en el mismo archivo y lo pisa. Propuesta (decide Mario):
- **Antes** (V5 con los parámetros provisionales): `02-DOCS/attachments/validacion/AAAA-MM-DD_V5_antes.md`
- **Después** (V5 tras V6): `02-DOCS/attachments/validacion/AAAA-MM-DD_V5_despues.md`
- **Esta nota** resume y compara las dos. Las tablas largas se quedan en los adjuntos.

## 1. Qué se compara
| | Planta real | Planta virtual |
|---|---|---|
| Programa | FactoryMain (`SLD.py` original), umbral 1460 | `run_virtual.py` (mismo `SLD.py`), umbral 1460 (`fc414a9`) |
| Piezas | _n_ blancas, _n_ rojas, _n_ azules (fecha) | 5 + 5 + 5 (fecha) |
| Fuente del tiempo | `ts` del TXT, muestreo ≥ 0,2 s | `t_pc` de `vio/txt5/*` |
| Trazas | `virtual/validacion/trazas/real_*.jsonl` | `virtual/validacion/trazas/virtual_*.jsonl` |

## 2. Qué se cambió en la planta virtual (V6)
Solo la planta virtual; el código de control no se toca (D013, punto 2).

| Parámetro (`ParametrosSLD.asset`) | Antes | Después | De dónde sale | Commit |
|---|---|---|---|---|
| `vMax` | 100 mm/s (provisional) | | | |
| curva velocidad ↔ consigna (300 / 350 / 512) | — | | | |
| `posI1`, `posI2`, `posI3` | 0,1 / 120,1 / 225,1 mm (escena) | | | |
| `posCilindroBlanco/Rojo/Azul` | 247,6 / 307,7 / 367,6 mm (escena) | | | |
| `mmPorCambioC1` | 6,0 mm | | | |
| `toleranciaCaptura` | 10 mm (provisional) | | | |
| `tiempoExtension`, `tiempoRetorno` | 0,15 / 0,15 s | | | |
| `tensionBlanca/Roja/Azul`, `ruidoColor` | 675 / 1275 / 1700 mV, ruido 0 | | | |

❓ Para la defensa: ¿qué parámetro cambió más el resultado? (Pista: mirar qué tramo de tiempos se movió más entre «antes» y «después».)

## 3. Resultado: antes y después
### Clasificación y secuencia
| Métrica | Real | Virtual antes | Virtual después | Objetivo (D011) | ¿Cumple? |
|---|---|---|---|---|---|
| Decide como la planta con esa tensión | | | | igual en ambas | |
| Secuencia correcta | 21/21 (17-11) | | | 100 % | |
| Rampa vista en la traza | | | | — | |

> Antes de rellenar esto: corregir `clasificacion()` de `comparar_trazas.py` (V5.2). Hoy compara con el color esperado, no con la decisión de la planta.

### Tiempos (s, media ± desviación)
| Color | Tramo | Real | Virtual antes | Error antes | Virtual después | Error después | Cumple (≤ 10 % o ≤ 0,4 s) |
|---|---|---|---|---|---|---|---|
| Blanca | I1→I3 | 4,84 ± 0,19 | | | | | |
| Blanca | I3→cilindro | 1,26 ± 0,10 | | | | | |
| Blanca | I1→rampa | 6,32 ± 0,31 | | | | | |
| Roja | I1→I3 | 4,95 ± 0,66 | | | | | |
| Roja | I3→cilindro | 2,79 ± 0,16 | | | | | |
| Roja | I1→rampa | 8,06 ± 0,65 | | | | | |
| Azul | I1→I3 | 4,66 ± 0,25 | | | | | |
| Azul | I3→cilindro | 4,83 ± 0,14 | | | | | |
| Azul | I1→rampa | 9,78 ± 0,25 | | | | | |

Valores reales del 2026-11-17 (`2026-11-17_V2_resultados_reales.md`); se sustituyen si la nueva sesión graba más piezas.

Gráfica: `02-DOCS/attachments/validacion/AAAA-MM-DD_tiempos_real_vs_virtual.png` (la saca `comparar_trazas.py --grafica`).

### Control con vídeo
| Pieza | Tramo | Vídeo (60 fps) | Traza real | Diferencia |
|---|---|---|---|---|
| | | | | |

## 4. Sensor de color (D012)
- Tensiones reales medidas: blanca ___, roja ___ (rango ___), azul ___.
- Decisión de Mario: opción A (dejarlo) o B (sensor realista con ruido) → se apunta en [[D012 Sensor de color virtual realista]].
- Prueba que lo confirma: un programa con umbral 1400 (`nivel4.py`) falla con algunas rojas **en las dos plantas** (real: 0/3 el 17-11).

## 5. Veredicto
**SLD: CUMPLE / NO CUMPLE** con los criterios de D011.
- Si no cumple: qué tramo, por qué, y qué se corrige (siempre en la planta virtual).
- Si cumple: la SLD se marca ✅ en el [[Plan de trabajo]] y se escribe su capítulo de la memoria.

## 6. Lo que se aprende para las demás estaciones
Para [[D014 Método de calibración y validación por componentes]] y para la [[Siguiente estación - propuesta]]:
- Qué componentes quedan calibrados y se reutilizan (motor sin encoder con finales de carrera, barrera, sensor de color, cilindro, compresor).
- Qué faltó en las trazas (resolución, C1, tensión) y cómo se cubre en la próxima estación.
- Cuánto tiempo de maqueta hizo falta: sirve para reservar las siguientes sesiones.

Relacionado: [[SLD - Clasificadora]], [[D011 Validación con la planta real]], [[D012 Sensor de color virtual realista]], [[Sesión de maqueta - Cerrar la SLD]].
