---
tags: [planta, estación]
---

# DPS — Entrada y salida de piezas

Bandeja de entrada (DSI) y de salida (DSO), lector de color y **lector NFC**. No tiene TXT propio: usa E/S del TXT 2 (`I7` barrera de salida, `I8` [[Sensor de color]], contador `C4`) y el lector NFC PN532 (librería `pynfc`, I2C).

## Qué hace
- **Al entrar una pieza:** se deja en la entrada (DSI), el robot la coge, la pone delante del sensor de color y la baja al lector, que lee su chip y graba en él. Después va al almacén.
- **Al entregar un pedido:** el robot trae la pieza de la clasificadora, la pasa otra vez por el lector y la deja en la salida (DSO). Allí se recoge a mano.

![[2026-12-29_dps_cuatro_pasos.jpg]]
*Fotos 1 y 2, una pieza que entra; 3 y 4, la misma al entregarla.*

## Código
- Python: `DPS.py`, `Nfc.py`. Unity: `ControladorDPS_mqtt.cs`, `PlataformaDSO_proxy.cs`.
- Topics: `dt/dps/dsi`, `dt/dps/dso`, `dt/dps/color`, `dt/dps/nfc`.

## Planta virtual · 🟡 provisional
- ✅ (2026-12-28) Hecha junto con el VGR, porque comparten TXT y programa: [[VGR - Robot de vacío]].
- `DPS.py` y `Nfc.py` originales. `pynfc` está sustituido por `virtual/nfc_virtual.py`: cada pieza lleva su número de chip y el programa lee y escribe en él. Ver [[Librería fischertechnik virtual]].
- El lector tarda y falla el primer intento de grabar, como en las grabaciones de julio: [[Comparación de la fábrica - ensayo con julio]].
- (2026-12-29) La pieza se apoya contra los topes redondos de la placa, no en su centro, y las barreras están donde el sensor de la escena: [[Hitbox e interferencias]].
- Lo menos seguro es la salida: la ventosa suelta la pieza a 9-13 mm de su sitio. Se mide en la maqueta ([[Pruebas en la planta real]], apartado 2).
