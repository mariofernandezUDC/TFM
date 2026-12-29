---
tags: [planta, estación]
---

# SSC — Cámara, semáforo y sensores ambientales (TXT 0, maestro)

Cámara USB con pan/tilt (2 motores con encoder y finales de carrera), semáforo de estado (LEDs `O6`–`O8`), LED de conexión `O5`, LDR (`I3`) y sensor ambiental BME680 (I2C).

## E/S

Tabla en el inventario (fuente única, no se duplica aquí):

![[Inventario de E-S#SSC – Cámara y semáforo (TXT 0, maestro)]]

## Código
- Python: `SSC_PTU.py`, `SSC_PTU_Axes1Ref.py`, `SSC_Lights.py`, `SSC_Publisher.py`, `SSC_Subscriber.py`.
- Unity: `ControladorCamaraSSC_mqtt.cs`, `ControladorLEDsSSC_mqtt.cs`, `UI_PTUController.cs`.

## Planta virtual
Hecha el 2026-12-28 · 🟡 provisional. `SSC_PTU.py`, `SSC_PTU_Axes1Ref.py` y `SSC_Lights.py` originales, sin tocar, mueven la cámara y encienden el semáforo en `PlantaVirtual.unity`. Código: `SSC_Planta.cs`, `EjeEncoder.cs`, `VirtualIO_TXT0.cs` y `preparar_camara()` en `virtual/run_virtual.py`. Cómo usarlo: `virtual/README.md`.

![[2026-12-28_ssc_camara.jpg]]
*Arriba, la cámara; abajo, lo que ve. Al arrancar busca su referencia y se queda mirando al almacén. Las demás posiciones son órdenes.*

![[2026-12-28_ssc_semaforo.jpg]]
*Semáforo con la fábrica entera: verde en reposo y amarillo mientras trabaja.*

**Todos los valores están en `ParametrosSSC.asset`**, cada uno con su origen.

| Qué | Valor provisional | De dónde sale |
|---|---|---|
| Giro | 0,0947° por paso | escena de Adrián; el programa supone 0,1° |
| Inclinación | 0,179° por paso | escena; **no cuadra** con el programa, que supone 0,1° |
| Velocidad de los dos ejes | 170 pasos/s | suposición: como los motores del robot y del almacén. En las grabaciones la cámara no se mueve |
| Posiciones (centro, almacén, aparcada) | 925/425, 1450/290 y 925/100 pasos | `FactoryCalibDefault.json` |
| Luz ambiente (LDR) | 5300 Ω fijos | grabación real: de 4734 a 5927 Ω |
| Temperatura, humedad y presión | 32,5 °C, 42 % y 1017,8 hPa fijos | grabación real. El programa resta 4 °C antes de publicar |

**Qué significa el semáforo** (`SSC_Lights.py`): rojo si alguna estación está en error, amarillo si alguna trabaja, verde si todas están listas. Amarillo y verde a la vez quiere decir que alguna aún no ha arrancado; por eso es lo que se ve con la SSC sola.

**Comparado con la grabación real,** al pedir una blanca: el semáforo está en amarillo 114 s en la virtual y 129 s en la maqueta. En la virtual se pone verde un instante (0,2 s) a mitad, justo cuando la clasificadora ha acabado y el robot aún no ha arrancado. En la grabación no se ve ese parpadeo.

**Decisiones de Claude, fáciles de cambiar**
- **Las órdenes de mover la cámara van por `vio/ssc/orden`** y las atiende la misma función que en la maqueta (D006.12 en [[D006 Protocolo vio]]).
- **No se manda otra orden mientras la cámara se mueve.** El programa original no lo comprueba, y podría perder la posición.
- **La vista de la cámara está apagada** y se enciende con la tecla **C**: dibuja la escena otra vez y eso gasta PC. Python no recibe esas imágenes.
- **Las tapas del semáforo se oscurecen al apagarse.** Con el color vivo del modelo no se distinguía cuál estaba encendida.

**Usarla para ver fallos y que siga la pieza:** [[La cámara que sigue la pieza]] (rama `camara`).

⚠️ La cámara es lo menos seguro de toda la virtual: no hay ninguna grabación suya en movimiento. Lo que falta medir está en [[Pruebas en la planta real]].
