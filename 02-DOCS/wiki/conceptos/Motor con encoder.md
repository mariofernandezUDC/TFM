---
tags: [concepto, componente]
---

# Motor con encoder

Motor de 9 V con un encoder que da pulsos al girar. El TXT cuenta esos pulsos en un **contador** (`motor_step_counter`) y así conoce la posición del eje.

## API usada (ver [[Librería fischertechnik virtual]])
- `set_speed(v, Motor.CW/CCW)`: velocidad 0–512 y sentido.
- `start()` / `stop()`: marcha y paro.
- `set_distance(n)` + `start_sync()` / `stop_sync()`: mover **n pasos** y parar solo (lo hace el firmware). `is_running()` dice si sigue moviéndose.
- Contador: `get_count()`, `set_motor()`.

## Modelo en la planta virtual
**Hecho el 2026-12-28 (software):** órdenes, contador y paro en el paso exacto, D006.10 en [[D006 Protocolo vio]]. Lo mecánico sigue siendo provisional.

Velocidad a 512 sacada de las tres grabaciones reales (`datosPieza*.json`, `dt/*/pos`), en pasos/s:

| Eje | Alejándose de la referencia | Volviendo |
|---|---|---|
| HBW horizontal | 167 | 189 |
| HBW vertical | 191 | 156 |
| VGR giro | 159 | 178 |
| VGR vertical | 191 | 157 |
| VGR extensión | 183 | 167 |

No se ve rampa de arranque apreciable a esa resolución (un dato cada 0,1–0,2 s). Los dos ejes verticales van más rápido alejándose de la referencia: la referencia está arriba (`Axes1Ref.py`), así que alejarse es bajar y el peso ayuda. La explicación es una deducción mía, sin medir.

![[2026-12-28_ejes_hbw.png]]
*Los dos ejes del almacén yendo a varios huecos con los programas originales, contra una planta falsa en Python: en cada parada, lo que cree el programa y la posición coinciden a 1 paso.*

🔧 **Diseño de Mario.** Preguntas guía:
- ❓ ¿Relación velocidad (0–512) → pasos/s? ¿Es lineal? ¿Hay rampa de aceleración?
- ❓ ¿Relación pasos → mm (o grados) del eje? Ver la calibración en `FactoryCalibDefault.json`.
- ❓ ¿Qué pasa al llegar a un tope mecánico? (El eje se para, pero el motor sigue "encendido".)
- ❓ ¿Cómo se comporta el contador al cambiar de sentido?

💻 La parte de software (qué hace exactamente `set_distance` en el firmware) se documenta en F1.

Usado en: [[VGR - Robot de vacío]], [[HBW - Almacén]], [[SLD - Clasificadora]], [[SSC - Cámara y semáforo]].
