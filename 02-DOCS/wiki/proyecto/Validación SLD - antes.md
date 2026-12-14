---
tags: [validación, SLD, informe]
---

# Validación de la SLD · antes de calibrar (2026-12-14)

> Informe **«antes»** de V5 ([[D011 Validación con la planta real]]): la planta virtual sin calibrar frente a la captura real del 2026-11-17. El «después», tras V6, irá en [[Informe SLD - después de calibrar]]. Generado con `comparar_trazas.py` (commit `c9beb15`); las tablas de abajo son su salida sin tocar.

## Lectura en cuatro líneas
- **Secuencia y transporte: igual en las dos plantas.** Todas las piezas caen en la rampa que decide la planta (real 21/21, virtual 15/15). El 95 % de secuencia de la real es la azul que quedó partida entre dos archivos (notas de `real_roja_20261117_204204`), no un fallo de la planta.
- **Color:** blancas y azules 100 % en las dos. Rojas: real 7/11, virtual 5/5. **Sin juzgar** hasta medir la tensión de cada pieza: la virtual da 1275 mV fijos ([[D012 Sensor de color virtual realista]], opción B).
- **Tiempos: NO CUMPLE.** La virtual va **≈ 2 veces más rápida** en todos los tramos (I1→I3: 2,3 s frente a 4,8 s). El error es casi igual a 512 y a 350: apunta a la velocidad de la cinta (`vMax` de `ParametrosSLD`, una suposición), no a la posición de los cilindros.
- **Siguiente:** V6, calibrar la velocidad de la cinta y las distancias con medidas 🔧 ([[Sesión de maqueta - Cerrar la SLD]]) o identificándolas desde las trazas ([[D014 Método de calibración y validación por componentes]]).

![[2026-12-14_V5_tiempos_antes.png]]
*Tiempos medios por tramo, real frente a virtual, antes de calibrar.*

Datos: trazas reales `virtual/validacion/trazas/real_*_20261117_*.jsonl`; virtuales `virtual_*_20261214_*.jsonl` (5 + 5 + 5, umbral 1460, rampa vaciada tras cada pieza; ver sus `.notas.md`).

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
| blanca | I1 → I3 (cinta 512) | 4.837 ± 0.190 (n=5) | 2.286 ± 0.181 (n=5) | -2.551 | -52.7 % | ❌ |
| blanca | I3 → cilindro | 1.258 ± 0.098 (n=5) | 0.472 ± 0.033 (n=5) | -0.785 | -62.4 % | ❌ |
| blanca | Fase 2 (cinta 350) | 1.060 ± 0.283 (n=5) | 0.469 ± 0.033 (n=5) | -0.592 | -55.8 % | ❌ |
| blanca | Ciclo I1 → cilindro | 6.095 ± 0.201 (n=5) | 2.758 ± 0.202 (n=5) | -3.337 | -54.7 % | ❌ |
| roja | I1 → I3 (cinta 512) | 4.948 ± 0.665 (n=7) | 2.240 ± 0.117 (n=5) | -2.708 | -54.7 % | ❌ |
| roja | I3 → cilindro | 2.792 ± 0.162 (n=7) | 1.253 ± 0.004 (n=5) | -1.539 | -55.1 % | ❌ |
| roja | Fase 2 (cinta 350) | 2.728 ± 0.111 (n=7) | 1.248 ± 0.005 (n=5) | -1.480 | -54.2 % | ❌ |
| roja | Ciclo I1 → cilindro | 7.740 ± 0.637 (n=7) | 3.493 ± 0.119 (n=5) | -4.247 | -54.9 % | ❌ |
| azul | I1 → I3 (cinta 512) | 4.662 ± 0.248 (n=9) | 2.378 ± 0.148 (n=5) | -2.284 | -49.0 % | ❌ |
| azul | I3 → cilindro | 4.829 ± 0.138 (n=9) | 2.220 ± 0.009 (n=5) | -2.609 | -54.0 % | ❌ |
| azul | Fase 2 (cinta 350) | 4.803 ± 0.114 (n=9) | 2.217 ± 0.010 (n=5) | -2.586 | -53.8 % | ❌ |
| azul | Ciclo I1 → cilindro | 9.491 ± 0.245 (n=9) | 4.598 ± 0.148 (n=5) | -4.893 | -51.6 % | ❌ |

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
| 1 | virtual_azul_20261214_200137.jsonl | azul | 0.000 | 0.261 | 2.350 | 2.355 | 4.566 | 5.090 | azul | OK |
| 2 | virtual_azul_20261214_200137.jsonl | azul | 0.000 | 0.428 | 2.510 | 2.515 | 4.737 | 5.261 | azul | OK |
| 3 | virtual_azul_20261214_200137.jsonl | azul | 0.000 | 0.079 | 2.150 | 2.151 | 4.379 | 4.899 | azul | OK |
| 4 | virtual_azul_20261214_200137.jsonl | azul | 0.000 | 0.281 | 2.370 | 2.372 | 4.575 | 5.111 | azul | OK |
| 5 | virtual_azul_20261214_200137.jsonl | azul | 0.000 | 0.431 | 2.510 | 2.512 | 4.734 | 5.260 | azul | OK |
| 6 | virtual_blanca_20261214_195834.jsonl | blanca | 0.000 | 0.141 | 2.231 | 2.236 | 2.684 | 3.210 | blanca | OK |
| 7 | virtual_blanca_20261214_195834.jsonl | blanca | 0.000 | 0.057 | 2.139 | 2.143 | 2.605 | 3.139 | blanca | OK |
| 8 | virtual_blanca_20261214_195834.jsonl | blanca | 0.000 | 0.027 | 2.110 | 2.113 | 2.556 | 3.080 | blanca | OK |
| 9 | virtual_blanca_20261214_195834.jsonl | blanca | 0.000 | 0.439 | 2.520 | 2.521 | 2.987 | 3.510 | blanca | OK |
| 10 | virtual_blanca_20261214_195834.jsonl | blanca | 0.000 | 0.334 | 2.429 | 2.435 | 2.959 | 3.489 | blanca | OK |
| 11 | virtual_roja_20261214_200005.jsonl | roja | 0.000 | 0.069 | 2.150 | 2.155 | 3.396 | 3.929 | roja | OK |
| 12 | virtual_roja_20261214_200005.jsonl | roja | 0.000 | 0.217 | 2.289 | 2.292 | 3.546 | 4.080 | roja | OK |
| 13 | virtual_roja_20261214_200005.jsonl | roja | 0.000 | 0.299 | 2.379 | 2.384 | 3.632 | 4.160 | roja | OK |
| 14 | virtual_roja_20261214_200005.jsonl | roja | 0.000 | 0.005 | 2.090 | 2.095 | 3.344 | 3.871 | roja | OK |
| 15 | virtual_roja_20261214_200005.jsonl | roja | 0.000 | 0.209 | 2.290 | 2.297 | 3.545 | 4.070 | roja | OK |
