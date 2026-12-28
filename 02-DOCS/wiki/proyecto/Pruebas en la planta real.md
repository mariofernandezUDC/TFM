---
tags: [proyecto, validación, maqueta]
---

# Pruebas en la planta real

> **Lista única para el día de la maqueta**, pedida por Mario el 2026-12-28. Se va ampliando con cada estación. Lo que se hace en la virtual sin medida real está marcado como provisional; aquí está cómo salir de dudas.
> Cada fila dice para qué sirve. **Primero lo ⭐**: si solo hay una mañana, con eso basta para avanzar en todas las estaciones.

## Antes de ir
- [ ] Reservar la maqueta.
- [ ] Llevar: regla o calibre, móvil que grabe a 60 fps, cinta de carrocero, 5 piezas de cada color numeradas por debajo y esta lista impresa.
- [ ] Repasar `virtual/validacion/README.md`, pasos V0 y V2 (dos brokers: **no parar el 1883**).
- [ ] Preparar antes la grabación de **toda** la fábrica: `grabar_trazas.py` hoy solo escucha a la SLD. Sirve `mosquitto_sub -t "#" -v` a un archivo, con la hora en cada línea. *(Claude puede dejarlo hecho.)*

## 1. Fábrica completa ⭐
Un solo rato de grabación sirve para todas las estaciones.

- [ ] ⭐ Con FactoryMain, **meter una pieza de cada color por la entrada** y esperar a que se guarden. *Para qué: las grabaciones que tenemos son de sacar piezas; de guardar no hay ninguna.*
- [ ] ⭐ **Pedir una pieza de cada color**, hasta la salida. Repetir 3 veces si da tiempo.
- [ ] ⭐ Vídeo de un ciclo entero, con el robot a la vista.
- [ ] ⭐ Copiar del TXT el archivo de calibración que usa la maqueta (`FactoryCalib…json`). *Para qué: en la virtual van las posiciones de fábrica. Si la maqueta está recalibrada, cambian las posiciones del robot, los huecos del almacén y los umbrales de color.*

## 2. Robot (VGR), entrada y salida
| | Qué mirar | En la virtual, provisional | Cómo |
|---|---|---|---|
| ⭐ | Milímetros por paso del **brazo** y de la **subida** | 0,129 y 0,128 mm (escena de Adrián) | mover un eje una cantidad conocida de pasos y medir con la regla |
| ⭐ | Grados por paso del **giro** | 0,196° (escena) | de la entrada al almacén son 1390 pasos: en la escena, 272° |
| ⭐ | ¿Dónde cae la pieza en la **salida**? | la ventosa llega a 18 mm del centro y la pieza se centra sola | foto desde arriba al soltarla. Es donde peor cuadra la escena |
| ⭐ | Tensión del sensor de color para cada pieza | 675 / 1225 / 1650 mV (centro de cada rango) | consola del TXT. La roja es la delicada: su rango solo tiene 150 mV |
| | Tensión sin pieza delante | 2500 mV (suposición) | consola del TXT |
| | Lectura y escritura del chip | instantánea; en la grabación el robot está parado 7,6 s | cronometrar en el vídeo, al guardar y al sacar |
| | ¿A qué distancia agarra la ventosa? | 17,5 mm de lado y 12 mm de alto | mirar si toca la pieza en la entrada, la caja y las tres rampas |
| | ¿Cuánto tarda en agarrar y soltar? | 0,2 s | vídeo |
| | Tiempo en subir hasta arriba al arrancar | ≈ 5,5 s, y el programa se para a los 7 s | cronometrar desde la posición de aparcado |

## 3. Almacén (HBW)
| | Qué mirar | En la virtual, provisional | Cómo |
|---|---|---|---|
| ⭐ | Milímetros por paso en **horizontal** | 0,148 | regla del centro de la primera columna al de la última, entre 1215 pasos (en la escena, 179,0 mm) |
| ⭐ | Milímetros por paso en **vertical** | 0,145 | regla de la primera fila a la última, entre 775 pasos (en la escena, 113,5 mm) |
| | Recorrido de la horquilla | 39,3 mm en ≈ 4,1 s | regla |
| | Cinta: distancia entre sus dos barreras | 105 mm | regla |

