---
tags: [proyecto, extras]
---

# Extras · ideas

Ideas fuera del núcleo del TFM. Solo se hacen si sobra tiempo, cuando la planta virtual sea fiable ([[D013 Enfoque del TFM - puesta en marcha virtual]], [[Plan de trabajo]]).

## 1. Inyección de fallos (F4)

### Dónde va
- Una **capa de fallos entre la librería virtual y Unity**, activada por `vio/sim/fallo`.
- **El programa de control no se toca:** ve el fallo igual que en la maqueta, a través de sus entradas y salidas.

### Catálogo por componente
| Componente | Fallo |
| --- | --- |
| Barrera de luz | Bloqueada (siempre cortada) o ciega (nunca corta) |
| Final de carrera | No actúa |
| Motor | Atascado o lento |
| Compresor | Sin presión |
| Electroválvula | Pegada |
| Sensor de color | Descalibrado |
| Encoder | Pierde pulsos |
| Ventosa (VGR) | Fuga de vacío |
| Pieza | Mal colocada |

### Primeros 4, para la SLD
1. **I3 ciega:** la barrera I3 nunca detecta la pieza.
2. **Compresor sin presión:** los cilindros no expulsan.
3. **Cilindro rojo pegado.**
4. **Sensor de color desplazado:** las lecturas salen desplazadas respecto a las reales.

### Ejercicio para el alumno
- El alumno diagnostica un **fallo oculto** con el monitor de E/S.
- Métricas: **tiempo** hasta el diagnóstico, **intentos** y si deja la planta en **estado seguro**.

### Validación con la maqueta
Se puede validar sin romper nada:
- Tapar la barrera.
- Desconectar el tubo del compresor.
- Colocar una pieza torcida.

## 2. Umbral de color de los ejercicios (sale de D012)
- Los ejercicios del alumno usan **1400** («el que usa la fábrica»). FactoryMain usa **1460** (`set_calib_data_SLD()`, `vscode/lib/SLD.py:155-170`).
- En la maqueta: `soluciones/nivel4.py` con 1400 → rojas 0/3; con 1460 → rojas 3/3 ([[D011 Validación con la planta real]]).
- Idea: los ejercicios pasan al umbral de la planta real (1460 o el de la calibración). O mejor, el ejercicio enseña a calibrar el umbral con la planta en vez de copiarlo.
- Archivos con 1400 hoy: `virtual/alumno/ejercicios/nivel3_color.py`, `nivel4_expulsar.py`, `soluciones/nivel3.py`, `soluciones/nivel4.py`, `ejemplos/clasificar_por_color.py`, `plantilla_sld.py`, `mi_sld.py` y `virtual/maqueta_manual.py`.
- Habría que ajustar los tests de los niveles (`virtual/tests/test_ejercicios.py`).
- Con el sensor realista de [[D012 Sensor de color virtual realista]], el fallo con 1400 ya se ve en la virtual.

## 3. Otros extras
- **Alumno (F5 ampliado):** modo programador, dashboard, retos ([[F5 - Modo programador]], [[D008 Lanzador desde Unity]], [[D009 Dashboard del alumno]]).
- **Empaquetado (F6):** [[D004 Paquete autónomo para el alumno]].
