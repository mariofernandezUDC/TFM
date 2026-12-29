---
tags: [proyecto, validación, maqueta]
---

# Pruebas en la planta real

> **Lista única para el día de la maqueta**, pedida por Mario el 2026-12-28. Se va ampliando con cada estación. Lo que se hace en la virtual sin medida real está marcado como provisional; aquí está cómo salir de dudas.
> Cada fila dice para qué sirve. **Primero lo ⭐**: si solo hay una mañana, con eso basta para avanzar en todas las estaciones.
>
> ⚠️ **Es la única forma de conseguir datos (2026-12-29).** Adrián ya no los tiene: su base los borraba sola. Lo que no se grabe ese día no existirá.

## Antes de ir
- [ ] ⭐ Reservar la maqueta, mejor el día entero. Si solo dan una mañana, pedir ya una segunda.
- [ ] Llevar un USB, para la copia de las grabaciones.
- [ ] Llevar: regla o calibre, móvil que grabe a 60 fps, cinta de carrocero, las piezas numeradas por debajo (al menos 3 de cada color para la fábrica; 10 para el sensor de color de la clasificadora) y esta lista impresa.
- [ ] Repasar `virtual/validacion/README.md`, pasos V0 y V2 (dos brokers: **no parar el 1883**).
- [x] Preparar la grabación de toda la fábrica: `virtual/validacion/grabar_fabrica.py` (2026-12-28). Cómo se usa, en el apartado 1.
- [ ] La víspera, ensayar en casa el paso 3 del apartado 1. Sin el broker 1884 abierto dirá «No se puede conectar»: con eso basta para saber que arranca.
- [ ] Quitar la suspensión automática del PC. Si se duerme, la grabación se corta.

## 1. Fábrica completa ⭐
Un solo rato de grabación sirve para todas las estaciones.

### Cómo grabar
El grabador **solo escucha**: no manda nada a la planta (salvo que se le pida encender la cámara, apartado 8). Los comandos se escriben en PowerShell, en la carpeta `Github/TFM`.

1. **Conecta la maqueta** como la otra vez: pasos 1 a 3 de V0 en `virtual/validacion/README.md` (broker 1884, IP del PC y FactoryMain).
2. **Comprueba** que en la ventana del broker sale `New client connected from 10.x.x.x`. Ese es el TXT.
3. **Empieza a grabar**, antes de meter la primera pieza:
   ```powershell
   py -3.12 virtual/validacion/grabar_fabrica.py --nombre ajustar_entradas
   ```
   Tiene que salir `Conectado a localhost:1884`.
4. **Mira la línea que sale cada 5 segundos.** Es la cuenta de datos de cada estación, por ejemplo `VGR 152  DPS 4  HBW 121…`. Con el robot en marcha, su número tiene que subir. Si pone `!! 20 s sin recibir nada` y la fábrica está quieta, es normal; si se está moviendo, repasa el paso 2.
5. **Apunta lo que haces:** escribe en esa misma ventana `entra blanca 1` y pulsa Intro. Queda guardado con la hora, y luego sabremos qué pieza es cada una.
6. **Para con Ctrl+C.** Sale un resumen con `OK` o `FALTA` en cada estación. Míralo antes de seguir: si falta algo que sí se ha movido, repite allí mismo.

**Entre pieza y pieza, espera al semáforo en verde.** Si se mezclan dos, el comparador no puede separar sus tiempos.

### Dos tandas: ajustar y validar
Con unas grabaciones se **ajusta** la virtual y con otras se **comprueba**. Si fueran las mismas, acertaría seguro y no demostraría nada. Por eso llevan nombres distintos.

Haz las grabaciones en este orden, cambiando el nombre en el paso 3. Una vuelta son 3 piezas de cada color: el almacén tiene 9 huecos. **Empieza con el almacén vacío.**

