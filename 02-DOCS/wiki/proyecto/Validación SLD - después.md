---
tags: [validación, SLD, informe]
---

# Validación de la SLD · después de calibrar la cinta (2026-12-14)

> Informe **«después»** de V6 ([[D011 Validación con la planta real]]): la misma comparación que [[Validación SLD - antes]], con `vMax` = 46,6 mm/s identificada de las trazas reales (`80c1d43`). Generado con `comparar_trazas.py`; las tablas de abajo son su salida sin tocar. Plantilla del cierre: [[Informe SLD - después de calibrar]].

## Lectura en cuatro líneas
- **Tiempos: los 12 tramos cumplen.** Errores de la media entre −6 % y +0,2 %; el más alto, I3→cilindro de la blanca (−0,24 s, −19 %), entra por el suelo de 2 × 0,2 s de D011. Antes la virtual iba ≈ 2 veces más rápida.
- **Transporte y secuencia:** cada pieza cae en la rampa que decide la planta (real 21/21, virtual 15/15). El veredicto sale NO CUMPLE **solo** por el 95 % de secuencia de la real: es el ciclo 22, la azul que quedó partida entre dos archivos al grabar (notas de `real_roja_20261117_204204`), no un fallo de ninguna planta.
- **Color:** blancas y azules 100 % en las dos. Rojas sin juzgar hasta medir la tensión de cada pieza ([[D012 Sensor de color virtual realista]], opción B).
- **Lo que falta para cerrar la SLD:** tensiones reales y sensor realista (D012 B), medir con regla la distancia I1→I3 (la identificación supone la de la escena, 225 mm) y la **dispersión**: la virtual varía 0,01-0,1 s de pieza a pieza y la real 0,1-0,6 s ([[D014 Método de calibración y validación por componentes]], variación entre pasadas).

![[2026-12-14_V6_tiempos_despues.png]]
*Tiempos medios por tramo, real frente a virtual, con la cinta calibrada.*

## Cómo se calibró
- De arranque de la cinta a I3: real 4,47 s (n = 21), virtual 2,08 s con `vMax` = 100 mm/s. Razón 2,146 → `vMax` = 100 / 2,146 = **46,6 mm/s**.
- Comprobación independiente: la fase 2 (350), que no se usó para calcular, daba la misma razón (2,17-2,26). Un solo parámetro explicaba el error de las dos fases.

## Resultado de la comparación

Ciclos: real 22, virtual 15.  Periodo de muestreo real: 0.2 s. Tolerancia: 10 % o ≤ 0.40 s.

### Clasificación y secuencia

| Origen | Rampa = decisión de la planta (D011) | Sin dato | Acierto frente al color de la pieza | Secuencia correcta | Rampa vista en la traza |
|---|---|---|---|---|---|
| Real | 100 % (21/21) | 1 | 81 % (17/21) | 95 % (21/22) | 95 % (21/22) |
| Virtual | 100 % (15/15) | 0 | 100 % (15/15) | 100 % (15/15) | 100 % (15/15) |

### Acierto por color (real frente a virtual)

| Color | Real | Virtual | Cumple |
|---|---|---|---|
| blanca | 100 % (5/5) | 100 % (5/5) | ✅ |
| roja | 64 % (7/11) | 100 % (5/5) | sin juzgar: la real falla y faltan las tensiones de cada pieza (D012) |
| azul | 100 % (5/5) | 100 % (5/5) | ✅ |

### Tiempos: virtual frente a real (dt/sld) (segundos, media ± desviación)

