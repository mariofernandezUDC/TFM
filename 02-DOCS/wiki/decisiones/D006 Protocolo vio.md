---
tags: [decisión]
---

# D006 · Protocolo `vio` de E/S (TXT 5, SLD)

- **Fecha:** 2026-11-05 · **Estado:** ✅ Aceptada (de momento solo TXT 5, la [[SLD - Clasificadora]]) · **Ampliada:** 2026-11-05 con D006.5 y D006.6; 2026-11-06 con D006.7 y D006.8 · **D006.9 (TXT 3 y 4, MPO)** el 2026-12-14: puntos 1 y 2 aceptados, punto 3 abierto 🔧

## Contexto
La [[Librería fischertechnik virtual]] (Python) y la maqueta virtual (Unity) tienen que intercambiar el estado de las E/S del TXT 5 por MQTT. Hay que fijar cómo se empaquetan los mensajes, cada cuánto se envían, qué pasa si se corta la comunicación y en qué unidades viajan los valores. Es el paso F0.3 de [[F0 - Prueba de concepto SLD]]. Explicación y ejemplos: [[Protocolo vio]].

## Opciones
- A. **Un mensaje con la imagen completa** de entradas y otro con la de salidas, como la [[Imagen de E-S]] de un PLC.
- B. **Un topic por borne** (`vio/txt5/I1`, `vio/txt5/I2`…).

Para el latido (D006.5): reenviar `vio/txt5/out` de forma periódica, o un topic de latido aparte.
Para la prueba sin Unity (D006.6): una herramienta que haga de maqueta a mano, o desactivar la regla de 0,5 s en pruebas.

## Decisión

### D006.1 · Empaquetado: imagen completa (opción A)
- `vio/txt5/in`: **entradas**, de la maqueta a Python. Se envía **de forma periódica**.
- `vio/txt5/out`: **salidas**, de Python a la maqueta. Se envía **cuando cambia** alguna salida **y además cada 100 ms** aunque no cambie (D006.5).
- Cada mensaje es una foto de **un mismo instante**: todas las entradas son coherentes entre sí.

### D006.2 · C1 como estado, imagen a 100 Hz
- `C1` viaja como **estado del interruptor** (`true`/`false`), no como cuenta. `SLD.py` lo lee con `get_state()` y **cuenta él mismo los cambios**: cada cambio de estado suma 1, en los dos sentidos. Ver [[Contador por pulsos]].
- Frecuencia de `vio/txt5/in`: **100 Hz por defecto, configurable**.
- **Regla:** la imagen tiene que ser bastante más rápida que los cambios de `C1`. Si es lenta, se pierden cuentas y la pieza se pasa de su cilindro.

### D006.3 · Datos viejos y estado seguro
- **En Python:** si la última imagen recibida tiene **más de 0,5 s**, cualquier lectura de la librería **espera a una imagen nueva** y avisa por consola. Nunca trabaja con datos viejos.
- **En Unity:** si no recibe nada por `vio/txt5/out` durante **más de 0,5 s**, pone las salidas en **estado seguro**: motor parado y válvulas cerradas (D006.5).

### D006.4 · Valores iguales a los de la API real, sin conversión
- `I2` en la escala de `get_voltage()`: los umbrales de la SLD van de 200 a 2000. La unidad está pendiente de confirmar.
- `M1` = `{"speed": 0–512, "dir": "CW"/"CCW", "running": bool}`.
- `O5`–`O8` = `bool`.
- Barreras (`I1`, `I3`, `I6`–`I8`) y `C1` = `bool`.

### D006.5 · Latido: `out` periódico
- Python envía `vio/txt5/out` **cuando cambia y además cada 100 ms** aunque no cambie.
- Unity pasa a **estado seguro** si no recibe nada durante **más de 0,5 s**.
- **Descartado:** un topic de latido aparte.

### D006.6 · Prueba sin Unity: `maqueta_manual.py`
- **No se desactiva** la regla de 0,5 s de D006.3, ni siquiera en pruebas.
- Se hará una herramienta, **`maqueta_manual.py`**, que:
  - publica la imagen de entradas `vio/txt5/in` a **100 Hz**;
  - permite cambiar desde el teclado `I1`, `I3`, `I6`–`I8`, `C1` e `I2`;
  - muestra lo que llega por `vio/txt5/out`.
