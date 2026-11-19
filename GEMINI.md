# Contexto y Guía Maestra del Proyecto: TilesGarden Game (`AlgebraTilesGardenGame`)

> **Propósito de este documento:** Servir como fuente de verdad única para cualquier agente de IA o desarrollador que abra este proyecto en otra PC, evitando pérdida de contexto sobre su objetivo pedagógico, reglas matemáticas inmutables, arquitectura, activos visuales y decisiones de diseño consolidadas.

---

## 1. Identidad, Propósito y Narrativa

- **Nombre del proyecto:** *TilesGarden Game* (nombre interno Godot/.NET: `AlgebraTilesGardenGame`; título en portada: **`TILES GARDEN — Math Fest Fall 2026 Edition`**).
- **Repositorio Git:** `https://github.com/Hyper2502/TilesGardenGameMathFest.git`
- **Objetivo pedagógico:** Videojuego educativo 2D de matemáticas discretas en **Godot 4 (.NET / C#)** para enseñar visualmente la factorización de polinomios cuadráticos **mónicos** ($x^2 + bx + c$) y **no mónicos** ($ax^2 + bx + c = (\alpha x + A)(\beta x + B)$ con $a = \alpha\beta > 0$) usando **Algebra Tiles** (mosaicos de álgebra) tematizados como parcelas de un huerto.
- **Temática y personajes:**
  - **Kiwi (`"kiwi"`):** Granjera guía del huerto que representa las piezas **positivas** ($+x^2$ = sandías, $+x$ = zanahorias, $+1$ = papas sobre parcela de tierra). Guía al jugador mediante diálogos, siluetas holográficas punteadas (`Consejo Kiwi`) y el cuaderno de reglas (`Cuaderno de kiwi (reglas)`).
  - **Mr. Puffs (`"zarigueya"`, antes *Barnaby*):** Socio del huerto que representa los términos **negativos** ($-x^2$ = melones, $-x$ = yucas, $-1$ = betabeles sobre parcela de tierra). Opera el **Puesto de Trueque** del panel lateral derecho para prestar **Pares Nulos ($+x$ y $-x$)** cuando la geometría exige barras laterales adicionales sin alterar la suma neta del polinomio. *(Los nuevos modelos vectoriales `.svg` están integrados en fase de prueba; los 6 retratos PNG anteriores quedan respaldados en `scratch/old_characters_backup/`).*

---

## 2. Entorno Técnico y Flujo de Trabajo (Checklist para otra PC)

- **Motor requerido:** **Godot `4.7.2-stable` edición .NET (Mono)** (`4.7`, `C#`, `Forward Plus`, renderer Windows `d3d12`, `window/stretch/mode="canvas_items"`, `window/stretch/aspect="expand"`).
- **SDK .NET:** `Godot.NET.Sdk/4.7.2`, `<TargetFramework>net8.0</TargetFramework>` (`net9.0` condicional para `android`) en [AlgebraTilesGardenGame.csproj](AlgebraTilesGardenGame.csproj).
- **Escena principal (`project.godot`):** `run/main_scene="res://MainMenu.tscn"`.
- **Compilación por CLI:**
  ```powershell
  dotnet build AlgebraTilesGardenGame.csproj
  ```
  *(Usar `--no-restore` solo cuando los paquetes NuGet de `Godot.NET.Sdk` ya estén restaurados en esa máquina).*
- **Plugin MCP incluido (`addons/godot_ai/`):** Habilitado en `project.godot` junto al autoload `_mcp_game_helper="*res://addons/godot_ai/runtime/game_helper.gd"`. Si en la nueva PC está conectado el servidor MCP `godot` con el editor abierto, priorizar `editor_state`, `project_run`, `game_manage`, `editor_screenshot`, `logs_read` y `ui_manage` para probar cambios en vivo y detectar regresiones visuales o de consola.
- **Historial reciente (`git log`):** El hito previo consolidado está en el commit `9ff4def` (*Actulizacion de menus, con visuales temporales*) sobre `37a7088` (*Loan System, Negatives Numbers Appearance, New Validator*) y `4a60b27` (*Gameplay Algebra Garden*). Al migrar de PC, ejecutar `git status` para asegurarse de haber hecho *commit* y *push* de esta versión renovada de `GEMINI.md` y de cualquier cambio local posterior.

---

## 3. Reglas Estrictas de Preservación y Rendimiento

### A. Núcleo matemático intocable (NO modificar salvo instrucción explícita)
- `AlgebraTile.cs`
- `TileSignFactory.cs`
- `GeometryValidator.cs`
- `AlgebraLevel.cs`

### B. Contratos compartidos que NO deben romperse al editar UI o paletas
- `Board.cs` depende de `WarmPasturePalette.GetTileCropTexture(AlgebraTile)`, `WarmPasturePalette.GetTileFillColor`, `WarmPasturePalette.GetTileTextColor`, `WarmPasturePalette.GetTileLabel`, `WarmPasturePalette.GetEffectiveEdgeSign`, `WarmPasturePalette.GetEdgeColor` y los tokens de color/tipografía. **Nunca reemplazar `WarmPasturePalette.cs` eliminando estos miembros compartidos.**
- `MainMenu.cs`, `LevelSelectMap.cs`, `DialogueBox.cs` y `WarmPasturePalette.cs` reutilizan `BiomeController.LoadTextureResilient(string resPath)` para cargar imágenes desde `res://` con respaldo por `Image.LoadFromFile` si falta `.import`.
- Cuando se realicen cambios cosméticos en menú o selector de niveles, mantener intactos `GameManager.cs`, `Board.cs` y `Main.cs` salvo que la tarea pida explícitamente modificar mecánicas o HUD de partida.

### C. Complejidad y Caché $O(1)$
- Toda textura procedural o estilo pesado se genera una sola vez y se cachea en estructuras estáticas:
  - `WarmPasturePalette.PlankCache` para las tablas de madera del menú.
  - `BiomeController.TextureCache` y texturas procedurales de partículas (`_petalTexture`, `_glowMoteTexture`, `_diamondSparkTexture`).
  - `LevelSelectMap.BiomeZoneStyleBoxes` para los 6 recuadros de estación y `_nodePositions` precalculados en `ComputeNodePositionsO1()`.
- Evitar asignaciones de `Image`, `StyleBox`, `Font` o `List` dentro de `_Draw()` o `_Process()`.

---

## 4. Núcleo Matemático Implementado: Piezas, Bordes y Validación

### A. Cuadrícula y Dimensiones (`Board.cs`)
- `UNITSIZE = 50f`, `MIN_BOARD_PADDING = 14f`. Sobre el tablero de `840×478 px`, `GetGridRect()` centra de forma exactamente simétrica una cuadrícula **`16×9`** (`800×450 px`: `20 px` a izquierda/derecha y `14 px` arriba/abajo, ajustándose dinámicamente mediante `OnBoardResized`).
- `+x²` / `-x²`: `3×3` unidades (`150×150 px`).
- `+x` / `-x`: `3×1` unidades horizontal (`150×50 px`) o `1×3` vertical (`50×150 px`) al rotar.
- `+1` / `-1`: `1×1` unidad (`50×50 px`).

### B. Signos de Bordes y Área (`TileSignFactory.cs` y `AlgebraTile.cs`)
En `AlgebraTile`, el constructor inicializa `SetDimensions(right, top)` y `AreaSign = HorizontalSign * VerticalSign`. Al llamar a `Rotate()` (giro horario de 90°), se rotan `Top -> Right -> Bottom -> Left`, se invierte `Size` `(Size.Y, Size.X)` y se permutan `(HorizontalSign, VerticalSign)`.

Distribución inicial exacta en `TileSignFactory.cs`:
- **Piezas positivas (`CreatePositiveXSquared`, `CreatePositiveX`, `CreatePositiveUnit`):**
  - `Top`: `+` (`EdgeSign.Positive`), `Right`: `+` (`EdgeSign.Positive`)
  - `Bottom`: `-` (`EdgeSign.Negative`), `Left`: `-` (`EdgeSign.Negative`)
  - *(Coincide con la regla enseñada en `GameManager.NotebookTutorialLines`: "arriba/derecha verde (+), abajo/izquierda rojo (-)").*
- **Piezas negativas `X` y `X²` (`CreateNegativeX`, `CreateNegativeXSquared`):**
  - `Top`: `-`, `Bottom`: `-`, `Left`: `+`, `Right`: `+`
- **Unidad negativa (`CreateNegativeUnit`):**
  - `Top`: `+`, `Bottom`: `+`, `Left`: `-`, `Right`: `-` (`AreaSign == -1` porque `Right` es `-` y `Top` es `+`).

### C. Reglas de Adyacencia y Validación (`GeometryValidator.cs` y `Board.cs`)
1. **`HasCompatibleEdges`:** Valida cada contacto de bordes cuando **al menos una de las dos piezas es `Unit`** (`involvesUnit`). En `GetEdgeSign`:
   - Las piezas `Unit` evalúan el borde individual (`Top`, `Bottom`, `Left`, `Right`), por lo que **rotar las unidades** determina si las costuras coinciden (`+` con `+` o `-` con `-`).
   - Las piezas `X` y `XSquared` reportan `EdgeSign.Positive`; `NegativeX` y `NegativeXSquared` reportan `EdgeSign.Negative`.
2. **`ValidateAlgebraicArrangement` (tubería completa):**
   - `HasExpectedTiles`: suma de `+x²` igual a `level.ExpectedXSquared` (con `0` de `-x²`), suma con signo de `+x/-x` igual a `ExpectedX` y suma de unidades igual a `ExpectedUnits` (los Pares Nulos suman `0`).
   - `HasOverlaps`: sin intersecciones (`Tolerance = 0.001f`).
   - `HasCompatibleEdges`: sin conflictos rojo/verde con unidades.
   - `FormsCompleteRectangle`: todas las piezas alineadas a `UNITSIZE` y `occupiedCells.Count == boundingArea` (cero huecos).
   - **Bloque `x²` compacto y en esquina:** validación $O(1)$ por *Bounding Box* (`blockW * blockH == sqAreaSum` y múltiplos del lado de $x^2$), anclado tocando al menos un borde izquierdo/derecho y uno superior/inferior del rectángulo total.
   - **Franjas e intersección:** barras $x$/$-x$ alineadas a lo ancho o alto del bloque $x^2$ (y en `Board.TryCalculateFactors`, sin mezclar $+x$ y $-x$ dentro de una misma franja lateral), y todas las unidades estrictamente dentro del cuadrante opuesto al bloque $x^2$.

---

## 5. Mapa Completo de Archivos y Escenas

### Escenas (`.tscn`) y Controladores de Pantalla
- **[MainMenu.tscn](MainMenu.tscn) + [MainMenu.cs](MainMenu.cs)** (`res://MainMenu.tscn`, escena inicial):
  - Título `TILES GARDEN` (`GetTitleFont()` serif clásico) + subtítulo `Math Fest Fall 2026 Edition` (`GetSubtitleFont()` itálica) sobre `VignetteTop` semitransparente con animación flotante suave (`StartHeroAnimations`).
  - Cicla automáticamente entre los 6 biomas cada `7.0s` (`RepresentativeSeasonLevels = { 1, 6, 11, 16, 21, 26 }`) adaptando fondo y madera de los 5 botones.
  - Botones (`324×40`): `Continuar cosecha (nivel X/30)`, `Mapa de las 6 estaciones`, `Modo infinito (noche de cosecha)`, `Cuaderno de kiwi (reglas)`, `Salir del huerto`.
- **[LevelSelectMap.tscn](LevelSelectMap.tscn) + [LevelSelectMap.cs](LevelSelectMap.cs)** (`res://LevelSelectMap.tscn`):
  - Selector visual de los **30 niveles en 6 estaciones** dispuestos en serpentina (fila 1: `1→5`, `6→10`; fila 2 invertida: `15←11`, `20←16`; fila 3: `21→25`, `26→30`).
  - Cabecera superior con botón tablón de madera estacional `← Volver al Menú` (`BackMenuButton`), título `Mapa de las 6 Estaciones` en negrita (`FontWeight = 800`), bancales redondeados (`CornerRadius = 14` con postes esquineros de madera), sendero de **ramas curvas de árbol con brotes/hojas estacionales** (`DrawBranchPath` y `DrawSeasonalTwig`), nodos estilo **rodaja de tronco tallada con brote** (`DrawFarmLogNode`) y **letreros de madera clavados** en los hitos (`1: Tutorial`, `16: Par Nulo`, `26: ax²+bx+c`, `30: Final`), más barra inspectora inferior con el botón de tablón verde `Sembrar Nivel X`.
- **[Main.tscn](Main.tscn) + [Main.cs](Main.cs)** (`res://Main.tscn`):
  - HUD superior: clúster izquierdo (`MenuButton`, `ResetButton`, `RotateButton`, `HintButton` *"Consejo Kiwi"*), tarjeta central (`ExpressionLabel` + `StageBadgeLabel`) y clúster derecho (`CheckButton` *"Comprobar Cosecha"*, `NextLevelButton` *"Siguiente Nivel"*).
  - Banner inferior al HUD `InstructionsLabel` para guía y diagnósticos semánticos por color (neutro, error, éxito, trueque).
  - Área central dividida 70/30 en `GameplaySplitRow`:
	- Izquierda: tablero `Board` (cuadrícula simétrica **`16×9`** con `UNITSIZE = 50f`, `20 px` de margen horizontal y `14 px` vertical) con spawn inicial centrado al iniciar/reiniciar.
	- Derecha: panel fijo `BarterStandPanel` (`252 px`, diseño único artesanal de madera y pergamino **"Puesto de Trueque"** con subtítulo de Mr. Puffs) con 1 columna espaciosa de botones tablón de madera e iconos `.svg` (`Par Nulo (+x / -x)`, `Pedir +x`, `Pedir -x`, `Devolver préstamos` — deshabilitado cuando no hay préstamos), separador de madera, plaquita grabada `SignRulePlaque` (ley de bordes `+`/`-` y atajo `[R]`) y barra rápida de sesión `SessionQuickRow` (`MapQuickButton` `"Mapa"` y `MuteToggleButton` `"Sonido: ON/OFF"`). Sin tarjeta de Kiwi ni balanza/diagnóstico en vivo que rompan el descubrimiento.
  - Incluye también `DialogueBox`, `BiomeController` y `BgmPlayer`. *(Nota: `LoanDrawer.cs` se conserva en disco por compatibilidad, aunque `Main.tscn` usa ya la sección integrada en `BarterStandPanel`).*
- **[DialogueBox.tscn](DialogueBox.tscn) + [DialogueBox.cs](DialogueBox.cs)** (`res://DialogueBox.tscn`):
  - Cuadro RPG reutilizable con atenuador opcional (`cinematic`), retrato con animación de entrada, placa coloreada por hablante (`Speakers`), efecto máquina de escribir con un único `Tween` y variación de tono determinista por ángulo áureo (`GoldenAngle`). Bloquea interacciones del tablero mientras `IsActive == true`.

### Sistemas, Datos y Estética (`.cs` / `.tres`)
- **[GameManager.cs](GameManager.cs):** Gestor estático de estado de sesión (`GameMode.Story` / `GameMode.Endless`), currículo curado `StoryCurriculum` de 30 niveles (`TotalStoryLevels = 30`, `LevelsPerBiome = 5`), formateo de ecuaciones y factores, diálogos narrativos (`StoryDialogues` en niveles `1, 6, 11, 16, 21, 26`) y `NotebookTutorialLines`. *Nota: actualmente el progreso (`HighestStoryLevelUnlocked`, `EndlessStreak`, `BestEndlessStreak`) vive en memoria de sesión y no se persiste en disco.*
  - **Estación 1 (1–5, `spring` — *Primavera Florida*):** Mónicos positivos simples.
  - **Estación 2 (6–10, `summer` — *Verano Dorado*):** Mónicos positivos amplios.
  - **Estación 3 (11–15, `autumn` — *Otoño Brumoso*):** Factores dobles negativos `(-a)(-b) = +ab`.
  - **Estación 4 (16–20, `burrow` — *Madriguera del Bosque*):** Signos mixtos y **Par Nulo (+x / -x)** con Mr. Puffs.
  - **Estación 5 (21–25, `winter` — *Helada Invernal*):** Diferencias de cuadrados ($x^2 - a^2$) y simétricos.
  - **Estación 6 (26–30, `festival` — *Festival de la Cosecha*):** Polinomios no mónicos $ax^2 + bx + c$ ($a > 1$).
  - **Modo Infinito (`endless_twilight` — *Noche de Cosecha*):** Delega en `LevelGenerator.cs` acotando factores por seguridad geométrica.
- **[LevelGenerator.cs](LevelGenerator.cs):** Generador procedimental ponderado para Modo Infinito (mónicos `1-5`, hasta `a=2` en `6-15`, y hasta `a∈{2,3,4}` desde `16+`).
- **[AudioManager.cs](AudioManager.cs)** (Autoload registrado en `project.godot`): Pool circular de 16 `AudioStreamPlayer` para superposición polifónica sin cortes de colas de reverberación, con caché $O(1)$ e historial anti-repetición doble `(Last, Prev)` en `PlayRandomVariant` para variaciones suaves de registro grave-medio (`C3–E4`, `130–330 Hz`, *Animal Crossing* + *Monument Valley* sobre madera afelpada, kalimba/Rhodes suave, *pad* cálido y cámara FFT íntima con tolerancia tonal `0.006f` en tablero / `0.008f` en clics: `sfx_tile_place_1..4`, `sfx_tile_snap_1..4`, `sfx_tile_pickup_1..4`, `sfx_tile_rotate_1..4`, `sfx_ui_click_1..4`, `sfx_marquee_select_1..3`, trueques `1..3`, errores, cosecha `sfx_harvest_success_1..3`, `sfx_next_level_1..2`, `sfx_campaign_finale`, `sfx_audio_toggle`; manteniendo `sfx_ui_hover` intacto), doble reproductor BGM con *crossfade* (`0.6s`) y detección automática multi-pista (`bgm_{id}.*`, `bgm_{id}_1..3.*` en `.ogg`, `.mp3` o `.wav`), más control global de silencio (`ToggleMute` / evento `MuteChanged`).
- **[BiomeController.cs](BiomeController.cs):** Define `StoryBiomes` + `EndlessTwilightBiome`, realiza transiciones suaves de color/fondo (`bg_{id}.png`), emite partículas procedurales `CpuParticles2D` propias por estación y delega la música estacional a `AudioManager.PlayBiomeBgm`.
- **[WarmPasturePalette.cs](WarmPasturePalette.cs) y [WarmPastureTheme.tres](WarmPastureTheme.tres):** Paleta **"Pradera Cálida"**, jerarquía de botones HUD (`Primary`, `Secondary`, `Tertiary`, `Disabled`), tipografías, `AttachButtonJuice` (con `playDefaultClick` configurable para evitar doble sonido en botones con firma exclusiva), generador $O(1)$ de tablones de madera redondeados `CreateWoodPlankStyleBox` (`RoundedBoxSdf` con `cornerRadius = 9.5f`, 3 listones sin clavos, variantes estacionales, verde cosecha, nogal-ciruela de Mr. Puffs `ApplyBarnabyWoodPlankButtonTheme` y abedul claro `ApplyWeatheredWoodPlankButtonTheme`, incluyendo estado `disabled`), iconos vectoriales cacheados (`CropIconCache` vía `GetCropIconTexture` / `GetNullPairIconTexture`) y `GetTileCropTexture`.
- **[Board.cs](Board.cs):** Mecánica completa del tablero:
  - Arrastre individual (`DragThreshold = 12f`), imán de cuadrícula simétrica (`SnapToGrid`, `GetGridRect`) con ajuste seguro ante redimensionado (`OnBoardResized`) y vista previa verde/roja.
  - **Selección múltiple por arrastre (*Marquee*)** al arrastrar en espacio vacío (`selectedTiles`) y arrastre en bloque (`StartFloatingGroup`, `ClampGroupDelta`, `TryPlaceFloatingGroup`).
  - **Rotación** por doble clic, aro superior (`RotateHandle`) o botón `Rotar Pieza` (solo selección individual, con giro visual suave de 90°). Clic derecho cancela arrastre o limpia selección.
  - **Vida y movimiento táctil cero-GC (`_Process` / `_Draw`):** estado visual `TileVisualAnim` por pieza (brote escalonado *pop-in*, *drag lift & sway* al mover, *squash-and-stretch* al plantar, vibración de cosecha izquierda→derecha y brisa sutil en reposo sin alterar coordenadas matemáticas), más pools fijos $O(1)$ `GridRipple[12]` (ondas al plantar/cosechar) y `BoardMote[48]` (motitas de tierra/hoja/chispas doradas), resalte suave de celda bajo el cursor y haz solar diagonal lento sobre la cuadrícula.
  - **Distinción sonora inteligente al soltar:** `CheckPlacementHasGoodSnap` distingue colocación libre (`sfx_tile_place_1..3`) de encaje en costura compatible o silueta (`sfx_tile_snap_1..3`).
  - Renderizado por capas: cuadrícula, **silueta holográfica** punteada verde (`ActivateHologramBlueprint`, activa al inicio en `1, 16, 26` o al pulsar `Consejo Kiwi`), sombra flotante, parcela + textura de cultivo, costuras de borde `+`/`-`, costuras magnéticas/conflictos en tiempo real, cartelito matemático (centrado en `±x²` y en esquina inferior derecha para `±x`/`±1`) y factores sobre el rectángulo validado con reposicionamiento anti-recorte.
  - **Tutorial guiado** paso a paso en niveles `1`, `16` y `26`, diagnóstico progresivo en `ValidateConstruction`, evento `TelemetryChanged` (`BoardTelemetry`) para el panel derecho, estante dinámico desde la derecha en `TryFindFreePosition` y conexión completa con `AudioManager`.

---

## 6. Directrices Estéticas Consolidadas (NO revertir sin orden explícita)

1. **Botones del Menú Principal (`MainMenu` + `WarmPasturePalette`):**
   - Deben ser **tablones de madera (`StyleBoxTexture`)** clásicos de 3 listones **sin clavos ni remaches** (`DrawPlankRivet` eliminado), con esquinas redondeadas moderadas (`cornerRadius = 9.5f` en `220×42`).
   - Los 5 botones comparten **exactamente el mismo color** en cada instante y cambian de tono suavemente según la estación del fondo (`ApplySeasonalWoodPlankButtonTheme`).
   - Texto en **negrita** (`GetMenuPlankBoldFont()`), en *Sentence case / inicial mayúscula*, con color crema-dorado `Color(1.0f, 0.96f, 0.84f, 1.0f)` y contorno `Color(0.22f, 0.12f, 0.06f, 1.0f)` idéntico al título `TILES GARDEN`.
   - Mantener la franja superior translúcida `VignetteTop` detrás del título y el contraste entre título Serif (`GetTitleFont()`) y subtítulo itálico (`GetSubtitleFont()`).
2. **Cultivos en Piezas (`GetTileCropTexture` y `assets/tiles/`):**
   - Activos `.svg` oficiales creados por el equipo (`dirt_tile.svg` como parcela base abajo y los 6 cultivos vectoriales encima), compilados en 8 texturas `3×` nítidas:
	 - **Kiwi (Positivos):** `+x²` = 4 sandías (`watermelon.svg`, `tile_pos_x2.png`), `+x` = 3 zanahorias (`carrot.svg`, `tile_pos_x_h.png` / `tile_pos_x_v.png`), `+1` = 1 papa (`potato.svg`, `tile_pos_unit.png`).
	 - **Mr. Puffs (Negativos):** `-x²` = 4 melones (`melon.svg`, `tile_neg_x2.png`), `-x` = 3 yucas (`cassava.svg`, `tile_neg_x_h.png` / `tile_neg_x_v.png`), `-1` = 1 betabel (`beet.svg`, `tile_neg_unit.png`).
   - **Regla crítica de rotación:** Rotar un rectángulo `+x` o `-x` debe cambiar entre su sprite horizontal (`_h`) y vertical (`_v`) manteniendo exactamente el mismo cultivo y perspectiva derecha (zanahoria sigue siendo zanahoria, yuca sigue siendo yuca).
3. **Fondos y Partículas (`BiomeController.cs`):**
   - Conservar los fondos ilustrados actuales en `assets/backgrounds/bg_*.png` y las partículas climáticas procedurales actuales; el usuario descartó expresamente reemplazos alternativos.
4. **Mapa de las 6 Estaciones (`LevelSelectMap`):**
   - Conservar cabecera en negrita, bancales con esquineros de madera (`CornerRadius = 14`), ramas orgánicas con brotes estacionales, nodos tipo rodaja de tronco tallada, letreros de madera en hitos (`1, 16, 26, 30`) y botones con estilo tablón de madera.

---

## 7. Inventario de Activos y Notas Operativas

- `assets/backgrounds/`: `bg_spring.png`, `bg_summer.png`, `bg_autumn.png`, `bg_burrow.png`, `bg_winter.png`, `bg_festival.png`, `bg_endless_twilight.png`.
- `assets/tiles/`: 7 `.svg` fuente (`dirt_tile.svg`, `watermelon.svg`, `melon.svg`, `carrot.svg`, `cassava.svg`, `potato.svg`, `beet.svg`) + 8 `.png` compuestos (`tile_pos_x2.png`, `tile_neg_x2.png`, `tile_pos_x_h.png`, `tile_pos_x_v.png`, `tile_neg_x_h.png`, `tile_neg_x_v.png`, `tile_pos_unit.png`, `tile_neg_unit.png`).
- `assets/characters/`:
  - `kiwi/`: fuente vectorial `kiwi_asset.svg` + retratos PNG rasterizados con margen (`560×648`): `kiwi_happy.png`, `kiwi_cheer.png`, `kiwi_thinking.png`. *(En fase de prueba; originales respaldados en `scratch/old_characters_backup/kiwi/`).*
  - `zarigueya/` (**Mr. Puffs**): fuente vectorial `mr_puffs.svg` + retratos PNG rasterizados con margen (`560×648`): `zarigueya_neutral.png`, `zarigueya_pleased.png`, `zarigueya_smug.png`. *(En fase de prueba; originales respaldados en `scratch/old_characters_backup/zarigueya/`).*
- `assets/audio/sfx/`: 60 efectos `.wav` (`44100 Hz`, 16-bit PCM mono, 57 re-armonizados en registro grave-medio suave entre `-7.00` y `-10.50 dB` con ataque acolchado de `15 ms`, filtro paso-bajo triple `950–1350 Hz`, centroides espectrales `< 335 Hz` y cámara FFT íntima `230–1250 ms` + 3 archivos preservados): `sfx_tile_place_1..4` (y base), `sfx_tile_snap_1..4` (y base), `sfx_tile_pickup_1..4` (y base), `sfx_tile_rotate_1..4` (y base), `sfx_ui_click_1..4` (y base), `sfx_marquee_select_1..3` (y base), `sfx_loan_null_pair_1..3` (y `sfx_loan_trade`), `sfx_loan_pos_x_1..3`, `sfx_loan_neg_x_1..3`, `sfx_loan_return`, `sfx_check_error_1..2` (y base), `sfx_harvest_success_1..3` (y base), `sfx_next_level_1..2` (y `sfx_level_complete`), `sfx_campaign_finale`, `sfx_audio_toggle`, `sfx_ui_back`, `sfx_map_launch`, `sfx_board_reset`, `sfx_hint_hologram`, `sfx_tile_invalid`; conservando intactos `sfx_ui_hover` y los blips de voz (`sfx_dialogue_kiwi`, `sfx_dialogue_zarigueya`).
- `assets/audio/bgm/`: Contiene `.gitkeep`; listo para soltar canciones `bgm_main_menu.*` o `bgm_{id}.*` / `bgm_{id}_1..3.*` (`.ogg`, `.mp3` o `.wav`). `AudioManager` rotará las variantes automáticamente por estación con *crossfade*.
- `assets/fonts/`: No incluida en disco actualmente; `WarmPasturePalette` busca `title_font.ttf`, `equation_font.ttf` y `ui_bold.ttf`, haciendo fallback automático a fuentes del sistema (`SystemFont`).