| Color | Tramo | Real (dt/sld) | Virtual | Diferencia | Error | Cumple |
|---|---|---|---|---|---|---|
| blanca | I1 → I3 (cinta 512) | 4.837 ± 0.190 (n=5) | 4.716 ± 0.187 (n=5) | -0.122 | -2.5 % | ✅ |
| blanca | I3 → cilindro | 1.258 ± 0.098 (n=5) | 1.017 ± 0.012 (n=5) | -0.241 | -19.2 % | ✅ |
| blanca | Fase 2 (cinta 350) | 1.060 ± 0.283 (n=5) | 1.013 ± 0.014 (n=5) | -0.048 | -4.5 % | ✅ |
| blanca | Ciclo I1 → cilindro | 6.095 ± 0.201 (n=5) | 5.732 ± 0.195 (n=5) | -0.363 | -6.0 % | ✅ |
| roja | I1 → I3 (cinta 512) | 4.948 ± 0.665 (n=7) | 4.780 ± 0.030 (n=5) | -0.168 | -3.4 % | ✅ |
| roja | I3 → cilindro | 2.792 ± 0.162 (n=7) | 2.712 ± 0.009 (n=5) | -0.080 | -2.9 % | ✅ |
| roja | Fase 2 (cinta 350) | 2.728 ± 0.111 (n=7) | 2.707 ± 0.010 (n=5) | -0.021 | -0.8 % | ✅ |
| roja | Ciclo I1 → cilindro | 7.740 ± 0.637 (n=7) | 7.492 ± 0.026 (n=5) | -0.248 | -3.2 % | ✅ |
| azul | I1 → I3 (cinta 512) | 4.662 ± 0.248 (n=9) | 4.674 ± 0.098 (n=5) | +0.012 | +0.2 % | ✅ |
| azul | I3 → cilindro | 4.829 ± 0.138 (n=9) | 4.781 ± 0.013 (n=5) | -0.049 | -1.0 % | ✅ |
| azul | Fase 2 (cinta 350) | 4.803 ± 0.114 (n=9) | 4.775 ± 0.013 (n=5) | -0.028 | -0.6 % | ✅ |
| azul | Ciclo I1 → cilindro | 9.491 ± 0.245 (n=9) | 9.454 ± 0.105 (n=5) | -0.037 | -0.4 % | ✅ |

**Veredicto: NO CUMPLE**

### Detalle por pieza · real

| # | Archivo | Esperado | I1_on | cinta_on_1 | I3_on | cinta_on_2 | cilindro_on | rampa | Rampa | Secuencia |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | real_azul_20261117_204709.jsonl | azul | 0.000 | 0.420 | 5.103 | 5.103 | 10.000 | 10.205 | azul | OK |
| 2 | real_azul_20261117_204709.jsonl | azul | 0.000 | 0.250 | 4.539 | 4.539 | 9.287 | 9.694 | azul | OK |
| 3 | real_azul_20261117_204709.jsonl | azul | 0.000 | 0.633 | 4.833 | 4.833 | 9.750 | 10.171 | azul | OK |
| 4 | real_azul_20261117_204709.jsonl | azul | 0.000 | 0.429 | 4.676 | 4.676 | 9.282 | 9.505 | azul | OK |
| 5 | real_azul_20261117_204709.jsonl | azul | 0.000 | 0.438 | 4.753 | 4.753 | 9.450 | 9.662 | azul | OK |
| 6 | real_blanca_20261117_203739.jsonl | blanca | 0.000 | 0.251 | 4.923 | 4.923 | 6.249 | 6.466 | blanca | OK |
| 7 | real_blanca_20261117_203739.jsonl | blanca | 0.000 | 0.211 | 4.746 | 5.168 | 5.856 | 6.071 | blanca | OK |
| 8 | real_blanca_20261117_203739.jsonl | blanca | 0.000 | 0.236 | 4.640 | 4.640 | 6.003 | 6.003 | blanca | OK |
| 9 | real_blanca_20261117_203739.jsonl | blanca | 0.000 | 0.414 | 4.753 | 5.034 | 6.015 | 6.265 | blanca | OK |
| 10 | real_blanca_20261117_203739.jsonl | blanca | 0.000 | 0.259 | 5.125 | 5.408 | 6.352 | 6.774 | blanca | OK |
| 11 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.253 | 6.368 | 6.368 | 8.986 | 9.410 | roja | OK |
| 12 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.433 | 4.821 | 4.821 | 9.554 | 9.826 | azul | OK |
| 13 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.000 | 4.383 | 4.383 | 9.292 | 9.499 | azul | OK |
| 14 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.223 | 4.301 | 4.538 | 9.337 | 9.760 | azul | OK |
| 15 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.241 | 4.308 | 4.308 | 7.005 | 7.427 | roja | OK |
| 16 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.439 | 5.047 | 5.260 | 8.087 | 8.304 | roja | OK |
| 17 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.451 | 4.729 | 4.729 | 7.508 | 7.756 | roja | OK |
| 18 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.437 | 4.552 | 4.552 | 9.471 | 9.715 | azul | OK |
| 19 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.000 | 4.809 | 4.809 | 7.418 | 7.835 | roja | OK |
| 20 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.470 | 4.606 | 4.840 | 7.503 | 7.750 | roja | OK |
| 21 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.435 | 4.771 | 4.771 | 7.674 | 7.909 | roja | OK |
| 22 | real_roja_20261117_204204.jsonl | roja | 0.000 | 0.215 | - | - | - | - | - | MAL |