- El **hito 1** se prueba con ella, en vez de con MQTT Explorer. Es una tarea de F0.4.

### D006.7 · Sin entradas frescas, no se envía `out` (2026-11-06)
- Mientras la librería espera entradas (la última imagen tiene más de 0,5 s, o todavía no ha llegado ninguna), **deja de enviar `vio/txt5/out`**. Deja de enviar los cambios y también el latido.
- Así Unity pasa a **estado seguro** por la regla de D006.5.
- Cuando vuelven las entradas, `out` se reanuda solo, empezando por la imagen de salidas que haya en ese momento.
- **El latido significa "lazo de control sano"**: Python está vivo **y** recibe entradas frescas. No basta con que Python esté vivo.
- Mensajes de `in` inválidos (JSON roto, falta una clave o un tipo incorrecto): la imagen entera **se descarta**, con un aviso limitado a uno cada 2 s, y **no renueva la hora**. No se mezclan imágenes parciales.
- Detalles de la implementación (no cambian el protocolo): QoS 0 y sin `retain` en los dos topics.

### D006.8 · Hombre muerto en Unity y `out` inválido (2026-11-06)
- Si el **hilo principal de Unity** lleva **más de 0,5 s sin avanzar** (pausa del editor o cuelgue), **deja de enviarse `vio/txt5/in`**. Cuando Unity vuelve a avanzar, `in` se reanuda solo.
- Así, pausar Unity pausa todo el lazo: Python ve las entradas caducadas (D006.3) y deja de enviar `out` (D006.7), y Unity pasa a estado seguro (D006.5).
- Un **`out` inválido** (JSON roto, falta una clave, un tipo incorrecto o `speed` fuera de 0–512) **se descarta entero**, con un aviso como mucho cada 2 s, y **no renueva la hora** del último `out`. Las claves de más se ignoran, igual que en `in`.
- Implementado en `VirtualIO_TXT.cs` (F0.5).

## Por qué
- **D006.1.** Con un topic por borne, las entradas llegarían sueltas y de instantes distintos. La lógica podría ver, por ejemplo, la barrera `I3` de un instante y el color `I2` de otro. La imagen completa evita eso, igual que en un PLC.
- **D006.2.** `SLD.py` no se toca ([[D001 Sustituir el hardware, no la lógica]]). Por eso la librería entrega lo mismo que el hardware real, un estado, y el conteo lo sigue haciendo el código original.
- **D006.3.** Es mejor que la lógica se pare y avise a que actúe sobre un mundo que ya no existe. En el otro sentido, una maqueta sin órdenes no debe dejar la cinta en marcha.
- **D006.4.** Si los valores son los mismos que devuelve la API real, la librería virtual no convierte nada y lo que aprende el alumno vale tal cual en la planta real.
- **D006.5.** Si `out` solo se enviara al cambiar, Unity no distinguiría "nada cambia" de "Python se ha caído". Reenviar la imagen cada 100 ms resuelve las dos cosas con el mismo mensaje. Un topic de latido aparte sería otra pieza que mantener, sin ninguna ventaja.
- **D006.6.** Si la regla de 0,5 s se desactivara en pruebas, lo probado no sería lo que funciona de verdad. Con `maqueta_manual.py`, la librería recibe el mismo flujo a 100 Hz que le dará Unity, y la regla se prueba también.
- **D006.7.** Es como un PLC que pierde su módulo de entradas: pone las salidas en estado seguro. Si el latido siguiera mientras Python espera, Unity mantendría la cinta en marcha con la lógica ciega, y la pieza se pasaría de su cilindro. Es coherente con D006.3: no se actúa sobre un mundo que ya no se ve. Con un `retain` en `in`, un mensaje viejo parecería nuevo, y por eso no se usa.
- **D006.8.** Es el mismo hombre muerto de D006.7, en el otro sentido. El hilo de 100 Hz de Unity va aparte del hilo principal. Si Unity se pausa o se cuelga, ese hilo seguiría enviando entradas viejas, y Python creería que la planta está viva. Cortar `in` hace que una pausa de Unity pare todo el lazo (D006.3 + D006.7). La regla del `out` inválido es la misma que la de `in`: un mensaje que no se entiende no demuestra que Python esté sano.

