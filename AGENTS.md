# AGENTS.md — Aula 0

Guía para cualquier agente de IA (y para humanos nuevos en el repo). Está escrita para que puedas trabajar sin preguntar lo obvio. Si algo de aquí contradice el código, **gana el código**: corrige este archivo en el mismo cambio.

## Qué es este proyecto

**Aula 0** es un juego de terror en primera persona (walking sim con sigilo, estilo Backrooms) ambientado en réplicas distorsionadas de la UTEZ. 8 niveles (el último es el CDS), sin combate; los profesores hostiles patrullan, te persiguen y, si te atrapan, reinicias. Proyecto escolar de 7 personas.

- Diseño: [docs/GDD.md](docs/GDD.md) (fuente de verdad; transcripción completa del documento original) · Resumen: [docs/BRIEF.md](docs/BRIEF.md) · Requisitos y estado: [docs/PRD.md](docs/PRD.md)
- Balance y dificultad (decidido 2026-12-01): [docs/PLAN_BALANCEO.md](docs/PLAN_BALANCEO.md). Lo marcado «(en implementación)» aún no está en el código; mientras tanto **gana el código**.
- **Antes de implementar una mecánica o nivel, lee la sección correspondiente del PRD.** Ahí está el estado actual, la definición de «nivel terminado» y las contradicciones conocidas del GDD (§10). Si tu tarea cae en una de esas contradicciones, **no elijas por tu cuenta: pregunta**.

## Stack

- Unity **6000.6.0f1**, URP 17.6, Input System 1.20 (`Assets/InputSystem_Actions.inputactions`), AI Navigation 2.0.14, uGUI.
- C# en un solo ensamblado (`Assembly-CSharp`; **no hay `.asmdef`**). Editor en `Assets/_Project/Scripts/Editor/` (ensamblado `Assembly-CSharp-Editor`).
- Windows 11. El shell por defecto es PowerShell; la ruta del proyecto **tiene un espacio** (`Aula 0`): entrecomilla siempre las rutas.
- Hay `.gitignore` de Unity, pero el repo git aún no se ha inicializado. No hay CI ni build por línea de comandos configurada.

## Estructura

Todo lo del juego vive en `Assets/_Project/`. Lo demás de `Assets/` (`Scenes/SampleScene`, `TutorialInfo`, `Settings`) es plantilla de Unity/URP: no lo toques salvo que la tarea lo pida.

```
Assets/_Project/
  Art/            Materials/ Textures/ Models/ Shaders/ References/   (en su mayoría GENERADO por código, ver abajo)
  Audio/          Ambient/ SFX/ Footsteps/                            (GENERADO por AudioClipGenerator)
  Prefabs/        Player/ Enemies/ Interactables/ Environment/LibraryKit/ Environment/ClassroomKit/
  Resources/      LevelCatalog.asset, Fonts/                          (único uso aceptado de Resources)
  Scenes/         MainMenu/  Levels/Level_NN_Nombre/
  ScriptableObjects/  Missions/ (también aloja los LevelDefinition) Items/ Notes/ Enemies/
  Scripts/        Core AI Audio Interaction Inventory Levels Missions Player UI Editor
  Settings/       PostProcessing/ Rendering/
```

## Estado de los niveles (2026-12-01)

> El juego tiene **8 niveles** (1-7 y el CDS). Las misiones de los niveles 3, 4 y 6 descritas abajo son las **actuales**: cambian con las fases 3 y 4 de [docs/PLAN_BALANCEO.md](docs/PLAN_BALANCEO.md) (§4: una tarea principal + salida). Los **profesores** de los niveles 2, 3, 4, 6 y 8 también cambian (§3.4): las cantidades descritas abajo son las actuales.

