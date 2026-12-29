---
tags: [planta, estación]
---

# VGR — Robot de vacío (TXT 2)

Robot de 3 ejes con encoder (giro `M1`, vertical `M2`, extensión `M3`) y una **ventosa** (compresor `O7` + válvula `O8`). Mueve las piezas entre las estaciones. Es la estación más compleja junto con el MPO.

## E/S

Tabla en el inventario (fuente única, no se duplica aquí):

![[Inventario de E-S#VGR – Robot de vacío + DPS (TXT 2)]]

## Código
- Python: `VGR.py` (38 KB, la más larga), `VGR_Axes1Ref.py`, `Axes1Ref.py` y `Axes2Ref.py` (referenciado y movimiento de ejes).
- Posiciones de destino en `data/FactoryCalibDefault.json` → `VGR.poslist` (DSI, DSO, HBW, MPO, lector de color…).
- Unity: `ControladorVGR_mqtt.cs`, `GripVGR_proxy.cs`. Topics: `dt/vgr/pos`, `dt/vgr/grip`.

## Planta virtual (2026-12-28) · 🟡 provisional
`VGR.py`, `DPS.py` y `Nfc.py` originales, sin tocar, mueven el robot en `PlantaVirtual.unity`. Con las cinco estaciones a la vez, una pieza hace el recorrido entero: **entrada → color → chip → almacén**, y al pedirla, **almacén → horno → clasificadora → chip → salida**. Código: `VGR_Planta.cs`, `EjeEncoder.cs`, `VirtualIO_TXT2.cs`, `virtual/nfc_virtual.py` y `virtual/pedidos.py`. Cómo usarlo: `virtual/README.md`.

![[2026-12-28_vgr_guardar.jpg]]
![[2026-12-28_vgr_sacar.jpg]]
*Arriba, guardar una pieza blanca. Abajo, pedirla.*

**Todos los valores están en `ParametrosVGR.asset`** (clic en el archivo y se cambian en el Inspector), cada uno con su origen.

| Qué | Valor provisional | De dónde sale |
|---|---|---|
| Giro | 0,196° por paso; 159 / 178 pasos/s | ángulo: escena · velocidad: grabación real |
| Subida | 0,128 mm por paso; 191 bajando, 157 subiendo | ídem |
| Brazo | 0,129 mm por paso; 183 / 167 pasos/s | ídem |
| Posiciones de cada estación, en pasos | las de `FactoryCalibDefault.json` | programa original |
| Distancia para agarrar | hasta 17,5 mm de lado y 12 mm de alto | radio: escena · altura: suposición |
| Distancia para soltar | hasta 30 mm de su sitio | suposición, por la salida (abajo) |
| Tensiones de color | 675 / 1225 / 1650 mV | centro de cada rango de `DPS.py` |

**Cómo agarra.** La ventosa coge la pieza si hay vacío (compresor y válvula encendidos), está cerca y la pieza está debajo. Al quitar el vacío, la suelta: si hay un apoyo debajo, queda en él; si no, se cae y se apunta un fallo.

**Decisiones de Claude, fáciles de cambiar**
- **La pieza queda en su sitio al dejarla.** Los apoyos tienen bordes que la guían. Sin esto, los pocos milímetros de cada paso se irían sumando.
- **La salida es donde peor cuadra la escena.** La ventosa suelta la pieza a 9-13 mm de su sitio. Eran 18 hasta el 2026-12-29, cuando se vio que la pieza no va en el centro de la placa, sino contra los topes redondos ([[Hitbox e interferencias]]). La tolerancia sigue en 30 mm hasta medir en la maqueta.
- **La pieza de la salida se retira a mano** (tecla R), como en la maqueta.
- **El chip tarda como en la maqueta.** Detectarlo son 1,1 s y el primer intento de grabarlo falla (3,6 s más), igual que en las tres grabaciones de julio ([[Comparación de la fábrica - ensayo con julio]]). Al guardar una pieza se supone lo mismo, sin datos.
- **Pedidos en fila y con aviso.** En la maqueta, pedir un color que no hay deja al robot 50 s esperando y acaba en error.
- **Cámara, altavoz y sensor ambiental:** no hacen nada. El programa los pide para arrancar.

**Comparado con la grabación real,** desde que coge la pieza en el almacén. ⚠️ Tabla y gráfica son de antes de imitar el tiempo del chip; con él, el pedido pasa de 82,1 a 87,5 s de media, frente a 91,3 s en la maqueta:

| | Blanca | Roja | Azul |
|---|---|---|---|
| La deja en el horno: virtual / real | 12,1 / 12,4 s | 12,2 / 12,1 s | 12,2 / 12,4 s |
| La recoge de la rampa | 65,0 / 67,4 s | 67,1 / 69,6 s | 69,1 / 71,3 s |
| La deja en la salida | 81,5 / 91,5 s | 83,7 / 90,6 s | 85,7 / 93,1 s |

![[2026-12-28_vgr_real_vs_virtual.png]]
*El orden y las posiciones coinciden. En la blanca, casi toda la diferencia del final eran los 7,6 s que el robot real pasó sobre el lector.*

⚠️ No es una validación: las velocidades salen de esas mismas grabaciones. Lo que falta medir está en [[Pruebas en la planta real]].

⚠️ Al arrancar, el robot tarda unos 5,5 s en subir a su referencia y el programa original se para a los 7 s. Si el PC se atasca justo entonces, sale `timeout 7.0s`: hay que reiniciar Play y el programa.

## 🔧 Diseño de Mario
- ❓ Cinemática de 3 ejes: pasos de encoder → ángulo y desplazamientos → posición de la ventosa. (Provisional, arriba.)
- ❓ ¿Cuándo "agarra" la ventosa? (contacto + vacío). (Provisional, arriba.) Ver [[Neumática - válvula y compresor]].
