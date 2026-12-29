---
tags: [proyecto, plan]
---

# Plan de trabajo

Enfoque: [[D013 Enfoque del TFM - puesta en marcha virtual]]. **El mismo código Python da el mismo resultado en la planta virtual y en la maqueta real, en todas las estaciones.** Donde no coincida, se corrige la planta virtual con medidas reales, no el código.

Cada estación sigue el ciclo **modelar → validar con la maqueta → corregir**. Una estación está cerrada cuando da el mismo resultado que la real, con los criterios de [[D011 Validación con la planta real]].

**Método para todas las estaciones** (propuesta): [[D014 Método de calibración y validación por componentes]]. Registrador de E/S en el TXT, parámetros de cada componente ajustados desde las trazas reales y banco de pruebas automático con esas trazas.

## Calendario hasta la entrega (junio de 2027)

| Periodo | Contenido | Criterio de "hecho" | Estado |
| --- | --- | --- | --- |
| **Nov–dic 2026** | **Cerrar la [[SLD - Clasificadora]]:** V3 (misma prueba en la virtual), V5 (comparar real vs virtual), calibrar la velocidad de la cinta y el sensor de color ([[D012 Sensor de color virtual realista]]). Preparar el registrador de E/S del TXT (D014). **Sesión de maqueta:** grabar `dt/#` de **toda** la fábrica con FactoryMain haciendo pedidos completos (datos de referencia para las demás estaciones). | SLD con el mismo resultado en las dos plantas; trazas reales de toda la fábrica guardadas | 🚧 |
| **Ene 2027** | [[MPO - Horno y mesa giratoria]] y la cadena MPO → SLD ([[Siguiente estación - propuesta]]). **En paralelo, sin maqueta:** motor con encoder en la librería virtual ✅ (2026-12-28). | MPO con el mismo resultado en las dos plantas; la pieza llega a la SLD y se clasifica igual | 🚧 (M3 hecho; falta la maqueta) |
| **Feb–mar 2027** | [[HBW - Almacén]] y [[VGR - Robot de vacío]]: ejes con encoder. **Riesgo principal** del plan ([[Riesgos]]). Después, [[DPS - Entrada y salida]] / [[SSC - Cámara y semáforo]] (baja prioridad) | HBW, VGR, DPS y SSC con el mismo resultado en las dos plantas | 🚧 (HBW, VGR, DPS y SSC adelantados en la virtual; falta la maqueta) |
| **Abr 2027** | **Fábrica completa:** FactoryMain entero contra la planta virtual | Pedidos completos con el mismo resultado en las dos plantas | ⏳ |
| **May–jun 2027** | Memoria (repaso y cierre) y margen | Memoria entregada | ⏳ |

## Reglas de trabajo
- **La memoria se escribe sobre la marcha:** al cerrar cada estación, una tarde para pasarla a capítulo (`02-DOCS/wiki/memoria/`). En mayo–junio solo se repasa y se cierra.
- **Las sesiones de maqueta se reservan con antelación.** Son el recurso crítico: cada estación necesita al menos una para validar.

## Línea de la cámara (aparte, idea de Mario del 2026-12-29)
[[La cámara que sigue la pieza]], en la rama de git `camara`. No retrasa la validación. **Contárselo a Javier**, porque amplía lo acordado.
1. 🟡 Imagen en directo, aviso cuando una pieza no llega y fotos del momento. Ensayada en la virtual.
2. 🟡 La cámara sigue la pieza por los sensores. Ensayada en la virtual.
3. 📝 Aprendizaje automático: reconocer la pieza y los fallos por la imagen. Solo apuntada; el día de la maqueta se guardan fotos.

## Hitbox e interferencias (2026-12-29)
✅ Revisada la virtual en un ciclo entero y corregidos cinco sitios donde la pieza o la caja se metían en la planta. ⏳ Dos dudas y lo que sigue siendo ideal se miran en la maqueta ([[Pruebas en la planta real]], apartado 9). Detalle: [[Hitbox e interferencias]].

## Extras (solo si sobra tiempo)
Javier los considera un añadido para cuando la planta virtual sea fiable. No se invierte más en ellos hasta cerrar el núcleo. Ideas: [[Extras - ideas]].
- **Alumno (F5 ampliado):** modo programador, dashboard, retos. F5 ya hecho en parte queda como extra adelantado ([[F5 - Modo programador]]).
- **Inyección de fallos (F4).**
- **Empaquetado (F6):** [[D004 Paquete autónomo para el alumno]].

## Fases antiguas (F0–F7)
El plan anterior iba por fases técnicas (F0 prueba de concepto SLD, F1 librería virtual, F2 modelos por estación, F3 flujo completo, F4 modo operador, F5 modo programador, F6 empaquetado, F7 validación). Con D013:
- F0, F2 y F7 se funden en el ciclo por estación del calendario.
- F1 (librería virtual completa) y F3 (flujo completo) se hacen a medida que llegan las estaciones y en abril.
- F4, F5 y F6 pasan a extras.

## Estado real (2026-12-29)
**Resumen**

