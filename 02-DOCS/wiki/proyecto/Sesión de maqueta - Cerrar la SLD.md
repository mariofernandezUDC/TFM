---
tags: [proyecto, SLD, validación, maqueta]
---

# Sesión de maqueta · Cerrar la SLD

> Es el detalle de la SLD. La lista general, con todas las estaciones: [[Pruebas en la planta real]].

> Lista para llevar a la próxima sesión con la maqueta real. Con lo que se apunte aquí se hace **V6** (calibrar la planta virtual y repetir V3 y V5) y se decide el sensor de color realista de [[D012 Sensor de color virtual realista]].
> Las mediciones 🔧 las decide Mario: aquí van las opciones, no la respuesta.

## Antes de ir
- [ ] Reservar la maqueta (en el [[Plan de trabajo]] estaba en nov–dic).
- [ ] Llevar: regla o calibre, móvil que grabe a 60 fps, cinta de carrocero para marcar la cinta, 5 piezas de cada color (mejor siempre las mismas, numeradas por debajo).
- [ ] En las plantillas de `virtual/validacion/plantillas/`, `real_consola.csv` pone `umbral_rojo_azul = 1400`. Con FactoryMain es **1460** ([[D011 Validación con la planta real]], punto 5). Cambiarlo antes o apuntarlo al rellenar.
- [ ] Repasar `virtual/validacion/README.md`, pasos V0 y V2 (dos brokers: **no parar el 1883**).

## Bloque A · Tensiones de color (para D012)
**Para qué:** saber qué tensión da cada color de verdad, y cuánto varía de pieza a pieza. Sin esto no se puede decidir entre la opción A y la B de D012, ni el modelo de ruido.

| Qué | Cuántas | Dónde se apunta | Parámetro virtual |
|---|---|---|---|
| Tensión mínima de cada pieza (`Color: …` en la consola de ROBO Pro) | 10 blancas, 10 rojas, 10 azules (más rojas si se puede: son las del límite) | `plantillas/real_consola.csv` | `tensionBlanca`, `tensionRoja`, `tensionAzul`, `ruidoColor` (`ParametrosSLD.cs:99-105`) |
| La misma pieza varias veces | 1 pieza de cada color × 5 pasadas | `real_consola.csv`, columna `notas` | separa «varía la pieza» de «varía la lectura» |
| Tensión sin pieza (cinta vacía delante del sensor) | 3 lecturas | `notas` | `tensionSinPieza` |
| Rampa en la que cae cada pieza | todas | `rampa_real` | para V5: la decisión de la planta |

🔧 **Preguntas para Mario:**
- ❓ ¿Vas a numerar las piezas? Si una roja lee siempre alto, es la pieza (como la que «se rayaba» el 17-11); si cambia de pasada en pasada, es ruido del sensor. Son dos modelos distintos para D012.
- ❓ ¿Importa la luz de la sala? Opción: repetir 3 lecturas de una pieza con la luz del techo encendida y apagada.

## Bloque B · Medidas físicas de la cinta (V6)
**Para qué:** hoy los valores de `ParametrosSLD.asset` salen de la escena 3D o son de prueba («PROVISIONAL»). Cada medida sustituye a un parámetro.

| Magnitud | Parámetro virtual (`ParametrosSLD.cs`) | Valor actual | Plantilla |
|---|---|---|---|
| Velocidad de la cinta a 512 | `vMax` (l. 43) | 100 mm/s (provisional) | `medidas_fisicas.csv` |
| Velocidad a 350 | (sale de la curva velocidad ↔ consigna) | — | ídem |
| **Velocidad a 300** (la pone el MPO al pasar la pieza, `MPO.py`, `setConvBeltSpeedSLD(300)`) | ídem | — | añadir fila |
| Distancia I1 → I3 | `posI1`, `posI3` (l. 59, 61) | 225 mm (escena) | ídem |
| Distancia I1 → sensor de color I2 | `posI2` (l. 60) | 120 mm (escena) | añadir fila |
| Distancia I3 → eje de cada cilindro | `posCilindro*` (l. 62-64) | 22,5 / 82,6 / 142,5 mm (escena) | ídem |
| mm por cambio de C1 | `mmPorCambioC1` (l. 71) | 6,0 mm | ídem |
| Dónde para la roja respecto al eje del cilindro | `toleranciaCaptura` (l. 95) | 10 mm (provisional) | ídem |
| Duración del empujón del cilindro | `tiempoExtension`, `tiempoRetorno` (l. 80-82) | 0,15 s cada uno | ídem |
| Carrera del cilindro | `carreraCilindro` (l. 78) | 29,6 mm (escena) | añadir fila |
| Inercia al parar (cuánto avanza la pieza tras `stop()`) | ninguno todavía | — | añadir fila |
| Posición del sensor rojo `I7` (en la virtual se movió +15 mm en X) | escena | +15 mm | `notas` |

🔧 **Opciones para medir la velocidad** (decide Mario):
1. **Vídeo a 60 fps + marcas** en la cinta cada 50 mm: distancia / fotogramas. Precisión ≈ 1/60 s.
2. **Desde la traza:** distancia I1→I3 medida con regla / tiempo I1→I3 de la traza. Fácil, pero la traza va a 0,2 s: error de hasta ±0,4 s sobre ≈ 4,8 s (≈ 8 %).
3. **Programa de medida aparte en el TXT** (no toca FactoryMain): cinta a 300, 350 y 512 y tiempo entre I1 e I3 leído a 1 ms. Es el «registrador» de [[D014 Método de calibración y validación por componentes]] en pequeño.

🔧 **Opciones para mm por cambio de C1:**
1. Contar en el vídeo los golpes de la leva de C1 entre dos marcas.
2. Distancia I3→cilindro azul / 26 cambios (lo que ya dice la plantilla). Rápido, pero mezcla la inercia.
3. El mismo programa de medida del punto 3 anterior, imprimiendo los cambios de C1.

## Bloque C · Trazas y vídeo
- [ ] **Referencia de V5:** 5 blancas, 5 rojas y 5 azules con FactoryMain y `grabar_trazas.py --origen real` (como el 17-11). Si se repiten, mejor: más n para la media.
- [ ] **Vídeo de control** (D011): 2 piezas por color a 60 fps, fotogramas en `plantillas/video_real.csv`.
- [ ] **Toda la fábrica** (Plan de trabajo, nov–dic): grabar `dt/#` (no solo `dt/sld/#`) con FactoryMain haciendo **pedidos completos**. Son los datos de referencia de la siguiente estación. Hoy `grabar_trazas.py` solo se suscribe a la SLD: ❓ ¿se amplía antes con una opción `--todo`, o se graba con `mosquitto_sub -t "dt/#" -v` a un archivo?

## Bloque D · Si sobra tiempo
- [ ] V7 con traza: averiguar por qué el proyecto del alumno no se conectó al broker (falta la línea `MQTT con el PC: …` en la consola).
- [ ] Probar el registrador de E/S de D014 si ya está escrito.

## Al volver
1. Pasar las hojas a los CSV y guardarlos en `02-DOCS/attachments/validacion/AAAA-MM-DD_*`.
2. V6: Mario ajusta `ParametrosSLD.asset` con las medidas (los parámetros ajustados dejan de ser «PROVISIONAL» y su `origen` dice de dónde salen).
3. Repetir V3 y V5 → informe «después»: [[Informe SLD - después de calibrar]].

Relacionado: [[SLD - Clasificadora]], [[D011 Validación con la planta real]], [[D012 Sensor de color virtual realista]], [[D014 Método de calibración y validación por componentes]], [[Plan de trabajo]].
