---
tags: [contexto, claude]
---

# Contexto para Claude

> Nota pensada para que Claude (o cualquier asistente) recupere el contexto al empezar una sesión. **Mantenerla al día al final de cada sesión.**

## Quién y qué
- **Mario** es ingeniero mecánico (sector naval y fabricación mecánica) y programa mucho en su trabajo. Este es **su** TFM.
- El TFM parte del gemelo digital en Unity de la Learning Factory 4.0 de Fischertechnik (repositorio de Adrián Romero Lustres, UDC) y hace su **puesta en marcha virtual**: el mismo código Python da el mismo resultado en la planta virtual y en la maqueta real, en todas las estaciones ([[D013 Enfoque del TFM - puesta en marcha virtual]]). Lo del alumno es extra. Ver [[Objetivo y alcance]].
- Repositorio en el PC de Mario: `C:\Users\Mario\Desktop\TFM-UNITY\Github\TFM` (Unity 6000.3.6f1, URP).
- Esta bóveda: `02-DOCS/wiki` dentro del repositorio (rama `planta-virtual`). Original tal como llegó: `02-DOCS/raw/boveda-obsidian/`. Ver [[D005 Gestión del repositorio]], punto 9.

## Reglas de trabajo (ver [[D003 Forma de trabajo con Claude]])
1. **Mario decide y escribe el código central. Claude explica, propone y revisa.** Claude escribe solo el código repetitivo, y siempre explicándolo.
2. **🔧 La mecánica y el movimiento los diseña Mario**: cinemática, velocidades, carreras, conversión de pasos a mm, modelado de piezas. Claude plantea preguntas y opciones, pero **no da la solución mecánica** salvo que Mario la pida.
3. Cada cambio sigue el formato **qué y por qué → dónde exactamente (archivo, función, línea) → cómo comprobarlo**.
4. Pasos pequeños y verificables, con un commit por paso.
5. Claude **no toca el repositorio** sin que Mario se lo pida. **El push lo hace siempre Mario.**
6. Preguntas de comprensión ❓ de vez en cuando, como preparación para la defensa.
7. **Mario es nuevo en Git** ([[Git para principiantes]], [[Rutina Git]]): **un comando cada vez**, decir qué salida se espera y pedirle que pegue lo que le sale. Nunca proponer comandos destructivos (`push --force`, `reset --hard`, `clean`) sin explicar el riesgo.
8. **No pisar a Adrián:** seguir [[D005 Gestión del repositorio]] (solo push a `origin`, rama `planta-virtual`, carpetas y escena propias).
9. Al final de cada sesión: nota en `diario/`, actualizar esta nota y el [[Plan de trabajo]], y crear o enlazar las notas nuevas.

