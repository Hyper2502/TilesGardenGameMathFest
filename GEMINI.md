# Directivas de Proyecto: TilesGarden Game (Antigravity & Godot 4 C#)

## 1. Identidad y Contexto
Este proyecto es un videojuego educativo de matemáticas discretas desarrollado en **Godot 4 (C#)** llamado *TilesGarden Game: La Huerta Algebraica de Kiwi*.
Su objetivo es la factorización de polinomios cuadráticos ($x^2 + bx + c$ y $ax^2 + bx + c$) mediante **Algebra Tiles** (Mosaicos de Álgebra).

---

## 2. Regla Fundamental de Signos de Bordes (Convención del Profesor)
Toda manipulación de piezas, cálculo de adyacencia o validación algebraica DEBE respetar de forma estricta la siguiente distribución de signos por borde:

### A. Piezas Positivas (Área > 0: $x^2$, $+x$, $+1$)
* **Top (Arriba):** `EdgeSign.Positive` (`+`)
* **Left (Izquierda):** `EdgeSign.Positive` (`+`)
* **Right (Derecha):** `EdgeSign.Negative` (`-`)
* **Bottom (Abajo):** `EdgeSign.Negative` (`-`)

### B. Piezas Negativas (Área < 0: $-x^2$, $-x$, $-1$)
* **Top (Arriba):** `EdgeSign.Negative` (`-`)
* **Bottom (Abajo):** `EdgeSign.Negative` (`-`)
* **Left (Izquierda):** `EdgeSign.Positive` (`+`)
* **Right (Derecha):** `EdgeSign.Positive` (`+`)

### C. Condición Universal de Contacto (`HasCompatibleEdges`)
Para que dos piezas $A$ y $B$ sean adyacentes válidamente:
* **Verticalmente ($A$ sobre $B$):** `A.Bottom == B.Top` (ej. el borde inferior `-` de una positiva se acopla con el borde superior `-` de una negativa).
* **Horizontalmente ($A$ a la izquierda de $B$):** `A.Right == B.Left`.

---

## 3. Preservación del Código Base
* No alterar ni refactorizar de forma destructiva las clases matemáticas centrales:
  * `AlgebraTile.cs`
  * `TileSignFactory.cs`
  * `GeometryValidator.cs`
  * `AlgebraLevel.cs`
* Cualquier nueva interfaz (menús, selector de niveles, sonido, modales) debe añadirse de forma modular y desacoplada alrededor de este núcleo.

---

## 4. Principio de Acción Mínima e Integración MCP (`godot`)
* **Código sin bucles redundantes:** Priorizar fórmulas cerradas $O(1)$ o pasadas únicas $O(N)$ (como cálculo directo por *Bounding Box* o estantes indexados) frente a barridos de fuerza bruta.
* **Uso obligatorio del MCP de Godot:** Cuando el editor de Godot esté abierto, emplear las herramientas del servidor MCP `godot` (`editor_state`, `scene_manage`, `node_create`, `theme_manage`, `ui_manage`, `project_run`, `logs_read`, `editor_screenshot`) para construir escenas y verificar cambios en vivo, evitando manipular manualmente archivos `.tscn` en texto plano.