## Consecuencias
- La librería virtual guarda la última imagen y responde a `is_dark()`, `get_state()` o `get_voltage()` desde memoria.
- El riesgo de pulsos perdidos queda controlado por la regla de D006.2, pero **hay que medirlo** (ver "Pendientes").
- Con el latido de 100 ms y el límite de 0,5 s, Unity aguanta unos 5 mensajes perdidos seguidos antes de pasar a estado seguro.
- Con D006.7, si se corta `in`, Unity pasa a estado seguro **como mucho en 1 s**: 0,5 s hasta que Python ve caducada la imagen y otros 0,5 s hasta que Unity nota que falta el latido.
- **Medido en F0.4 (2026-11-06):** el riesgo de D006.2 es real. En Windows, `sleep` no baja de unos 15,6 ms. La maqueta solo llegaba a 40–60 Hz y `SLD.py` perdió 4 de 30 cambios de `C1`. Con el reloj de 1 ms (`timeBeginPeriod(1)`) va a 95–101 Hz y no se pierde ninguno. **Unity tendrá que garantizar también los 100 Hz reales** (F0.5).
- **Medido en F0.5 (2026-11-06):** `VirtualIO_TXT.cs` publica `in` a **100,00 Hz** durante 60 s, con el hueco más largo de 14,5 ms (`virtual/medir_vio.py`), con el editor en segundo plano. Al parar Python, Unity pasa a estado seguro a los **505 ms** del último `out`. Al pausar Unity, el lazo entero se para y se recupera solo (D006.8).
- Con D006.8, cualquier parada del hilo principal de Unity de más de 0,5 s corta `in` un momento. Pasa al entrar en Play (el primer fotograma tarda) y con cada `unity command script eval`. Python avisa de que las entradas caducan y se recupera solo.
- F0.4 suma una tarea: `maqueta_manual.py`.
- El protocolo se ampliará a los demás TXT en F1 (`vio/txtN/in`, `vio/txtN/out`).

## D006.9 · Ampliación a los TXT 3 y 4 para el MPO · ✅ 1 y 2 aceptados, 3 abierto (2026-12-14)
Paso **M1** del MPO ([[Siguiente estación - propuesta]], [[MPO - Horno y mesa giratoria]]). **Decidido por Mario (2026-12-14): 1A y 2A.** El punto 3 espera a medir en la maqueta.

### Lo que ya está y no cambia
- En Python, `EnlaceVio(numero_txt)` (`virtual/fischertechnik/vio.py:50-58`) ya arma `vio/txt{N}/in` y `vio/txt{N}/out` para cualquier número de TXT. Las reglas D006.1 a D006.8 valen tal cual para cada TXT.
- Formatos (D006.4): motores `{"speed", "dir", "running"}`, válvulas y compresor `bool`, barreras y finales de carrera `bool`.
- **Nuevo en el formato:** el LED del horno (`E3 O8`, `set_brightness(0 o 512)`) viaja como **entero 0–512**, igual que lo pide la API.
- En Unity, `VirtualIO_TXT.cs` está escrito **solo para el TXT 5** (`EntradasTXT5`, línea 41). Habrá que hacer el equivalente para el 3 y el 4 (es código: va en M3, con su propio paso).

### Lo nuevo que hay que decidir
**1. Topics: uno por TXT o uno para toda la planta**
- **A. Un par por TXT** (`vio/txt3/*`, `vio/txt4/*`), como ya anunciaba este documento (Consecuencias, «F1»). Reutiliza `EnlaceVio` sin cambios y se parece a la planta real, donde cada TXT tiene sus propias E/S. **Recomendada.**
- B. Una sola imagen de toda la planta (`vio/planta/*`). Las entradas de todos los TXT serían del mismo instante, pero hay que rehacer lo del TXT 5 y la real no funciona así.

