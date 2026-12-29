# Log

## [2026-12-29] revisión | hitbox e interferencias de la virtual
- Nueva: [Hitbox e interferencias](proyecto/Hitbox%20e%20interferencias.md) y dos capturas en `attachments/fabrica`.
- Actualizadas: Pruebas en la planta real (apartado 9), las notas de VGR, DPS, HBW, SLD y MPO, 00 Contexto, Plan de trabajo, index, diario 2026-12-29.

## [2026-12-29] repaso | wiki entera: capturas en todas las estaciones, siglas y notas atrasadas
- Nuevas: [La planta virtual en imágenes](proyecto/La%20planta%20virtual%20en%20imágenes.md), [Siglas y palabras](conceptos/Siglas%20y%20palabras.md), diario 2026-12-29 y tres capturas (`attachments/fabrica`, `F0` y `DPS`).
- Adrián no tiene datos: Riesgos, Plan de trabajo, Pruebas en la planta real (tandas de ajustar y de validar), Comparación de julio, Modo simulación actual.
- Puestas al día: index, 00 Contexto, Arquitectura, Guía - Índice, F5, las notas de estación, `software/`, Preguntas para el tutor y Siguiente estación.

## [2026-12-28] prueba | fábrica completa: 24 piezas seguidas; borradores de la memoria
- Nuevos: Borrador - Método, Borrador - Clasificadora (SLD) y capturas en `attachments/fabrica`.
- Actualizadas: diario 2026-12-28, Pruebas en la planta real, 00 Contexto, Plan de trabajo, Estructura de la memoria, index.

## [2026-12-28] validación | comparador de toda la fábrica, ensayado con las grabaciones de julio
- Añadido después: tiempo del chip y lista de valores sacados de julio.
- Nuevo: [informe del ensayo](proyecto/Comparación%20de%20la%20fábrica%20-%20ensayo%20con%20julio.md) y su gráfica en `attachments/validacion`.
- Actualizadas: diario 2026-12-28, Pruebas en la planta real, 00 Contexto, Plan de trabajo, index, Librería fischertechnik virtual, los README de `virtual/` y `virtual/validacion/`.

## [2026-12-28] estación | SSC: cámara y semáforo en Unity (valores provisionales); ya están las seis estaciones
- Código: `3a01a27` (virtual), `6e2d7a8` (Unity). Capturas en `attachments/SSC`.
- Actualizadas: diario 2026-12-28, SSC, D006 (D006.12), Pruebas en la planta real (apartado 7), 00 Contexto, Plan de trabajo, README de `virtual/`.

## [2026-12-28] estación | VGR y DPS: robot virtual en Unity y fábrica entera (medidas provisionales)
- Código: `31e19df` (virtual), `d48ed6c` (Unity). Capturas en `attachments/VGR`.
- Nuevo: [Pruebas en la planta real](proyecto/Pruebas%20en%20la%20planta%20real.md), lista única para el día de la maqueta.
- Actualizadas: diario 2026-12-28, VGR, DPS, HBW, D006 (D006.10 y D006.11), 00 Contexto, Plan de trabajo, index, README de `virtual/`.

## [2026-12-28] estación | HBW: planta virtual del almacén en Unity (medidas provisionales)
- Código: `HBW_Planta.cs`, `EjeEncoder.cs`, `VirtualIO_TXT1.cs`, `ParametrosHBW`, `PlantaHBWTest.cs`, `vgr_fingido.py`, `run_virtual.py --estacion hbw`, `test_hbw.py`.
- Capturas en `attachments/HBW`. Serie larga de azules MPO → SLD: 12 de 12.
- Actualizadas: diario 2026-12-28, HBW, D006 (D006.10), 00 Contexto, Plan de trabajo, README de `virtual/`.

