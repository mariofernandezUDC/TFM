---
tags: [mapa]
---

# 🧠 Cerebro del TFM

> **Puesta en marcha virtual de la Learning Factory 4.0** — una planta virtual en la que el mismo código Python da el mismo resultado que en la maqueta real, estación a estación y después la fábrica entera ([[D013 Enfoque del TFM - puesta en marcha virtual]]).

Esta bóveda (`02-DOCS/wiki`) es el **contexto global** del TFM. Cada nota es una idea, y los enlaces `[[...]]` las conectan entre sí. Para verla en Obsidian, abre la carpeta `02-DOCS` como bóveda (no `wiki`: las imágenes están al lado, en `attachments`, y no saldrían) y usa la **vista de grafo** (Ctrl+G) para ver cómo se relaciona todo.

## Por dónde empezar
- 🖼️ **[[La planta virtual en imágenes]]: qué es y qué hace, en cinco minutos.**
- 🔤 [[Siglas y palabras]]: qué significan VGR, TXT, `vio`, V3…
- 🎯 [[Objetivo y alcance]]: qué se quiere conseguir.
- 🏗️ [[Arquitectura de la planta virtual]]: cómo está construida.
- 🗺️ [[Plan de trabajo]]: calendario por estaciones hasta junio y estado.
- 🧭 [[Guía - Índice]]: las guías paso a paso del plan antiguo.
- 📓 Diario: la última sesión está en [[2026-12-29]].
- ✅ Cómo se mide «mismo resultado»: [[D011 Validación con la planta real]]. Lo siguiente: reservar la maqueta. Es la única forma de conseguir datos para validar.
  - 🧪 Para el día de la maqueta: [[Pruebas en la planta real]] (todas las estaciones). Detalle de la SLD: [[Sesión de maqueta - Cerrar la SLD]]. Informe que se rellena después: [[Informe SLD - después de calibrar]].
  - 📷 Línea aparte, en la rama `camara`: [[La cámara que sigue la pieza]].
  - 🧱 ¿Choca algo en la virtual? ¿Qué sigue siendo ideal?: [[Hitbox e interferencias]].
  - 📊 Fábrica entera, real frente a virtual: [[Comparación de la fábrica - ensayo con julio]] (ensayo, no validación).
  - ➡️ Por qué el horno fue antes que el almacén: [[Siguiente estación - propuesta]].
- 💡 Extras para cuando la planta virtual sea fiable (alumno, inyección de fallos, empaquetado): [[Extras - ideas]].

## Mapa de la bóveda
| Carpeta | Qué contiene |
|---|---|
| `proyecto/` | Objetivo, arquitectura, plan, riesgos, preguntas para el tutor, sesiones de maqueta e informes de validación |
| `planta/` | Una nota por estación: qué hace, su lógica y tus preguntas 🔧. Las E/S viven solo en [[Inventario de E-S]]. Hub: [[Learning Factory 4.0]] |
| `software/` | Lo que ya hay hecho (Python y Unity). Hub: [[Mapa del código]] |
| `conceptos/` | Ideas técnicas reutilizables ([[Motor con encoder]], [[Imagen de E-S]], [[Marioneta vs planta]]…) |
| `decisiones/` | Por qué se hizo cada cosa (D001, D002…). Imprescindible para la defensa |
| `diario/` | Una nota por sesión de trabajo |
| `guia/` | Paso a paso por fases: qué hacer, dónde y cómo comprobarlo |
| `memoria/` | Estructura de la memoria del TFM enlazada con las notas, y borradores base del método y de la clasificadora |
| `plantillas/` | Plantillas para notas nuevas |
| `harness/` | Configuración del asistente (perfil, plan instalado). No son decisiones del TFM |

Registro de cambios de la wiki: `log.md`. Original de la bóveda, tal como llegó: `02-DOCS/raw/boveda-obsidian/`.

## Leyenda
- 🔧 **Diseño de Mario**: decisiones mecánicas o de movimiento. La guía plantea las preguntas, pero las respuestas las das tú.
- 💻 **Software**: Claude explica, propone y revisa.
- ❓ Pregunta de comprensión: respóndela con tus palabras antes de seguir.
- ⏳ Pendiente · ✅ Hecho · 🚧 En curso

## Contexto para Claude
[[00 Contexto para Claude]]: reglas de trabajo y estado actual. Es lo primero que Claude lee al empezar cada sesión.
