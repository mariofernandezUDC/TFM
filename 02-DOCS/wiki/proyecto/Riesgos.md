---
tags: [proyecto, riesgos]
---

# Riesgos y decisiones abiertas

| Riesgo | Por qué importa | Mitigación |
|---|---|---|
| **Sin datos históricos de la maqueta** (2026-12-29) | Adrián no guarda datos: su base los borraba sola. Solo hay tres pedidos de julio y la clasificadora del 2026-11-17, y ya se usaron para ajustar. **Sin sesión de maqueta no se puede validar la fábrica** | Reservar la maqueta cuanto antes. Grabarlo nosotros, con tandas distintas para ajustar y para validar, y copiarlo a dos sitios antes de irse ([[Pruebas en la planta real]]) |
| **Sondeo con retraso** | La lógica original mueve un eje y espera en bucle a que se cierre un [[Final de carrera]]. Si la E/S llega tarde, el eje se pasa | [[Imagen de E-S]] a ~100 Hz + topes mecánicos en la simulación. Ver [[Hilos y sondeo (polling)]] |
| **Pulsos perdidos** | La [[SLD - Clasificadora]] cuenta pulsos de un final de carrera **leyendo su estado en bucle**. Si los pulsos son más rápidos que la imagen de E/S, se pierden. Ver [[Contador por pulsos]] | ❓ ¿Qué frecuencia de pulsos da la cinta? 🔧 Mario. Opciones de software en [[Contador por pulsos]]. ✅ (2026-12-28) Caso real encontrado y arreglado: Windows ignoraba el reloj de 1 ms ([[2026-12-28]]) |
| **Semántica del firmware** | `set_distance`, `start_sync`… hay que reproducirlos tal cual. Ver [[Motor con encoder]] | ✅ Hecho en la librería virtual (2026-12-28). Falta comprobar en la maqueta que el contador se pone a cero en cada movimiento. Antes: documentación de Fischertechnik y trazas reales. Desde el 2026-12-14 el MPO va antes que HBW y VGR: el motor con encoder se hace **en paralelo, en la mesa**, para no retrasar este riesgo ([[Siguiente estación - propuesta]]) |
| **Calibración** | `FactoryCalibDefault.json` está en pasos de encoder; la escena en metros | Provisional, con los valores de la escena, en los `Parametros….asset`. 🔧 Se miden con regla en la maqueta ([[Pruebas en la planta real]]) |
| **Doble fuente de movimiento** | Hoy los `*_mqtt.cs` animan a partir de `dt/*` (ver [[Marioneta vs planta]]). La planta virtual también moverá la escena | ✅ Decidido en [[D007 Quién mueve la escena]]: en modo virtual manda la planta. En `PlantaVirtual.unity` las marionetas de las estaciones hechas están desactivadas. Cerrado |
| **Bucles sin timeout** | El código original espera indefinidamente (p. ej. `while not isEjectionTriggered()`). Un sensor fallido lo cuelga | Es *didáctico*: se puede usar como ejercicio de fallos (F4) |
| **Licencia** | `lib/` es código de Fischertechnik | Comprobar si se puede redistribuir a los alumnos |
| **Alcance** | 72 E/S y 6 estaciones | Primero el núcleo: las seis estaciones iguales a la maqueta. Alumno, fallos y paquete son extras ([[D013 Enfoque del TFM - puesta en marcha virtual]]). Las seis ya funcionan en la virtual |
