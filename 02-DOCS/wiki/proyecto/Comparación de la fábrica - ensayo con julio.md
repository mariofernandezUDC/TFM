---
tags: [validación, fábrica, informe]
---

# Comparación de la fábrica entera · ensayo con las grabaciones de julio (2026-12-28)

> **Es un ensayo del comparador, no la validación** ([[D011 Validación con la planta real]]). Hay una sola grabación real por color, y parte de las velocidades de la virtual se sacaron de esas mismas grabaciones. La validación necesita datos nuevos: [[Pruebas en la planta real]]. Adrián no tiene más (su base de datos los borraba sola, 2026-12-29), así que solo pueden salir de la maqueta.

## Lectura rápida
Pedir una pieza, desde que el robot la coge en el almacén hasta que la deja en la salida:

| | Segundos | Diferencia | Tramos que cumplen |
|---|---|---|---|
| Real (julio) | 91,3 | | |
| Virtual, primera comparación | 82,1 | −9,2 s (−10 %) | 8 de 16 |
| **Virtual, con el tiempo del chip** | **87,5** | **−3,9 s (−4 %)** | **9 de 16** |

Entre una y otra solo cambió el lector del chip. Con él pasan a cumplir dos: el total y «de la rampa al lector». «Ir a por ella a la rampa» deja de cumplir por 0,1 s (6,9 → 6,5 s), y ahí el chip no interviene: es lo que varía la virtual de una pasada a otra.

### El chip
En las tres grabaciones de julio **falla el primer intento de grabar el chip**. `nfc_write_history()` (VGR.py) escribe, lee para comprobar, no lee nada, espera 1 s y repite; el segundo intento va bien en unos 0,2 s. Se ve en `dt/dps/nfc`: Raw → None → Raw. El 2026-11-17 el registro del broker tiene ese mismo patrón dos veces (se reconoce por el tamaño de los mensajes). Por qué falla, no se sabe.

La virtual hace ahora lo mismo, con el programa original sin tocar. Está arriba en `virtual/nfc_virtual.py`, provisional: `DETECTAR_S` 1,1 s, `PRIMER_INTENTO_S` 3,6 s y `PRIMER_INTENTO_FALLA`. Al guardar una pieza se aplica igual (unos 5,5 s más), pero de eso no hay grabación real con la que comparar.

### Lo que queda
| Tramo | Diferencia | Por qué |
|---|---|---|
| Del almacén al horno | −1,7 s | El robot real tarda más en el recorrido. Falta medirlo |
| Hornear | −1,2 s | La luz parpadea 14 veces: unos 0,48 s cada vez en la maqueta y 0,41 en la virtual. Parece que cada orden al TXT del horno tarda unos 40 ms más (hipótesis) |
| Del chip a la salida | −1,0 s | Solo falla la blanca: en julio su primer intento duró 5,1 s y los otros dos, unos 3 |
| Ir a por ella a la rampa | −0,8 s | Robot, como el primero |
| Meter la bandeja, cogerla con el brazo y clasificar la azul | de +0,1 a +0,8 s | Sin explicar |

![[2026-12-28_fabrica_pedidos_julio_chip.png]]
*Con el tiempo del chip. La gráfica de antes: [[2026-12-28_fabrica_pedidos_julio.png]].*

## Valores que salen de julio
⚠️ **No usar `datosPieza{Blanca,Roja,Azul}.json` para validar lo que dependa de esta tabla:** la virtual se ajustó con ellas y acertaría por construcción. Para validar hacen falta grabaciones nuevas.

| Estación | Valor sacado de julio | Dónde |
|---|---|---|
| Robot | Velocidad de giro, vertical y extensión (seis valores) | `ParametrosVGR.asset` |
| Almacén | Velocidad horizontal y vertical, de la horquilla y de la cinta | `ParametrosHBW.asset` |
| Horno | Velocidad de la bandeja, del brazo y de la mesa | `ParametrosMPO.asset` |
| Lector del chip | Detectar, primer intento y que falle | `virtual/nfc_virtual.py` |
| Cámara y ambiente | LDR, temperatura, humedad y presión (no deciden nada) | `ParametrosSSC.asset`, `dispositivos.py` |

La **clasificadora** no está en la tabla: su cinta (46,6 mm/s) se calibró con las trazas del 2026-11-17, y la cinta de salida del horno usa la misma velocidad.

## Informe del programa, sin tocar

Hecho con `virtual/validacion/comparar_fabrica.py`. Cumple si la media se desvía un 10 % o menos, o 0,4 s o menos (D011).

**9 de 16 tramos cumplen.** Por mirar: del almacén al horno (robot); dejarla → meter la bandeja (horno); hornear (horno); sacarla → cogerla con el brazo (horno); de la entrada a los cilindros (clasificadora); ir a por ella a la rampa (robot); del chip a la salida (salida).

