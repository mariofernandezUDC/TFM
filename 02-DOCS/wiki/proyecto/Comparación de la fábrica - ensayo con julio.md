---
tags: [validación, fábrica, informe]
---

# Comparación de la fábrica entera · ensayo con las grabaciones de julio (2026-12-28)

> **Es un ensayo del comparador, no la validación** ([[D011 Validación con la planta real]]). Hay una sola grabación real por color, y parte de las velocidades de la virtual se sacaron de esas mismas grabaciones. La validación necesita datos nuevos: [[Pruebas en la planta real]].

## Lectura rápida
Pedir una pieza, desde que el robot la coge en el almacén hasta que la deja en la salida, cuesta **91,3 s en la real y 82,1 s en la virtual**: 9 s menos. Cumplen 8 de 16 tramos.

| Dónde se van los segundos | Por qué | Seguro |
|---|---|---|
| Del chip a la salida: 5,6 s | En la maqueta el robot se queda quieto sobre el lector entre 4,3 y 7,6 s, mientras borra y escribe el chip. En la virtual eso no tarda nada | Sí, se ve en los tres colores |
| De la rampa al lector: 1,7 s, y del almacén al horno: 1,6 s | El robot real tarda más en el recorrido; en el lector, además, leer el chip también cuesta | A medias: falta medir el robot |
| Hornear: 1,3 s | La luz parpadea 14 veces. En la maqueta cada parpadeo dura unos 0,48 s y en la virtual 0,41: parece que cada orden al TXT del horno tarda unos 40 ms más | Es una hipótesis |

Tres tramos van al revés, más lentos en la virtual: meter la bandeja (+0,7 s), cogerla con el brazo (+0,4 s) y de la entrada a los cilindros en la azul. Sin explicar todavía.

De **guardar** una pieza no hay ninguna grabación real: solo salen los tiempos de la virtual.

![[2026-12-28_fabrica_pedidos_julio.png]]

## Informe del programa, sin tocar

Hecho con `virtual/validacion/comparar_fabrica.py`. Cumple si la media se desvía un 10 % o menos, o 0,4 s o menos (D011).

**8 de 16 tramos cumplen.** Por mirar: del almacén al horno (robot); dejarla → meter la bandeja (horno); hornear (horno); sacarla → cogerla con el brazo (horno); de la entrada a los cilindros (clasificadora); de la rampa al lector del chip (robot); del chip a la salida (salida); del almacén a la salida (total).

### Guardar una pieza (0 ciclos reales, 3 virtuales)

| Estación | Tramo | Real, s | Virtual, s | Diferencia | |
|---|---|---|---|---|---|
| Robot | de la entrada a cogerla | – | 6,8 (6,4–7,2) | – | sin datos reales |
| Robot | cogerla → leer el color | – | 3,6 (3,5–3,9) | – | sin datos reales |
| Almacén | sacar la caja vacía por la cinta | – | 5,9 (5,7–6,0) | – | sin datos reales |
| Robot | leer el color → dejarla en la caja | – | 27,4 (27,3–27,5) | – | sin datos reales |
| Almacén | devolver la caja por la cinta | – | 1,8 (1,6–1,8) | – | sin datos reales |
| TOTAL | de la entrada a la caja | – | 37,8 (37,7–37,9) | – | sin datos reales |

### Pedir una pieza (3 ciclos reales, 3 virtuales)

| Estación | Tramo | Real, s | Virtual, s | Diferencia | |
|---|---|---|---|---|---|
| Almacén | sacar la caja por la cinta | 6,1 (5,9–6,2) | 6,0 (5,9–6,0) | −0,1 s (−2 %) | ✅ |
| Robot | del almacén al horno | 12,3 (12,1–12,4) | 10,7 (10,6–10,8) | −1,6 s (−13 %) | ❌ azul, blanca, roja |
| Almacén | devolver la caja por la cinta | 1,8 (1,7–1,8) | 1,8 (1,6–1,8) | +0,0 s (+1 %) | ✅ |
| Horno | dejarla → meter la bandeja | 2,9 (2,5–3,1) | 3,6 (3,3–3,9) | +0,7 s (+24 %) | ❌ azul |
| Horno | hornear | 7,8 (7,6–8,0) | 6,5 (6,5–6,5) | −1,3 s (−16 %) | ❌ azul, blanca, roja |
| Horno | sacarla → cogerla con el brazo | 3,7 (3,6–3,7) | 4,1 (4,1–4,1) | +0,4 s (+12 %) | ❌ blanca, roja |
| Horno | brazo del horno a la mesa | 11,0 (10,9–11,1) | 11,0 (11,0–11,1) | +0,1 s (+0 %) | ✅ |
| Horno | mesa: de dejarla a fresar | 3,4 (3,4–3,4) | 3,5 (3,5–3,5) | +0,1 s (+2 %) | ✅ |
| Horno | mesa: de fresar a la cinta | 7,5 (7,4–7,6) | 7,2 (7,2–7,2) | −0,3 s (−4 %) | ✅ |
| Clasificadora | de la mesa a la entrada | 2,0 (1,7–2,1) | 1,9 (1,9–2,1) | −0,1 s (−3 %) | ✅ |
| Clasificadora | de la entrada a los cilindros | 4,7 (4,5–5,1) | 5,0 (4,8–5,0) | +0,2 s (+4 %) | ❌ azul |
| Clasificadora | de los cilindros a la rampa | 3,2 (1,4–5,1) | 3,5 (1,7–5,4) | +0,3 s (+9 %) | ✅ |
| Robot | ir a por ella a la rampa | 7,3 (7,1–7,3) | 6,9 (6,8–7,2) | −0,3 s (−5 %) | ✅ |
| Robot | de la rampa al lector del chip | 10,4 (9,9–10,8) | 8,8 (8,6–8,8) | −1,7 s (−16 %) | ❌ azul, blanca, roja |
| Salida | del chip a la salida | 11,4 (10,7–12,9) | 5,8 (5,7–5,9) | −5,6 s (−49 %) | ❌ azul, blanca, roja |
| TOTAL | del almacén a la salida | 91,3 (90,1–92,8) | 82,1 (79,8–84,8) | −9,2 s (−10 %) | ❌ blanca |

Entre paréntesis, el tiempo más corto y el más largo.

### Ciclos encontrados

| Grabación | Ciclo | Color | Sin ver |
|---|---|---|---|
| datosPiezaAzul.json | pedir | azul | – |
| datosPiezaBlanca.json | pedir | blanca | – |
| datosPiezaRoja.json | pedir | roja | – |
| fabrica_virtual_completa_20261228_162353.jsonl | guardar | blanca | – |
| fabrica_virtual_completa_20261228_162353.jsonl | guardar | roja | – |
| fabrica_virtual_completa_20261228_162353.jsonl | guardar | azul | – |
| fabrica_virtual_completa_20261228_162353.jsonl | pedir | blanca | – |
| fabrica_virtual_completa_20261228_162353.jsonl | pedir | roja | – |
| fabrica_virtual_completa_20261228_162353.jsonl | pedir | azul | – |
