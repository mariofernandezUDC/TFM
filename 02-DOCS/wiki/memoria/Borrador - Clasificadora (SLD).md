---
tags: [memoria, borrador, SLD]
---

# Borrador · Clasificadora (SLD) (capítulos 5 y 8)

> ⚠️ **Material de base, no texto final.** Lo ha preparado Claude con las notas de la wiki para que Mario lo revise y **lo escriba con sus palabras**. La normativa del máster sobre el uso de IA sigue sin respuesta: [[Preguntas para el tutor]].
>
> 🔴 = falta medirlo o validarlo. 🔧 = lo decide o lo explica Mario.

Aplica el [[Borrador - Método]]. Índice: [[Estructura de la memoria]].

## 1. Qué hace la estación
Recibe una pieza en una cinta, lee su color y la empuja con un cilindro a la rampa de ese color ([[SLD - Clasificadora]]). Se eligió la primera porque trabaja sola y reúne casi todos los tipos de componente.

1. La pieza tapa la barrera de entrada (I1) y la cinta arranca a velocidad 512.
2. Mientras avanza, el programa lee el sensor de color (I2) y se queda con el **valor más bajo**: el del momento en que la pieza lo tapa del todo.
3. Al llegar a la segunda barrera (I3), la cinta sigue a 350 y el programa cuenta los cambios de un interruptor (C1) para saber cuánto ha avanzado.
4. Al llegar a la cuenta de su color, la cinta para y el cilindro empuja 0,5 s.
5. Comprueba con otra barrera que la pieza está en la rampa.

| Color | Tensión que espera el programa | Para en el cambio de C1 |
|---|---|---|
| Blanca | de 200 a 1150 | 6 |
| Roja | de 1150 a 1460 | 15 |
| Azul | de 1460 a 2000 | 26 |

### Lo que se descubrió leyendo el programa original
- Si la barrera de la rampa no ve la pieza, marca un error, pero la línea siguiente lo borra: ese error casi nunca se llega a ver.
- Si la pieza no llega nunca a I3, el programa espera para siempre.
- Con un color fuera de rango, `SLD.py` no apaga ni la cinta ni el compresor. 🔴 Falta comprobar si lo hace otro módulo.

## 2. El modelo
![[2026-11-06_paso2_azul_ante_cilindro.png]]
*La cinta para la pieza azul delante de su cilindro contando solo los cambios de C1.*

| Parámetro | Valor | De dónde sale | Estado |
|---|---|---|---|
| Velocidad de la cinta a 512 | 46,6 mm/s | Grabaciones reales (apartado 4) | 🔴 Falta comprobar la distancia |
| Distancia de I1 a I3 | 225 mm | Modelo 3D de la escena | 🔴 Medir con regla |
| Cilindros blanco, rojo y azul, desde I1 | 247,5 / 307,6 / 367,5 mm | Modelo 3D | 🔴 Medir |
| Avance por cambio de C1 | 6,0 mm | Ajuste a las tres paradas del programa | 🔴 Medir |
| Cilindro: salir y volver | 0,15 s y 0,15 s | Suposición | 🔴 Medir con vídeo |
| Descentrado máximo para entrar en la rampa | 10 mm | Provisional | 🔴 Medir |
| Tensión de blanca, roja y azul | 675 / 1275 / 1700 mV | Valores de prueba | 🔴 Medir |

La cinta mueve la pieza sin deslizamiento y para en seco. 🔧 *Mario: justificar esa simplificación, o cambiarla.*

### Un detalle que hay que explicar: los 10 mm
Las cuentas 6, 15 y 26 no encajan a la vez con las posiciones del modelo 3D: salen 6,68 mm por cambio entre el blanco y el rojo, y 5,45 entre el rojo y el azul. Con 6,0 mm, la roja queda 8,4 mm antes de su cilindro. Con una tolerancia de 8 mm entraban 3 rojas de 10; con 10 mm, 10 de 10. **Subirla tapa el desajuste, no lo explica.** Lo aclaran las medidas en la maqueta.

## 3. Primera comparación: la virtual iba el doble de rápida
Maqueta: 21 piezas el 2026-11-17 (5 blancas, 11 rojas y 5 azules), con el programa de la fábrica. Virtual: 15 piezas, 5 por color, el 2026-12-14.

![[2026-12-14_V5_tiempos_antes.png]]
*Antes de ajustar: la virtual tarda más o menos la mitad en todos los tramos.*

