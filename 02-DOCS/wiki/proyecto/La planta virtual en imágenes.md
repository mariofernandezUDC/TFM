---
tags: [proyecto, capturas, mapa]
---

# La planta virtual en imágenes

> Para entender el proyecto en cinco minutos, sin saber nada de antes. Todas las fotos son de la planta virtual en Unity, movida por los programas originales de la maqueta. Las siglas están en [[Siglas y palabras]].

## Qué es
La Learning Factory 4.0 es una maqueta de una fábrica: guarda piezas de tres colores y, cuando se pide una, la hornea, la fresa, la clasifica y la entrega. Este TFM hace una **copia virtual** en la que funciona **el mismo programa** que en la maqueta. El objetivo es que dé el mismo resultado ([[D013 Enfoque del TFM - puesta en marcha virtual]]).

![[2026-12-29_vista_general.jpg]]
*La fábrica entera en Unity, con sus seis estaciones. En el almacén hay seis piezas guardadas.*

## Guardar una pieza
**Entrada → color → chip → almacén.** Alrededor de un minuto.

1. La pieza se deja en la entrada. El robot la coge, le mira el color y graba sus datos en el chip que lleva dentro.

![[2026-12-29_dps_cuatro_pasos.jpg]]
*Fotos 1 y 2: la pieza entra. Fotos 3 y 4: la misma zona cuando la pieza sale. Más: [[DPS - Entrada y salida]].*

2. El almacén saca una caja vacía, el robot deja la pieza en ella y el almacén la guarda.

![[2026-12-28_vgr_guardar.jpg]]
*El robot, de la entrada a la caja. Más: [[VGR - Robot de vacío]].*

![[2026-12-28_hbw_guardar.jpg]]
*El almacén, guardando la caja. Más: [[HBW - Almacén]].*

## Pedir una pieza
**Almacén → horno → fresa → clasificadora → chip → salida.** Alrededor de dos minutos.

1. El almacén saca la caja y el robot lleva la pieza al horno.
2. El horno la «cuece», un brazo la pasa a la mesa giratoria, la fresa la trabaja y una cinta se la lleva.

![[2026-12-28_M3_ciclo_paso_a_paso.jpg]]
*Horno, brazo, mesa, fresa y cinta. Más: [[MPO - Horno y mesa giratoria]].*

3. La clasificadora lee el color y un cilindro la empuja a su rampa.

![[2026-12-29_sld_cuatro_pasos.jpg]]
*Más: [[SLD - Clasificadora]].*

4. El robot la recoge de la rampa, la pasa por el lector del chip y la deja en la salida.

![[2026-12-28_vgr_sacar.jpg]]
*El recorrido del robot en un pedido.*

## Mientras tanto
La cámara vigila y el semáforo dice cómo va todo: verde, lista; amarillo, trabajando; rojo, error.

![[2026-12-28_ssc_semaforo.jpg]]
*Más: [[SSC - Cámara y semáforo]].*

## ¿Funciona?
- **Aguanta:** 24 piezas guardadas y entregadas en dos series de unos 34 minutos, sin fallos ([[2026-12-28]]).
- **¿Va igual que la maqueta?** Aún no está demostrado para la fábrica entera. En un ensayo con tres grabaciones de julio, un pedido dura 87,5 s en la virtual y 91,3 s en la maqueta, pero parte de la virtual se ajustó con esas mismas grabaciones ([[Comparación de la fábrica - ensayo con julio]]).
- **Qué falta:** un día con la maqueta para medir y grabar datos nuevos ([[Pruebas en la planta real]]).