## Estado actual (2026-12-29)
- **En una frase:** las seis estaciones funcionan en la virtual con los programas originales y valores provisionales. **Lo que bloquea es la maqueta:** hay que reservarla para medir y validar.
- **Adrián no tiene datos (2026-12-29):** su InfluxDB los borraba sola. Vía cerrada. Los datos nuevos solo salen de grabar la maqueta, con **tandas distintas para ajustar y para validar** ([[Pruebas en la planta real]], apartado 1).
- **Wiki repasada (2026-12-29):** para enterarse rápido, [[La planta virtual en imágenes]] y [[Siglas y palabras]]. Toda estación nueva o cambiada lleva captura. En Obsidian se abre `02-DOCS`, no `02-DOCS/wiki` (si no, no salen las imágenes).
- **Motor con encoder (2026-12-28):** hecho en la librería virtual (D006.10 en [[D006 Protocolo vio]], pendiente de que Mario lo repase). Detalle: [[2026-12-28]].
- **VGR y fábrica entera en Unity (2026-12-28):** `VGR.py` y `DPS.py` originales mueven el robot; con `run_virtual.py --estacion fabrica` una pieza va de la entrada al almacén y, al pedirla, al horno, la clasificadora y la salida (teclas 7/8/9 meter, con Mayús pedir, R retirar). Provisional en `ParametrosVGR.asset`; porqués en [[VGR - Robot de vacío]]. Lo hizo Claude; Mario lo repasará. ⚠️ No congelar Unity (`unity command script …`) en los primeros 10 s: el programa original se para a los 7 s sin referencia.
- **SSC en Unity (2026-12-28):** cámara y semáforo con los programas originales (`run_virtual.py --estacion ssc`, y también en `fabrica`; flechas mover, Inicio centro, Fin aparcar, C ver lo que ve). **Ya están las seis estaciones en la virtual.** Provisional en `ParametrosSSC.asset`; no hay grabaciones de la cámara moviéndose. Porqués en [[SSC - Cámara y semáforo]] y D006.12.
- **Lista para la maqueta:** [[Pruebas en la planta real]]. Mario irá un día con ella: **apuntar ahí todo lo nuevo que haya que comprobar en la planta real.** La grabación de toda la fábrica está preparada (`virtual/validacion/grabar_fabrica.py`, ensayada solo en el PC) y la comparación también (`comparar_fabrica.py`).
- **Prueba larga de la fábrica (2026-12-28):** 24 de 24 piezas en dos series de unos 34 min. Menú **Planta virtual → Prueba larga** (`Editor/PruebaLarga.cs`, sin congelar Unity mientras corre). `VGR.py` atiende antes las entradas que los pedidos.
- **Memoria (2026-12-28):** [[Borrador - Método]] y [[Borrador - Clasificadora (SLD)]] son material de base; el texto final lo escribe Mario.
- **Real frente a virtual, ensayo con julio (2026-12-28):** pedir una pieza, 91,3 s y 87,5 s, con el lector del chip fallando el primer intento como en la maqueta (`nfc_virtual.py`, provisional). ⚠️ No es validación, y las grabaciones de julio no sirven para validar lo ajustado con ellas (la lista está en la nota): [[Comparación de la fábrica - ensayo con julio]]. La virtual publica `dt/*` con `Digital_Twin.py` original solo para poder comparar.
- **HBW en Unity (2026-12-28):** `HBW.py` original guarda y saca piezas (`run_virtual.py --estacion hbw`; teclas 7/8/9 guardar blanca/roja/azul, con Mayús sacar). Lo hizo Claude; Mario lo repasará. **Medidas provisionales** de la escena de Adrián, en `ParametrosHBW.asset`: Mario no sabe los mm por paso y no aparecen en los manuales consultados; se miden en la maqueta ([[HBW - Almacén]]). Con `--estacion hbw` el VGR está fingido (`virtual/vgr_fingido.py`).
- **MPO, M3 hecho (2026-12-22):** `MPO.py` y `SLD.py` originales mueven la cadena MPO → SLD en `PlantaVirtual.unity` (`run_virtual.py --estacion mpo+sld`, teclas 4/5/6). Lo hizo Claude a petición de Mario, que lo repasará después. Porqués y cómo probarlo: [[2026-12-22]]. Todo `ParametrosMPO.asset` es provisional hasta la maqueta (M7).
  - ✅ (2026-12-28) Azul que se pasaba de su cilindro: Windows ignoraba a ratos el reloj de 1 ms y `SLD.py` perdía cuentas de `C1`. Arreglado en `vio.py` (`_ceder()`). Serie larga con el arreglo: 12 de 12 bien. Si vuelve, buscar «sin procesar imágenes» en la consola.
