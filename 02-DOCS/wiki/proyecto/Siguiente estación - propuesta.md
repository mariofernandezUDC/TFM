---
tags: [proyecto, plan, estación, propuesta]
---

# Siguiente estación · Propuesta

- **Fecha:** 2026-12-14 · **Estado:** ✅ **Aceptada: opción A, MPO** (Mario, 2026-12-14: acepta la recomendada)
- **Enfoque:** [[D013 Enfoque del TFM - puesta en marcha virtual]]. Mismo código Python, mismo resultado en las dos plantas, estación a estación. La [[SLD - Clasificadora]] es la plantilla.

> 📌 **Cómo acabó (2026-12-29):** el horno se hizo el 2026-12-22 y las demás estaciones el 2026-12-28, todas en la virtual. Lo de abajo es el razonamiento de entonces.

## Qué decía el plan
El [[Plan de trabajo]] pone **HBW y VGR en ene–feb** (motores con encoder, riesgo principal) y **MPO, DPS y SSC en marzo**. Esta nota revisa ese orden con lo que se ve en el código.

## Lo que se ve en el código (`vscode/lib/`)
| Estación | Qué API usa | Cómo arranca un ciclo | ¿Se puede probar sola en la maqueta? | Topics `dt/*` |
|---|---|---|---|---|
| **MPO** (TXT 3 y 4) | Solo **motores sin encoder con finales de carrera** (`move2Ref` de `Axes2Ref.py`), válvulas, compresor, LED y fototransistor. Ningún `set_distance` ni `start_sync` | Pieza en la bandeja del horno: `isOvenTriggered()` = `I5` a oscuras (`MPO.py:439`) | **Sí**: se pone la pieza a mano, como en la SLD con I1 | `dt/mpo/oven`, `arm`, `turntable`, `belt` |
| **HBW** (TXT 1) | Ejes X e Y con **encoder** (`Axes1Ref.py`: 14 `set_distance`, 12 `start_sync`); horquilla con finales de carrera (`Axes2Ref`, n.º 1 y 2) | Peticiones del VGR (`getwp_reqHBW_fetchContainer()`, `getwp_reqHBW_fetchWP()`, `HBW.py:46-180`) | **No directamente**: hace falta un pedido (VGR + nube) o un «VGR falso» | `dt/hbw/pos`, `belt` |
| **VGR** (TXT 2) | 3 ejes con **encoder** (`Axes1Ref.py`) y ventosa | Pedidos y llegadas de pieza de las demás estaciones | **No**: depende de todas | `dt/vgr/pos`, `grip` |

En la librería virtual, `EncoderMotorVirtual.set_distance()`, `start_sync()` y `stop_sync()` todavía lanzan `NotImplementedError` (`virtual/fischertechnik/dispositivos.py:206-216`). `EncoderMotorCounter.get_count()` devuelve siempre 0.

## Opciones
### A. MPO primero (recomendada)
- **A favor:**
  - Usa los **mismos tipos de componente que la SLD** (motor con finales de carrera, barrera, válvula, compresor). Es la prueba de que el método de [[D014 Método de calibración y validación por componentes]] escala: se reutilizan modelos y solo se aporta geometría y trazas.
  - Se prueba **sola**, con una pieza puesta a mano en el horno, igual que la SLD.
  - Al terminar, el MPO **entrega la pieza a la SLD** (`MPO.py`: `setConvBeltSpeedSLD(300)`). Da la primera prueba de **dos estaciones encadenadas**, MPO → SLD, que adelanta parte de la «fábrica completa» de abril.
  - Las trazas de referencia (`dt/mpo/*`) salen de la grabación de `dt/#` que ya está en la [[Sesión de maqueta - Cerrar la SLD]].
- **En contra:**
  - Retrasa el riesgo principal, los encoders del HBW y del VGR.
  - Dos TXT (3 y 4) y una **dependencia neumática** entre ellos: el compresor del TXT 4 da aire al horno del TXT 3 ([[MPO - Horno y mesa giratoria]]).

### B. HBW primero (lo que dice el plan)
- **A favor:** ataca pronto el riesgo principal (`set_distance`, `start_sync`, encoders). Si sale mal, queda más margen.
- **En contra:** necesita implementar primero el motor con encoder en la librería virtual. Además, para probarlo solo hace falta inventarse un «VGR falso» que mande las peticiones, en la virtual **y** en la real. En la real eso es tocar lo que corre en el TXT.

### C. VGR primero
- No tiene sentido: depende de todas las demás.

