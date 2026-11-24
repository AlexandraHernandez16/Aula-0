# AGENTS.md — Aula 0

Guía para cualquier agente de IA (y para humanos nuevos en el repo). Está escrita para que puedas trabajar sin preguntar lo obvio. Si algo de aquí contradice el código, **gana el código**: corrige este archivo en el mismo cambio.

## Qué es este proyecto

**Aula 0** es un juego de terror en primera persona (walking sim con sigilo, estilo Backrooms) ambientado en réplicas distorsionadas de la UTEZ. 10 niveles, sin combate; los profesores hostiles patrullan, te persiguen y, si te atrapan, reinicias. Proyecto escolar de 7 personas.

- Diseño: [docs/GDD.md](docs/GDD.md) (fuente de verdad; transcripción completa del documento original) · Resumen: [docs/BRIEF.md](docs/BRIEF.md) · Requisitos y estado: [docs/PRD.md](docs/PRD.md)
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

## Estado de los niveles (2026-11-21)

- **Nivel 1** (Biblioteca / hub) y **Nivel 2** (Docencia 1) — jugables.
- **Nivel 3** (Docencia 4) — construido con `Level03Builder`; prueba de flujo en verde.
- **Nivel 4** (Cafetería «El Balcón») — construido con `Level04Builder`; prueba de flujo en verde. Plataforma elevada de 25.8 × 22.3 m a 3.5 m; nave alta con columnas de ~10 m y techo de lámina a dos aguas con armaduras y gabletes; banda alta de vidrio azul translúcido; todo en gris; escalera ancha con pretiles de concreto al oeste; 12 mesas largas gris claro con 10 sillas azules; local de cobro café rojizo con toldo azul y refrigeradores con bebidas; árboles frondosos. Acomodo del plano del equipo: barra en L (caja y refrigeradores) y cocina al noreste, cocina industrial al fondo (este), lavamanos con espejo al este y muesca sureste. Misión «cuenta pendiente» (la hoja de no adeudo necesita el sello de la cafetería): apagar 5 equipos ruidosos (`NoisyAppliance` + `ApplianceGoal`: su ruido atrae a los hostiles con `TeacherAI.NotifyLoudNoise` y sirve de señuelo) → juntar 4 tickets al azar (`SignatureSpawner` + `MissionItemGoal`) → pagarlos en la caja (`CashRegister`, sella la hoja) → salir por el acceso, trabado hasta pagar. 3 hostiles (visión 9 m, rutas por zona) + 1 inofensivo; 14 escondites (todas las mesas, tras la barra, alacena y casilleros).
- **Nivel 5** (CECADEC) — `Level05Builder`, edificio real de 2 pisos con minijuego de terminales (`AnomalousTerminal` + `TerminalBreakerPanel`).
- **Nivel 10** (CDS) — en construcción con `Level10Builder` (layout basado en los croquis reales del CDS). Fija la victoria final del juego y la confrontación con el Profesor Principal.
- **Niveles 6–9** — pendientes (6 Rectoría/checkpoint → 7 Estacionamiento → 8 Salas de cómputo → 9 Auditorio).

## Flujo del juego (niveles 1, 2 y 3 implementados)

1. **Menú principal → Nueva partida → elegir dificultad** (`MainMenuController`). La dificultad **solo** decide con qué objetos empieza el jugador (`Difficulty.cs`):
   - **Fácil:** cámara + linterna + hoja de no adeudo · **Medio:** solo la cámara (con ella los otros dos brillan en verde) · **Difícil:** nada, hay que buscar los tres.
