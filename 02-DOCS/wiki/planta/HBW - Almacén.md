---
tags: [planta, estación]
---

# HBW — Almacén automático (TXT 1)

Almacén de 9 huecos (3×3) con un transelevador de 2 ejes con encoder (horizontal `M2`, vertical `M4`), una horquilla que se extiende y se retrae (`M3`, con finales de carrera) y una cinta de entrada y salida (`M1`).

## E/S

Tabla en el inventario (fuente única, no se duplica aquí):

![[Inventario de E-S#HBW – Almacén (TXT 1)]]

## Código
- Python: `HBW.py`, `HBW_AxesNRef.py` (referenciado de ejes), `HBW_Storage.py` (inventario), `HBW_MQTT.py`.
- Unity: `ControladorHBWposition_mqtt.cs`, `ControladorCintaHBW_mqtt.cs`, `ControladorSpawnPiecesHBW_mqtt.cs`, proxies `BrazoHBW`, `CintaHBW`, `ContenedorHBW`, `SoporteHBW`.
- Topics: `dt/hbw/pos`, `dt/hbw/belt`, `f/i/stock`. Ver [[Contrato MQTT]].

## Planta virtual (2026-12-28) · 🟡 provisional
`HBW.py` original guarda y saca piezas en `PlantaVirtual.unity`. Código: `HBW_Planta.cs`, `EjeEncoder.cs`, `VirtualIO_TXT1.cs` y `virtual/vgr_fingido.py`. **Todos los valores están en `ParametrosHBW.asset`** (clic en el archivo y se cambian en el Inspector), cada uno con su origen.

| Qué | Valor provisional | De dónde sale |
|---|---|---|
| **mm por paso, horizontal** | 0,1476 | escena: 293,0 mm / 1985 pasos |
| **mm por paso, vertical** | 0,1454 | escena: 122,9 mm / 845 pasos |
| Velocidades a 512, pasos/s | horizontal 167 / 189 · vertical 191 bajando, 156 subiendo | grabación real |
| Horquilla | 39,3 mm a 9,7 mm/s | carrera: escena · tiempo (≈ 4,1 s): grabación real |
| Cinta | 73 mm/s a 512; `I1` e `I4` a 105 mm | velocidad: grabación real y distancia de la escena · posición: escena |
| Final de la cinta | la caja se para contra la placa, a 116,6 mm | escena ([[Hitbox e interferencias]]) |
| Huecos y cinta, en pasos | los de `poslist_HBW_defaults` | programa original |
| Topes de los ejes, tolerancias, altura de la horquilla (−5 mm) | ver el `.asset` | suposición o ajuste a ojo |

**Los mm por paso no cambian la lógica.** El programa trabaja en pasos, y las velocidades también están en pasos/s. Si el valor real es otro, cambia dónde se dibuja el carro, no lo que hace el almacén.

**¿Salen en un manual de fischertechnik?** En lo consultado no aparecen. Sí dan los pulsos por vuelta del motor, y no coinciden entre sí: 63,3 en el [manual del almacén de 9 V](https://www.studica.com/Images/uploaded/Resources/FT/536626-automated_high-bay_warehouse_9v_edu.pdf), 63,9 en el de la [Lernfabrik 4.0](https://www.fischertechnik.de/-/media/fischertechnik/fite/service/elearning/simulieren/lernfabrik-40-9v-v2/lernfabrik-txt-40-9vengb.pdf) y 75 en la [ficha del motor suelto](https://www.fischertechnik.de/en/products/spare-parts/actuators/153422-encoder-motor-9v-red). Faltaría el avance por vuelta. (Consulta rápida sobre resúmenes, sin leer los PDF enteros.)

**🔧 Cómo medirlos en la maqueta:** con una regla, distancia entre el centro de la primera y la última columna, y entre la primera y la última fila. Se dividen entre 1215 y 775 pasos. En la escena son 179,0 y 113,5 mm. Esos pasos son los de fábrica: si la maqueta tiene su propia calibración, usar los suyos.

**Cómo coge y deja una caja.** La horquilla entra por debajo, sube 40 pasos y se la lleva; para dejarla, baja 40. En la planta, la caja cambia de manos a mitad de ese recorrido, si la horquilla está extendida y alineada. Si el carro se mueve de lado con la horquilla fuera, o deja una caja donde ya hay otra, se apunta un choque y sale un aviso.

**VGR fingido.** `HBW.py` espera a que el VGR le pida cosas. Con `--estacion hbw` (el almacén solo), `vgr_fingido.py` hace las mismas llamadas de `Factory.py`, y Unity pone o quita la pieza. Con el [[VGR - Robot de vacío]] en marcha se aparta solo.

![[2026-12-28_hbw_guardar.jpg]]
![[2026-12-28_hbw_sacar.jpg]]
*Arriba, guardar una pieza blanca. Abajo, sacarla.*

Comparación con la maqueta y su límite: [[2026-12-28]].

## 🔧 Diseño de Mario
- Punto de partida para lo de abajo: `ControladorHBWposition_mqtt.cs` ya tiene la equivalencia pasos ↔ escena (0–1985 en horizontal, 0–845 en vertical), y `HBW_AxesNRef.py` los huecos en pasos (A1 750/70, B2 1360/435, C3 1965/845, cinta 0/710).
- ❓ Posición de cada hueco en pasos de encoder ↔ coordenadas en la escena. (Provisional, arriba.)
- ❓ Topes mecánicos de cada eje. (Provisional: 10 pasos después del límite del programa.)