### Detalle por pieza · virtual

| # | Archivo | Esperado | I1_on | cinta_on_1 | I3_on | cinta_on_2 | cilindro_on | rampa | Rampa | Secuencia |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | virtual_blanca_20261214_200953.jsonl | blanca | 0.000 | 0.418 | 4.860 | 4.861 | 5.897 | 6.420 | blanca | OK |
| 2 | virtual_blanca_20261214_200953.jsonl | blanca | 0.000 | 0.132 | 4.629 | 4.634 | 5.642 | 6.170 | blanca | OK |
| 3 | virtual_blanca_20261214_200953.jsonl | blanca | 0.000 | 0.018 | 4.470 | 4.477 | 5.474 | 5.999 | blanca | OK |
| 4 | virtual_blanca_20261214_200953.jsonl | blanca | 0.000 | 0.491 | 4.939 | 4.941 | 5.953 | 6.479 | blanca | OK |
| 5 | virtual_blanca_20261214_200953.jsonl | blanca | 0.000 | 0.229 | 4.680 | 4.684 | 5.694 | 6.210 | blanca | OK |
| 6 | virtual_roja_20261214_201155.jsonl | roja | 0.000 | 0.294 | 4.750 | 4.755 | 7.473 | 8.000 | roja | OK |
| 7 | virtual_roja_20261214_201155.jsonl | roja | 0.000 | 0.296 | 4.749 | 4.753 | 7.465 | 7.998 | roja | OK |
| 8 | virtual_roja_20261214_201155.jsonl | roja | 0.000 | 0.339 | 4.790 | 4.798 | 7.493 | 8.020 | roja | OK |
| 9 | virtual_roja_20261214_201155.jsonl | roja | 0.000 | 0.367 | 4.819 | 4.821 | 7.532 | 8.060 | roja | OK |
| 10 | virtual_roja_20261214_201155.jsonl | roja | 0.000 | 0.338 | 4.790 | 4.796 | 7.494 | 8.031 | roja | OK |
| 11 | virtual_azul_20261214_201356.jsonl | azul | 0.000 | 0.074 | 4.539 | 4.544 | 9.302 | 9.829 | azul | OK |
| 12 | virtual_azul_20261214_201356.jsonl | azul | 0.000 | 0.147 | 4.601 | 4.609 | 9.386 | 9.911 | azul | OK |
| 13 | virtual_azul_20261214_201356.jsonl | azul | 0.000 | 0.279 | 4.730 | 4.732 | 9.527 | 10.050 | azul | OK |
| 14 | virtual_azul_20261214_201356.jsonl | azul | 0.000 | 0.300 | 4.750 | 4.759 | 9.533 | 10.069 | azul | OK |
| 15 | virtual_azul_20261214_201356.jsonl | azul | 0.000 | 0.295 | 4.750 | 4.752 | 9.524 | 10.050 | azul | OK |
