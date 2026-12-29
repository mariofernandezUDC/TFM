---
tags: [proyecto, cámara, extra]
---

# La cámara que sigue la pieza

> Idea de Mario (2026-12-29): que Claude **vea** los fallos con la cámara de la propia planta, en directo, sin que nadie se los tenga que contar. Es una **línea aparte de la validación** y tiene su propia rama de git, `camara`. La validación sigue siendo lo primero.
> ⚠️ Amplía lo acordado en [[D013 Enfoque del TFM - puesta en marcha virtual]]. **Contárselo a Javier** ([[Preguntas para el tutor]]).

## Fases
| | Qué | Estado (2026-12-29) |
|---|---|---|
| 1 | **Imagen en directo, aviso y fotos.** Si una pieza no llega a tiempo al siguiente sensor, sale un aviso y se juntan las fotos de ese rato | 🟡 ensayada en la virtual; falta la maqueta |
| 2 | **La cámara sigue la pieza** por los sensores | 🟡 ensayada en la virtual; falta la maqueta |
| 3 | **Aprendizaje automático:** reconocer la pieza y los fallos por la imagen | 📝 solo apuntada |

## Fase 1: el aviso
El grabador del día de la maqueta vigila cada pieza. Sabe cuánto se tarda normalmente de un sensor al siguiente, y si pasa mucho más, avisa. Dice qué fue lo último que se vio, qué faltó, en qué estación y qué puede haber pasado.

**Los datos dicen dónde y cuándo; las fotos, por qué.** El aviso no reconoce nada en la imagen: las fotos las mira una persona o Claude.

![[2026-12-29_ssc_pieza_caida.jpg]]
*Ensayo en la virtual: se soltó la pieza a propósito camino del horno. El robot siguió como si la llevara. El aviso salió 15 s después de que «la dejara» en el horno. Las dos filas de arriba imitan un móvil; las dos de abajo son la cámara de la planta, con su resolución real (320 × 240). A las 10:39:02 se ve caer la pieza roja.*

**Lo que no detecta:** una pieza que se cae entre el lector del chip y el almacén. Ahí no hay ningún sensor. Sale después, al pedirla, porque la caja está vacía.

## Fase 2: seguir la pieza
Los sensores ya dicen en qué estación está la pieza. Con eso, la cámara gira a una posición guardada para cada una. No hay que entrenar nada.

![[2026-12-29_ssc_sigue_la_pieza.jpg]]
*Un pedido entero en la virtual, visto por la cámara de la planta. Sin fallos ni choques.*

**Hasta dónde llega,** según la virtual:
- Se ve bien el robot, la mesa giratoria, las rampas, el chip y la salida.
- **No se ve dentro del horno**, porque la cámara está justo encima, ni dentro de la caja del sensor de color.
- Un solo sitio cubre casi todo el trabajo del robot: la posición `robot` (giro 1125, inclinación 325). Mirando al centro, la primera vez, la pieza caída no se veía.

⚠️ **Por qué no se usa al validar:** en el programa original, los motores de la cámara, el robot y el almacén comparten una variable (`temp`, en `Axes1Ref.py`). Si dos arrancan en el mismo instante, uno podría moverse la distancia del otro. Es muy improbable y ya puede pasar hoy entre el robot y el almacén, pero mover más la cámara lo hace más probable. Además, si un eje se atasca, el programa entero se cierra.

## Qué usa de la planta (comprobado en el código)
| | Mensaje | Dónde |
|---|---|---|
| Imagen | `i/cam`: JPEG de 320 × 240 con su hora, por el mismo broker que los datos | `SSC_Publisher.py` |
| Encenderla | `c/cam`: `on` y `fps`. **Arranca apagada** | `MQTT.py` |
| Moverla | `o/ptu`: las órdenes de los botones del panel | `SSC_PTU.py` |
| Dónde apunta | `dt/ssc/camera`: giro e inclinación en pasos | `Digital_Twin.py` |

No se toca el programa original. Código propio, en la rama `camara`: `grabar_fabrica.py` (`--fotos`, `--movil`), `buscar_fallos.py` y `seguir_pieza.py`, en `virtual/validacion/`.

## Fase 3: aprendizaje automático (sin empezar)
- **Idea por estudiar:** sacar de la planta virtual imágenes **ya etiquetadas**, porque Unity sabe dónde está cada pieza, y comprobar el modelo con fotos reales. Entrenar con una y probar con la otra sería otra forma de demostrar que las dos se parecen.
- **Punto de partida:** en un [artículo](https://arxiv.org/html/2503.10356v1) reconocen piezas de colores en una fábrica Fischertechnik con unas 2.500 fotos propias.
- **Lo que hace falta ya:** fotos reales. Por eso se guardan el día de la maqueta ([[Pruebas en la planta real]], apartado 8).
- **Dudas:** las fotos son pequeñas y muy comprimidas, y en esta planta casi todo es rojo, como una de las piezas.

## 🔧 Provisional
- Las cuatro posiciones de la cámara (`POSICIONES`) y cuándo cambia de una a otra (`MIRAR`), en `seguir_pieza.py`.
- El margen del aviso: una vez y media lo normal más 10 s (`FACTOR` y `MARGEN_S`, en `buscar_fallos.py`).

Relacionado: [[SSC - Cámara y semáforo]], [[Extras - ideas]], [[Plan de trabajo]].