- **Enfoque (2026-11-18, [[D013 Enfoque del TFM - puesta en marcha virtual]]):** objetivo principal = puesta en marcha virtual. Mismo código → mismo resultado; si no coincide, se corrige la planta virtual con medidas reales, no el código. Cada estación: modelar → validar con la maqueta → corregir. **Lo del alumno (F5, dashboard, retos), la inyección de fallos (F4) y el empaquetado (F6) son extras:** no se invierte más en ellos hasta cerrar el núcleo ([[Extras - ideas]]).
- **Calendario:** en [[Plan de trabajo]] (única fuente). La virtual va adelantada; la maqueta, atrasada. La memoria se escribe al cerrar cada estación.
- **En curso: cerrar la SLD** (antes «F7, validación frente a la planta real», tras la reunión con el tutor del 2026-11-17: [[Reunión tutor 2026-11-17 - Acta]]). Método y criterios: [[D011 Validación con la planta real]]. Diario: [[2026-12-14]]. Plan paso a paso de V3 y V5: [TFM · Plan para cerrar la SLD](https://claude.ai/artifact/51sFQeNddjTkMjq1rTT84n).
  - Código en `virtual/validacion/` (grabador, conversor a eventos, comparador, ping) y `virtual/tests/test_validacion.py` (13 OK). Guía: `virtual/validacion/README.md`.
  - ✅ Captura real con FactoryMain: 21 piezas (`virtual/validacion/trazas/`). Blancas 5/5, azules 5/5, rojas 7/11. Secuencia OK 21/21.
  - ✅ Prueba del alumno (`soluciones/nivel4.py`) en la maqueta: rojas 0/3 con 1400 y 3/3 con 1460; 9/9 con 1460. Causa: `set_calib_data_SLD()` fija 1460. Propuesta: [[D012 Sensor de color virtual realista]] (decide Mario).
  - ✅ (2026-12-14) V3.0 batería `virtual/tests` con Unity fuera de Play: 33/33 OK. V3.1 la virtual carga la calibración de fábrica como FactoryMain, umbral **1460** (`fc414a9`, 35/35 OK).
  - ✅ (2026-12-14) V3: 15/15 en la virtual (`315df24`). V5 «antes»: [[Validación SLD - antes]]: transporte y secuencia iguales, **tiempos NO CUMPLE (virtual ≈ 2 veces más rápida, apunta a `vMax`)**, rojas sin juzgar hasta tener tensiones. Piezas metidas por comando: `unity command script eval` → `SLD_Planta.ColocarPieza(...)` y `QuitarTodas()` (Mario no quiere que se controle su pantalla).
  - ✅ (2026-12-14) V6, cinta: `vMax` 100 → **46,6 mm/s**, identificada de las trazas (`80c1d43`). [[Validación SLD - después]]: **los 12 tramos de tiempo cumplen** (error de la media −6 % a +0,2 %). El NO CUMPLE que queda es solo la azul partida de la grabación real (95 % de secuencia), no un fallo de planta.
  - ⏳ Para cerrar la SLD: D012 B (tensiones reales y sensor realista), medir I1→I3 con regla 🔧 (la identificación supone 225 mm de la escena), dispersión de la virtual mucho menor que la real (D014). Además: sesión de maqueta (tensiones, medidas, vídeo), modo «alumno» en `a_eventos.py`, traza del programa del alumno (no conectó al broker). Incidencia sin aclarar: una pieza metida a mano reaccionó 2,4 s tarde (diario 2026-12-14).
  - Preparado (2026-12-14): [[Sesión de maqueta - Cerrar la SLD]] (lista de medidas, tensiones, trazas y vídeo), [[Informe SLD - después de calibrar]] (esbozo para después de V6) y [[Siguiente estación - propuesta]] (aceptada: MPO antes que HBW).
  - Fuera del repo (llevan la IP del PC): `TFM-UNITY\planta_real\` (guía de conexión, `mosquitto_1884.conf`, `.ft` del TXT, vídeos).
- **F5 (extra adelantado, parado desde el 2026-11-18), lanzador «Cargar programa» desde Unity.** Encargo: [[Encargo - Lanzador desde Unity]]. Último diario: [[2026-11-11]].
  - P1 ✅ [[D008 Lanzador desde Unity]] (`f14c4e8`). P2 ✅ `LanzadorPrograma.cs` y test automático (`752617f`, `d1ccf58`, `4bd36c4`, `027b87a`). P3 ✅ Parar y código de salida (`27defdc`).
  - P4a ✅ esqueleto del dashboard (`4ced235`) y ajustes tras la revisión de Mario (`651ce47`): soluciones y plantilla ocultas al alumno, SLD entera en el hueco central (vista 55°/90°), paneles negros con alfa 0,85, salida en 4 líneas con «Ver detalle». Diseño en [[D009 Dashboard del alumno]].
  - P4b ✅ panel «Sensores y salidas» y etiquetas `I1`…`C1` sobre la planta (cian = activa); escala mínima 12/14 para que el texto no baje de 12 px a 1366×768.
  - P4c ✅ «Resultado» (% de acierto, bien/mal/en cinta), «Ciclo por pieza» (media y las 4 últimas) y «Retos» (niveles 1–4; pinchar uno lo elige). Cada pieza cuenta una vez, al pasar a `EnRampa`; nunca por el estado de I6–I8.
  - P4d ✅ píldoras Blanca, Roja, Azul y Quitar encima de la planta (lo mismo que las teclas 1, 2, 3 y 0). Botón neutro; el color solo en el punto (D009). Si la entrada está ocupada, aviso en «Salida».
  - P5 ✅ errores en rojo en «Salida»: el bloque de `mostrar_error` (archivo y línea, también de un hilo), la salida se amplía sola y el estado pasa a «Error». Si el programa no llega a arrancar (Python o programa no encontrado), aviso en rojo y código −2 (evento `LanzadorPrograma.NoArranca`).
  - 🏁 Hito para el tutor: «Cargar programa» se puede enseñar. Guion de la reunión al día (demo con el dashboard; PowerShell como plan B).
  - **P6 aplazado** (2026-11-11) hasta después de la reunión con el tutor: meter binarios de terceros en el repo y su licencia (EPL-2.0/EDL) se deciden allí. Para la demo basta el Mosquitto del PC (servicio en 1883).
  - 23 tests de PlayMode en verde (2026-12-28) (`Assets/Scripts/PlantaVirtual/Tests/`: `LanzadorProgramaTest.cs` y `PlantaHBWTest.cs`; necesitan Mosquitto en marcha). Tiempos a rampa 2,7 / 4,3 / 5,3 s; estado seguro a 0,50 s tras Parar.
- **F0 en pausa** desde que el tutor priorizó «cargar código». F0.1, F0.3, F0.4 (hito 1), F0.5 y F0.7 ✅. F0.6 🟡: `SLD.py` clasifica las tres piezas; faltan las medidas reales 🔧. F0.2, F0.8 (versión corta) y F0.9 ⏳.
- **F5:** F5.1 ✅ y F5.2 ✅ (2026-11-07). F5.3 ⏳ (prueba de ROBO Pro Coding 🔧). F5.4 🚧 lanzador desde Unity.
- **Lo último medido (2026-11-11):** en el test de P2 la roja paró a −8,8 mm. Entra en la tolerancia provisional de 10 mm (con 8 mm habría fallado). La tolerancia definitiva sale de la medida en la maqueta 🔧.
- **Pendientes 🔧 de Mario:** tolerancia de captura de la roja. Medir en la maqueta `v_max`, los mm por cuenta de `C1`, las distancias de `I3` a cada cilindro y la inercia del motor al parar. Prueba de ROBO Pro Coding (F5.3).
- **Otros pendientes:** display falso que solo imprima los cambios. Preguntar al tutor si los alumnos programarán en Python o en PLC ([[Preguntas para el tutor]]).
- **Entorno (sigue vigente):** Python del PC `py -3.12` con paho-mqtt 2.2.0; Mosquitto como servicio de Windows en 1883 (planta virtual) y, solo con la maqueta, un segundo broker en 1884 arrancado a mano como Administrador (planta real, [[D011 Validación con la planta real]]). ROBO Pro Coding 6.5.4 instalado (Microsoft Store). `sys.setswitchinterval(0.001)` en el lanzador (`cf1a692`) baja el p95 de recepción de 105 a 5 ms (era el GIL). Sensor rojo `I7` movido +15 mm en X, solo en `PlantaVirtual.unity`.
- **Unity:** Unity CLI con `com.unity.pipeline`. Burst desactivado en el editor (Smart App Control). `MQTT_InterfaceClient` desactivado en `PlantaVirtual.unity` (host `CHANGE_ME`). Unity ensucia el árbol de trabajo (Layout Groups, saltos de línea, `Unity.slnx`): ver [[Rutina Git]], «Ruido de Unity». Capturas en `02-DOCS/attachments/<fase>/`.
- **Repositorio:** `origin` = fork de Mario (`mariofernandezUDC/TFM`), `upstream` = Adrián (`AdrianRomeroUDC/TFM`, sin permiso de push). Rama de trabajo: `planta-virtual`. El 2026-12-29 Mario subió todo lo del 28; qué falta por subir se ve con `git status`. Pendiente: de quién es `adaptacion-vr`.
- **Harness del asistente:** rsc 4.2.8 (se actualiza solo al abrir sesión; el 2026-12-14 dejó `.claude/*`, `.gitignore` y `.rsc.json` cambiados sin commitear). Codex es el segundo asistente desde el 2026-11-06. `main` bloqueada: el asistente trabaja en `planta-virtual` y no hace push. Sin worktrees ([[D005 Gestión del repositorio]]). Configuración en `harness/`.
- **Decisiones tomadas:** [[D001 Sustituir el hardware, no la lógica]], [[D002 Modo operador y modo programador]], [[D003 Forma de trabajo con Claude]], [[D004 Paquete autónomo para el alumno]], [[D005 Gestión del repositorio]], [[D006 Protocolo vio]] (TXT 5; con D006.9, TXT 3 y 4; con D006.10, TXT 1; con D006.11, TXT 2 y lector NFC; D006.5 latido de 0,5 s), [[D007 Quién mueve la escena]], [[D008 Lanzador desde Unity]] (2026-11-11: proceso aparte, desplegable, Parar = matar el proceso), [[D009 Dashboard del alumno]] (2026-11-11: planta en el centro, UI Toolkit, acentos lima/cian/ámbar, soluciones ocultas), [[D010 Flujo del alumno]], [[D011 Validación con la planta real]] (2026-11-17: dos brokers, `ts` del TXT, criterios), [[D012 Sensor de color virtual realista]] (umbral 1460 aplicado en la virtual el 2026-12-14; el sensor realista sigue en propuesta), [[D013 Enfoque del TFM - puesta en marcha virtual]] (2026-11-18: puesta en marcha virtual; lo del alumno es extra), [[D014 Método de calibración y validación por componentes]] (propuesta).
- **Abierto:**
  - [[Preguntas para el tutor]].
  - Pendientes de D006: medidas 🔧 de la cinta y de `C1`, tiempo T en las grabaciones, unidad de `get_voltage()`, autoría de `SLD.py` (licencia).
  - Pendientes de D008: P6 (broker portable en 18830; aplazado hasta después de la reunión con el tutor), parada limpia con `vio/sim/parar`, ruta de Python y raíz del repo en la build (F6).
- **Formato del protocolo:** [[Protocolo vio]]. Valores iguales a los de la API real, sin conversión.

## Al empezar una sesión, leer
[[index]] → esta nota → el último diario → [[Plan de trabajo]] → la nota de la fase en curso.
