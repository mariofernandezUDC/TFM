---
tags: [software, unity]
---

# Modo simulación actual (`SimuladorOffline.cs`)

- `GenerarJSONSimulacion.cs` descarga de InfluxDB todos los mensajes MQTT de una ventana de tiempo en la que una pieza recorrió la planta real, y los guarda en `Assets/DatosSimulacion/datosPieza{Blanca,Roja,Azul}.json`.
- `SimuladorOffline.cs` **reproduce** esos mensajes con los tiempos originales, inyectándolos en `MQTTClient`. Para el resto de scripts es como si llegaran de la planta.

## Limitación
Es un **vídeo**, no una planta: no reacciona a nada. No se puede programar, mover un eje ni provocar un fallo. Ver [[Marioneta vs planta]].

## Valor para el TFM
Son las **únicas grabaciones reales de la fábrica entera** que hay: un pedido de cada color, de julio. Adrián ya no tiene más, porque la base de datos los borra sola (2026-12-29).

⚠️ La planta virtual se ajustó con ellas, así que no sirven para validar lo ajustado: [[Comparación de la fábrica - ensayo con julio]].