**2. Un motor de un TXT que para con un sensor de otro** (`move2Ref(3)`: `E3 M2` para con `E4 I5`)
Con un latido por TXT puede pasar esto: llega `vio/txt3/*` pero `vio/txt4/in` se retrasa o se corta. Por D006.3, `is_closed()` de `E4 I5` espera y avisa, pero `E3 M2` **sigue en marcha** en Unity, porque el lazo del TXT 3 está sano. El brazo seguiría hasta el tope.
- **A. «Lazo sano» global** (**recomendada**): en Python, si caduca la imagen de **cualquier** TXT, ningún TXT envía `out` (es D006.7 aplicado a toda la planta). Unity pone todo en estado seguro. Es lo más seguro. En Unity, si las imágenes de los tres TXT salen del mismo hilo, también se cortan a la vez cuando Unity se para (D006.8).
- B. Un lazo por TXT y, en Unity, un tope mecánico en cada eje que impida pasarse. Más parecido a la real, pero un fallo de un TXT dejaría el resto moviéndose.

**3. Frecuencia y frenada al llegar al final de carrera** 🔧
`move2Ref` lee el final de carrera cada ≈ 1 ms y llama a `stop()`. En la virtual, entre que el final de carrera se cierra en Unity y el `stop()` llega de vuelta pasan hasta ≈ 2 × 10 ms (imagen a 100 Hz, D006.2), más la frenada del motor.
- ❓ A 512, ¿cuánto avanza cada eje en 20 ms? Si es menos que la holgura del final de carrera, 100 Hz basta. Si no, opciones: subir la frecuencia de `in` para los TXT 3 y 4, o que Unity pare el eje en el tope físico (como la mitigación de [[Riesgos]], «Sondeo con retraso»).
- ❓ En la real, ¿el motor frena en seco o se pasa un poco? Se puede ver en vídeo (M7).

### Antes de aplicarla
- [x] Mario decide 1 (A, un par de topics por TXT) y 2 (A, «lazo sano» global) el 2026-12-14.
- [x] Aplicada en código el 2026-12-22 (M3): `PuenteVio.cs` y `VirtualIO_TXT3/4.cs` en Unity; `grupo` y `planta_sana()` en `vio.py`. Los tres TXT van a 100 Hz.
- [ ] 🔧 Punto 3: frenada y frecuencia, tras medir en la maqueta (M7). Dato de la virtual a 100 Hz: los ejes se pasan 0,2–0,4 mm (bandeja y brazo) y 1–2° (mesa) desde que toca el final de carrera hasta que paran.
- [ ] Explicación con ejemplos en [[Protocolo vio]].
- [x] Prueba sin Unity: `virtual/tests/test_mpo.py` hace un ciclo entero con una planta falsa (2026-12-22).

## D006.10 · Motores con encoder (HBW, VGR y SSC) · 🟡 Aplicada en Python y en Unity (TXT 1 y 2), pendiente de que Mario la repase (2026-12-28)
Elegida por Claude para poder avanzar. En Unity la usan el HBW y el VGR: `EjeEncoder.cs` cuenta y para; `VirtualIO_TXT1.cs` y `VirtualIO_TXT2.cs` leen y escriben los mensajes.

**El problema.** `set_distance(n)` mueve el eje `n` pasos y para solo. En el TXT, contar y parar lo hace el firmware. `Axes1Ref.py` se fía del todo: al terminar apunta `abspos = inicio + n`, sin mirar el contador.

**Opciones**
- **A. Para la planta (elegida).** Python manda la distancia y la planta cuenta y para en el paso exacto. Es el mismo reparto que en la real.
- B. Para Python cuando el contador llega a `n`. Más simple, pero el paro llega hasta unos 20 ms tarde: a ≈ 170–190 pasos/s son 3 o 4 pasos de error en cada movimiento, y se acumulan.

**Mensajes.** Solo cambian los motores que tienen contador. El `M1` de la SLD, que no lo tiene, viaja igual que antes.
- `out`: `"M2": {"speed": 512, "dir": "CW", "running": true, "distance": 750, "orden": 17}`. `distance` es `null` si no hay límite (`start_sync`).
- `in`: `"C2": {"count": 312, "orden": 17, "fin": false}`.

**Reglas para la planta**
1. Cada movimiento lleva un número de `orden` nuevo. Al verlo, la planta pone el contador a cero y `fin` a `false`.
2. `count` son pasos dados y siempre sube, en los dos sentidos.
3. Al llegar a `distance`, el eje para en ese paso exacto y `fin` pasa a `true`, aunque `running` siga en `true`.
4. Mientras `C2` traiga otra `orden`, Python entiende que la planta aún no ha visto el movimiento: sigue en marcha y la cuenta es 0.

