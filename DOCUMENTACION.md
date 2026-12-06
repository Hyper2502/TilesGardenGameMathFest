# Tiles Garden — Documentación Técnica y de Módulos

**Tiles Garden (Math Fest Fall 2026 Edition)** es un videojuego educativo de acertijos matemáticos desarrollado en **Godot 4.7 (.NET / C#)**. El jugador resuelve factorizaciones de polinomios cuadráticos (`ax² + bx + c = (αx + A)(βx + B)`) acomodando parcelas agrícolas de colores y bordes compatibles hasta formar un único rectángulo completo sin huecos.

---

## Estructura de carpetas del proyecto

- **`scenes/`**: Escenas principales de Godot (`.tscn`) correspondientes al menú principal, mapa de niveles, tablero de juego, cuadro de diálogo y modal de perfiles.
- **`scripts/`**: Código fuente en C# organizado por responsabilidad:
  - **`scripts/core/`**: Estado global de sesión, currículo de niveles, generador procedural de retos y persistencia en disco.
  - **`scripts/gameplay/`**: Modelo de piezas algebraicas, validación geométrica/algebraica y lógica interactiva del tablero.
  - **`scripts/visuals/`**: Controlador de biomas, ornamentación animada sobre la interfaz, paletas estacionales y generación de texturas de botones e íconos.
  - **`scripts/ui/`**: Controladores de escenas, mapa de progresión, cuadros de diálogo y gestión de perfiles Arcade.
  - **`scripts/audio/`**: Sistema global de efectos de sonido (SFX) y música ambiental (BGM) con transiciones suaves.
- **`themes/`**: Tema visual base (`WarmPastureTheme.tres`) compartido entre las interfaces.
- **`assets/`**: Recursos gráficos, tipografías y audio del juego:
  - **`assets/backgrounds/`**: Ilustraciones por bioma para el menú principal (`bg_menu_*.png`) y el tablero de juego (`bg_level_*.png`).
  - **`assets/map/`**: Los 6 paneles verticales ilustrados de escenario (`map_panel_1_spring.png` a `map_panel_6_celestial.png`), sobre los cuales `LevelSelectMap.cs` dibuja el camino empedrado procedural HD.
  - **`assets/tiles/`**: Cultivos y parcelas ilustradas adaptadas a cada uno de los 6 biomas y al Modo Infinito.
  - **`assets/characters/`**: Retratos expresivos de los personajes (*Kiwi* y *Mr. Puffs*).
  - **`assets/audio/`**: Música de fondo por bioma (`bgm/`) y efectos táctiles con variantes aleatorias (`sfx/`).
  - **`assets/fonts/`**: Tipografía variable *Nunito* utilizada en encabezados e interfaz.
  - **`assets/icon/`**: Ícono representativo de la aplicación (`.png` y `.ico`).
  - **`assets/originals/`**: Respaldo de los archivos vectoriales originales base (cabaña base, textura de tierra y cultivos originales).
- **`export/`**: Carpeta reservada para el ejecutable compilado para distribución independiente en Windows.

---

## Guía de módulos (C#)

### 1. Núcleo, Progresión y Datos (`scripts/core/`)

- **`GameManager.cs`**  
  Administra el estado global de la partida activa (`Story` o `Endless`), el nivel actual, la racha en curso en Modo Infinito y el currículo fijo de los **50 niveles** del Modo Historia repartidos en **6 biomas** (8 niveles por estación del 1 al 40 y 10 pruebas maestras del 41 al 50 en *Santuario Celestial*). Controla además el **desbloqueo secuencial progresivo** (`1 → 50`, restringiendo `IsLevelUnlocked` y clampeando accesos salvo en Modo Profesor) y mantiene en memoria RAM el estado efímero de sesión docente (`IsAdminMode`), verificando la contraseña mediante **BCrypt** (`BCrypt.Net-Next`, *work factor* 11) con bloqueo temporal tras 5 intentos fallidos vía `IAdminAuthService`, sin almacenar contraseñas ni hashes en texto plano.

- **`ProfileContracts.cs`** *(Contratos extensibles y persistencia compatible Web)*  
  Define las interfaces desacopladas para futura integración con plataformas educativas y exportación Web (`IExternalIdentityProvider`, `IProfileStorageService`, `ExternalUserIdentity`), junto con `LocalIdentityProvider` y `GodotUserFileStorageService`, que persiste de forma estrictamente monohilo usando `Godot.FileAccess` sobre `user://tiles_garden_save.json` para exportación Web/CDN.

- **`SaveManager.cs`**  
  Gestiona los perfiles de jugador, el progreso individual (`HighestStoryLevelUnlocked`, `LastPlayedStoryLevel`, `StoryCompleted`), metadatos de auditoría (`OriginSource`, `CreatedAtUtc`, `UpdatedAtUtc`, `CreatedByExternalId`, `CreatedByExternalName`), banderas de aula (`LockProfileCreation`, `SingleStudentProfileMode`) y el Salón de la Fama del Modo Infinito delegando la lectura/escritura en `SqliteProfileRepository` (escritorio) o `ProfileContracts.cs` (Web).

- **`AlgebraLevel.cs`**  
  Estructura inmutable que describe un reto cuadrático a partir de sus factores `(αx + A)(βx + B)`. Expone tanto los coeficientes expandidos (`ExpectedXSquared`, `ExpectedX`, `ExpectedUnits`) como las cantidades iniciales de piezas y factores esperados.

- **Arquitectura Clean (`src/` y `tests/`)**  
  La lógica de dominio (`TilesGarden.Domain`), las estrategias de nivel (`StoryLevelGenerationStrategy` / `EndlessLevelGenerationStrategy`), la fábrica de piezas (`AlgebraTileFactory`), la persistencia local **EF Core 8 SQLite** (`SqliteProfileRepository`) y las pruebas **xUnit** (`TilesGarden.Tests`) residen en `src/` y `tests/`, permitiendo ejecución 100% offline/local en escritorio y futura exportación Web local.

---

### 2. Jugabilidad, Piezas y Verificación (`scripts/gameplay/`)

- **`GeometryValidator.cs`** *(Confirmación y verificación matemática)*  
  Es el módulo encargado de validar si las piezas colocadas sobre la parcela forman una factorización correcta. Ejecuta una verificación escalonada y determinista (`Validate`) que retorna un `ValidationReport` con los factores horizontales y verticales o el motivo exacto del fallo (`ValidationFailureReason`):
  1. Comprueba que el tablero no esté vacío y descarta traslapes (`HasOverlaps`).
  2. Evalúa el sistema híbrido de **bordes reales rotables + fusión interna `±1`** (`HasCompatibleEdges` / `DiagnoseEdgeConflict` / `ResolveUnitPolarizations`):
     - Los bloques `±x²` muestran signo `+` en sus cuatro bordes y conectan con barras `±x` u otras piezas cuyo borde en contacto coincida en signo.
     - Las barras `±x` exponen su signo (`+` verde / `-` azul o rojo según el bioma) en sus cuatro lados y validan coincidencia real de signo tanto con otras barras como con cuadritos `±1` en cualquier lado de contacto.
     - Las unidades `±1` conservan bordes reales rotables manualmente con `[R]` o doble clic (`+1` Modelo A2 clásico: `Top=+`, `Left=+`, `Bottom=-`, `Right=-`; `-1`: `Top=+`, `Bottom=+`, `Left=-`, `Right=-`), exigen coincidencia real estricta en los bordes que tocan piezas `±x` o `±x²`, validan consistencia algebraica por ejes contra esquinas mixtas (`HasAxisSignConflict`) y **anulan cualquier restricción/costura interna entre unidades del mismo signo (`±1 ↔ ±1`)**.
  3. Valida el balance algebraico neto de bloques `+x²`, barras `x` y unidades (`HasExpectedTiles`), permitiendo Pares Nulos `(+x) + (-x) = 0`.
  4. Comprueba alineación en cuadrícula y ausencia total de huecos mediante conservación exacta de área en O(n) (`FormsCompleteRectangle`).
  5. Exige que los bloques `+x²` integren un sub-rectángulo compacto anclado en una esquina, que las barras `x` se alineen en franjas consistentes por signo y que las unidades cierren la esquina opuesta.

- **`AlgebraTile.cs`**  
  Representa una baldosa/cultivo individual en el tablero con posición, tamaño, bandera de préstamo (`IsLoaned`), signos en los cuatro bordes (`Top`, `Bottom`, `Left`, `Right`) y signos direccionales (`HorizontalSign`, `VerticalSign`). Su método `Rotate()` rota 90° dimensiones, bordes y orientación en barras `±x`, unidades `±1` y grupos rectangulares.

- **`TileSignFactory.cs`**  
  Fábrica estática que instancia cada tipo de baldosa (`+x²`, `-x²`, `+x`, `-x`, `+1`, `-1`), configurando `+1` en el Modelo A2 clásico (`Top=+`, `Left=+`, `Bottom=-`, `Right=-`) y `-1` (`Top=+`, `Bottom=+`, `Left=-`, `Right=-`).

- **`Board.cs`**  
  Controla toda la interacción física y visual sobre la parcela jugable: generación y distribución inicial de piezas, ajuste automático entre cuadrícula de `50 px` (`16 × 9`) y `40 px` (`20 × 11`), selección individual o por recuadro (*marquee*), arrastre con imán inteligente, rotación de barras `±x` y rotación sobre su propio eje para grupos exclusivos de unidades `±1` (`RotateSelectedGroup`), doble clic, manija circular o tecla `[R]`, Puesto de Trueque (Pares Nulos atómicos, préstamo y devolución de barras `x`), proyección de silueta guía (*Pista*), verificación contra `GeometryValidator`, franjas de signo suavizadas (`3.2 px`), ocultamiento de costuras internas `±1 ↔ ±1` y bordes libres en unidades acopladas, y marco Arcade con llamas ingletadas a 45° en el Modo Infinito.

---

### 3. Sistema Visual y Ambientación (`scripts/visuals/`)

- **`BiomeController.cs`**  
  Define los perfiles visuales completos (`BiomeProfile`) de los 6 biomas de Historia (*Pradera Primaveral*, *Jardín de Sakura*, *Cañón del Ámbar*, *Gruta Bioluminiscente*, *Glaciar Invernal*, *Santuario Celestial*) y del Modo Infinito (*Forja de Obsidiana*). Carga las ilustraciones de fondo de menú o nivel, aplica paletas cromáticas a tarjetas/botones/tablero con transiciones suaves y configura el sistema de partículas climáticas (`CpuParticles2D`: pétalos, flores de cerezo, hojas de otoño, esporas bioluminiscentes, copos hexagonales, destellos dorados y ascuas nocturnas).

- **`BiomeLivingChrome.cs`**  
  Capa ligera de dibujo vectorial animado (`_Draw` sin asignaciones por cuadro) montada sobre el HUD de juego. Añade detalles orgánicos específicos de cada bioma alrededor de los paneles y botones superiores (brotes verdes, ramas de cerezo, cristales de ámbar, zarcillos bioluminiscentes, escarcha, aureolas con rayos de Zeus redondeados al `corner_radius` real en el Olimpo y marcos/llamas de fuego redondeadas siguiendo las esquinas en Modo Infinito).

- **`WarmPasturePalette.cs`**  
  Centraliza colores de marca, bordes `+`/`-` suavizados adaptados por bioma (`GetEdgeColor` / `UsesBlueNegativeEdge`: azul pastel `NegativeEdgePastelBlue` en *Pradera*, *Sakura*, *Ámbar* y *Forja Nocturna*; rojo suave `NegativeEdge` en *Gruta*, *Glaciar* y *Olimpo*), fuentes tipográficas (`Nunito-Variable.ttf` y tipografía serif del título), cachés de texturas e íconos, y generadores procedurales SDF con supersampling `2x2` SSAA y mipmaps: tablones de madera estacionales, placa de sesión docente verde salvia (`ApplyProfessorSessionBadgeTheme` reutilizando `CreateMainMenuProfilePlaqueStyleBox`), nubes olímpicas amplias a resolución `2×` con núcleo rectangular redondeado (`TopHudCloudSdf` / `CreateTopHudButtonStyleBox` a `136×48` lógicos), atlas HD de medallones, candado botánico, insignia `✓`/`★`, pin del mapa y catálogo estilizado de losas/piedras adaptativas por bioma (`GetMapRoadStoneTexture` / `GetMapRoadAccentTexture`).

---

### 4. Escenas e Interfaz de Usuario (`scripts/ui/`)

- **`MainMenu.cs`** *(Escena `scenes/MainMenu.tscn`)*  
  Pantalla de título. Rota periódicamente entre los 5 fondos de casa correspondientes a las estaciones terrenales, adapta los botones de madera al fondo activo, oculta el botón salir cuando corre en navegador Web e incorpora los activadores ocultos de **Modo Profesor** (`Ctrl + Shift + P`, `Alt + Shift + P`, palabra clave silenciosa `"prof"`, y pulsación sostenida de `3.0 s` o `Alt + Doble Clic` dirigidos por eventos sobre el área completa de `HeroTitleGroup`), mostrando la placa superior `Modo profesor  •  Salir` al iniciar sesión docente, además de permitir continuar desde el último nivel desbloqueado/jugado, abrir el tutorial o gestionar el Salón Arcade.

- **`LevelSelectMap.cs`** *(Escena `scenes/LevelSelectMap.tscn`)*  
  Mapa vertical desplazable en curva sinusoidal del Nivel 1 (abajo) al Nivel 50 (arriba) sobre los 6 paneles ilustrados de escenario. Dibuja una sola vez en su capa estática (`_staticNodesCanvas`, `StaticDrawCount == 1`) el **camino de piedra estilizado HD** (`DrawStylizedStoneRoad`: cinta continua `ArrayMesh` sin costuras con sombra, bordillo, mortero cóncavo, plazas en los extremos y mosaico de losas convexas `2×2` SSAA y detalles orgánicos adaptados a los 6 biomas) junto con los medallones e insignias HD (`128×128` y `64×64` SSAA `2×2`: completado con `✓`, hito con estrella dorada `★`, activo disponible y bloqueado en piedra tallada con candado botánico). Bloquea niveles no desbloqueados tanto en el selector como al intentar iniciar partida y oculta spoilers de ecuación/respuesta en **Modo Estudiante**. Al autenticar **Modo Profesor** (incluyendo atajos `Ctrl/Alt + Shift + P`, `"prof"`, pulsación sostenida `3.0 s` o `Alt + Doble Clic` sobre el panel inferior `BottomInspectorCard`), muestra la placa `Modo profesor  •  Salir`, desbloquea visualmente los 50 niveles y restaura la vista previa completa con ecuación y respuesta factorizada en el panel inferior.

- **`AdminAuthModal.cs`**  
  Modal centrado de autenticación docente diseñado con la estética nativa de pergamino (`#FAF5E8`), borde cálido de madera (`#7C502D`), título `"Modo profesor"`, campo enmascarado con `Secret = true`, bordes en café claro (`#CCA680` / `#A8774C`), cursor parpadeante oscuro visible (`#3D2718`), botones centrados en café (`"Cancelar"` y `"Ingresar"`), atajos `Enter`/`Escape` y animación de sacudida ante clave incorrecta, junto con la placa superior sencilla `Modo profesor  •  Salir`. Verifica las credenciales exclusivamente en RAM mediante el hash configurado en `GameManager`.

- **`Main.cs`** *(Escena `scenes/Main.tscn`)*  
  Orquesta la pantalla principal de juego conectando HUD superior (dimensionando botones a `136×48` en bioma `"celestial"` para dar respiro a las nubes del Olimpo y `122×42` en los demás biomas), tablero (`Board`), panel lateral *Puesto de Trueque* con leyenda dinámica de bordes (`"● Azul (-)"` o `"● Rojo (-)"`), banner de instrucciones, botones de navegación, modal Arcade en Modo Infinito, cuadro de diálogo (`DialogueBox`) y adaptaciones cromáticas emitidas por `BiomeController`.

- **`DialogueBox.cs`** *(Escena `scenes/DialogueBox.tscn`)*  
  Cuadro de diálogo narrativo y tutorial con retrato expresivo del personaje (*Kiwi* o *Mr. Puffs*), placa de nombre teñida dinámicamente, efecto máquina de escribir con sílabas sonoras y avance mediante clic o teclado (`Enter` / `Espacio`).

- **`ArcadeProfileModal.cs`** *(Escena `scenes/ArcadeProfileModal.tscn`)*  
  Ventana modal del *Salón Arcade* con aislamiento por defecto en **Modo Estudiante** (permite consultar el Salón de la Fama Top 8, ver el perfil activo y crear un nuevo perfil sin PIN si la política del aula lo permite, ocultando la lista completa de otros jugadores, botones de borrado y resets globales). En **Modo Profesor**, habilita la gestión completa del aula: conmutar/eliminar cualquier perfil, abrir la **Ficha de Auditoría (`•••`)** con identificador, origen (`Local`/`SCORM`), fechas y alertas por múltiples cuentas, reiniciar racha/tabla y configurar las políticas `LockProfileCreation` y `SingleStudentProfileMode`.

---

### 5. Audio (`scripts/audio/`)

- **`AudioManager.cs`**  
  Autoload global que garantiza el título limpio `"Tiles Garden"` en la ventana nativa mediante `DisplayServer.WindowSetTitle`, gestiona un pool circular de 16 canales para efectos de sonido táctiles (sin cortes ni saturación al arrastrar o rotar piezas rápidamente), selecciona variantes aleatorias en O(1) evitando repetir las dos últimas tomas y controla la reproducción musical entre escenas con crossfade entre dos reproductores y bucle sin costuras para pistas WAV (PCM y QOA).

---

## Guardado de progreso y ejecución independiente

- **Archivo de progreso:** En escritorio persiste mediante **EF Core 8 Code-First** en `tiles_garden.db` (SQLite, ubicado en `%APPDATA%\Godot\app_userdata\Tiles Garden\tiles_garden.db` en Windows) y conserva respaldo JSON (`user://tiles_garden_save.json`) únicamente para exportación Web.
- **Ejecución sin Godot instalado:** Para ejecutar la versión compilada en cualquier computadora con Windows de 64 bits, distribuya completa la carpeta **`export/Tiles Garden/`** conservando juntos el ejecutable **`Tiles Garden.exe`**, el paquete **`Tiles Garden.pck`** y la carpeta **`data_AlgebraTilesGardenGame_windows_x86_64/`**.