2. **Nivel 1 – Biblioteca (el *hub*, `LevelDefinition.isHub`).** Se reúne el equipo que falta y se usa la cámara. Cumplida la misión, **cualquier puerta** (menos las de cristal de la entrada) es un *portal*: se abre, se cierra de golpe, fundido a negro y empieza el nivel siguiente (`LevelManager.TryUsePortal`). Se recuerda por qué puerta se entró (`SaveData.lastDoorId`).
3. **Nivel 2 – Docencia 1** (`returnsToHub`). Hay 2 profesores hostiles, escondites, y 2 firmas repartidas al azar (pared, suelo o mesa) que **brillan con la cámara**. Al reunirlas reaparece la puerta de salida; al cruzarla se **vuelve a la biblioteca, en la zona de recepción**, mirando al mostrador y sin repetir instrucciones. El punto es dato del nivel (`LevelDefinition.hasReturnPoint/returnPoint/returnYaw`); si un hub no lo define, se usa la sala de la puerta que cruzó (`LevelManager.TryFindReturnSpot`).
4. De vuelta en la biblioteca, cualquier puerta lleva al **nivel siguiente** (`levelsCompleted + 1`). Si esa escena no existe todavía, `LevelManager.GoToLevel` salta al **siguiente nivel construido** del catálogo (p. ej. 3 → 5); solo si no queda ninguno muestra la pantalla provisional de «fin de demostración».
   **Nivel 3 – Docencia 4** (`returnsToHub`). Réplica del edificio real (fuente de verdad: **fotos** del edificio, que mandan sobre el croquis del equipo; el GDD solo dice «variación del ala A»). Medidas de Docencia 1: módulo de 7 m (salones de 7×7), pasillo de 3.2 m, dos plantas; 42×17.2 m. Pasillo único con salones a los dos lados; el jugador aparece en el **vestíbulo** (fachada de vidrio al sur) y la **escalera en U** está justo enfrente, cruzando el pasillo, con barandal rojo (también entre los dos tramos, abiertos) y un **ventanal de piso a techo** detrás que da a un **bosque** (`BuildStairWindow`, `BuildForest`). Abajo: 5 salas de cómputo (bancas largas), auditorio (con el breaker) y baños; al pie de la escalera hay **baños a izquierda y derecha** (puertas en los muros oeste y este del descanso); pasada la escalera, tras un **cancel de vidrio** (sin letrero) que cruza el pasillo (`GlassPartition`), está la zona este: **sala de internet** (cubículos, al sur; pizarrones en los muros laterales y un **ventanal** al fondo que da al bosque del sur, `Ventanal`) y, detrás de los baños, **Soporte técnico** con su propio cancel y una mesa por fuera (`FillSupport`); en el extremo oeste del pasillo hay una **«salida» falsa** (`RandomRoomDoor`) que te manda a un salón al azar. Arriba: 3 salas de cómputo con islas de mesas (CC-6, CC-7 y CC-8; 12 puestos cada una), 3 aulas, oficinas, sala de maestros y baño de docentes en los extremos del pasillo. Puertas internas entre salas contiguas dan rutas de huida. 2 profesores hostiles (uno por planta) y 1 **inofensivo** (`HarmlessTeacherAI`, prefab compartido `Teacher_Harmless`) que sube y baja la escalera. Misión en 3 objetivos: apagar 12 monitores (arriba) → bajar el breaker del auditorio (abajo; `BreakerSwitch`, no hace nada hasta cumplir el objetivo anterior) → salir por la puerta de entrada. Los 12 monitores se eligen **al azar en cada partida**, 4 por sala de entre 36 (`MonitorMissionPicker` + `InteractableCountGoal`), y solo esos **brillan con la cámara** (`CameraRevealable`). Al bajar el breaker hay un **apagón simulado** (`BlackoutController`: Volume `Aula0_Blackout_L03`, paneles y monitores apagados, linterna ×2.5; la luz horneada no se puede apagar) y a los 3 s un chispazo atrae a los hostiles al auditorio (`TeacherAI.NotifyLoudNoise`, `rush`). La puerta de entrada se ve desde el inicio pero está **trabada** hasta el breaker (`LevelExitDoor.requiredObjectiveId`); entonces aparecen las señales verdes. Sustos: hojas que cambian de sitio (`UnseenMover`, una solo con el apagón), sillas que giran y fluorescentes que parpadean fijos en el pasillo alto y el descanso.
5. Ser atrapado reinicia desde el Nivel 1 con el equipo inicial de la dificultad (`SaveSystem.RestartRun`), salvo checkpoint del Nivel 6.

## Arquitectura del runtime (lo que importa saber)

Namespaces: `Aula0.Core`, `Aula0.Player`, `Aula0.Interaction`, `Aula0.Inventory`, `Aula0.Missions`, `Aula0.Levels`, `Aula0.AI`, `Aula0.Audio`, `Aula0.UI`, `Aula0.EditorTools`. Un namespace por carpeta de `Scripts/`.

