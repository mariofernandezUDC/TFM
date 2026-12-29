---
tags: [guía, mapa]
---

# Guía de desarrollo · Índice

> ⚠️ **Las fases F0 a F7 son del plan antiguo.** Desde el 2026-11-18 se trabaja por estaciones ([[Plan de trabajo]]). Esta página queda para encontrar las guías de entonces y saber en qué acabó cada fase.

Cada fase tiene su nota con los pasos. Cada paso sigue el mismo formato:
> **Objetivo** → **Qué hacer** → **Dónde** → **Cómo comprobarlo** → **Entregable** (nota o commit)

🛠️ **Chuleta de Git:** [[Rutina Git]] (los comandos de cada día y cuándo parar).

Leyenda: 🔧 diseño de Mario · 💻 software (Claude acompaña) · ❓ pregunta de comprensión

| Fase | Nota | Estado |
|---|---|---|
| F0 | [[F0 - Prueba de concepto SLD]] | ✅ en lo principal: `SLD.py` original clasifica las tres piezas. Faltan las medidas en la maqueta |
| F1 | [[Librería fischertechnik virtual]] | ✅ para los seis TXT (2026-12-28) |
| F2 | Modelos por estación: [[La planta virtual en imágenes]] | 🚧 las seis funcionan; valores provisionales |
| F3 | Flujo completo | 🚧 24 de 24 piezas en la virtual ([[2026-12-28]]); falta compararlo con la maqueta |
| F4 | Modo operador e inyección de fallos | extra, sin empezar |
| F5 | [[F5 - Modo programador]] | extra, parado: F5.1 y F5.2 hechos, y casi todo F5.4 (cargar desde Unity) |
| F6 | Empaquetado | extra, sin empezar |
| F7 | Validación: [[D011 Validación con la planta real]] y `virtual/validacion/README.md` | 🚧 clasificadora: 12 tiempos de 12. Las demás esperan a la maqueta: [[Pruebas en la planta real]] |

**Por qué solo F0 y F5 tienen guía propia:** el plan cambió a estaciones antes de detallar las demás. Lo hecho en cada estación está en su nota de `planta/`.

📨 **Encargos para Claude Code** (carpeta `guia/encargos/`): [[Encargo - Lanzador desde Unity]], [[Encargo - Flujo del alumno con VS Code]].

Resumen de las fases: [[Plan de trabajo]].