**Supuesto por comprobar en la maqueta 🔧:** que el contador del TXT se pone a cero al empezar cada movimiento. Se deduce de `Axes1Ref.py`, que usa la cuenta como distancia recorrida. No he encontrado documentación oficial que lo diga.

Prueba: `virtual/tests/test_encoder.py`. Detalle: [[2026-12-28]].

## D006.11 · TXT 2 (VGR y DPS), lector NFC y pedidos · 🟡 Aplicada, pendiente de que Mario la repase (2026-12-28)
Elegida por Claude para poder avanzar.

- **`vio/txt2/in` y `out`:** como los demás TXT, con los tres motores de D006.10. `C4` viaja como estado de barrera (`true`/`false`), no como cuenta, porque el programa original solo mira su estado.
- **`vio/nfc`** (Unity → Python): `{"uid": "04…"}` si hay un chip sobre el lector y `{"uid": ""}` si no. Unity lo repite; si calla 2 s, Python entiende que no hay chip. Va aparte porque en la maqueta el lector no es un borne: va por I2C.
- **La memoria de cada chip está en Python** (`nfc_virtual.py`). Unity solo dice qué chip hay. Alternativa descartada: guardarla en Unity, que obligaba a pasar los bytes por MQTT en los dos sentidos.
- **`vio/hbw/pedido`** (Unity → Python): pedir una pieza. Con el VGR en marcha, `pedidos.py` llama a la función original que en la maqueta atiende `f/o/order`.

Prueba: `virtual/tests/test_vgr.py`. Detalle: [[VGR - Robot de vacío]].

## D006.12 · TXT 0 (SSC) y órdenes de cámara · 🟡 Aplicada, pendiente de que Mario la repase (2026-12-28)
Elegida por Claude para poder avanzar.

- **`vio/txt0/in` y `out`:** como los demás TXT, con los dos motores de D006.10 y los cuatro LED (`O5` a `O8`, de 0 a 512). `I3` (LDR) viaja como entero, en ohmios.
- **`vio/ssc/orden`** (Unity → Python): `{"cmd": "relmove_left", "degree": 10}`, el mismo formato que usa la maqueta en `o/ptu`. Lo atiende `mqtt_callback4` original.
- **El sensor ambiental y la imagen de la cámara no viajan:** no son bornes del TXT y ninguna estación decide nada con ellos. El sensor da valores fijos en Python. Alternativa descartada: mandar la imagen por MQTT, que pesa mucho y no la usa nadie.

Prueba: `virtual/tests/test_ssc.py`. Detalle: [[SSC - Cámara y semáforo]].

## Puntos abiertos (cerrados el 2026-11-05)
1. ~~¿Cómo sabe Unity que Python sigue vivo?~~ → D006.5.
2. ~~¿Cómo se prueba el hito 1 sin Unity con la regla de 0,5 s?~~ → D006.6.

## Pendientes
- [ ] 🔧 **Diseño de Mario:** velocidad de la cinta v = (valor / 512) × v_max, con v_max medido.
- [ ] 🔧 **Diseño de Mario:** mm de cinta por cada cuenta de `C1`.
- [ ] 🔧 **Diseño de Mario:** comprobar si la relación es lineal, midiendo a velocidad 350 y a 512.
- [ ] **Tarea futura:** sacar de las grabaciones reales (`datosPieza*.json` o Influx) el tiempo T desde que la cinta arranca a 350 hasta que para, por color, para validar los 100 Hz.
- [ ] Confirmar la unidad de `get_voltage()`.
- [ ] Comprobar con `git log` qué parte de `vscode/lib/SLD.py` es de Fischertechnik (lógica generada por ROBO Pro Coding) y qué añadió Adrián (comentarios en español, `sld_cylinder_state`). Afecta a la licencia: ver "Licencia" en [[Riesgos]].
- [x] Escribir `maqueta_manual.py` (tarea de F0.4, D006.6). Hecho el 2026-11-06, en `virtual/`.

Relacionado: [[Protocolo vio]], [[Imagen de E-S]], [[Contador por pulsos]], [[Hilos y sondeo (polling)]], [[Librería fischertechnik virtual]], [[F0 - Prueba de concepto SLD]] (F0.3, F0.4 y hito 1).
