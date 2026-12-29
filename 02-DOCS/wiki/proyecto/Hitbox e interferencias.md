---
tags: [proyecto, planta-virtual, validación]
---

# Hitbox e interferencias

> Pregunta de Mario (2026-12-29): ¿están bien hechas las hitbox en la virtual, o es algo ideal que luego no se parecerá a la planta?
> **Respuesta corta:** los sensores ven bien la pieza. Pero las hitbox no hacen que nada choque, y había cuatro sitios donde la pieza o la caja se metían dentro de la planta. Están corregidos. Quedan dos dudas para la maqueta.

## Cómo funciona
Una **hitbox** (*collider*) es la forma invisible con la que Unity sabe que dos cosas se tocan.

- **En la virtual, la única que cuenta es la de la pieza.** Es una caja a su medida, y la usan las barreras de luz para verla. Como los haces cruzan de lado a lado, da lo mismo que sea caja y no cilindro.
- **Hay otras 129 en la escena, de Adrián.** Son de su gemelo; la virtual no las usa. Casi todas cuadran con lo que se ve.
- **Nada choca de verdad.** Robot, almacén, horno y cilindros van por donde manda el programa. Si algo se cruza en su camino, lo atraviesan. Solo hay un aviso: el carro del almacén moviéndose de lado con la horquilla fuera.

## Cómo se comprobó
Se grabó dónde está cada parte cada 0,05 s mientras la fábrica guardaba 9 piezas y servía 3 (23.836 posturas). Después se rellenaron las 3.021 partes del modelo con cubitos de 1 mm y se buscó, postura a postura, cuáles ocupaban el mismo sitio.

**Límite:** los roces de menos de 1 o 2 mm no se distinguen del redondeo. Y se compara con el modelo de Adrián, no con la maqueta.

## Qué estaba bien
- Ni el robot ni el almacén ni el brazo del horno atraviesan nada, ni se cruzan entre ellos.
- La puerta del horno, la mesa, los cilindros y las nueve cajas en sus huecos: solo encajes normales.
- La cámara no se movió en esta prueba.

## Qué se corrigió
![[2026-12-29_hitbox_antes_despues.jpg]]
*Arriba, antes: la pieza o la caja, metidas en los topes. Abajo, ahora.*

| Dónde | Qué pasaba | Ahora | Parámetro |
|---|---|---|---|
| Cinta del almacén | la caja atravesaba 10 mm la placa del final | se para contra ella | `topeCinta` (HBW) |
| Entrada | la pieza se metía 4 mm en los topes redondos | apoyada contra ellos | `asientoEntrada` (VGR) |
| Salida | lo mismo | apoyada contra ellos | `asientoSalida` (VGR) |
| Rampas | la pieza se metía en la pared del final | se para en sus topes | `topeRampa` (SLD) |
| Caja del almacén | la pieza se hundía 2 mm en el fondo | apoyada en él | `fondoCaja` (HBW) |

Las barreras de luz de la entrada y la salida estaban en el centro de la placa. Ahora están donde el sensor en la escena (`hazEntrada` y `hazSalida`).

**La mejor señal de que es lo correcto:** nadie tocó las posiciones del robot, que son las del programa original, y ahora la ventosa cae mucho más centrada.

| Distancia de la ventosa al centro de la pieza | Antes | Ahora |
|---|---|---|
| Entrada | 8 mm | 2 mm |
| Caja del almacén | 13 mm | 4,6 mm |
| Rampas | 4 a 7 mm | 1 a 4 mm |
| Salida, al soltarla | 18 mm | 9 a 13 mm |

Los números salen de la escena, así que siguen siendo provisionales.

## Dos dudas para la maqueta
No se han tocado, porque dependen de medidas reales. Están en [[Pruebas en la planta real]], apartado 9.

![[2026-12-29_hitbox_dudas.jpg]]
*1: el robot saca la pieza del almacén y roza un poste. 2: la bandeja del horno, con todo lo demás oculto.*

1. **La pieza roza un poste del almacén** cuando el robot la saca y empieza a girar: le faltan unos 4 mm de altura para pasar por encima.
2. **La bandeja del horno entra 15 mm de más.** Acaba dentro de un bloque fijo del fondo. El recorrido, 52,4 mm, es de la escena de Adrián; hasta tocar el bloque serían unos 37,5 mm. El tiempo no cambia, porque sale de la planta real.

## Qué sigue siendo ideal
En la virtual siempre sale bien; en la maqueta puede fallar.

| En la virtual | En la maqueta podría |
|---|---|
| La pieza va pegada a la ventosa: ni resbala, ni se inclina, ni se cae | caerse o torcerse con poco vacío |
| La ventosa agarra a 12 mm de altura; en las rampas quedan 8 mm | no agarrar si no toca |
| Al soltarla, la pieza se coloca sola en su sitio | quedarse donde cae, o montada en un borde |
| La caja queda centrada en su hueco | quedar torcida |
| El cilindro empuja siempre recto y la rampa nunca atasca | girar la pieza o atascarla |
| Del horno a su cinta, la pieza va recta: atraviesa 2 mm las guías | rozarlas y colocarse con ellas |
| Los ejes paran en seco y sin holgura | pasarse un poco |
| Si algo se cruza, lo atraviesa sin avisar | chocar |

**Qué hacer con esto:** nada hasta ver la maqueta. Si allí las piezas no se caen ni se tuercen, lo ideal es suficiente. Si pasa, se añade ese fallo con su frecuencia real.

Relacionado: [[Pruebas en la planta real]], [[D013 Enfoque del TFM - puesta en marcha virtual]], [[Riesgos]].
