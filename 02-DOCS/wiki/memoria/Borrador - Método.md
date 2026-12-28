---
tags: [memoria, borrador]
---

# Borrador · Método (capítulos 4 y 8)

> ⚠️ **Material de base, no texto final.** Lo ha preparado Claude con las notas de la wiki para que Mario lo revise y **lo escriba con sus palabras**. La normativa del máster sobre el uso de IA sigue sin respuesta: [[Preguntas para el tutor]].
>
> 🔴 = falta medirlo o validarlo. 🔧 = lo decide o lo explica Mario. 📚 = falta la referencia bibliográfica.

Sigue en [[Borrador - Clasificadora (SLD)]], que aplica este método a la primera estación. Índice: [[Estructura de la memoria]].

## 1. Qué se quiere demostrar
Que **el mismo programa de control da el mismo resultado en la planta virtual y en la maqueta** ([[D013 Enfoque del TFM - puesta en marcha virtual]]). Si no coinciden, se corrige la planta virtual con medidas reales. El programa no se toca.

En la industria esto se llama **puesta en marcha virtual**: probar el programa real contra un modelo de la máquina. Aquí el programa corre en un PC y no en su controlador, así que es la variante *software-in-the-loop* ([[Puesta en marcha virtual]]). 📚

## 2. De un gemelo que copia a una planta que responde
El gemelo de partida ([[Gemelo en Unity]]) necesita la maqueta encendida: recibe mensajes y dibuja lo que dicen. En la planta virtual la causa va al derecho ([[Marioneta vs planta]]):

| | Gemelo de partida | Planta virtual |
|---|---|---|
| Quién decide qué pasa | Los mensajes de la maqueta | El modelo, a partir de las órdenes del programa |
| Color de la pieza | Se pinta con el que dice el mensaje | Lo tiene la pieza, y el sensor lo lee |
| Sensores | Enseñan lo que dice el mensaje | Se calculan: la pieza tapa el haz |
| Un fallo del programa | No se ve | Se ve: la pieza acaba donde no debe |

## 3. Se cambia el hardware, no el programa
Había dos caminos ([[D001 Sustituir el hardware, no la lógica]]): reescribir el control dentro de Unity, o dejar el programa de Fischertechnik como está y sustituir solo la librería que habla con los motores y los sensores. Se eligió el segundo, porque lo que se quiere probar es justo ese programa.

```
Programa original (Python)         no se toca
        │  is_dark(), set_speed()…
Librería fischertechnik virtual    misma interfaz que la del controlador
        │  imagen de E/S por MQTT (vio)
Planta virtual (Unity)             ejes, sensores, neumática y piezas
```

Detalle: [[Arquitectura de la planta virtual]], [[Librería fischertechnik virtual]].

## 4. Cómo hablan el programa y la planta
Como en un PLC, viaja la **imagen completa** de entradas y de salidas, no cada señal por su lado ([[Imagen de E-S]], [[D006 Protocolo vio]]).

| Decisión | Valor | Por qué |
|---|---|---|
| Entradas, de Unity a Python | 100 Hz | El programa cuenta pulsos leyendo un interruptor. Si la imagen va lenta, se pierden |
| Salidas, de Python a Unity | Al cambiar y cada 100 ms | Sin ese repaso, «nada cambia» y «el programa se ha caído» se verían igual |
| Datos caducados | Más de 0,5 s | El programa espera, y la planta para motores y cierra válvulas |
| Unidades | Las de la librería real | No hay nada que convertir |

**Medido** (2026-11-06, [[F0 - Prueba de concepto SLD]]): 100,00 Hz durante 60 s, con 14,5 ms de hueco máximo. Al parar Python, la planta pasa a estado seguro 505 ms después de la última orden.

### Un problema que merece contarse: el reloj de Windows
- `sleep` no baja de unos 15,6 ms si no se pide un reloj de 1 ms. Con 40-60 Hz, el programa perdió 4 de 30 pulsos. A unos 100 Hz no perdió ninguno.
- Más tarde, una pieza azul de diez se pasó 36,3 mm. Hubo parones mientras el programa contaba, casi todos múltiplos de 15,6 ms. La explicación más probable es que Windows ignorara la petición del reloj; **se deduce de los parones, no está medido directamente**.
- Se arregló en la librería virtual, no en el programa. Después, 12 azules de 12 bien. Detalle: [[2026-12-28]].

## 5. Cómo se modela cada componente
No se simula la física con detalle: basta con que las señales sean las de la maqueta. Cada tipo de componente es un modelo con parámetros, que se reutiliza de una estación a otra: motor con cinta, barrera de luz, cilindro, sensor de color, contador de pulsos y motor con encoder.

Cada parámetro guarda **valor, unidad, origen y si es provisional**. Así se sabe en todo momento qué está medido y qué es una suposición.

🔧 *Aquí va la aportación mecánica de Mario: por qué cada modelo es suficiente y qué deja fuera.*

## 6. Cómo se ajusta: identificar los parámetros con datos
Se graba la maqueta, se mide cuánto tarda cada tramo y se calcula el parámetro que hace coincidir la planta virtual. Lo que no se ha usado para calcular sirve de comprobación.

🔴 El método por componentes ([[D014 Método de calibración y validación por componentes]]) es todavía una **propuesta**: falta que Mario lo apruebe. Con la cinta de la clasificadora ya se hizo así.

## 7. Cómo se valida
Criterios de [[D011 Validación con la planta real]], fijados **antes** de comparar:

| Qué | Cómo se mide | Se acepta si |
|---|---|---|
| Clasificación | Piezas en la rampa que corresponde a la decisión del programa | Igual en las dos |
| Secuencia | Ciclos con los pasos en su orden | 100 % |
| Tiempos | Error de la media de cada tramo, color por color | ≤ 10 %, o ≤ 0,4 s en tramos cortos |

- **Por qué 0,4 s:** la maqueta publica cada 0,2 s como mucho, así que un tramo corto no se puede medir al 10 %. Son dos periodos de muestreo.
- **El reloj** de los datos reales es el del controlador. Así el retraso de la wifi (109,5 ms de media, ida y vuelta) no entra en los tiempos.
- **Lo que se le pide a la virtual no es que acierte siempre**, sino que haga lo mismo que la real. Si la real se equivoca con una pieza, la virtual también debería.

### Límites que hay que reconocer
- 🔴 **Los mismos datos no valen para ajustar y para validar.** La cinta de la clasificadora se ajustó y se comparó con las grabaciones del 2026-11-17. El robot, el almacén, el horno y el chip se ajustaron con las de julio. Hace falta una sesión nueva: [[Pruebas en la planta real]].
- 🔴 **Solo se compara la media.** La maqueta varía más de una pieza a otra que la planta virtual, y todavía no hay criterio para esa variación.
- 🔴 **Pocas repeticiones:** entre 5 y 9 piezas por rampa en la clasificadora y una por color en la fábrica entera.

## Qué falta para cerrar el capítulo
- [ ] 🔧 Mario: repasarlo y escribirlo con sus palabras
- [ ] 🔧 Decidir D014 (método por componentes)
- [ ] 📚 Referencias: gemelo digital (la clasificación de Kritzinger et al., 2018, está en [[Gemelo digital]]; comprobar la cita), puesta en marcha virtual y herramientas parecidas (FACTORY I/O)
- [ ] 🔴 Datos nuevos de la maqueta para validar con algo que no se haya usado al ajustar
- [ ] Respuesta del tutor sobre el uso de IA
