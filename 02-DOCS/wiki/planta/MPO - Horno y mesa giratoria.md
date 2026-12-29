---
tags: [planta, estación]
---

# MPO — Estación de procesado múltiple (TXT 3 y TXT 4)

Mete la pieza en un horno, un brazo la pasa a una mesa giratoria, la fresa la trabaja y una cinta la manda a la [[SLD - Clasificadora]]. El ciclo en fotos está más abajo, en «M3 · Planta virtual».

- **Horno (TXT 3):** plataforma que entra y sale (`M1`), puerta neumática (`O7`), brazo de transferencia con ventosa (`M2`, `O5`, `O6`), luz del horno (`O8`).
- **Mesa giratoria (TXT 4):** gira (`M1`) entre 3 posiciones (brazo, fresa, cinta), fresa (`M2`), cinta de salida (`M3`), empujador neumático (`O7`) y un compresor (`O8`) que da aire a toda la estación.

## E/S — Horno

Tabla en el inventario (fuente única, no se duplica aquí):

![[Inventario de E-S#MPO – Horno (TXT 3)]]

## E/S — Mesa giratoria

Tabla en el inventario (fuente única, no se duplica aquí):

![[Inventario de E-S#MPO – Mesa giratoria, fresa y cinta (TXT 4)]]

> **Siguiente estación tras la SLD** (decidido el 2026-12-14): [[Siguiente estación - propuesta]]. ✅ M0 (entender), M1 (protocolo) y **M3 (código en Unity, 2026-12-22)**. Falta validar con la maqueta (M7).

## Código
- **Planta virtual (M3):** `MPO_Planta.cs`, `EjeVirtual.cs`, `ParametrosMPO.asset`, `VirtualIO_TXT3.cs` y `VirtualIO_TXT4.cs`, en `Assets/Scripts/PlantaVirtual/`. Se lanza con `run_virtual.py --estacion mpo` o `mpo+sld`; teclas 4, 5 y 6 meten una pieza en el horno.
- Python: `MPO.py`. Marionetas de Adrián (desactivadas en `PlantaVirtual.unity`): `ControladorHornoMPO_mqtt.cs`, `ControladorBrazoMPO_mqtt.cs`, `ControladorTurntableMPO_mqtt.cs`, `ControladorCintaMPO_mqtt.cs` + proxies. Topics `dt/mpo/*`.

## Lógica (`vscode/lib/MPO.py`, función `thread_MPO`) · M0
Al arrancar, `moveRefMPO()` (`MPO.py:232`) abre la puerta y lleva a la vez la bandeja (fuera), el brazo (sobre la mesa) y la mesa (frente al brazo) a sus finales de carrera; después cierra la puerta y apaga el compresor. Estado 1 (reposo).

Bucle infinito, cada 1 s. Si `I5` del TXT 3 (barrera de la entrada del horno) está a oscuras → hay pieza → estado 2:

| # | Paso | Qué hace (función) | Termina por | Tiempo fijo |
|---|---|---|---|---|
| 1 | Abrir puerta | compresor `E4 O8` ON + válvula `E3 O7` ON (`openDoor`) | tiempo | 3,5 s |
| 2 | Bandeja adentro | `E3 M1` CW (`move2Ref(5)`) | final de carrera `E3 I1` | — |
| 3 | Cerrar puerta | `E3 O7` OFF (`closeDoor`); **el compresor sigue ON** | tiempo | 1 s |
| 4 | Cocción y preparación | **a la vez**: LED `E3 O8` 14 × (0,2 s ON + 0,2 s OFF) = 5,6 s; hilo 1: brazo al horno `E3 M2` CW → `E3 I3` (`move2Ref(4)`); hilo 2: mesa al brazo `E4 M1` CCW → `E4 I1` (`move2Ref(7)`) | LED y luego `join` de los dos hilos | 5,6 s |
| 5 | Abrir puerta | `openDoor` | tiempo | 1 s |
| 6 | Bandeja afuera | `E3 M1` CCW → `E3 I2` (`move2Ref(6)`) | final de carrera | — |
| 7 | Coger pieza | bajar `E3 O6` → 1 s → vacío `E3 O5` → 1 s → subir (`pickup`) | tiempo | 2 s |
| 8 | Brazo a la mesa | `E3 M2` CCW → **`E4 I5`** (`move2Ref(3)`) | final de carrera **de otro TXT** | — |
| 9 | Soltar pieza | bajar → 0,4 s → sin vacío → 0,3 s → subir → 0,5 s → **compresor OFF** (`release`) | tiempo | 1,2 s |
| 10 | Mesa a la fresa | `E4 M1` CW → `E4 I2` (`move2Ref(10)`), espera 1 s | final de carrera | 1 s |
| 11 | Fresar | `E4 M2` CW 2,5 s → CCW 2,5 s → OFF, espera 1 s | tiempo | 6 s |
| 12 | Mesa a la cinta | `E4 M1` CW → `E4 I3` (`move2Ref(9)`) | final de carrera | — |
| 13 | Expulsar | compresor ON → 0,4 s → `E4 O7` ON 0,1 s → OFF → compresor OFF (`eject`) | tiempo | 0,5 s |
| 14 | Cinta de salida | `E4 M3` a 512 (`convBeltMPO`) **y la cinta de la SLD a 300** (`setConvBeltSpeedSLD`, motor del TXT 5) | `E4 I4` a oscuras, espera 5 s, `E4 M3` OFF | 5 s |

Vuelve al estado 1. La pieza sigue en la cinta de la SLD, que la recoge cuando la ve en su `I1` ([[SLD - Clasificadora]]).

Tiempo fijo por ciclo (solo esperas): ≈ 3,5 + 1 + 5,6 + 1 + 2 + 1,2 + 1 + 6 + 0,5 + 5 ≈ **26,8 s**. El resto lo ponen los movimientos hasta los finales de carrera, que son los que hay que calibrar.

### Movimientos hasta final de carrera (`Axes2Ref.py`, `move2Ref`)
Todos a velocidad 512. Si no llegan en `TIMEOUT_S` (`Axes2Ref.py:70`), el programa **se cierra entero** (`os._exit`, `_exit_Axe2Ref`).

| `move2Ref` | Qué mueve | Motor | Sentido | Para con | Timeout |
|---|---|---|---|---|---|
| 3 | Brazo a la mesa | `E3 M2` | CCW | `E4 I5` | 46 s |
| 4 | Brazo al horno | `E3 M2` | CW | `E3 I3` | 46 s |
| 5 | Bandeja adentro | `E3 M1` | CW | `E3 I1` | 9,8 s |
| 6 | Bandeja afuera | `E3 M1` | CCW | `E3 I2` | 9,8 s |
| 7 | Mesa al brazo | `E4 M1` | CCW | `E4 I1` | 7,2 s |
| 8 | Mesa a la fresa (antihorario) | `E4 M1` | CCW | `E4 I2` | 5,6 s |
| 9 | Mesa a la cinta | `E4 M1` | CW | `E4 I3` | 5,6 s |
| 10 | Mesa a la fresa (horario) | `E4 M1` | CW | `E4 I2` | 7,2 s |

(1 y 2 son la horquilla del [[HBW - Almacén]].) `move2Ref(8)` no se usa en el ciclo.

### Diagrama de estados
```mermaid
stateDiagram-v2
    [*] --> Referencia
    Referencia --> Reposo : moveRefMPO
    Reposo --> Horno : I5 (TXT 3) a oscuras
    Horno --> Transferencia : bandeja fuera (I2)
    Transferencia --> Fresa : pieza soltada en la mesa
    Fresa --> Salida : mesa en la cinta (I3, TXT 4)
    Salida --> Reposo : I4 (TXT 4) + 5 s
    Reposo --> Error : error de fábrica = MPO
    Error --> Reposo : botón ACK
    note right of Reposo : estado 1
    note right of Horno : estado 2 · puerta, bandeja, luz
    note right of Error : estado 4
```
Igual que en la SLD, solo se publican 1, 2 y 4 (`_set_state_MPO`). Las fases internas van dentro del estado 2.

### Qué publica para el gemelo (`Digital_Twin.py`)
`dt/mpo/oven` (puerta, luz, bandeja dentro/fuera), `dt/mpo/arm` (bajado, vacío), `dt/mpo/turntable` (expulsor) y `dt/mpo/belt`. **Corregido el 2026-12-22:** las grabaciones reales de `Unity/Assets/DatosSimulacion/datosPieza*.json` sí traen los `move2Ref` de la bandeja, el brazo y la mesa, así que se sabe cuándo empieza y acaba cada movimiento. No se publica la posición en mm. ❓ Para M4: ¿basta, o hace falta el registrador de E/S de [[D014 Método de calibración y validación por componentes]] para ver los finales de carrera?

### El código hace algo distinto de lo que parece (útil para la memoria)
1. **Un TXT para el motor de otro.** `move2Ref(3)` mueve el brazo del TXT 3 y para con un final de carrera del TXT 4 (`E4 I5`). Y el paso 14 arranca la cinta de la SLD (TXT 5). Todo funciona porque **un solo programa** maneja todos los TXT. En la planta virtual, la librería tiene que servir varios controladores a la vez.
2. **La puerta se queda «abierta» sin aire.** `release()` y `eject()` apagan el compresor, pero nadie vuelve a cerrar la puerta (`E3 O7` sigue ON) al acabar el ciclo. Lo que hace la puerta de verdad depende de la neumática 🔧 (ver abajo).
3. **Comentarios cambiados en `moveRefMPO`:** dicen «plataforma» en `move2Ref(3)` (es el brazo) y «brazo» en `move2Ref(6)` (es la bandeja). El código está bien; los comentarios no.
4. **Un timeout cierra toda la fábrica**, no solo el MPO (`os._exit`).
5. **Fresa sin sensor:** gira por tiempo. En la planta virtual basta con animarla; no cambia el resultado.

### Eventos de un ciclo para validar (borrador para M6)
`I5_on` → `puerta_abre` → `bandeja_dentro` → `luz_1` … `luz_14` → `bandeja_fuera` → `brazo_baja` → `vacio_on` → `brazo_en_mesa` → `vacio_off` → `expulsor` → `cinta_mpo_on` → `I4_on` → `cinta_mpo_off` → (`I1` de la SLD).
Tramos candidatos: I5→bandeja dentro, I5→bandeja fuera, bandeja fuera→pieza en la mesa, pieza en la mesa→expulsor, expulsor→I4, **I5→I1 de la SLD** (la cadena entera).

## M3 · Planta virtual (2026-12-22)
Todos los valores están en `ParametrosMPO.asset` con su origen, y **todos son provisionales**.

| Qué | Valor | De dónde sale |
|---|---|---|
| Bandeja | 19,9 mm/s, 52,4 mm | tiempos: grabación real · carrera: escena |
| Brazo | 20,4 mm/s, 197 mm | tiempos: grabación real · carrera: escena |
| Mesa | 113 °/s; fresa a 176,85°, cinta a 267,18° | tiempos: grabación real · ángulos: escena |
| Cinta de salida | 46,6 mm/s; `I4` a 105,6 mm | velocidad de la SLD (V6) · posición: escena |
| Tiempos de puerta, brazo y expulsor; topes; altura del haz de `I5` | ver el `.asset` | suposición o ajuste a ojo |

- Ciclo puerta → `I4`: 40,9 s en la virtual, 41,8 s en la real. No es validación independiente: las velocidades salen de esas mismas grabaciones.
- Detalle, porqués y la incidencia abierta: [[2026-12-22]] y [[2026-12-28]].

![[2026-12-28_M3_ciclo_paso_a_paso.jpg]]
*Un ciclo completo con una pieza azul, movido por `MPO.py` y `SLD.py` originales.*

## 🔧 Diseño de Mario
Respuestas de Mario del 2026-12-14. Las marcadas «provisional» se comprueban en la maqueta (M7).

1. **Neumática (compresor del TXT 4 compartido con el TXT 3): opción A, provisional.** Un cilindro (puerta, brazo que baja, expulsor) solo se mueve si su válvula está en ON **y** el compresor está encendido. Sin aire, un muelle lo devuelve a su sitio: la puerta baja sola aunque `E3 O7` siga en ON.
2. **Ventosa (`E3 O5`): opción A.** Agarra la pieza mientras la válvula de vacío está en ON **y** el compresor encendido. Si el compresor se apaga, la pieza se cae. (En el ciclo normal el compresor está ON de `pickup` a `release`, así que solo cambia algo al probar fallos.)
3. **Movimiento de la pieza: opción A, cinemática.** La pieza va pegada a lo que la lleva (bandeja → ventosa → mesa → cinta de salida → cinta de la SLD), con un traspaso explícito entre uno y otro, como en la SLD (`SLD_Planta.cs`: posición en mm y estados de la pieza).
4. **Medidas: opción A, traza `dt/mpo/*` de FactoryMain + vídeo a 60 fps.** Sin código nuevo en el TXT. El brazo y la mesa, que no salen en `dt/mpo/*`, se miden en el vídeo. El registrador de E/S de [[D014 Método de calibración y validación por componentes]] queda para más adelante, si hace falta. Qué medir:
   - tiempo de cada movimiento hasta su final de carrera (bandeja dentro y fuera, brazo horno ↔ mesa, mesa al brazo, a la fresa y a la cinta);
   - longitud de la cinta de salida y posición de su barrera del final (`E4 I4`);
   - cuánto se pasa cada eje tras tocar el final de carrera (frenada, punto 3 de D006.9);
   - cuánto tarda en bajar la puerta sin aire (para confirmar la respuesta 1);
   - recorrido de la bandeja: con 52,4 mm acaba dentro de un bloque fijo ([[Hitbox e interferencias]]);
   - altura del haz de `E3 I5` sobre la bandeja (en la escena pasaría por encima de la pieza).
