---
tags: [proyecto, arquitectura]
---

# Arquitectura de la planta virtual

La idea central es **sustituir el hardware, no la lógica** ([[D001 Sustituir el hardware, no la lógica]]). El programa cree que habla con motores y sensores; en realidad habla con Unity.

![[2026-12-29_vista_general.jpg]]
*La capa 1, la planta virtual en Unity. Desde el 2026-12-28 están las seis estaciones, con valores provisionales.*

```
┌─────────────────────────────────────────────────────────────┐
│ 4. LÓGICA DE CONTROL (Python)                                │
│    Operador:    FactoryMain.py + lib/ originales             │
│    Programador: programa del alumno (misma API)              │
└──────────────────────────────┬──────────────────────────────┘
                               │ motor.set_speed(), switch.is_closed()…
┌──────────────────────────────▼──────────────────────────────┐
│ 3. LIBRERÍA `fischertechnik` VIRTUAL (Python)                │
└──────────────────────────────┬──────────────────────────────┘
                               │ imagen de E/S por MQTT (`vio/…`)
┌──────────────────────────────▼──────────────────────────────┐
│ 2. PUENTE DE E/S — broker MQTT del PC (Mosquitto, 1883)      │
└──────────────────────────────┬──────────────────────────────┘
┌──────────────────────────────▼──────────────────────────────┐
│ 1. PLANTA VIRTUAL (Unity): ejes, sensores, neumática, piezas │
│    + escena 3D existente + compatibilidad `dt/*`             │
└─────────────────────────────────────────────────────────────┘
```

## Capas
1. **Planta virtual (Unity).** Un modelo de comportamiento por tipo de componente: [[Motor con encoder]], [[Final de carrera]], [[Barrera de luz]], [[Sensor de color]], [[Neumática - válvula y compresor]], [[Contador por pulsos]]. Las piezas tienen color propio y son ellas las que *causan* las lecturas de los sensores (ver [[Marioneta vs planta]]). 🔧 El diseño mecánico de cada modelo es de Mario.
2. **Puente de E/S.** Mosquitto en el propio PC. Los mensajes son los del [[Protocolo vio]]. Iría dentro del paquete final, que es un extra ([[D004 Paquete autónomo para el alumno]]). Ver [[MQTT]].
3. **[[Librería fischertechnik virtual]].** Tiene la misma interfaz que la del TXT 4.0 y, por debajo, lee y escribe una [[Imagen de E-S]].
4. **Lógica de control.** La original de Fischertechnik ([[Lógica de control en Python]]) o la del alumno.

## Dónde está cada capa
| Capa | Archivos |
|---|---|
| 4. Lógica | `vscode/FactoryMain.py` y `vscode/lib/`, sin tocar. Se lanza con `virtual/run_virtual.py --estacion fabrica` |
| 3. Librería virtual | `virtual/fischertechnik/`, y `virtual/nfc_virtual.py` para el chip |
| 2. Puente | `virtual/fischertechnik/vio.py` (Python) y `PuenteVio.cs` (Unity) |
| 1. Planta | `Unity/Assets/Scripts/PlantaVirtual/` y la escena `PlantaVirtual.unity` |

## Qué se reutiliza
- La escena 3D, la interfaz y los modos de [[Gemelo en Unity]].
- El [[Contrato MQTT]] `dt/*`: el hilo original `Digital_Twin.py` sigue publicándolo a partir de los contadores virtuales.
- Las grabaciones del [[Modo simulación actual]], como trazas de referencia. Ya se usaron para ajustar velocidades, así que no sirven para validar eso.

## Decisión: ¿quién mueve la escena? ✅
En modo virtual manda la planta: ver [[D007 Quién mueve la escena]] (F0.7). Era el riesgo "Doble fuente de movimiento" de [[Riesgos]].
