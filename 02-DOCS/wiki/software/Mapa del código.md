---
tags: [software, mapa]
---

# Mapa del código

```
TFM-UNITY/
├── planta_real/               ← fuera del repositorio (llevan la IP del PC): GUIA_CONEXION.md (puesta en marcha con la planta real,
│                                 Mosquitto 1884, WiFi GII), mosquitto_1884.conf, .ft del TXT y vídeos
└── Github/TFM/                 ← el repositorio (rama de trabajo: planta-virtual)
    ├── 01-TOOLS/               ← herramientas del harness
    ├── 02-DOCS/
    │   ├── wiki/               ← esta bóveda (en Obsidian se abre la carpeta de arriba, `02-DOCS`)
    │   └── raw/boveda-obsidian/  ← copia original de la bóveda, tal como llegó (2026-11-05)
    ├── ROBO Pro Coding/FactoryMain-DigitalTwin.ft  ← lo que realmente se ejecuta en el TXT
    ├── virtual/                ← la planta virtual en Python: librería, lanzador, ejercicios, tests y validación (ver su README.md)
    ├── vscode/                 ← copia legible del Python  → [[Lógica de control en Python]]
    │   ├── FactoryMain.py
    │   ├── data/FactoryCalibDefault.json
    │   └── lib/  (controller, HBW, VGR, MPO, DPS, SLD, SSC_*, MQTT, Digital_Twin, Influx_Collector…)
    └── Unity/                  ← gemelo en Unity 6000.3.6f1  → [[Gemelo en Unity]]
        └── Assets/
            ├── Scenes/PlantaVirtual.unity                  ← la escena de este TFM
            ├── Scripts/PlantaVirtual/                      ← su código: una clase por estación y sus parámetros
            ├── Scenes/GemeloDigital_LearningFactory.unity  ← la de Adrián, sin tocar
            ├── Modelo3D/LearningFactory_modelo3D_Unity_v2.fbx
            ├── Scripts/{MovimientoDelGemelo, Interfaz, Simulacion, Trazabilidad}
            └── DatosSimulacion/datosPieza{Blanca,Roja,Azul}.json
```

## Notas
- [[Lógica de control en Python]]: hilos, `controller.py` y cómo se accede al hardware.
- [[Gemelo en Unity]]: modos, scripts y cómo se mueve la escena.
- [[Contrato MQTT]]: los topics que unen las dos partes.
- [[Modo simulación actual]]: el reproductor de grabaciones.