- **Datos como ScriptableObjects.** `LevelDefinition` (índice, escena, misión, `isHub`, `returnsToHub`, textos), `MissionDefinition` (objetivos ordenados por `id`; `completedByItemId` cumple un objetivo si el jugador ya tiene ese objeto), `EnemyDefinition`, `ItemDefinition` (`persists`: si pasa de un nivel a otro; las firmas no), `NoteDefinition`. `LevelCatalog` (en `Resources/`) lista los 10 niveles.
- **`LevelManager`** (uno por escena, en `_Systems`, `DefaultExecutionOrder(-900)`): arranca la misión, autoguarda, gestiona portales de la biblioteca, el regreso al hub, el fundido y el reinicio tras captura. Si la escena siguiente no está en Build Settings muestra la pantalla provisional.
- **`SaveSystem`** (estático, JSON en `persistentDataPath/aula0_save.json`): nivel actual, checkpoint, notas **y** `difficulty`, `items` (el equipo pasa de un nivel a otro), `levelsCompleted`, `returnFromLevel`, `lastDoorId`. `PlayerInventory` carga `items` en `Awake`.
- **`MissionManager`**: los objetivos se completan **en orden**; uno disparado antes de tiempo queda diferido. Completar = `MissionManager.Instance.Complete("id")` (un `id` inexistente ahora avisa con `Debug.LogWarning`). Componentes de apoyo: `MissionItemGoal` (reunir N objetos), `ObjectiveGate` (activa/desactiva objetos al cumplir un objetivo), `ObjectiveZone`, `LevelExitDoor`.
- **`GameState`**, **`GameEvents`**, **`SaveSystem`**, **`ScreenFade`** son estáticos. **Todo `static` con estado lleva `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` que lo resetea.** Sigue ese patrón.
- **IA:** `TeacherAI` (`Patrol → Investigate → Chase → Search → ReturnToPatrol → Capture`), `PatrolRoute` (los hijos son waypoints), `LevelNavMesh` (NavMesh horneado en el editor: agente de radio 0.3 m y **altura 2.4 m**, así que los marcos de puerta por donde deban pasar los profesores necesitan más de 2.4 m libres; el marco del kit de la biblioteca solo da 2.1 m, por eso Docencia 1 usa `DoorFrame_Tall`).
- **Colocación aleatoria:** `ItemSpawner` (objetos del Nivel 1; **solo coloca los que el jugador aún no tiene**) y `SignatureSpawner` (firmas del Nivel 2, sobre `ItemSpawnPoint`; la rotación del punto orienta la hoja: plana o pegada a una pared).
- **Interacción:** hereda de `Interactable` y sobreescribe `OnInteract`. `DoorInteractable` tiene el gancho del portal.
- **UI:** se construye **por código** (`UiFactory`, `GameUI`). `BriefingPanel` es deliberadamente mínimo: título, **una frase** (`LevelDefinition.briefingIntro`) y 5 teclas. **No lo llenes de texto.**

## Cómo se construye el contenido (importante)

El Nivel 1, el menú, el kit de la biblioteca, el prefab del jugador, materiales, texturas y audio **los genera código del editor**, no se editaron a mano. El Nivel 2 también, con un constructor aparte.

| Constructor | Menú | Qué hace |
|---|---|---|
| `Level01Builder.BuildAll` | `Aula 0 > Construir Nivel 1 (todo)` | Regenera **todo** el proyecto base: texturas, materiales, audio, kit, jugador, profesor, menú, escena del Nivel 1, y hornea. **Riesgoso.** |
| `Level03Builder.Build` | `Aula 0 > Construir Nivel 3 (Docencia 4)` | Carga el kit del salón que crea el constructor del Nivel 2 (**ejecútalo antes**) y escribe lo propio del Nivel 3: escena de dos plantas (el plano está como datos en `Rooms`, `Rects0/Rects1` y `BuildWalls`), prefabs `L03_Monitor`/`L03_Breaker`/`Teacher_Harmless`, misión, enemigos, notas. Ajusta el mensaje de cierre del Nivel 2. ~3-4 min por el horneado. |
| `Level04Builder.Build` | `Aula 0 > Construir Nivel 4 (Cafetería)` | Carga el kit de la biblioteca y del salón (**ejecuta antes el Nivel 2**) y escribe lo propio del Nivel 4: escena, prefabs `Prefabs/Level04/`, materiales `Art/Materials/Environment/Level04/`, misión, tickets, notas, enemigo. ~3 min por el horneado. |
| `Level02Builder.Build` | `Aula 0 > Construir Nivel 2 (Docencia 1)` | Reutiliza el kit existente y solo escribe lo del Nivel 2 (escena, kit del salón, texturas/materiales propios, misión, firmas, notas) y 3 ajustes del Nivel 1 (hub, instrucciones breves, cámara inicial). Tarda ~3 min por el horneado. |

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
| **Prueba de flujo Nivel 4** | `Aula 0 > Prueba de flujo Nivel 4 (Play)` / `Library/aula0_playtest_l4.request` | `Logs/aula0_playtest_l4.txt` + `Logs/shots_ui_l4/*.png`. Entra directo al Nivel 4 (equipo completo), comprueba profesores (3+1), equipos y tickets que brillan con la cámara, que el ruido atrae a los hostiles, el acceso trabado, el orden de la misión y el regreso a la biblioteca. Respalda y restaura tu partida. |
| Capturas del Nivel 4 | `Aula 0 > Capturas del Nivel 4` / `Library/aula0_shots_l4.request` | `Logs/shots_l4/*.png` |
| Capturas del Nivel 2 | `Aula 0 > Capturas del Nivel 2` / `Library/aula0_shots_l2.request` | `Logs/shots_l2/*.png` (espera a que termine el horneado) |
| Capturas del Nivel 1 | `Aula 0 > Capturas del Nivel 1` | `Logs/shots/*.png` |
| Prueba de humo (Nivel 1) | `Aula 0 > Prueba de humo (Play)` | **Desactualizada**: asume el flujo anterior del Nivel 1 (terminar la misión mostraba la pantalla final). Úsala solo como referencia o actualízala. |