- **Nivel 1** (Biblioteca / hub) y **Nivel 2** (Docencia 1) — jugables.
- **Nivel 3** (Docencia 4) — construido con `Level03Builder`; prueba de flujo en verde.
- **Nivel 4** (Cafetería «El Balcón») — construido con `Level04Builder`; prueba de flujo en verde. Plataforma elevada de 25.8 × 22.3 m a 3.5 m; nave alta con columnas de ~10 m y techo de lámina a dos aguas con armaduras y gabletes; banda alta de vidrio azul translúcido; todo en gris; escalera ancha con pretiles de concreto al oeste; 12 mesas largas gris claro con 10 sillas azules; local de cobro café rojizo con toldo azul y refrigeradores con bebidas; árboles frondosos. Acomodo del plano del equipo: barra en L (caja y refrigeradores) y cocina al noreste, cocina industrial al fondo (este), lavamanos con espejo al este y muesca sureste. Misión «paga tu cuenta» (la hoja de no adeudo necesita el sello de la cafetería): juntar 3 tickets al azar (`SignatureSpawner`, brillan con la cámara) → pagarlos en la caja (`CashRegister`, lleva el progreso y sella la hoja al cobrar) → salir por el acceso, trabado hasta pagar. Los 5 equipos ruidosos (`NoisyAppliance`) siguen en la cocina como señuelos (su ruido atrae a los hostiles con `TeacherAI.NotifyLoudNoise`), pero ya no son objetivo: no hay `ApplianceGoal`. 1 hostil (visión 12 m, campo 90°, alerta 1.00, persecución 3.2, investigación 3.5 s, pérdida de vista 3.5 s) + 1 inofensivo; 14 escondites (todas las mesas, tras la barra, alacena y casilleros).
- **Nivel 5** (CECADEC) — `Level05Builder`, edificio real de 2 pisos con minijuego de terminales (`AnomalousTerminal` + `TerminalBreakerPanel`): 3 terminales maestras (2 en PB y 1 en PA), 1 hostil (visión 12 m, campo 90°, alerta 1.00, persecución 3.3, pérdida de vista 3.5 s) + 1 inofensivo. Sin prueba de flujo: se verifica con el informe de construcción (en verde: 3 terminales, 0 inalcanzables) y un recorrido manual (pendiente).
- **Nivel 6** (Rectoría/checkpoint) — construido con `Level06Builder`; misión de leer el registro, recoger el expediente 06-R y sellarlo en Secretaría. Tiene **1 profesor hostil** (decisión del equipo 2026-12-01) y devuelve a la biblioteca al terminar; falta validar en Unity.
- **Nivel 7** (Estacionamiento infinito) — construido con `Level07Builder`. **Infinito y distinto en cada visita**: se genera por bloques alrededor del jugador (`ParkingWorld`). Exterior en hora azul; en lugar de profesores, **1 guardia de seguridad corrompido** (hostil) y **2 guardias inofensivos** (decisión del equipo 2026-11-23, Δ GDD, ver PRD §10 #17).
- **Nivel 8 (CDS) — último nivel del juego** (decisión 2026-12-01). En el código todavía es el **Nivel 10** (`Level10Builder`, `Level_10_CDS`, `levelIndex = 10`) hasta la Fase 5 del plan de balanceo, que lo pasa a `Level08Builder` / `Level_08_CDS`. Construido con `Level10Builder` (layout basado en los croquis reales del CDS); fija la victoria final. **Hoy solo tiene 1 profesor hostil: el Profesor Principal existe como `EnemyDefinition` pero no está en la escena** (Fase 5). Objetivo: 1 hostil + 1 inofensivo + jefe = 3 profesores.
- **Salas de cómputo y Auditorio** — **cancelados** (decisión 2026-12-01). El Nivel 3 ya incluye salas de cómputo y un auditorio.

## Flujo del juego (niveles 1, 2, 3 y 7 descritos aquí)

1. **Menú principal → Nueva partida → elegir dificultad** (`MainMenuController`). La dificultad decide con qué objetos empieza el jugador (`Difficulty.cs`) y, **en todos los niveles**, cómo perciben los profesores, el aguante, la batería y el alcance de la cámara sobre el hostil (ver «Balance y dificultad»; esa parte está en implementación). Equipo inicial:
   - **Fácil:** cámara + linterna + hoja de no adeudo · **Medio:** solo la cámara (con ella los otros dos brillan en verde) · **Difícil:** nada, hay que buscar los tres.
2. **Nivel 1 – Biblioteca (el *hub*, `LevelDefinition.isHub`).** Se reúne el equipo que falta y se usa la cámara. Cumplida la misión, **cualquier puerta** (menos las de cristal de la entrada) es un *portal*: se abre, se cierra de golpe, fundido a negro y empieza el nivel siguiente (`LevelManager.TryUsePortal`). Se recuerda por qué puerta se entró (`SaveData.lastDoorId`).
3. **Nivel 2 – Docencia 1** (`returnsToHub`). Hay 2 profesores hostiles, escondites, y 2 firmas repartidas al azar (pared, suelo o mesa) que **brillan con la cámara**. Al reunirlas reaparece la puerta de salida; al cruzarla se **vuelve a la biblioteca, en la zona de recepción**, mirando al mostrador y sin repetir instrucciones. El punto es dato del nivel (`LevelDefinition.hasReturnPoint/returnPoint/returnYaw`); si un hub no lo define, se usa la sala de la puerta que cruzó (`LevelManager.TryFindReturnSpot`).
4. De vuelta en la biblioteca, cualquier puerta lleva al **nivel siguiente** (`levelsCompleted + 1`). Si esa escena no existe todavía, `LevelManager.GoToLevel` salta al **siguiente nivel construido** del catálogo (p. ej. 3 → 5); solo si no queda ninguno muestra la pantalla provisional de «fin de demostración».
   **Nivel 3 – Docencia 4** (`returnsToHub`). Réplica del edificio real (fuente de verdad: **fotos** del edificio, que mandan sobre el croquis del equipo; el GDD solo dice «variación del ala A»). Medidas de Docencia 1: módulo de 7 m (salones de 7×7), pasillo de 3.2 m, dos plantas; 42×17.2 m. Pasillo único con salones a los dos lados; el jugador aparece en el **vestíbulo** (fachada de vidrio al sur) y la **escalera en U** está justo enfrente, cruzando el pasillo, con barandal rojo (también entre los dos tramos, abiertos) y un **ventanal de piso a techo** detrás que da a un **bosque** (`BuildStairWindow`, `BuildForest`). Abajo: 5 salas de cómputo (bancas largas), auditorio (con el breaker) y baños; al pie de la escalera hay **baños a izquierda y derecha** (puertas en los muros oeste y este del descanso); pasada la escalera, tras un **cancel de vidrio** (sin letrero) que cruza el pasillo (`GlassPartition`), está la zona este: **sala de internet** (cubículos, al sur; pizarrones en los muros laterales y un **ventanal** al fondo que da al bosque del sur, `Ventanal`) y, detrás de los baños, **Soporte técnico** con su propio cancel y una mesa por fuera (`FillSupport`); en el extremo oeste del pasillo hay una **«salida» falsa** (`RandomRoomDoor`) que te manda a un salón al azar. Arriba: 3 salas de cómputo con islas de mesas (CC-6, CC-7 y CC-8; 12 puestos cada una), 3 aulas, oficinas, sala de maestros y baño de docentes en los extremos del pasillo. Puertas internas entre salas contiguas dan rutas de huida. 2 profesores hostiles (uno por planta) y 1 **inofensivo** (`HarmlessTeacherAI`, prefab compartido `Teacher_Harmless`) que sube y baja la escalera. Misión en 3 objetivos: apagar 12 monitores (arriba) → bajar el breaker del auditorio (abajo; `BreakerSwitch`, no hace nada hasta cumplir el objetivo anterior) → salir por la puerta de entrada. Los 12 monitores se eligen **al azar en cada partida**, 4 por sala de entre 36 (`MonitorMissionPicker` + `InteractableCountGoal`), y solo esos **brillan con la cámara** (`CameraRevealable`). Al bajar el breaker hay un **apagón simulado** (`BlackoutController`: Volume `Aula0_Blackout_L03`, paneles y monitores apagados, linterna ×2.5; la luz horneada no se puede apagar) y a los 3 s un chispazo atrae a los hostiles al auditorio (`TeacherAI.NotifyLoudNoise`, `rush`). La puerta de entrada se ve desde el inicio pero está **trabada** hasta el breaker (`LevelExitDoor.requiredObjectiveId`); entonces aparecen las señales verdes. Sustos: hojas que cambian de sitio (`UnseenMover`, una solo con el apagón), sillas que giran y fluorescentes que parpadean fijos en el pasillo alto y el descanso.
   **Nivel 7 – Estacionamiento infinito** (`returnsToHub`). **No tiene bordes ni mapa fijo:** `ParkingWorld` (en la escena, `DefaultExecutionOrder(-1000)`) genera bloques de 34 m alrededor del jugador (radio ~3.1 bloques, ~105 m) y recicla los que quedan a más de ~3.9 bloques: autos, islas, palmeras y luminarias salen de una **reserva de objetos** (no se crean ni destruyen al caminar) y se genera **un bloque por fotograma**. Cada bloque es **determinista** (semilla de la visita + coordenadas): volver a un sitio lo encuentra igual, pero **cada visita usa otra semilla** (`fixedSeed = -1`). Contenido de un bloque: dos hileras dobles de cajones con isla central (guarnición amarilla, luminaria doble LED y palmera de tronco encalado, árbol de hoja ancha o solo pasto, con agave), pasillos en z = 0 y en los bordes; ~14 % de las hileras son **estacionamiento de motos** (líneas amarillas); columnas con **calle** norte-sur o **alameda** de palmeras que no termina; zonas por ruido de baja frecuencia: **normal**, **escasa** (palmeras en cajones) y **anómala** (asfalto hundido, autos hundidos, flotando, cortados, sin ruedas, de pie, estirados, diminutos, «sin cargar»); y, rara vez, **piezas especiales** de bloque entero (`ParkingSetPiece`, nunca dos juntas): plaza de la fuente de la UTEZ (chorro congelado, estructuras rojas, monumento), fuente seca, fuente hundida (solo en zona anómala), fuente desplazada, objetos transportados (casilleros, pizarrón «CUPO: SIN LÍMITE», sillas) y **acceso con muros** (muro de piedra volcánica, terraza con muros rojos, como el estacionamiento real). **Los assets se basan en fotos de los estacionamientos de la UTEZ** (`Level07Builder.Campus.cs`): luminarias LED blancas de poste moderno y cabeza plana, faroles de globo blanco en plazas, palmeras con la base del tronco encalada, árboles de hoja ancha, agaves, guarniciones amarillas, barreras naranjas, tambos, techados de lámina, señal de cruce peatonal y, en la plaza, alas rojas en V, el bloque «2030» y la barda de pilares de piedra con reja roja. El bloque (0,0) es siempre la **pieza de inicio** (puerta suelta de Docencia 1, andador techado, paradero «RUTA UTEZ», fuente incompleta). Las piezas y materiales están en `Prefabs/Level07/L07_ParkingKit.asset` (`ParkingKit`). **Luz en tiempo real, nada horneado** (solo el ambiente del cielo): las luminarias son `LampMarker` sin luz propia; `ParkingWorld` asigna ~16 spots y ~12 puntuales a las más cercanas y dibuja para todas un halo tenue, un charco de luz falso (`Aula0/GroundDecal`) y bruma más cálida; más allá de lo generado no hay halos (`distantHalos` apagado: horizonte oscuro, solo el resplandor verde de la salida) y un asfalto lejano que sigue al jugador (`HorizonFollower`) oculta el borde bajo la niebla. ~4.5 % de los autos normales están estacionados con los faros prendidos. **NavMesh en tiempo de ejecución** alrededor del jugador (±80 m; mismo agente: radio 0.3, altura 2.4, islas < 14 m² descartadas), reconstruido en segundo plano al moverse ~14 m. Misión: **4 firmas, una a la vez** (`ProgressiveSignatureSpawner`): cada una aparece en un `SignatureAnchor` (cofre de un auto, poste, borde de fuente, banca, casillero…) a 45-75 m en una dirección al azar, alcanzable por el NavMesh; brillan con la cámara **hasta 110 m** (la cámara es la brújula); si el jugador se aleja más de 125 m de la firma actual, esta reaparece cerca de él (nunca se pierde). Al tomar la última, `HeadlightGuide`: temblor (luces y halos se atenúan, global `_Aula0HaloDim`), la **salida aparece lejos** (130-170 m, en un bloque aún no generado, girada hacia el jugador; su resplandor verde se ve sobre la niebla) y, mientras el jugador avanza, los autos que miran hacia la ruta del NavMesh **por delante de él** encienden sus faros (se quedan encendidos aunque el bloque se recicle); cerca de la salida se enciende en ola la avenida de autos hasta la caseta y la pluma (`LevelExitDoor` con `requiredObjectiveId`). Enemigos: guardia hostil (`TeacherAI` sin cambios + `GuardVisual` + `GuardRadioSweep`) y 2 inofensivos (`HarmlessTeacherAI`); sus rutas (`DynamicPatrolRoute`) se recolocan en un anillo alrededor del jugador y `GuardLeash` los hace reaparecer fuera de su vista si quedan a más de ~72 m (nunca durante persecución, búsqueda o captura). Escondites: `HideSpot` bajo **camionetas altas** (variante reciclable `L07_Car_SUV_Escondite`, ~45 % de las SUV normales). La captura del guardia muestra un **screamer** (`GuardScreamer`, solo presentación).
5. Ser atrapado reinicia desde el Nivel 1 con el equipo inicial de la dificultad (`SaveSystem.RestartRun`), salvo checkpoint del Nivel 6. **El checkpoint se marca al entrar al Nivel 6** (`SaveSystem.SetCurrentLevel`): desde ahí, ser atrapado (también dentro de Rectoría) reinicia en el Nivel 6 y conserva el equipo. Es el único checkpoint y no se puede desactivar.

## Arquitectura del runtime (lo que importa saber)

Namespaces: `Aula0.Core`, `Aula0.Player`, `Aula0.Interaction`, `Aula0.Inventory`, `Aula0.Missions`, `Aula0.Levels`, `Aula0.AI`, `Aula0.Audio`, `Aula0.UI`, `Aula0.EditorTools`. Un namespace por carpeta de `Scripts/`.

- **Datos como ScriptableObjects.** `LevelDefinition` (índice, escena, misión, `isHub`, `returnsToHub`, textos), `MissionDefinition` (objetivos ordenados por `id`; `completedByItemId` cumple un objetivo si el jugador ya tiene ese objeto), `EnemyDefinition`, `ItemDefinition` (`persists`: si pasa de un nivel a otro; las firmas no), `NoteDefinition`. `LevelCatalog` (en `Resources/`) lista los niveles del juego (8; hoy el asset aún tiene 10 entradas hasta la Fase 5 del plan de balanceo).
- **`LevelManager`** (uno por escena, en `_Systems`, `DefaultExecutionOrder(-900)`): arranca la misión, autoguarda, gestiona portales de la biblioteca, el regreso al hub, el fundido y el reinicio tras captura. Si la escena siguiente no está en Build Settings muestra la pantalla provisional.
- **`SaveSystem`** (estático, JSON en `persistentDataPath/aula0_save.json`): nivel actual, checkpoint, notas **y** `difficulty`, `items` (el equipo pasa de un nivel a otro), `levelsCompleted`, `returnFromLevel`, `lastDoorId`. `PlayerInventory` carga `items` en `Awake`.
- **`MissionManager`**: los objetivos se completan **en orden**; uno disparado antes de tiempo queda diferido. Completar = `MissionManager.Instance.Complete("id")` (un `id` inexistente ahora avisa con `Debug.LogWarning`). Componentes de apoyo: `MissionItemGoal` (reunir N objetos), `ObjectiveGate` (activa/desactiva objetos al cumplir un objetivo), `ObjectiveZone`, `LevelExitDoor`.
- **`GameState`**, **`GameEvents`**, **`SaveSystem`**, **`ScreenFade`** son estáticos. **Todo `static` con estado lleva `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` que lo resetea.** Sigue ese patrón.
- **IA:** `TeacherAI` (`Patrol → Investigate → Chase → Search → ReturnToPatrol → Capture`), `PatrolRoute` (los hijos son waypoints), `LevelNavMesh` (NavMesh horneado en el editor: agente de radio 0.3 m y **altura 2.4 m**, así que los marcos de puerta por donde deban pasar los profesores necesitan más de 2.4 m libres; el marco del kit de la biblioteca solo da 2.1 m, por eso Docencia 1 usa `DoorFrame_Tall`).
- **Colocación aleatoria:** `ItemSpawner` (objetos del Nivel 1; **solo coloca los que el jugador aún no tiene**) y `SignatureSpawner` (firmas del Nivel 2, sobre `ItemSpawnPoint`; la rotación del punto orienta la hoja: plana o pegada a una pared).
- **Interacción:** hereda de `Interactable` y sobreescribe `OnInteract`. `DoorInteractable` tiene el gancho del portal.
- **Pasos por superficie:** `SurfaceTag` (en el suelo o en un grupo padre) elige mármol/alfombra/loseta; su campo opcional `footstepOverride` usa clips propios (el asfalto del Nivel 7) sin tocar la `AudioLibrary` compartida.
- **UI:** se construye **por código** (`UiFactory`, `GameUI`). `BriefingPanel` es deliberadamente mínimo: título, **una frase** (`LevelDefinition.briefingIntro`) y 5 teclas. **No lo llenes de texto.**

## Balance y dificultad (decidido 2026-12-01)

Fuente completa: [docs/PLAN_BALANCEO.md](docs/PLAN_BALANCEO.md). **Estado: decidido, en implementación por fases.** Mientras algo no esté en el código, gana el código.

- **8 niveles; el último es el CDS (Nivel 8).** Salas de cómputo y Auditorio están cancelados.
- **La dificultad afecta a los profesores en todos los niveles** (en implementación, Fase 1). El perfil vive en `DifficultyInfo.Profile` (salvo el alcance de la cámara, que vive en su propio componente) y `TeacherAI` lo aplica sobre los valores de `EnemyDefinition` **sin modificar el asset** (es compartido):

| Parámetro | Fácil | Medio | Difícil |
|---|---|---|---|
| Distancia de visión | ×0.65 | ×1.0 | ×1.25 |
| Distancia a la que nota la linterna | ×0.6 | ×1.0 | ×1.2 |
| Oído | ×0.7 | ×1.0 | ×1.2 |
| Velocidad de alerta | ×0.8 | ×1.0 | ×1.2 |
| Segundos para perder al jugador | ×0.8 | ×1.0 | ×1.2 |
| Segundos de búsqueda | ×0.8 | ×1.0 | ×1.25 |
| Velocidad de persecución | ×0.95 | ×1.0 | ×1.0 |
| Aguante al correr | 7 s | 5 s | 4 s |
| Consumo de batería de la linterna | ×0.7 | ×1.0 | ×1.3 |
| Alcance de la cámara para ver al hostil | 25 m | 15 m | 8 m |

  Límites: visión efectiva entre 6 y 20 m; persecución de hostiles normales ≤ 3.5 m/s (el jugador corre a 3.5), solo el Profesor Principal llega a 3.8. Estas son **todas** las variables de dificultad: no añadas otras sin acordarlo.
- **Profesores: máximo 3 por nivel (hostiles + inofensivos + jefe) y nunca menos que en el nivel anterior.** Niveles 1 a 8: **0, 1, 2, 2, 2, 3, 3, 3** (N2 1 hostil; N3-N5 1 hostil + 1 inofensivo; N6 1 hostil + 2 inofensivos; N7 1 guardia hostil + 2 inofensivos; N8 1 hostil + 1 inofensivo + Profesor Principal). **La dificultad no cambia estas cantidades.** Los inofensivos aparecen en el Nivel 3 y siguen en todos los niveles. Hoy el código tiene 0, 2, 3, 2, 2, 1, 3 y 1 (los niveles 2, 3, 6 y 8 siguen pendientes de las fases 1, 2, 4 y 5; la Fase 3 ya dejó los niveles 4 y 5 en 2).
- **La dificultad por nivel es estrictamente creciente** (Nivel 2 < 3 < 4 < 5 < 6 < 7 < 8) en las tres dificultades, medida con el índice de dificultad del plan (§3). Los valores de IA de cada nivel (visión, alerta, persecución, pérdida de vista) están en el plan §3.4 y **cada `LevelNNBuilder` los escribe en su propio `EnemyDefinition`** (no se editan los `.asset` a mano: la siguiente construcción los pisa). Ejecuta `Aula 0 > Verificar curva de dificultad` tras cambiar un nivel: falla si se rompe el orden o el margen de 1.0 y lista los valores que aún difieren de la tabla (en implementación, Fase 1).
- **Contrato de misión:** niveles 2-7 = **una tarea principal** (un objetivo con contador; los pasos internos no son objetivos) **+ una salida explícita**. El Nivel 8 = dos tareas (firmas y panel) + salida. **Piezas de la tarea principal (Medio): 2, 3, 3, 3, 3, 4, 5 en los niveles 2-8; nunca bajan de un nivel al siguiente y son iguales en las tres dificultades** (plan §4). Hoy el código pide 2, 12, 3, 3, 1, 4 y 5 (los niveles 3 y 6 siguen en implementación de las fases 2 y 4). Docencia 4 pierde el objetivo del breaker (el apagón se dispara al cumplir los monitores) y la Cafetería ya pidió 3 tickets sin objetivo de equipos (siguen como señuelos de ruido).
- **Cámara de mano:** con ella encendida, el profesor **hostil** se ve con un contorno rojo y distorsión VHS (el inofensivo no); solo a través del lente, nunca como icono o marcador en el HUD (en implementación, Fase 6).
- **Susto de captura:** al ser atrapado por **cualquier profesor hostil** (hoy solo el guardia del Nivel 7, con `GuardScreamer`), su cara embiste la cámara ~1.9 s con estrobo rojo, estática y un grito sintético, y después aparece la pantalla de captura. Se generaliza como `CaptureScreamer`, que se añade solo a todo `TeacherAI` al cargar la escena (no se edita ni `TeacherAI.cs` ni el prefab del hostil); los inofensivos no lo tienen; solo ocurre al ser atrapado, nunca al ser detectado; opción «Reducir parpadeos» en Opciones (en implementación, Fase 6). `GuardScreamer` no se modifica.
- **Biblioteca:** figuras inmóviles extrañas que no persiguen ni dañan, 3 en la primera visita y +1 por nivel completado hasta 8, sin voces (en implementación, Fase 7).
- **Herramientas nuevas del plan** (aún no existen): `Aula 0 > Verificar curva de dificultad`, `DetectionProbe` (mide la distancia de detección por dificultad), `Level06PlayTest` (checkpoint) y `Level08PlayTest` (CDS).

## Cómo se construye el contenido (importante)

El Nivel 1, el menú, el kit de la biblioteca, el prefab del jugador, materiales, texturas y audio **los genera código del editor**, no se editaron a mano. El Nivel 2 también, con un constructor aparte.

| Constructor | Menú | Qué hace |
|---|---|---|
| `Level01Builder.BuildAll` | `Aula 0 > Construir Nivel 1 (todo)` | Regenera **todo** el proyecto base: texturas, materiales, audio, kit, jugador, profesor, menú, escena del Nivel 1, y hornea. **Riesgoso.** |
| `Level03Builder.Build` | `Aula 0 > Construir Nivel 3 (Docencia 4)` | Carga el kit del salón que crea el constructor del Nivel 2 (**ejecútalo antes**) y escribe lo propio del Nivel 3: escena de dos plantas (el plano está como datos en `Rooms`, `Rects0/Rects1` y `BuildWalls`), prefabs `L03_Monitor`/`L03_Breaker`/`Teacher_Harmless`, misión, enemigos, notas. Ajusta el mensaje de cierre del Nivel 2. ~3-4 min por el horneado. |
| `Level04Builder.Build` | `Aula 0 > Construir Nivel 4 (Cafetería)` | Carga el kit de la biblioteca y del salón (**ejecuta antes el Nivel 2**) y escribe lo propio del Nivel 4: escena, prefabs `Prefabs/Level04/`, materiales `Art/Materials/Environment/Level04/`, misión, tickets, notas, enemigo. ~3 min por el horneado. |
| `Level02Builder.Build` | `Aula 0 > Construir Nivel 2 (Docencia 1)` | Reutiliza el kit existente y solo escribe lo del Nivel 2 (escena, kit del salón, texturas/materiales propios, misión, firmas, notas) y 3 ajustes del Nivel 1 (hub, instrucciones breves, cámara inicial). Tarda ~3 min por el horneado. |
| `Level07Builder.Build` | `Aula 0 > Construir Nivel 7 (Estacionamiento)` | Necesita los recursos de los niveles 1 y 2 (jugador, audio, kits, materiales de las firmas). Genera **todo lo propio con prefijo `L07_`** en carpetas propias (`Art/{Models,Textures,Materials}/Level07`, `Audio/Level07`, `Prefabs/Level07`, `Settings/PostProcessing/L07_*`): mallas low-poly (4 tipos de vehículo y variantes, palmeras, luminarias, fuentes, guardia y su modelo de screamer), texturas, audio sintetizado, **las piezas del estacionamiento** (isla, alameda, objetos fuera de lugar, piezas especiales `L07_Pieza_*`, inicio y salida) y el `L07_ParkingKit`, misión, 4 firmas, notas, `Enemy_GuardiaCorrupto_Nivel7`; del catálogo solo ajusta el `Level_07` existente. **La escena no contiene el estacionamiento** (lo genera `ParkingWorld` al jugar): solo sistemas, jugador, guardias, horizonte y audio. No hay lightmaps ni NavMesh horneado; el «horneado» solo genera el ambiente del cielo (segundos). Valida **generando el estacionamiento con 6 semillas** en el editor (ver herramientas). Las cajas van a su propia caché (`Art/Models/Level07/L07_Box_*`), no a la carpeta compartida `Blockout`. Partido en `Level07Builder.cs`, `.Art`, `.Meshes`, `.Prefabs` y `.Scene` (kit y piezas). |

- **No ejecutes `BuildAll` para «probar» algo.** Pisa la escena y los prefabs del Nivel 1, del menú y del jugador y vuelve a hornear. (Ya **no** pisa `LevelDefinition` existentes ni deshabilita otras escenas de Build Settings.) Un cambio a mano en un asset generado **se pierde** en la siguiente construcción: cámbialo en el código que lo genera.
- `Level02Builder` aborta si la escena abierta tiene cambios sin guardar. Reconstruirlo es seguro e idempotente (sobrescribe solo sus propios assets).
- Los niveles 3–10 **no deben** construirse extendiendo `Level01Builder`. Usa `Level02Builder` como modelo (ver abajo).

## Herramientas de verificación (úsalas)

Todas se lanzan desde el menú **o** creando un archivo en `Library/`, que el editor detecta cada segundo aunque no tenga el foco. Los informes quedan en `Logs/` (ignorado por git).

| Qué | Menú / archivo de petición | Resultado |
|---|---|---|
| Construir Nivel 2 | `Aula 0 > Construir Nivel 2` / `Library/aula0_build_l2.request` | `Logs/aula0_build_l2_report.txt` (incluye validación de NavMesh: firmas, rutas y salida alcanzables) |
| **Prueba de flujo niveles 1-2** | `Aula 0 > Prueba de flujo Nivel 1-2 (Play)` / `Library/aula0_playtest_l2.request` con `easy`, `medium` o `hard` dentro | `Logs/aula0_playtest_l2.txt` + `Logs/shots_ui/*.png` (pantallas de UI). Entra a Play, recorre menú→biblioteca→portal→Nivel 2→firmas→regreso a la recepción→(carga del Nivel 3 si está construido; si no, su pantalla provisional), y **respalda y restaura tu partida guardada**. Inyecta la tecla **ESC real** y comprueba que el menú de pausa abre y cierra en 4 puntos del recorrido. Comprueba también que el jugador cabe junto a cada puerta de la biblioteca. |
| Construir Nivel 3 | `Aula 0 > Construir Nivel 3` / `Library/aula0_build_l3.request` | `Logs/aula0_build_l3_report.txt` (valida NavMesh: monitores, breaker, salida y rutas alcanzables, incluido el cruce de plantas) |
| **Prueba de flujo Nivel 3** | `Aula 0 > Prueba de flujo Nivel 3 (Play)` / `Library/aula0_playtest_l3.request` | `Logs/aula0_playtest_l3.txt` + `Logs/shots_ui_l3/*.png`. Va biblioteca → Nivel 3, comprueba profesores (2+1), que el breaker no funciona antes de tiempo, **sube la escalera en U caminando con el CharacterController**, apaga los 12 monitores, baja el breaker, sale y verifica el regreso a la biblioteca. Respalda y restaura tu partida. |
| Capturas del Nivel 3 | `Aula 0 > Capturas del Nivel 3` / `Library/aula0_shots_l3.request` | `Logs/shots_l3/*.png` |
| Construir Nivel 4 | `Aula 0 > Construir Nivel 4` / `Library/aula0_build_l4.request` | `Logs/aula0_build_l4_report.txt` (valida NavMesh: equipos, puntos de tickets, salida y rutas) |
| **Prueba de flujo Nivel 4** | `Aula 0 > Prueba de flujo Nivel 4 (Play)` / `Library/aula0_playtest_l4.request` | `Logs/aula0_playtest_l4.txt` + `Logs/shots_ui_l4/*.png`. Entra directo al Nivel 4 (equipo completo), comprueba profesores (1+1), los 5 equipos como señuelos (sin `ApplianceGoal`) y 3 tickets que brillan con la cámara, que el ruido atrae al hostil, el acceso trabado, el orden de la misión (3 tickets → pagar → salida) y el regreso a la biblioteca. Respalda y restaura tu partida. |
| Capturas del Nivel 4 | `Aula 0 > Capturas del Nivel 4` / `Library/aula0_shots_l4.request` | `Logs/shots_l4/*.png` |
| Construir Nivel 7 | `Aula 0 > Construir Nivel 7 (Estacionamiento)` / `Library/aula0_build_l7.request` (con `nobake` dentro omite el horneado del ambiente) | `Logs/aula0_build_l7_report.txt`: comprueba que ninguna pieza especial se salga de su bloque y, **con 6 semillas**, genera el estacionamiento en el editor y valida: aparición sobre el NavMesh y sin choques, guardias sobre el NavMesh, ≥ 4 puntos de firma alcanzables a 45-75 m (con la hoja al alcance de la mano), escondites con salida libre, la salida colocada a 130-170 m **alcanzable** por el NavMesh y con ≥ 6 autos para los faros por el camino, que cada semilla dé una distribución distinta, y el tiempo de generación por bloque. La escena se guarda vacía (`ParkingWorld.Teardown`) |
| **Prueba de flujo Nivel 7** | `Aula 0 > Prueba de flujo Nivel 7 (Play)` / `Library/aula0_playtest_l7.request` | `Logs/aula0_playtest_l7.txt` + `Logs/shots_ui_l7/*.png`. Comprueba el ambiente, el estacionamiento generado (pieza de inicio, bloques, NavMesh, suelo), 1+2 guardias con rutas alrededor del jugador, **una sola firma** lejos que brilla con la cámara a través de la niebla, movimiento, patrulla e investigación del guardia, persecución, escondite bajo camioneta, captura con screamer y reinicio desde el checkpoint; después prueba una segunda visita, el mundo infinito, las 4 firmas, la salida guiada por faros y el regreso a la biblioteca. Respalda y restaura tu partida. **Nota:** la prueba aún contiene una aserción que espera que el Nivel 6 no exista; actualizarla antes de usarla con este estado del proyecto |
| Capturas del Nivel 7 | `Aula 0 > Capturas del Nivel 7` / `Library/aula0_shots_l7.request` | `Logs/shots_l7/*.png`: genera el estacionamiento con la semilla 1234 y **fuerza cada pieza especial** alrededor del inicio (y la salida al sur) para fotografiarlas: vista cenital, inicio, hileras, plaza UTEZ, fuentes, objetos transportados, zona anómala, alameda, avenida y pluma, bajo la camioneta, faros, guardia y screamer. No guarda cambios en la escena |
| **Probar Nivel 7** | `Aula 0 > Probar Nivel 7 (Estacionamiento)` | Entra a Play directo en el estacionamiento (sin menú ni biblioteca; `LevelManager` da el equipo). Respalda tu partida al entrar y la restaura al salir de Play, y devuelve el botón Play a «arrancar desde el menú» (`PlayStartSetup`) |
| Capturas del Nivel 2 | `Aula 0 > Capturas del Nivel 2` / `Library/aula0_shots_l2.request` | `Logs/shots_l2/*.png` (espera a que termine el horneado) |
| Capturas del Nivel 1 | `Aula 0 > Capturas del Nivel 1` | `Logs/shots/*.png` |
| Aspecto de los profesores y capturas del monstruo | `Aula 0 > Capturas del monstruo` / `Library/aula0_monster.request` (solo aplicar: `Aula 0 > Aplicar aspecto a los profesores`) | Aplica **en su sitio** a `Teacher_Hostile.prefab` y `Teacher_Harmless.prefab` los modelos de `TeacherModelBuilder` (criatura alta y flaca de la imagen de referencia, **con la pose horneada**: encorvada, brazos de garras hasta el suelo, cabeza ladeada, lentes, ojos blancos; el inofensivo es la versión erguida y calmada), ajusta el volumen, deja `Monster_Tall.prefab` como copia solo visual y escribe `Logs/aula0_monster_report.txt` (medidas) y `Logs/shots_monster/*.png`. No reconstruye escenas ni toca la escena abierta. Hay que volver a ejecutarlo tras reconstruir el Nivel 5 (regenera el inofensivo antiguo). Los **guardias del Nivel 7 usan el mismo cuerpo** (`TeacherModelBuilder.BuildBody` con uniforme, gorra, radio y linterna) y se regeneran con `Construir Nivel 7`; sus capturas salen en el mismo informe (`09_*`, `10_*`). Los ajustes están en `SpecOf` |
| Prueba de humo (Nivel 1) | `Aula 0 > Prueba de humo (Play)` | **Desactualizada**: asume el flujo anterior del Nivel 1 (terminar la misión mostraba la pantalla final). Úsala solo como referencia o actualízala. |

**Con Unity abierto no uses `Unity.exe -batchmode`** sobre el mismo proyecto (falla: el proyecto está bloqueado). **Con Unity cerrado sí**: `Level07Batch` tiene entradas que esperan el trabajo asíncrono y cierran Unity con código 0 (bien) / 1 (fallas): `-batchmode -projectPath "<ruta>" -executeMethod Aula0.EditorTools.Level07Batch.<Build|BuildNoBake|BuildAndShots|Shots|PlayTest|Request> -logFile <log>` (**sin `-quit`**). `Request` lanza cualquier herramienta por su archivo de petición y espera su informe (`-a0request aula0_playtest_l3.request -a0report Logs/aula0_playtest_l3.txt`). Hay GPU disponible en modo batch, así que las capturas y el horneado funcionan. Nunca lances así `aula0_build.request` (es `BuildAll`). Para compilar sin tocar la ventana: el editor solo recompila al recuperar el foco; si automatizas, tráelo al frente y pulsa `Ctrl+R`. El log del editor está en **`Logs/Editor.log`** (no en `%LOCALAPPDATA%`): busca `error CS` solo en las líneas **nuevas** tras tu cambio, porque el archivo conserva errores de ciclos anteriores.

## Cómo agregar un nivel (3 en adelante)

> El juego tiene **8 niveles y ya están todos construidos**: no se agregan niveles nuevos sin decisión del equipo. Esta guía sirve para rehacer o reconstruir uno. Los `Level_NN.asset` ya existen y están en el catálogo: **no hay que tocar el catálogo.** `DataAssetBuilder` ya no sobrescribe los que existen.

1. Copia el enfoque de `Level02Builder` en un `LevelNNBuilder` propio (no edites `Level02Builder`). Reutiliza el kit existente cargándolo por `AssetDatabase`, **no** vuelvas a generarlo.
2. **Escena** `Scenes/Levels/Level_NN_Nombre/Level_NN_Nombre.unity`; el nombre debe coincidir **exactamente** con `LevelDefinition.sceneName`. Marca `returnsToHub = true`. `_Systems` necesita `AudioService`, `MissionManager`, `LevelManager`, `GameUI`, `AmbientCreaks`, `SignTextBinder`, volúmenes de post-proceso y el prefab `Player` (ver `Level02Builder.BuildSystems`).
3. **Misión:** cumple el contrato (una tarea principal + salida; ver «Balance y dificultad»). `MissionDefinition` con objetivos de `id` únicos; cada `id` necesita un disparador (`ReadableNote.completesObjectiveId`, `ObjectiveZone`, `MissionItemGoal`, `LevelExitDoor`…). La salida suele ser un `LevelExitDoor` oculto tras un `ObjectiveGate`.
4. **Textos cortos:** `briefingIntro` de **una o dos frases** (es lo único que se lee) y `completionMessage`.
5. **IA y NavMesh:** marcos de puerta con **> 2.4 m** de altura libre; `LevelNavMesh.Build`; `PatrolRoute` + `TeacherAI` con un `EnemyDefinition` cuyos valores salen de la tabla del plan §3.4. Valida alcanzabilidad como hace `ValidateNavMesh`.
6. **Escondites** (`HideSpot` con `hidePoint`/`exitPoint`): casilleros contra muros ciegos y bajo escritorios.
7. **Build Settings:** `Level02Builder.ConfigureBuildSettings` añade y habilita la escena sin tocar las demás.
8. **Verifica:** amplía `Level02PlayTest` (o crea el equivalente) y revisa las capturas. Cumple la «Definición de nivel terminado» del PRD §5.

## Convenciones de código

Reflejan lo que ya hace el repo; mantenlas.

- **Idioma:** comentarios, `Tooltip`, textos de UI, notas y mensajes de log en **español**. Identificadores de código en inglés.
- **Namespaces:** `Aula0.<Carpeta>`. Una clase principal por archivo, con el nombre del archivo.
- **Serialización:** campos privados con `[SerializeField]`; `[Tooltip]` en parámetros de diseño. Los campos que configura el editor por código se asignan con `EdUtil.Set(...)` / `EdUtil.SetObjects(...)`.
- **Datos antes que constantes:** valores de balance en ScriptableObjects o campos serializados. Los IDs de objetos clave están en `DifficultyInfo` (`camera`, `flashlight`, `no_adeudo`).
- **Acoplamiento:** entre sistemas, `GameEvents` o singletons con `Instance`. No busques objetos por nombre en runtime.
- **No añadas** ensamblados, paquetes ni dependencias sin acordarlo. No uses `Resources` salvo `LevelCatalog` y fuentes.
- **APIs de Unity 6:** usa `FindObjectsByType<T>()` / `FindAnyObjectByType<T>()` (sin `FindObjectsSortMode`, ya obsoleto). Evítalas en `Update`.
- **Cadenas con saltos de línea:** al editar C# con scripts, cuida que `\n` siga siendo la secuencia de escape y no un salto real (rompe la compilación).
- **Archivos `.meta`:** siempre se versionan junto a su asset.

## Lo que NO se debe construir (GDD)

Combate o armas, vida del jugador, economía/tienda, diálogos hablados o voces, minimapa o brújula, **marcador en pantalla o en el HUD** que distinga hostil de inofensivo (única excepción: el efecto diegético de la cámara de mano, ver «Balance y dificultad»), partidas múltiples (MVP), modos Historia y Hardcore. Las variables de dificultad son **exactamente** las de la tabla de «Balance y dificultad»; **no añadas otras sin acordarlo**.

## Reglas de colaboración (al subir a GitHub)

Ya existe `.gitignore`. Antes del primer commit:

1. `git init`.
2. En Unity: *Project Settings → Editor → Asset Serialization = Force Text* y *Version Control = Visible Meta Files*.
3. Configura **UnityYAMLMerge** como merge tool.

Normas de equipo recomendadas:

- **Un dueño por escena y por `Level_NN.asset`.** Las escenas (la del Nivel 1 tiene ~58 000 líneas de YAML con lightmaps) no se fusionan.
- Rama por tarea (`nivel-03-docencia4`, `feat/profesor-inofensivo`). Pull requests pequeños, revisados por otra persona.
- Archivos compartidos y de alto riesgo — avisa antes de tocarlos: `ProjectSettings/*`, `Packages/manifest.json`, `EditorBuildSettings.asset`, `LevelCatalog.asset`, `Player.prefab`, `InputSystem_Actions.inputactions`, `Scripts/Core/*`, `LevelManager.cs`, `SaveSystem.cs`.
- Commits en español, en imperativo y con alcance claro: `Agrega profesor inofensivo (RF-25)`.

## Deuda conocida (no la agraves)

Detalle en el PRD §9. **Resuelto:** inventario entre niveles, `DataAssetBuilder` destructivo, Build Settings que deshabilitaba niveles, IDs de misión inexistentes en silencio.

1. `BuildAll` mezcla «arranque del proyecto» con «construcción del Nivel 1»; falta separar bootstrap, kit compartido y niveles.
2. No existe prefab `_LevelSystems` ni escena plantilla: cada constructor monta `_Systems` por código.
3. `LevelDefinition.sceneName` es un string; `teacherCount` e `isCheckpoint` no los lee ningún código de runtime (la cantidad de profesores la decide cada constructor y debe seguir la plantilla del plan §3.4). El checkpoint real es `SaveSystem.CheckpointLevel`; `isCheckpoint` es informativo y el verificador comprueba que coinciden.
4. `ExitTurnstile` sigue pidiendo `"gafete"` (objeto que ya no existe); `ItemSpawner` y `MissionItemGoal` llevan los objetos del Nivel 1 en campos fijos.
5. **La prueba de humo del Nivel 1 está desactualizada** (flujo anterior); `Level02PlayTest` es la prueba vigente.
6. Profesor **inofensivo** ya existe (`HarmlessTeacherAI` + `Teacher_Harmless.prefab`, compartido por los niveles 3 y 5; hoy el Nivel 2 usa 2 hostiles y pasa a 1 con la Fase 1). El Nivel 7 reutiliza `TeacherAI`/`HarmlessTeacherAI` tal cual con su propio modelo de guardia (`L07_Guard_Corrupted` / `L07_Guard_Harmless`). Profesor Principal (jefe): se implementa en la Fase 5 (conciencia aproximada del jugador, sin la secuencia de sigilo guiado). «Contener la respiración», splash y créditos: pendientes (PRD).
7. Arte y materiales compartidos en carpetas únicas (`Art/Materials/Environment`): riesgo de colisión de nombres entre niveles.
8. Sin `.asmdef`: un error de compilación de una persona bloquea a todas.
9. El Nivel 7 genera su mundo en tiempo de ejecución (`ParkingWorld`): **no edites a mano la escena esperando ver el estacionamiento** (está vacía) ni le agregues objetos fijos fuera de la pieza de inicio; los cambios van en las piezas (`Level07Builder.Scene.cs`) o en el generador. Los guardias dependen de `DynamicPatrolRoute` + `GuardLeash` porque el NavMesh solo existe cerca del jugador.

## Cuando dudes

1. Consulta el PRD. 2. Si el GDD es ambiguo, está listado en PRD §10: pregunta. 3. Si el cambio es grande o toca la deuda conocida, propón el plan antes de ejecutarlo. 4. Prefiere cambios pequeños y verificables sobre refactors amplios, y **verifica con las herramientas de arriba** en vez de dar algo por comprobado.