La secuencia y el reparto en rampas ya coincidían; fallaban los 12 tiempos. Los errores iban del −49 % al −62 %, parecidos a las dos velocidades de la cinta. Eso apuntaba a una sola causa: la velocidad, que era una suposición (100 mm/s). Tablas: [[Validación SLD - antes]].

## 4. El ajuste: un solo número
- Desde que arranca la cinta hasta I3: 4,47 s en la maqueta (21 piezas) y 2,08 s en la virtual.
- 4,47 / 2,08 ≈ 2,15, así que la velocidad pasa de 100 a **46,6 mm/s**.
- **Comprobación:** el tramo a 350 no se usó para calcular, y daba casi la misma razón (de 2,17 a 2,26). Un solo parámetro explicaba el error de las dos velocidades.

🔴 El cálculo supone los 225 mm del modelo 3D. Si la distancia real es otra, la velocidad en mm/s cambia en la misma proporción, aunque ese tiempo siga cuadrando.

## 5. Después del ajuste
![[2026-12-14_V6_tiempos_despues.png]]
*Con la cinta ajustada, los 12 tramos cumplen el criterio.*

| Color | Tramo | Maqueta (s) | Virtual (s) | Error |
|---|---|---|---|---|
| Blanca | I1 → I3 | 4,84 ± 0,19 | 4,72 ± 0,19 | −2,5 % |
| Blanca | I3 → cilindro | 1,26 ± 0,10 | 1,02 ± 0,01 | −19,2 % (−0,24 s) |
| Roja | I1 → I3 | 4,95 ± 0,67 | 4,78 ± 0,03 | −3,4 % |
| Roja | I3 → cilindro | 2,79 ± 0,16 | 2,71 ± 0,01 | −2,9 % |
| Azul | I1 → I3 | 4,66 ± 0,25 | 4,67 ± 0,10 | +0,2 % |
| Azul | I3 → cilindro | 4,83 ± 0,14 | 4,78 ± 0,01 | −1,0 % |

- **I3 → cilindro de la blanca** se pasa del 10 % y entra por el margen de 0,4 s. Hay que decirlo así.
- Los tiempos se agrupan por la rampa a la que fue la pieza: por eso en la maqueta hay 5 blancas, 7 rojas y 9 azules (5 azules y 4 rojas que acabaron allí).
- Todas las piezas acabaron en la rampa que decidió el programa: 21 de 21 y 15 de 15.
- La herramienta da un ciclo real de 22 como malo: una azul quedó partida entre dos grabaciones. No es un fallo de la planta.

Tablas completas: [[Validación SLD - después]].

⚠️ **No es una validación independiente:** se compara con las mismas grabaciones con las que se ajustó la velocidad. Lo que sí aporta es que un parámetro sacado de un tramo arregla también el otro.

## 6. El color: donde las dos plantas todavía no son iguales
| Programa | Umbral rojo/azul | Rojas bien en la maqueta |
|---|---|---|
| Fábrica (`FactoryMain`) | 1460 | 7 de 11 |
| Ejercicio (`nivel4.py`) | 1400 | 0 de 3 |
| El mismo ejercicio | 1460 | 3 de 3 |

- La blanca y la azul acertaron siempre.
- Las rojas reales leen cerca del umbral, entre 1400 y 1460 aproximadamente. Es una deducción de estos resultados, 🔴 no una medida.
- En la virtual, la roja da siempre 1275 y acierta con los dos umbrales. **Un programa que falla en la maqueta funciona en la virtual**, justo lo que el proyecto quiere evitar.
- Arreglo propuesto: tensiones medidas y variación de una pieza a otra ([[D012 Sensor de color virtual realista]]). 🔴 Faltan las medidas.

## 7. Conclusión provisional
Con el mismo programa, la clasificadora virtual sigue los mismos pasos que la real y sus tiempos medios cumplen el criterio. **Todavía no está validada**: falta el color, comprobar las distancias y repetir la comparación con datos nuevos.

## Qué falta para cerrar el capítulo
Todo está en la lista para el día de la maqueta: [[Pruebas en la planta real]].
- [ ] 🔴 Tensión de cada color, con varias piezas
- [ ] 🔴 Distancia de I1 a I3 y de I3 a cada cilindro
- [ ] 🔴 Avance por cambio de C1, tiempos del cilindro y descentrado que admite la rampa
- [ ] 🔴 Una tanda nueva de piezas, que no se use para ajustar
- [ ] 🔴 La variación: la virtual cambia entre 0,01 y 0,2 s de una pieza a otra, y la real entre 0,1 y 0,7
- [ ] 🔧 Mario: justificar el modelo de la cinta y de los cilindros, y escribir el capítulo con sus palabras