**Con Unity abierto no uses `Unity.exe -batchmode`** sobre el mismo proyecto (falla: el proyecto está bloqueado). Para compilar sin tocar la ventana: el editor solo recompila al recuperar el foco; si automatizas, tráelo al frente y pulsa `Ctrl+R`. El log del editor está en **`Logs/Editor.log`** (no en `%LOCALAPPDATA%`): busca `error CS` solo en las líneas **nuevas** tras tu cambio, porque el archivo conserva errores de ciclos anteriores.

## Cómo agregar un nivel (3 en adelante)

> Los 10 `Level_NN.asset` ya existen y están en el catálogo: **no hay que tocar el catálogo.** `DataAssetBuilder` ya no sobrescribe los que existen.

1. Copia el enfoque de `Level02Builder` en un `LevelNNBuilder` propio (no edites `Level02Builder`). Reutiliza el kit existente cargándolo por `AssetDatabase`, **no** vuelvas a generarlo.
2. **Escena** `Scenes/Levels/Level_NN_Nombre/Level_NN_Nombre.unity`; el nombre debe coincidir **exactamente** con `LevelDefinition.sceneName`. Marca `returnsToHub = true`. `_Systems` necesita `AudioService`, `MissionManager`, `LevelManager`, `GameUI`, `AmbientCreaks`, `SignTextBinder`, volúmenes de post-proceso y el prefab `Player` (ver `Level02Builder.BuildSystems`).
3. **Misión:** `MissionDefinition` con objetivos de `id` únicos; cada `id` necesita un disparador (`ReadableNote.completesObjectiveId`, `ObjectiveZone`, `MissionItemGoal`, `LevelExitDoor`…). La salida suele ser un `LevelExitDoor` oculto tras un `ObjectiveGate`.
4. **Textos cortos:** `briefingIntro` de **una o dos frases** (es lo único que se lee) y `completionMessage`.
5. **IA y NavMesh:** marcos de puerta con **> 2.4 m** de altura libre; `LevelNavMesh.Build`; `PatrolRoute` + `TeacherAI` con un `EnemyDefinition` (duplica uno si quieres otros valores). Valida alcanzabilidad como hace `ValidateNavMesh`.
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

Combate o armas, vida del jugador, economía/tienda, diálogos hablados o voces, minimapa o brújula, marcador que distinga hostil de inofensivo, partidas múltiples (MVP). La dificultad actual (3 niveles) solo cambia el equipo inicial; **no añadas más variables de dificultad sin acordarlo**.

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
3. `LevelDefinition.sceneName` es un string; `teacherCount` e `isCheckpoint` no los lee ningún código de runtime (la cantidad de profesores la decide cada constructor).
4. `ExitTurnstile` sigue pidiendo `"gafete"` (objeto que ya no existe); `ItemSpawner` y `MissionItemGoal` llevan los objetos del Nivel 1 en campos fijos.
5. **La prueba de humo del Nivel 1 está desactualizada** (flujo anterior); `Level02PlayTest` es la prueba vigente.
6. Profesor **inofensivo** ya existe (`HarmlessTeacherAI` + `Teacher_Harmless.prefab`, compartido por los niveles 3 y 5; el Nivel 2 aún usa 2 hostiles). Profesor Principal (jefe), «contener la respiración», splash y créditos: pendientes (PRD).
7. Arte y materiales compartidos en carpetas únicas (`Art/Materials/Environment`): riesgo de colisión de nombres entre niveles.
8. Sin `.asmdef`: un error de compilación de una persona bloquea a todas.

## Cuando dudes

1. Consulta el PRD. 2. Si el GDD es ambiguo, está listado en PRD §10: pregunta. 3. Si el cambio es grande o toca la deuda conocida, propón el plan antes de ejecutarlo. 4. Prefiere cambios pequeños y verificables sobre refactors amplios, y **verifica con las herramientas de arriba** en vez de dar algo por comprobado.