| | Nombre | Qué haces | Qué puede salir en FALTA |
|---|---|---|---|
| ⭐ | `ajustar_entradas` | guardar 3 piezas de cada color | horno, clasificadora, salida y cámara |
| ⭐ | `ajustar_pedidos` | pedir esas 9, hasta la salida | entrada y cámara |
| ⭐ | `validar_entradas` | otra vuelta: guardar 3 de cada color | como arriba |
| ⭐ | `validar_pedidos` | pedir esas 9 | como arriba |
| ⭐ | `validar_entradas` y `validar_pedidos`, otra vez | una vuelta más, para tener 6 de cada color. El criterio pide 5 ([[D011 Validación con la planta real]]) | como arriba |
| | `camara` | mover la cámara desde el panel | todo menos la cámara |

- **Tiempo:** en la virtual, guardar y pedir una pieza son unos 3 minutos; una vuelta, algo menos de media hora. En la maqueta, cuenta con 40 minutos por vuelta y 2 horas las tres (estimación).
- **Repetir un nombre no borra nada:** cada archivo lleva la fecha y la hora.
- **Cambia el orden de los colores** entre vueltas.
- **Si falta tiempo,** recorta en `ajustar` (1 de cada color) antes que en `validar`.
- **No toques la maqueta entre las dos tandas** (ni calibración ni velocidades): tienen que ser de la misma máquina.
- **Antes de irte, copia la carpeta `virtual/validacion/trazas/` al USB** y comprueba que los archivos se abren con `--revisar`.

Los archivos quedan en `virtual/validacion/trazas/`, con el nombre `fabrica_…`. Para volver a ver el resumen de uno: `--revisar` y la ruta del archivo. Las fotos de la cámara solo se guardan con `--fotos` (apartado 8).

### Qué grabar

- [ ] ⭐ Con FactoryMain, **las entradas** de las dos tandas. *Para qué: las grabaciones que tenemos son de sacar piezas; de guardar no hay ninguna.*
- [ ] ⭐ **Los pedidos** de las dos tandas. *Para qué: solo hay uno de cada color, de julio, y ya se usó para ajustar.*
- [ ] Mirar cuánto se para el robot sobre el lector del chip, al guardar y al pedir, y si en la consola de FactoryMain sale `res:  False` y luego `res:  True`. *Para qué: en julio fallaba siempre el primer intento de grabar el chip y el robot se paraba entre 4 y 8 segundos. La virtual lo imita, pero al guardar es una suposición.*
- [ ] Con un pedido hecho, meter una pieza por la entrada antes de que el robot arranque: ¿guarda primero la pieza? *Para qué: en la virtual, sí, porque `VGR.py` mira antes la entrada.*
- [ ] ⭐ Vídeo de un ciclo entero, con el robot a la vista.
- [ ] ⭐ Copiar del TXT el archivo de calibración que usa la maqueta (`FactoryCalib…json`). *Para qué: en la virtual van las posiciones de fábrica. Si la maqueta está recalibrada, cambian las posiciones del robot, los huecos del almacén y los umbrales de color.*

## 2. Robot (VGR), entrada y salida
| | Qué mirar | En la virtual, provisional | Cómo |
|---|---|---|---|
| ⭐ | Milímetros por paso del **brazo** y de la **subida** | 0,129 y 0,128 mm (escena de Adrián) | mover un eje una cantidad conocida de pasos y medir con la regla |
| ⭐ | Grados por paso del **giro** | 0,196° (escena) | de la entrada al almacén son 1390 pasos: en la escena, 272° |
| ⭐ | ¿Dónde cae la pieza en la **salida**? | la ventosa la suelta a 9-13 mm de los topes redondos y la pieza se coloca sola contra ellos | foto desde arriba al soltarla. Es donde peor cuadra la escena |
| ⭐ | Tensión del sensor de color para cada pieza | 675 / 1225 / 1650 mV (centro de cada rango) | consola del TXT. La roja es la delicada: su rango solo tiene 150 mV |
| | Tensión sin pieza delante | 2500 mV (suposición) | consola del TXT |
| | Lectura y escritura del chip | imita a julio: 1,1 s en detectarlo y un primer intento que falla (3,6 s más la espera) | cronometrar en el vídeo, al guardar y al sacar |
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