## [2026-12-28] librería | motor con encoder (D006.10) y arreglo de la azul que se pasaba
- Código: `fb909b7`, `de4acf8` (librería virtual, `run_virtual.py`, `test_encoder.py`, `test_vio.py`).
- Nuevo: [diario 2026-12-28](diario/2026-12-28.md), capturas en `attachments/M3`, `attachments/reloj` y `attachments/encoder`.
- Actualizadas: D006 (D006.10), Protocolo vio, Motor con encoder, Librería fischertechnik virtual, HBW, MPO, Riesgos, 00 Contexto, Plan de trabajo, index, README de `virtual/`.

## [2026-12-22] estación | M3 del MPO: planta virtual del MPO en Unity
- Código: `12c6091`, `f8c9614`, `c5f5a02`, `25ca712`, `905f7e4` (Unity, librería Python, `ciclo_mpo.py`, tests).
- Nuevo: [diario 2026-12-22](diario/2026-12-22.md), foto `attachments/M3/2026-12-22_M3_brazo_con_pieza.jpg`.
- Actualizadas: MPO - Horno y mesa giratoria (M3 y corrección de lo que publica `dt/mpo/*`), D006 (D006.9 aplicada), 00 Contexto, Plan de trabajo, index, README de `virtual/` y de `virtual/validacion/`.

## [2026-12-14] validación | V6: cinta calibrada desde las trazas
- `vMax` 100 → 46,6 mm/s en `ParametrosSLD.asset` (`80c1d43`). Trazas virtuales «después» 5+5+5.
- Nuevo: [Validación SLD - después](proyecto/Validaci%C3%B3n%20SLD%20-%20despu%C3%A9s.md) (12/12 tramos de tiempo cumplen), gráfica `attachments/validacion/2026-12-14_V6_tiempos_despues.png`.
- Actualizadas: D011, 00 Contexto, Plan de trabajo, diario 2026-12-14.

## [2026-12-14] validación | V3 y V5 «antes» de la SLD
- Código: trazas virtuales 5+5+5 (`315df24`), `comparar_trazas.py` con el criterio de D011 (`c9beb15`).
- Nuevo: [Validación SLD - antes](proyecto/Validaci%C3%B3n%20SLD%20-%20antes.md), gráfica `attachments/validacion/2026-12-14_V5_tiempos_antes.png`, captura `2026-12-14_V3_roja_en_rampa.jpg`.
- Actualizadas: D011 (V3 y V5 hechos, V6 pendiente), 00 Contexto, Plan de trabajo, diario 2026-12-14.

## [2026-12-14] guía | Cerrar la SLD y siguiente estación (planificación)
- Nuevas en `proyecto/`: [Sesión de maqueta - Cerrar la SLD](proyecto/Sesi%C3%B3n%20de%20maqueta%20-%20Cerrar%20la%20SLD.md) (`9867ed8`), [Informe SLD - después de calibrar](proyecto/Informe%20SLD%20-%20despu%C3%A9s%20de%20calibrar.md) (`042630b`, esbozo), [Siguiente estación - propuesta](proyecto/Siguiente%20estaci%C3%B3n%20-%20propuesta.md) (`c745f2e`, propuesta).
- Actualizadas: index, Plan de trabajo, 00 Contexto para Claude, SLD - Clasificadora y MPO - Horno y mesa giratoria (enlaces).

## [2026-12-14] guía | Sesión 8: retomar el TFM, CLAUDE.md, V3.0 y V3.1
- Código fuera de la wiki: `CLAUDE.md` (`00594c2`); `virtual/run_virtual.py` carga la calibración de fábrica, umbral 1460, y tests (`fc414a9`).
- Nuevo: diario [2026-12-14](diario/2026-12-14.md).
- Actualizadas: 00 Contexto para Claude, index, Plan de trabajo, D011 (pendientes V3 y clasificación), D012 (umbral aplicado).

