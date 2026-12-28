---
tags: [planta, estación]
---

# DPS — Entrada y salida de piezas

Bandeja de entrada (DSI) y de salida (DSO), lector de color y **lector NFC**. No tiene TXT propio: usa E/S del TXT 2 (`I7` barrera de salida, `I8` [[Sensor de color]], contador `C4`) y el lector NFC PN532 (librería `pynfc`, I2C).

## Código
- Python: `DPS.py`, `Nfc.py`. Unity: `ControladorDPS_mqtt.cs`, `PlataformaDSO_proxy.cs`.
- Topics: `dt/dps/dsi`, `dt/dps/dso`, `dt/dps/color`, `dt/dps/nfc`.

## Planta virtual
- ✅ (2026-12-28) Hecha junto con el VGR, porque comparten TXT y programa: [[VGR - Robot de vacío]].
- `DPS.py` y `Nfc.py` originales. `pynfc` está sustituido por `virtual/nfc_virtual.py`: cada pieza lleva su número de chip y el programa lee y escribe en él. Ver [[Librería fischertechnik virtual]].