- [ ] Grabación `camara` del apartado 1: **mover la cámara un rato desde el panel**, para tener su traza.

## 8. Ver los fallos con la cámara
Para que Claude vea qué ha fallado sin que se lo cuentes. **Es una ayuda: si da problemas, se deja y se sigue con lo ⭐.** Qué es y qué se ve: [[La cámara que sigue la pieza]].

⚠️ Hasta que se junte con `planta-virtual`, esto solo está en la rama `camara`. Para usarlo ese día: `git switch camara`. Los avisos de pieza perdida también son de esa rama.

**Antes de las tandas** (unos 25 minutos)
- [ ] ⭐ **¿El wifi de la planta tiene internet?** Con el PC conectado, abre cualquier página. Claude lo necesita para mirar las fotos allí mismo. Si no hay, las fotos quedan guardadas y se miran después.
- [ ] **Apunta la cámara al robot:**
  ```powershell
  py -3.12 virtual/validacion/seguir_pieza.py --ir robot
  ```
  Tarda unos segundos y dice dónde ha quedado. Mira en el panel si se ven la entrada y el camino del almacén al horno. Si no, muévela con los botones y apunta lo que diga `seguir_pieza.py --donde`.
- [ ] **¿Encender la cámara cambia los tiempos?** Pide dos piezas del mismo color sin fotos (`--nombre camara_no`) y otras dos con fotos:
  ```powershell
  py -3.12 virtual/validacion/grabar_fabrica.py --nombre camara_si --fotos
  ```
  Compara las dos grabaciones con `comparar_fabrica.py` (`--real` la de `camara_no` y `--virtual` la de `camara_si`). **Si todo cumple, usa `--fotos` en todas las tandas.** Si no, úsalo solo en las de `ajustar`; en las de `validar` seguirás teniendo el aviso, sin fotos.

**Cuando salga un aviso `!! FALLO`**
1. No toques la planta hasta leerlo. Dice la estación y dónde está la hoja de fotos.
2. Dile a Claude «mira el último fallo». Están en `virtual/validacion/trazas/`, en la carpeta que acaba en `_fallos`.
3. Si el aviso es falso, escribe en el grabador `falso aviso`. Sirve para afinar el margen.

El grabador tiene que estar en marcha **antes** de meter la pieza. Si empieza a medias, el primer aviso puede ser falso.

**Al final, si sobra tiempo**
- [ ] **La cámara sigue la pieza:** en otra ventana, `py -3.12 virtual/validacion/seguir_pieza.py`, y pide una pieza. Nunca en las tandas de `validar`. En cada estación mira si se ve; si no, muévela con los botones y apunta lo que diga `--donde`.
- [ ] **Fotos para el aprendizaje automático:** deja `--fotos` puesto en esa grabación y mete piezas de los tres colores. Si alguna se cae sola, mejor: es justo lo que falta.
- [ ] Copia al USB también las carpetas `_fotos` y `_fallos`. **No van a git**, porque puede salir gente. Avisa a quien esté en la sala.

**Móvil Android viejo (opcional),** para ver toda la maqueta. En casa, media hora como mucho; si no sale, se descarta:
1. Instala en el móvil *IP Webcam* desde Google Play, conéctalo al mismo wifi que el PC y pulsa «Iniciar servidor». En la pantalla sale una dirección, por ejemplo `http://192.168.1.40:8080`.
2. Abre en el navegador del PC esa dirección acabada en `/shot.jpg`. Tiene que salir una foto.
3. Pruébalo con el grabador. Tiene que decir `Móvil conectado: llegan fotos`:
   ```powershell
   py -3.12 virtual/validacion/grabar_fabrica.py --virtual --nombre prueba_movil --segundos 30 --movil http://192.168.1.40:8080/shot.jpg
   ```