## Propuesta
**A, con una tarea de mesa en paralelo:**
1. **Ene 2027 · MPO** (y la cadena MPO → SLD) con el ciclo de la SLD.
2. **En paralelo, sin maqueta:** el modelo de motor con encoder en la librería virtual (`set_distance`, `start_sync`, `get_count`). Así el riesgo de los encoders avanza aunque la estación vaya después.
3. **Feb–mar 2027 · HBW y VGR.** Marzo, DPS y SSC (baja prioridad). Abril, fábrica completa sin cambios.

Aceptada el 2026-12-14: calendario del [[Plan de trabajo]] actualizado y apuntado en [[Riesgos]] que los encoders avanzan en la mesa.

## Cómo plantear el MPO con la SLD como plantilla
Mismos pasos que la SLD (V0…V7 de `virtual/validacion/README.md`), con los cambios de esta estación:

| Paso | En la SLD | En el MPO |
|---|---|---|
| **M0 · Entender** | `thread_SLD` y diagrama de estados ([[SLD - Clasificadora]]) | `thread_MPO` (`MPO.py:60-130`): horno → brazo → mesa → fresa → cinta → SLD. Diagrama de estados en [[MPO - Horno y mesa giratoria]] |
| **M1 · Protocolo** | `vio/txt5/*` ([[D006 Protocolo vio]], hoy solo TXT 5) | Ampliar `vio` a **TXT 3 y TXT 4** (`vio/txt3/*`, `vio/txt4/*`). Es una ampliación de D006: decide Mario |
| **M2 · Librería** | Ya cubierta | Nada nuevo: los mismos `create_motor`, `create_mini_switch`, `create_magnetic_valve`, `create_compressor`, `create_led`, `create_photo_transistor` |
| **M3 · Planta en Unity** 🔧 | `ParametrosSLD.asset` | `ParametrosMPO.asset` con la misma estructura (`Parametro` con valor, unidad, provisional, origen) |
| **M4 · Referencia real** | `dt/sld/*`, 5+5+5 piezas | `dt/mpo/*` + `dt/sld/*`. Se graban en la sesión de maqueta de la SLD (bloque C, `dt/#`) |
| **M5 · Misma prueba en la virtual** | `run_virtual.py` con `thread_SLD` | `run_virtual.py` con `thread_MPO` (y `thread_SLD` para la cadena) |
| **M6 · Comparar** | `a_eventos.py` y `comparar_trazas.py` | Los mismos scripts con una tabla de eventos del MPO (ver abajo) |
| **M7 · Calibrar y repetir** | Medidas de la cinta y del color | Medidas de abajo 🔧 |

### Qué es «el mismo resultado» en el MPO
Al MPO no le pasa como a la SLD: no decide nada por color. Su resultado es **la secuencia y los tiempos**:
- **Secuencia:** puerta abre → bandeja entra → puerta cierra → luz 14 veces (a la vez, el brazo y la mesa van a su posición en dos hilos) → bandeja sale → brazo recoge → mesa a la fresa → fresa → mesa a la cinta → expulsor → pieza en la SLD. Objetivo: 100 % (como en D011).
- **Tiempos:** por tramo, con el mismo criterio de D011 (≤ 10 % o ≤ 2 × periodo de muestreo).
- **Entrega:** la pieza llega a la SLD (y la SLD la clasifica igual que si se hubiera puesto a mano).
- ❓ Para Mario: ¿se añade algo más? Por ejemplo, que la mesa no se pase de posición, o qué pasa si un final de carrera no llega (los `TIMEOUT_S` de `Axes2Ref.py:70`).

### Medidas 🔧 para su sesión de maqueta (las decide Mario)
- Tiempo de cada movimiento a su final de carrera (bandeja dentro y fuera, brazo horno ↔ mesa, mesa a fresa, a cinta, a brazo). Cota superior: los `TIMEOUT_S` de `Axes2Ref.py:70` (5,6 a 46 s).
- Longitud de la cinta del MPO y distancia hasta la barrera del final (`isEndConveyorBeltTriggered()`).
- Duración del expulsor y del vacío del brazo.
- ❓ ¿Cómo se modela que el compresor del TXT 4 dé aire al horno del TXT 3: un único «depósito» compartido, o el TXT 3 solo funciona si el TXT 4 tiene el compresor encendido?

## Antes de decidir
- [x] Mario elige A, MPO (2026-12-14).
- [x] Si A: ampliar [[D006 Protocolo vio]] a TXT 3 y 4 (D006.9).
- [x] Grabar todas las estaciones en la misma sesión: `grabar_fabrica.py`, apartado 1 de [[Pruebas en la planta real]].

Relacionado: [[Plan de trabajo]], [[D013 Enfoque del TFM - puesta en marcha virtual]], [[D014 Método de calibración y validación por componentes]], [[Riesgos]], [[Motor con encoder]], [[HBW - Almacén]], [[VGR - Robot de vacío]], [[MPO - Horno y mesa giratoria]].
