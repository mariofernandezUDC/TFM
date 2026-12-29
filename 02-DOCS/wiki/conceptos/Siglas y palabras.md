---
tags: [concepto, mapa]
---

# Siglas y palabras

Lo que hay que saber para leer cualquier nota de esta wiki. Las estaciones, en foto: [[La planta virtual en imágenes]].

## Estaciones
| Sigla | Qué es | Nota |
|---|---|---|
| **DPS** | Entrada y salida de piezas. **DSI** es la entrada y **DSO**, la salida | [[DPS - Entrada y salida]] |
| **VGR** | Robot con ventosa que lleva las piezas de una estación a otra | [[VGR - Robot de vacío]] |
| **HBW** | Almacén de 9 huecos | [[HBW - Almacén]] |
| **MPO** | Horno, brazo, mesa giratoria y fresa | [[MPO - Horno y mesa giratoria]] |
| **SLD** | Clasificadora por color | [[SLD - Clasificadora]] |
| **SSC** | Cámara, semáforo y sensores de ambiente | [[SSC - Cámara y semáforo]] |

## Electrónica y programas
| Palabra | Qué es |
|---|---|
| **TXT** | El controlador de fischertechnik, el «PLC» de la maqueta. Hay seis, numerados del 0 al 5 |
| **E/S** | Entradas (sensores) y salidas (motores, válvulas, luces) |
| **I1, O5, M2, C1** | Bornes de un TXT: `I` entrada, `O` salida, `M` motor, `C` contador. `E4 I5` es la entrada 5 del TXT 4 |
| **Encoder, pasos** | El motor cuenta pulsos al girar. Un «paso» es un pulso; cuántos milímetros son hay que medirlo |
| **NFC, chip** | Etiqueta que lleva cada pieza dentro, donde se graba su historia |
| **FactoryMain** | El programa original que mueve la fábrica entera |
| **MQTT, broker** | Sistema de mensajes entre programas. El broker (Mosquitto) los reparte: puerto 1883 para la virtual y 1884 para la maqueta |
| **`dt/…`** | Mensajes con los que la fábrica cuenta lo que hace ([[Contrato MQTT]]) |
| **`vio/…`** | Mensajes que hacen de cables entre los programas y la planta virtual ([[Protocolo vio]]) |
| **Traza** | Grabación de esos mensajes con su hora |

## Códigos del proyecto
| Código | Qué es |
|---|---|
| **D001, D002…** | Decisiones, con su porqué (`decisiones/`) |
| **F0 a F7** | Fases del plan antiguo, sustituidas por el calendario por estaciones ([[Plan de trabajo]]) |
| **V0 a V7** | Pasos para validar la clasificadora ([[D011 Validación con la planta real]]). V3: la misma prueba en la virtual. V5: comparar. V6: calibrar y repetir |
| **M0 a M7** | Los mismos pasos en el horno. M3: hecho en Unity. M7: comprobado en la maqueta ([[Siguiente estación - propuesta]]) |
| **Provisional** | Valor supuesto o sacado del modelo 3D, que hay que medir en la maqueta |
| **Ajustar y validar** | Ajustar es cambiar la virtual para que se parezca a una grabación. Validar es compararla con **otra** grabación que no se ha usado para ajustar |