4. En la planta, repite el paso 2. **El wifi de un edificio a veces no deja que dos aparatos se vean entre ellos:** si no sale la foto, se deja.

El móvil no toca la planta, así que se puede usar también al validar.

## 9. Choques y lo que en la virtual es ideal
Por qué se pregunta cada cosa: [[Hitbox e interferencias]]. Casi todo se ve en el vídeo del ciclo entero; no hace falta tiempo aparte.

| | Qué mirar | En la virtual | Cómo |
|---|---|---|---|
| ⭐ | ¿La pieza **roza un poste** al salir del almacén con el robot? | lo roza: le faltan unos 4 mm de altura | vídeo de cerca al pedir una pieza |
| ⭐ | **Recorrido de la bandeja** del horno | 52,4 mm; entra 15 mm en un bloque fijo. Hasta tocarlo serían 37,5 | regla, de fuera a dentro |
| ⭐ | ¿La **caja** se para contra la placa del final de la cinta? | sí, y la cinta patina medio segundo | mirar al guardar una pieza |
| | ¿Dónde queda la pieza en la entrada y al final de las rampas? | contra los topes | foto desde arriba |
| | ¿La ventosa **toca** la pieza en las rampas? | no: quedan 8 mm y aun así la coge | vídeo de cerca |
| | ¿Se cae, se tuerce o se atasca alguna pieza? ¿Cuántas de cuántas? | nunca | apuntarlo en el grabador |
| | Al soltarla, ¿se coloca sola o se queda donde cae? | se coloca sola | foto en la salida, la bandeja y la caja |

## Al volver
1. El mismo día, dejar las grabaciones en dos sitios (PC y USB) y hacer un commit con ellas. Apuntar aquí cada resultado, con la fecha, y guardar fotos en `02-DOCS/attachments/validacion/`. Los vídeos, fuera del repositorio, en `planta_real/videos/`.
2. Pasar cada medida a su archivo de parámetros (`ParametrosVGR`, `ParametrosHBW`, `ParametrosMPO`, `ParametrosSLD`, `ParametrosSSC`).
3. Comparar la real con la virtual. Está todo preparado y ensayado ([[Comparación de la fábrica - ensayo con julio]]):
   1. **Primero ajustar**, solo con la tanda `ajustar`. Los pedidos:
      ```powershell
      py -3.12 virtual/validacion/comparar_fabrica.py --real "virtual/validacion/trazas/fabrica_ajustar_pedidos_*.jsonl" --virtual "virtual/validacion/trazas/fabrica_virtual_*.jsonl"
      ```
   2. Las entradas: el mismo comando, con `fabrica_ajustar_entradas_*`.
   3. Sale una tabla con los segundos de cada tramo en las dos y un ✅ o un ❌. Abajo, «Ciclos encontrados» tiene que decir una línea por cada pieza que metiste o pediste.
   4. Si cambia algo en la virtual, hay que volver a grabarla: Play en Unity, `run_virtual.py --estacion fabrica` y, en otra ventana, `py -3.12 virtual/validacion/grabar_fabrica.py --virtual --nombre completa`. Ctrl+C al acabar. Aparta antes la grabación virtual vieja, para que no se mezclen.
   5. **Después validar:** con la virtual ya ajustada y sin tocarla más, los mismos comandos con `fabrica_validar_pedidos_*` y `fabrica_validar_entradas_*`. **Ese es el resultado que vale para la memoria.** Si no cumple y hay que cambiar algo, esa tanda pasa a ser de ajuste y hace falta otra para validar.

Relacionado: [[VGR - Robot de vacío]], [[HBW - Almacén]], [[MPO - Horno y mesa giratoria]], [[SLD - Clasificadora]], [[SSC - Cámara y semáforo]], [[D011 Validación con la planta real]], [[Plan de trabajo]].