### Guardar una pieza (0 ciclos reales, 3 virtuales)

| Estación | Tramo | Real, s | Virtual, s | Diferencia | |
|---|---|---|---|---|---|
| Robot | de la entrada a cogerla | – | 6,8 (6,4–7,4) | – | sin datos reales |
| Robot | cogerla → leer el color | – | 3,6 (3,5–3,9) | – | sin datos reales |
| Almacén | sacar la caja vacía por la cinta | – | 5,9 (5,8–6,0) | – | sin datos reales |
| Robot | leer el color → dejarla en la caja | – | 32,8 (32,0–33,3) | – | sin datos reales |
| Almacén | devolver la caja por la cinta | – | 1,9 (1,8–1,9) | – | sin datos reales |
| TOTAL | de la entrada a la caja | – | 43,2 (42,9–43,5) | – | sin datos reales |

### Pedir una pieza (3 ciclos reales, 3 virtuales)

| Estación | Tramo | Real, s | Virtual, s | Diferencia | |
|---|---|---|---|---|---|
| Almacén | sacar la caja por la cinta | 6,1 (5,9–6,2) | 5,9 (5,7–6,0) | −0,2 s (−3 %) | ✅ |
| Robot | del almacén al horno | 12,3 (12,1–12,4) | 10,6 (10,6–10,6) | −1,7 s (−13 %) | ❌ azul, blanca, roja |
| Almacén | devolver la caja por la cinta | 1,8 (1,7–1,8) | 1,8 (1,8–1,8) | +0,1 s (+5 %) | ✅ |
| Horno | dejarla → meter la bandeja | 2,9 (2,5–3,1) | 3,7 (3,3–4,1) | +0,8 s (+29 %) | ❌ azul, roja |
| Horno | hornear | 7,8 (7,6–8,0) | 6,6 (6,5–6,7) | −1,2 s (−15 %) | ❌ azul, blanca, roja |
| Horno | sacarla → cogerla con el brazo | 3,7 (3,6–3,7) | 4,1 (4,1–4,1) | +0,4 s (+12 %) | ❌ blanca, roja |
| Horno | brazo del horno a la mesa | 11,0 (10,9–11,1) | 11,1 (11,1–11,1) | +0,1 s (+1 %) | ✅ |
| Horno | mesa: de dejarla a fresar | 3,4 (3,4–3,4) | 3,3 (3,3–3,3) | −0,1 s (−4 %) | ✅ |
| Horno | mesa: de fresar a la cinta | 7,5 (7,4–7,6) | 7,4 (7,4–7,4) | −0,1 s (−1 %) | ✅ |
| Clasificadora | de la mesa a la entrada | 2,0 (1,7–2,1) | 1,9 (1,8–1,9) | −0,1 s (−6 %) | ✅ |
| Clasificadora | de la entrada a los cilindros | 4,7 (4,5–5,1) | 4,9 (4,8–5,0) | +0,1 s (+3 %) | ❌ azul |
| Clasificadora | de los cilindros a la rampa | 3,2 (1,4–5,1) | 3,5 (1,7–5,4) | +0,3 s (+8 %) | ✅ |
| Robot | ir a por ella a la rampa | 7,3 (7,1–7,3) | 6,5 (6,4–6,6) | −0,8 s (−11 %) | ❌ azul, roja |
| Robot | de la rampa al lector del chip | 10,4 (9,9–10,8) | 9,9 (9,8–10,1) | −0,5 s (−5 %) | ✅ |
| Salida | del chip a la salida | 11,4 (10,7–12,9) | 10,4 (10,3–10,5) | −1,0 s (−9 %) | ❌ blanca |
| TOTAL | del almacén a la salida | 91,3 (90,1–92,8) | 87,5 (85,6–89,3) | −3,9 s (−4 %) | ✅ |

Entre paréntesis, el tiempo más corto y el más largo.

### Ciclos encontrados

| Grabación | Ciclo | Color | Sin ver |
|---|---|---|---|
| datosPiezaAzul.json | pedir | azul | – |
| datosPiezaBlanca.json | pedir | blanca | – |
| datosPiezaRoja.json | pedir | roja | – |
| fabrica_virtual_completa_20261228_164907.jsonl | guardar | blanca | – |
| fabrica_virtual_completa_20261228_164907.jsonl | guardar | roja | – |
| fabrica_virtual_completa_20261228_164907.jsonl | guardar | azul | – |
| fabrica_virtual_completa_20261228_164907.jsonl | pedir | blanca | – |
| fabrica_virtual_completa_20261228_164907.jsonl | pedir | roja | – |
| fabrica_virtual_completa_20261228_164907.jsonl | pedir | azul | – |