Los pasos son los de fábrica; si la calibración de la maqueta es otra, usar los suyos.

## 4. Motores con encoder (VGR, HBW y SSC)
- [ ] ⭐ **¿El contador se pone a cero al empezar cada movimiento?** Lo suponemos porque el programa usa la cuenta como distancia recorrida (D006.10). *Cómo: un programa corto que haga dos movimientos de 100 pasos e imprima la cuenta después de cada uno. Si sale 100 y 100, bien; si sale 100 y 200, hay que cambiarlo.* ⚠️ Antes, el eje lejos de los topes.
- [ ] ¿Cuántos pasos se pasa el eje al parar? En la virtual, ninguno.

## 5. Horno (MPO)
- [ ] ⭐ ¿La puerta baja sola al apagarse el compresor? ¿Cuánto tarda? *(Tu respuesta 1 de neumática, provisional.)*
- [ ] Altura del haz de `E3 I5` sobre la bandeja. En la escena pasaría por encima de la pieza; en la virtual se bajó a 7,2 mm.
- [ ] Largo de la cinta de salida y posición de su barrera `E4 I4` (105,6 mm en la escena).
- [ ] Vídeo a 60 fps de la bandeja, el brazo y la mesa. ¿Se pasan tras tocar el final de carrera?

## 6. Clasificadora (SLD)
La lista detallada, con las plantillas para apuntar, está en [[Sesión de maqueta - Cerrar la SLD]]. Lo esencial:
- [ ] ⭐ Tensión de color de 10 piezas de cada color (para [[D012 Sensor de color virtual realista]]).
- [ ] ⭐ Distancia de la barrera de entrada a la de los cilindros (`I1` → `I3`; en la escena, 225 mm).
- [ ] Distancia de `I3` a cada cilindro, milímetros por cuenta de `C1` y dónde para la roja.
- [ ] 5 piezas de cada color con FactoryMain, grabando.

## 7. Cámara y semáforo (SSC)
No hay ninguna grabación de la cámara moviéndose, así que aquí casi todo es suposición. Lo ⭐ son unos 10 minutos.

| | Qué mirar | En la virtual, provisional | Cómo |
|---|---|---|---|
| ⭐ | Grados por paso de la **inclinación** | 0,179° (escena); el programa supone 0,1° | móvil con nivel apoyado en la cámara, antes y después de subirla 20° desde el panel. En la virtual sube 36° |
| ⭐ | Grados por paso del **giro** | 0,095° (escena); el programa supone 0,1° | girar 90° desde el panel y medir con un transportador |
| ⭐ | Velocidad de los dos ejes | 170 pasos/s | vídeo al arrancar. Del centro a la referencia son 925 pasos: 5,4 s en la virtual |
| ⭐ | ¿A dónde mira en «almacén», «centro» y «aparcada»? | fotos en [[SSC - Cámara y semáforo]] | foto desde el mismo sitio y captura de la imagen de la cámara en cada posición |
| | Hacia dónde gira y se inclina al buscar la referencia | gira a la izquierda y baja | mirar al arrancar |
| | Luz ambiente | 5300 Ω fijos | consola del TXT, con luz normal y tapando el sensor |
| | ¿Parpadea en verde el semáforo a mitad de un pedido? | sí, 0,2 s, entre la clasificadora y el robot | vídeo del semáforo durante un pedido |
| | LED de conexión | apagado | ¿cuándo se enciende? |

- [ ] En la grabación del apartado 1, **mover la cámara un rato desde el panel**, para tener su traza.

## Al volver
1. Apuntar aquí cada resultado, con la fecha, y guardar trazas, fotos y vídeos en `02-DOCS/attachments/validacion/`.
2. Pasar cada medida a su archivo de parámetros (`ParametrosVGR`, `ParametrosHBW`, `ParametrosMPO`, `ParametrosSLD`, `ParametrosSSC`).
3. Repetir la prueba en la virtual y comparar con la grabación.

Relacionado: [[VGR - Robot de vacío]], [[HBW - Almacén]], [[MPO - Horno y mesa giratoria]], [[SLD - Clasificadora]], [[SSC - Cámara y semáforo]], [[D011 Validación con la planta real]], [[Plan de trabajo]].