## [2026-11-18] decision | Enfoque del TFM: puesta en marcha virtual (D013)
- Sesión de planificación, sin código. Origen: reunión con el tutor del 2026-11-17.
- Nuevas: [D013 Enfoque del TFM - puesta en marcha virtual](decisiones/D013%20Enfoque%20del%20TFM%20-%20puesta%20en%20marcha%20virtual.md) (aceptada), [Extras - ideas](proyecto/Extras%20-%20ideas.md).
- D012 reducida al núcleo y renombrada a [D012 Sensor de color virtual realista](decisiones/D012%20Sensor%20de%20color%20virtual%20realista.md) (sigue en propuesta); el umbral de los ejercicios pasa a extras.
- Actualizadas: Plan de trabajo (calendario por estaciones hasta junio; F4–F6 y alumno a extras), Objetivo y alcance, 00 Contexto para Claude, index, Preguntas para el tutor, D011 (pendiente de D012).

## [2026-11-17] decision | Sesión 7: validación con la planta real (F7), D011 y D012
- Código fuera de la wiki: `virtual/validacion/` y `virtual/tests/test_validacion.py` (parches V1–V5 y arreglos `19abf85`, `6e46ca0`, `f3d7f9a`), trazas reales en `virtual/validacion/trazas/` (`28ff966`).
- Nuevas: [D011 Validación con la planta real](decisiones/D011%20Validaci%C3%B3n%20con%20la%20planta%20real.md), [D012 Sensor de color virtual realista](decisiones/D012%20Sensor%20de%20color%20virtual%20realista.md) (propuesta), [Acta de la reunión con el tutor](proyecto/Reuni%C3%B3n%20tutor%202026-11-17%20-%20Acta.md), diario [2026-11-17](diario/2026-11-17.md).
- Actualizadas: Plan de trabajo (F7 adelantada), Reunión tutor - Guion (enlace al acta), 00 Contexto para Claude, index.
- Anexos en `02-DOCS/attachments/validacion/` (ping y resultados reales). Vídeos fuera del repo: `TFM-UNITY\planta_real\videos\`.

## [2026-11-11] guía | Capturas de más de 1 MB a JPG
- 6 PNG de `attachments/F5/` (P4a y ajustes a 1920×1080) pasados a JPG con calidad 85; enlaces del diario 2026-11-11 actualizados.
- D003: los PNG de más de 1 MB se guardan como JPG con calidad 85. Rutina Git: `m_Value` de las barras de desplazamiento en «Ruido de Unity».

## [2026-11-11] decision | Sesión 6: lanzador desde Unity (P1–P4a), D008 y D009
- Código fuera de la wiki: `LanzadorPrograma.cs`, `UI/` del dashboard y tests de PlayMode (`f14c4e8` … `651ce47`).
- Nuevas: [D009 Dashboard del alumno](decisiones/D009%20Dashboard%20del%20alumno.md), diario [2026-11-11](diario/2026-11-11.md).
- Actualizadas: D008 (soluciones ocultas), 00 Contexto para Claude (Estado actual), Plan de trabajo (F0 y F5), F5 - Modo programador (F5.4), Rutina Git (Ruido de Unity), Guía - Índice, index.
- Capturas en `02-DOCS/attachments/F5/` (las de 1920×1080 pasan de 1 MB: pendiente).

## [2026-11-06] guía | Cierre de sesión: F0.5 ✅, F0.6 pasos 1–3, nueva prioridad "cargar código"
- Probado a mano: hito 1 (con `maqueta_manual.py`, y el experimento sin `I6` confirma el comportamiento raro nº 1) y F0.5 (desde el Inspector).
- F0.6 pasos 1 a 3 (`3b95fb7`, `34ce739`, `eb10ee5`; los pasos 2 y 3 los hizo Codex): `SLD.py` clasifica las tres piezas solas. Sensor rojo +15 mm en X solo en `PlantaVirtual.unity` (`e765709`). GIL: p95 de 105 a 5 ms con `sys.setswitchinterval(0.001)` (`cf1a692`), y deja a la vista el sesgo de la roja (−8,4 mm).
- Mensaje del tutor: la próxima prioridad es el prototipo de "cargar código". F0.8 pasa a versión corta.
- Decisión: D003 ampliada con "Capturas para la memoria". Nueva carpeta `02-DOCS/attachments/F0/` (3 PNG y 3 CSV).
- Actualizadas: D003, diario 2026-11-06, guía F0 (hito 1, F0.5 ✅, F0.6 🟡, F0.8), Preguntas para el tutor, 00 Contexto para Claude.

## [2026-11-06] guía | F0.5 código hecho y medido; F0.7 cerrado
- Código nuevo fuera de la wiki: `Unity/Assets/Scripts/PlantaVirtual/VirtualIO_TXT.cs`, escena `PlantaVirtual.unity`, `virtual/medir_vio.py`.
- Decisiones: D006.8 en [D006](decisiones/D006%20Protocolo%20vio.md); [D007](decisiones/D007%20Qui%C3%A9n%20mueve%20la%20escena.md).
- Actualizadas: guía F0 (F0.5 🟡, F0.7 ✅), SLD - Clasificadora (posiciones), Protocolo vio, README de `virtual/`, diario 2026-11-06, 00 Contexto para Claude.

## [2026-11-06] guía | F0.4 cerrado: librería virtual mínima y hito 1
- Código nuevo fuera de la wiki: `virtual/` (librería `fischertechnik` virtual, `run_sld_virtual.py`, `maqueta_manual.py`, tests, README).
- Decisión: D006.7 en [D006](decisiones/D006%20Protocolo%20vio.md) (sin entradas frescas no se envía `out`).
- Actualizadas: Librería fischertechnik virtual, Protocolo vio, D006, guía F0 (F0.4 ✅, hito 1, aviso en F0.5), diario 2026-11-06, 00 Contexto para Claude.

## [2026-11-06] guía | F0.1 cerrado: diagrama de estados de la SLD
- Actualizadas: SLD - Clasificadora (sección "Diagrama de estados"), guía F0 (F0.1 ✅ y respuestas de comprobación), 00 Contexto para Claude.
- Nuevo: diario [2026-11-06](diario/2026-11-06.md).

## [2026-11-05] decision | D006.5 latido y D006.6 prueba sin Unity
- Cierran los dos puntos abiertos de [D006](decisiones/D006%20Protocolo%20vio.md).
- Actualizadas: Protocolo vio (latido, `maqueta_manual.py`), guía F0 (F0.3, tarea 4 de F0.4, hito 1, comprobación de F0.5), diario 2026-11-05, 00 Contexto para Claude.

## [2026-11-05] decision | D006 protocolo vio (TXT 5)
- Nuevas: [D006 Protocolo vio](decisiones/D006%20Protocolo%20vio.md), [Protocolo vio](conceptos/Protocolo%20vio.md).
- Actualizadas: guía F0 (F0.3 ✅, hito 1), Contador por pulsos (enlace a D006.2), diario 2026-11-05, 00 Contexto para Claude.
- Dos puntos abiertos apuntados en D006 (latido de Python; prueba a mano con la regla de 0,5 s).

## [2026-11-05] sweep | 48 ingested, 0 failed, 51 articles touched
- Ingested: bóveda de Obsidian (48 notas) `inbox/` → `raw/boveda-obsidian/` (copia verificada por SHA-256) → compilada en `wiki/` ([index](index.md)).
- Carpetas renombradas: `01 Proyecto`→`proyecto/`, `02 Planta real`→`planta/`, `03 Software existente`→`software/`, `04 Conceptos`→`conceptos/`, `05 Decisiones`→`decisiones/`, `06 Diario`→`diario/`, `07 Guía de desarrollo`→`guia/`, `08 Memoria`→`memoria/`, `99 Plantillas`→`plantillas/`. `00 Inicio` → `index.md`. Nombres de nota sin cambios.
- Fusión: tablas de E/S de SSC, HBW, VGR, MPO y SLD → fuente única en [Inventario de E-S](planta/Inventario%20de%20E-S.md) (72 filas comprobadas).
- Revisada [D005](decisiones/D005%20Gesti%C3%B3n%20del%20repositorio.md) punto 9. Nuevo diario [2026-11-05](diario/2026-11-05.md).
- No ingerido: `inbox/.obsidian/` (configuración local de Obsidian). Borrado bloqueado por el guard; pendiente de decisión.