| Estación | En la virtual | Frente a la maqueta |
|---|---|---|
| [[SLD - Clasificadora]] | ✅ | 🟡 los 12 tiempos cumplen; faltan color y distancias |
| [[MPO - Horno y mesa giratoria]] | ✅ provisional | ⏳ |
| [[HBW - Almacén]] | ✅ provisional | ⏳ |
| [[VGR - Robot de vacío]] y [[DPS - Entrada y salida]] | ✅ provisional | ⏳ |
| [[SSC - Cámara y semáforo]] | ✅ provisional | ⏳ |
| Fábrica entera | ✅ 24 de 24 piezas | ⏳ ensayo con julio: 87,5 s frente a 91,3 s |

- ⚠️ (2026-12-29) **Adrián ya no tiene los datos de la fábrica:** su base los borraba sola. La validación depende por completo de grabar la maqueta. **Lo primero es reservarla** ([[Riesgos]]).

**Detalle, por fecha**
- ✅ (2026-12-28) **Motor con encoder en la librería virtual** (`set_distance`, `start_sync`, `get_count`), D006.10.
- ✅ (2026-12-28) **Prueba larga de la fábrica completa en la virtual:** 24 piezas guardadas y entregadas en dos series de unos 34 min, sin fallos ([[2026-12-28]]). Para el hito de abril falta compararla con la maqueta.
- 📝 (2026-12-28) Memoria: borradores base para que Mario los reescriba, [[Borrador - Método]] y [[Borrador - Clasificadora (SLD)]].
- ⏳ 🔧 **Día de maqueta:** [[Pruebas en la planta real]], lista única de todas las estaciones. El grabador de toda la fábrica ya está preparado y ensayado en el PC.
- ✅ (2026-12-28) Comparador de toda la fábrica, ensayado con las grabaciones de julio ([[Comparación de la fábrica - ensayo con julio]]): primera comparación, 82,1 s por pedido en la virtual y 91,3 s en la real.
- ✅ (2026-12-28) Después se imitó el lector del chip, que tarda y falla el primer intento: ahora son 87,5 s frente a 91,3 s (9 de 16 tramos cumplen). Con qué valores de julio está ajustada la virtual: misma nota.
- ✅ (2026-12-28) **VGR y DPS en Unity:** `VGR.py` original, con medidas provisionales. Las cinco estaciones juntas llevan una pieza de cada color de la entrada a la salida ([[VGR - Robot de vacío]]). Falta medir en la maqueta.
- ✅ (2026-12-28) **SSC en Unity:** cámara y semáforo originales, con valores provisionales ([[SSC - Cámara y semáforo]]). Con ella están las seis estaciones en la virtual; lo que queda es medir y validar en la maqueta.
- ✅ (2026-12-28) **HBW en Unity:** `HBW.py` original guarda y saca piezas, con medidas provisionales. Falta medir los mm por paso en la maqueta 🔧 y validar ([[HBW - Almacén]]).
- ✅ (2026-12-22) **MPO, M3:** `MPO.py` original hace el ciclo completo en la planta virtual y entrega la pieza a la SLD. Valores provisionales ([[MPO - Horno y mesa giratoria]], [[2026-12-22]]).
- ⏳ MPO: medir en la maqueta 🔧 y validar (M7). La azul mal clasificada tras el MPO está arreglada (2026-12-28): 12 de 12 en la serie larga.
- **SLD:** `SLD.py` original clasifica las tres piezas en la virtual. Captura real del 2026-11-17 con FactoryMain: 21 piezas con trazas `dt/sld/*` (blancas 5/5, azules 5/5, rojas 7/11). `soluciones/nivel4.py` en la maqueta: 9/9 con umbral 1460 (con 1400, rojas 0/3).
- ✅ (2026-12-14) `virtual/tests` con Unity fuera de Play: 33/33 OK. Umbral 1460 en la virtual (D012, parte del umbral).
- ✅ (2026-12-14) V3 (15/15 en la virtual) y V5 «antes» ([[Validación SLD - antes]]): tiempos NO CUMPLE, la virtual va ≈ 2 veces más rápida.
- ✅ (2026-12-14) V6, cinta calibrada desde las trazas (`vMax` 46,6 mm/s): [[Validación SLD - después]], los 12 tramos de tiempo cumplen.
- ⏳ Sin maqueta: modo «alumno» en `a_eventos.py`; dispersión pieza a pieza en la virtual (D014). Plan paso a paso: [TFM · Plan para cerrar la SLD](https://claude.ai/artifact/51sFQeNddjTkMjq1rTT84n).
- ⏳ Con maqueta 🔧: medidas con regla, vídeo a 60 fps, `dt/#` de toda la fábrica con pedidos completos. Lista: [[Sesión de maqueta - Cerrar la SLD]]. Informe al terminar: [[Informe SLD - después de calibrar]].
- ✅ (2026-12-14) Orden de las estaciones: **MPO después de la SLD**, antes que HBW y VGR; el motor con encoder avanza en paralelo en la mesa ([[Siguiente estación - propuesta]], aceptada por Mario). Calendario de arriba actualizado.
- **F5 (extra adelantado):** F5.1 y F5.2 ✅; F5.4 P1–P3 y P4a ✅. Queda parado.
- Detalle: [[D011 Validación con la planta real]], [[2026-11-17]], [[Guía - Índice]].
