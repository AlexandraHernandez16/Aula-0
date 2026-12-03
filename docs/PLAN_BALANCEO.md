# Plan de balanceo de Aula 0

**Fecha:** 2026-12-01 · **Estado:** decidido por completo, pendiente de implementar · **Relacionado:** [AGENTS.md](../AGENTS.md), [PRD](PRD.md), [GDD](GDD.md), [BRIEF](BRIEF.md)

Este documento no deja nada abierto. **Cada fase es independiente:** tiene dueño único de sus archivos, trae los números que necesita y no espera a ninguna otra (§6). Lo que queda fuera está en §9.

## 1. Qué se decidió

1. **El juego tiene 8 niveles y el último es el CDS (Nivel 8).** Salas de cómputo y Auditorio se cancelan (el Nivel 3 ya incluye salas de cómputo y un auditorio). Hoy están construidos esos 8: 1-7 y el CDS, que en el código aún se llama Nivel 10.
2. **La dificultad afecta a los profesores en todos los niveles** (visión, linterna, oído, alerta, pérdida de vista, búsqueda), al aguante, a la batería y a la cámara, además del equipo inicial.
3. **La dificultad entre niveles es estrictamente creciente** en las tres dificultades: Nivel 2 < 3 < 4 < 5 < 6 < 7 < 8 (§3).
4. **Todos los niveles siguen las mismas reglas de misión, de piezas y de profesores** (§3.4 y §4): misión = una tarea + salida, las piezas no bajan de un nivel al siguiente, y hay máximo 3 profesores por nivel, nunca menos que en el anterior. Ni las piezas ni los profesores cambian con la dificultad.
5. **La cámara revela al profesor hostil** (efecto en el lente, sin marcador en pantalla).
6. **Todo profesor hostil muestra el susto de captura** (cara que embiste la cámara, estrobo rojo y grito sintético), no solo el guardia del Nivel 7.
7. **El Nivel 6 sigue siendo el único checkpoint** y se marca al **entrar** a él (§7).
8. Se corrigen la **pantalla negra tras perder** y la **linterna azul** al volver a la biblioteca, y se añaden **figuras extrañas** a la biblioteca.
9. **Las fases no dependen unas de otras**, para poder terminar todo hoy trabajando en paralelo.

> La nota «Nivel 2: reducir computadoras» se aplica a **Docencia 4 (Nivel 3)**: ahí están los monitores. Docencia 1 solo tiene firmas.

## 2. Diagnóstico: por qué hoy no hay secuencia

Valores leídos de `ScriptableObjects/Enemies/`, de las misiones y de los constructores. El **índice de dificultad (ID)** se define en §3.1. Jugador: camina a 1.4 m/s y corre a **3.5 m/s durante 5 s**.

| Nivel | Profesores | Piezas | Acciones | Visión (m) | Alerta/s | Persecución (m/s) | **ID hoy** |
|---|---|---|---|---|---|---|---|
| 2 Docencia 1 | 2 (2H) | 2 | 3 | 13 | 1.00 | 3.2 | **11.5** |
| 3 Docencia 4 | 3 (2H+1I) | **12** | 14 | 13 | 1.05 | 3.3 | **25.5** |
| 4 Cafetería | **4** (3H+1I) | 4 (+5 equipos) | 11 | 9 | 0.85 | 3.3 | **20.5** |
| 5 CECADEC | 2 (1H+1I) | 4 | 7 | 14 | 0.90 | **4.2** | **22.0** |
| 6 Rectoría | 1 | 1 (+leer y sellar) | 4 | 13 | 0.95 | 3.1 | **14.5** |
| 7 Estacionamiento | 3 (1H+2I) | 4 | 5 | 16 | 0.85 | 3.3 | **18.0** |
| 10 CDS | 1 (**sin jefe**) | 5 (+panel) | 7 | 13 | 1.00 | 3.2 | **18.5** |

Hallazgos:
- **Orden actual por dificultad:** 3 (25.5) > 5 > 4 > 7 > CDS (18.5) > 6 > 2. El nivel más difícil del juego es Docencia 4 y el CDS queda por debajo de cuatro niveles.
- **Profesores sin regla:** los totales son 2, 3, 4, 2, 1, 3, 1: suben y bajan, la Cafetería tiene 4 (más que el máximo de 3) y solo hay inofensivos en los niveles 3, 4, 5 y 7.
- **Objetos sin regla:** la tarea principal pide 2, **12**, 4, 4, 1, 4 y 5 piezas. Docencia 4 pide más del doble que el CDS (5 firmas; el CDS tiene 3 *objetivos*, no 3 objetos).
- **El Profesor Principal no existe en la escena.** `Level10Builder` solo coloca 1 profesor hostil y deja al jefe «para una futura iteración». El PRD decía «9 hostiles y 1 jefe»: era falso. Sin jefe, el CDS no puede ser el más difícil.
- **N5 persigue a 4.2 m/s**, más rápido que el jugador corriendo (3.5): solo se salva escondiéndose.
- `TeacherAI` lee `EnemyDefinition` directo, sin ningún multiplicador de dificultad.
- Los valores viven en cada `LevelNNBuilder`: editar un `.asset` a mano se pierde en la siguiente construcción.
- Misiones incoherentes: N3 tiene 3 objetivos, N4 tiene 4, N6 no tiene objetivo de salida, N2 y N7 tienen 2.

## 3. La curva objetivo

### 3.1 Índice de dificultad (ID)

```
ID = 2·Amenaza + Acciones + Percepción + Persecución + Espacio
Amenaza     = hostiles normales (1 c/u) + Profesor Principal (2)
Acciones    = piezas + pagar (N4) + leer, recoger y sellar (N6) + panel (N8) + salida (cada terminal de CECADEC cuenta 1.5)
Percepción  = (visión − 10) / 2 + (alerta − 0.8) · 10
Persecución = (velocidad de persecución − 3.0) · 5
Espacio     = 0-6, juicio de diseño: tamaño, plantas, eventos y minijuegos del nivel
```

Para cada nivel se usan la visión, alerta y persecución del **enemigo más fuerte** (en el CDS, el jefe). Con la dificultad se multiplican visión, alerta y persecución según §3.5.

### 3.2 Reglas

1. **Para cada dificultad, el ID debe subir en cada nivel, con al menos 1.0 de margen** (Nivel 2 < 3 < 4 < 5 < 6 < 7 < 8).
2. **Ningún nivel 2-7 supera al 8** en ninguna dificultad.
3. Persecución de profesores hostiles normales ≤ 3.5 m/s (el jugador corre a 3.5). Solo el Profesor Principal llega a 3.8.
4. Visión efectiva entre 6 y 20 m.

### 3.3 Resultado (calculado con los valores de §3.4, §4 y §5)

| Nivel | Fácil | Medio | Difícil |
|---|---|---|---|
| 2 Docencia 1 | 1.6 | 6.0 | 9.1 |
| 3 Docencia 4 | 5.0 | 9.5 | 12.7 |
| 4 Cafetería | 8.1 | 13.0 | 16.5 |
| 5 CECADEC | 11.1 | 16.0 | 19.5 |
| 6 Rectoría | 13.0 | 18.5 | 22.4 |
| 7 Estacionamiento | 20.3 | 26.0 | 30.1 |
| 8 CDS | 24.4 | 31.0 | 35.8 |
| **Margen mínimo entre niveles** | 1.9 | 2.5 | 2.9 |

Se cumple: **Docencia 4 es más difícil que Docencia 1 y más fácil que la Cafetería**, y así hasta el CDS, que es el más difícil en las tres dificultades. El salto del Nivel 7 al 8 es grande a propósito (jefe final).

### 3.4 Profesores por nivel

**Regla:** máximo **3** profesores por nivel (hostiles + inofensivos + jefe) y **nunca menos que en el nivel anterior**. Hay tres tramos: Nivel 2 = 1 profesor, Niveles 3-5 = 2, Niveles 6-8 = 3 (el checkpoint abre el tramo final). Los inofensivos aparecen en el Nivel 3 y están en todos los niveles siguientes. Hay **1 hostil** en cada nivel hasta el 7; el CDS suma al Profesor Principal. **La dificultad no cambia estas cantidades.**

| Nivel | Hostiles | Inofensivos | **Total** | Hoy |
|---|---|---|---|---|
| 1 | 0 | 0 | **0** | 0 |
| 2 | 1 | 0 | **1** | 2 |
| 3 | 1 | 1 | **2** | 3 |
| 4 | 1 | 1 | **2** | 4 |
| 5 | 1 | 1 | **2** | 2 |
| 6 | 1 | 2 | **3** | 1 |
| 7 | 2 guardias (uno ronda la firma activa, 2026-12-03) | 2 guardias | **4** (excepción, PRD §10 #30) | 4 |
| 8 | 1 + Profesor Principal | 1 | **3** | 1 |

En el CDS el jefe cuenta como profesor: hostil + inofensivo + jefe = 3. **Excepción (2026-12-03):** el Nivel 7 tiene 4 (se añadió el guardia de las firmas), así que el CDS tiene uno menos que el anterior; el verificador lo admite de forma explícita. La decisión de 1 hostil en Rectoría (2026-12-01) se mantiene.

Parámetros de IA del enemigo más fuerte de cada nivel (Medio). **Cada fase copia estos números en su propio nivel:**

| Nivel | Visión | Alerta/s | Persecución | Pérdida de vista | Notas |
|---|---|---|---|---|---|
| 2 | 11 | 0.85 | 3.0 | 3.5 s | |
| 3 | 11 | 0.90 | 3.0 | 3.5 s | |
| 4 | 12 (campo 90°) | 1.00 | 3.2 | 3.5 s | Investigación 5 → 3.5 s |
| 5 | 12 (campo 90°) | 1.00 | 3.3 (hoy 4.2) | 3.5 s | |
| 6 | 14 | 1.10 | 3.5 | 3.5 s | |
| 7 | 15 (hoy 16) | 1.10 | 3.5 | 3.0 s | Aviso de linterna 22 → 18 m |
| 8 hostil | 14 | 1.20 | 3.5 | 2.5 s | |
| 8 Profesor Principal | 16 | 1.40 | 3.8 | 3.0 s | |

El resto de campos de `EnemyDefinition` se conserva.

### 3.5 Perfil de dificultad (multiplicadores, aplican a todos los niveles)

| Parámetro | Fácil | Medio | Difícil |
|---|---|---|---|
| Distancia de visión | ×0.65 | ×1.0 | ×1.25 |
| Distancia a la que nota la linterna | ×0.6 | ×1.0 | ×1.2 |
| Oído | ×0.7 | ×1.0 | ×1.2 |
| Velocidad de alerta | ×0.8 | ×1.0 | ×1.2 |
| Segundos para perder al jugador | ×0.8 | ×1.0 | ×1.2 |
| Segundos de búsqueda | ×0.8 | ×1.0 | ×1.25 |
| Velocidad de persecución | ×0.95 | ×1.0 | ×1.0 |
| Aguante al correr (`runSeconds`) | 7 s | 5 s | 4 s |
| Consumo de batería de la linterna | ×0.7 | ×1.0 | ×1.3 |
| Alcance de la cámara para ver al hostil | 25 m | 15 m | 8 m |

Ejemplo con el Nivel 3 (visión 11 m): **Fácil 7.2 m · Medio 11 m · Difícil 13.8 m.** La detección instantánea (2.5 m) no cambia. **El número de profesores y de piezas no cambia con la dificultad.**

## 4. Contrato de misión y regla de piezas

Todos los niveles del 2 al 7 tienen **una tarea principal** (un objetivo) **y una salida explícita**. Excepciones: el Nivel 8 (**dos tareas y la salida**) y, desde el 2026-12-03, el Nivel 7 (**4 firmas y 3 autos únicos, y la salida**; PRD §10 #29). Los pasos internos son parte de la tarea, no objetivos nuevos.

**Regla de piezas.** «Piezas» son los objetos que el jugador recoge, apaga o pasos que cumple en la tarea principal: **2, 3, 3, 3, 3, 4, 5** (niveles 2 a 8). Nunca bajan de un nivel al siguiente y el CDS tiene el máximo. Son iguales en las tres dificultades. Hoy son 2, 12, 4, 4, 1, 4 y 5.

| Nivel | Tarea principal | Piezas | Salida | Cambio respecto a hoy |
|---|---|---|---|---|
| 1 | Hub: cámara, usarla, linterna y hoja | — | puertas-portal | Ninguno |
| 2 | `collect_signatures` (firmas) | 2 | `return_library` | Ninguno |
| 3 | `shutdown_monitors` (monitores) | 3 | `return_library` | Antes 12 monitores + breaker. **Se elimina el objetivo del breaker** |
| 4 | `pay_bill` («Paga tu cuenta»: tickets, luego pagar) | 3 | `return_library` | Antes 5 equipos + 4 tickets + pagar. **Se elimina el objetivo de apagar equipos** |
| 5 | `shutdown_terminals` (terminales) | 3 | `return_library` | Antes 4 |
| 6 | `stamp_expediente` (pasos: consultar el registro, recoger el expediente 06-R, sellarlo) | 3 | `return_library` (nuevo objetivo) | Antes 3 objetivos y sin salida explícita |
| 7 | `collect_signatures_est` (firmas) + `find_cars` (3 autos únicos) | 4 + 3 | `exit_parking` | **2026-12-03:** los autos pasan de reto opcional a objetivo |
| 8 | `collect_signatures_cds` (firmas) + `read_reminder` (panel) | 5 | `reach_exit` | Ninguno |

Reglas de aplicación:
- **Docencia 4:** el apagón y el chispazo que atrae a los hostiles (`BlackoutController`) se disparan al **cumplir los monitores**. La salida se traba hasta entonces. El breaker del auditorio queda como decorado, sin función. Los 3 monitores son 1 por sala de la planta alta.
- **Cafetería:** los 5 equipos ruidosos (`NoisyAppliance`) **se quedan en la cocina como señuelos de ruido** (siguen atrayendo a los hostiles con `NotifyLoudNoise`), pero **ya no son objetivo**. `pay_bill` se completa al pagar en `CashRegister` con los tickets.
- **Rectoría:** los pasos internos (registro → expediente → sello) se encadenan con bloqueos físicos y `ObjectiveGate`, no con objetivos. Se añade `LevelExitDoor` con `return_library`.

## 5. Acciones por nivel (insumo del ID)

| Nivel | Acciones | Qué cuenta |
|---|---|---|
| 2 | 3 | 2 firmas + salida |
| 3 | 4 | 3 monitores + salida |
| 4 | 5 | 3 tickets + pagar + salida |
| 5 | 5.5 | 3 terminales × 1.5 + salida |
| 6 | 4 | leer registro, recoger, sellar + salida |
| 7 | 8 | 4 firmas + 3 autos + salida |
| 8 | 7 | 5 firmas + panel + salida |

Espacio: N2 = 0, N3 = 2, N4 = 2, N5 = 4, N6 = 5, N7 = 6, N8 = 5. El CDS tiene el Espacio más bajo que N7 porque es un solo edificio; su dificultad viene del jefe.

## 6. Las 7 fases (independientes)

Tamaños: S pequeño · M mediano · L grande. **Todas empiezan hoy a la vez y en cualquier orden.** Dentro de cada fase, las tareas van ordenadas de más a menos valor: se hace en ese orden y las reconstrucciones de nivel (3-4 min) se lanzan al final.

### 6.1 Por qué no hay dependencias

1. **Un dueño por archivo.** Ningún archivo lo edita más de una fase (tabla de abajo). Cada nivel y su prueba son de una sola persona.
2. **No hay código compartido nuevo.** No existe tabla de balance ni API común que otra fase deba esperar: cada fase copia a su nivel los números de este documento (§3.4, §4).
3. **Los complementos de IA se enganchan solos.** La cámara y el susto de captura (Fase 6) se añaden a todo `TeacherAI` cuando carga la escena (`SceneManager.sceneLoaded` + `TeacherAI.All`). Solo la Fase 1 edita `TeacherAI.cs`.
4. **Convenciones fijas, escritas aquí:** el jefe se llama `ProfesorPrincipal` (Fase 5 lo crea, Fase 6 lo reconoce por el nombre); un hostil es todo objeto con `TeacherAI` y un inofensivo, todo objeto con `HarmlessTeacherAI`; las escenas existentes se cargan por su nombre actual.
5. **Pruebas propias.** Cada fase actualiza o crea su prueba; la regresión de la biblioteca va en un archivo nuevo, no en `Level02PlayTest`.
6. **Integración en cualquier orden.** Como los archivos son distintos, las ramas se fusionan sin conflicto en el orden en que terminen. Al final se corre la verificación completa (§8).

| Fase | Archivos que posee (nadie más los edita) |
|---|---|
| 1 | `Core/Difficulty.cs`, `AI/TeacherAI.cs`, `Player/PlayerStamina.cs`, `Player/Flashlight.cs`, `UI/MainMenuController.cs`, `Editor/Level02Builder*.cs`, `Editor/Level02PlayTest.cs`, nuevos `Editor/DetectionProbe.cs` y `Editor/CurveVerifier.cs` |
| 2 | `Editor/Level03Builder*.cs`, `Editor/Level03PlayTest.cs`, `Levels/MonitorMissionPicker.cs`, `Levels/BlackoutController.cs`, `Missions/InteractableCountGoal.cs`, escena y assets del Nivel 3 |
| 3 | `Editor/Level04Builder*.cs`, `Editor/Level04PlayTest.cs`, `Editor/Level05Builder*.cs`, `Interaction/NoisyAppliance.cs`, `Interaction/CashRegister.cs`, `Missions/ApplianceGoal.cs`, escenas y assets de los niveles 4 y 5 |
| 4 | `Editor/Level06Builder*.cs`, `Editor/Level07Builder*.cs` y `Level07PlayTest.cs`, nuevo `Editor/Level06PlayTest.cs`, `Core/SaveSystem.cs` (solo un comentario), escenas y assets de los niveles 6 y 7 |
| 5 | `Editor/Level10Builder.cs` (pasa a `Level08Builder.cs`), escena y assets del CDS, `LevelCatalog.asset`, `EditorBuildSettings.asset`, `Editor/DataAssetBuilder.cs`, `UI/PauseMenu.cs`, nuevo `Editor/Level08PlayTest.cs` |
| 6 | Archivos nuevos (`AI/TeacherAddonBootstrap.cs`, `Interaction/HostileCameraReveal.cs`, `UI/CaptureScreamer.cs`, su prueba), más `Core/GameSettings.cs` y `UI/OptionsPage.cs` |
| 7 | `Levels/LevelManager.cs`, `Core/ScreenFade.cs`, `Core/GameState.cs`, escena de la biblioteca (un objeto nuevo), archivos nuevos de las figuras y de la prueba de regresión |

Archivos compartidos que **solo se leen**: `Teacher_Hostile.prefab` (solo cambia con el menú del aspecto, §6.2), `Teacher_Harmless.prefab` (ídem), `Player.prefab`, `HandCamera.cs`, `GuardScreamer.cs`, `DynamicPatrolRoute.cs`. Ninguna fase los modifica. `GuardScreamer` **no se renombra**: el guardia del Nivel 7 conserva el suyo.

### 6.2 Aspecto de profesores y guardias (trabajo ya hecho en código, fuera de las 7 fases)

El **profesor hostil** replica la imagen de referencia del equipo y **la pose está horneada en el prefab** (se ve igual sin Play):

| Medida | Especificada | Medida en la captura |
|---|---|---|
| Pelvis | ~1.3 m | 1.32 m |
| Columna inclinada | 40° | 40° |
| Cabeza | ladeada 25° (Z) y girada 10° (Y) | 25° / 10° |
| Codo flexionado | 20° | 20° |
| Dedos más bajos | 0.15 m del suelo | 0.13 m |
| Altura de la silueta (encorvado) | 2.9 m (erguido) | 2.68 m (la cabeza cuelga por delante; erguido sería ~3.0 m) |

Brazos de 1.6 m (0.8 + 0.8), manos de palma de 0.12 m y 4 dedos de 0.28 m con 3 falanges en garra, piernas de 0.8 + 0.8 m con las rodillas hacia adelante y abiertas 15°, torso de 8 lados estrecho (0.35 × 0.20 m, más delgado en la cintura), extremidades cónicas de 6 lados con esferas en las articulaciones, cabeza ovalada de 8 lados (0.22 × 0.30 × 0.24 m) con cuencas hundidas, mandíbula caída y dientes de cono irregulares, 26 mechones finos, lentes de dos aros torcidos, ojos blancos emisivos, corbata de 0.08 × 0.7 m pegada al pecho y camisa separada (torso y mangas largas rotas). Estilo PS1/Backrooms: caras planas, textura de 256×256 con filtro Point y sin mipmaps, material Lit sin brillo, piel `#9A9584`, camisa `#B5AE9C`, pantalón/corbata `#121010`, manchas `#4A2B22`, Point Light tenue (rango 3, intensidad 0.4) pegado al monstruo.

**Desviaciones de la especificación (por geometría o para que se parezca a la referencia):**
- **Cuello:** la especificación pide 35° «adicionales» al torso (75° de la vertical), lo que dejaba el cuello casi horizontal y la cabeza mirando al suelo; se dejó a ~60° de la vertical y la cabeza mira al frente (la referencia tiene el cuello más inclinado hacia arriba).
- **Piernas:** con la pelvis a 1.3 m y muslo + pantorrilla de 0.8 m, la rodilla debe doblarse más de 25° (33° hacia adelante) para que los pies toquen el suelo.
- **Hombros caídos:** por una clavícula inclinada 15° (rotar el pivote cruzaba los brazos sobre el pecho).

| Enemigo | Aspecto |
|---|---|
| **Profesor hostil** | El diseño completo descrito arriba. |
| **Profesor inofensivo** | Mismo cuerpo y familia de formas, pero **erguido** (2.79 m), con manos de dedos normales, ojos apagados con pupila, boca cerrada, pelo peinado, camisa más limpia y chaleco azul. Va erguido porque `Level03Builder` y `Level04Builder` fijan en sus instancias `torsoLean = 2` y `neckTilt = 3`; si se quiere que también se encorve hay que cambiar esas líneas (Fases 2 y 3). |
| **Guardia hostil del Nivel 7** | **El mismo cuerpo y cara que el profesor hostil** (encorvado, brazos de garras, lentes, ojos blancos, sonrisa de dientes, cabeza ladeada, mangas rotas) con el uniforme: camisa y pantalón del uniforme, botas, gorra con placa, cinturón con radio y linterna en la mano; sin corbata ni pelo. Conserva `GuardVisual`, la radio, la linterna y el screamer. |
| **Guardia inofensivo del Nivel 7** | El mismo cuerpo en su versión calmada y erguida (ojos apagados, boca cerrada, manos normales) con el mismo uniforme. |
| **Profesor Principal** (Fase 5) | Usa `Teacher_Hostile.prefab` a escala ×1.25: hereda el aspecto. |

- **Jerarquía de huesos:** `Visual > Hips > { LegL > LowerLegL > FootL, LegR …, Torso (columna) > Chest > { Neck > Head, ShoulderL > ArmL > ForearmL > HandL > FingerL0..4, ShoulderR …, Tie } }`.
- **Código:** `Editor/TeacherModelBuilder.cs` (mallas `Art/Models/Teacher/TM_*` y `TH_*`, texturas `Art/Textures/Characters`, materiales `M_TM_*` / `M_TH_*`), `Editor/MonsterShots.cs` (capturas), `TeacherVisual` con campos nuevos (`armRestAngle`, `armSplay`, `limp`, `bodyRoll`, `headRoll`, `headLoll`, rodillas, `stepRate`; valores por defecto sin cambio para los demás), `GuardVisual` (`armRestAngle`, `headPitchBase`, `headYawBase`), `KitBuilder.Teacher()` y `GuardPrefab` (Level07Builder.Prefabs) con el mismo generador (`TeacherModelBuilder.BuildBody` con `BodyOptions` de uniforme y `BakePose`).
- **Animación:** idle con balanceo suave de brazos y cabeza ladeada; al caminar, pasos largos y lentos (`stepRate` 0.6), cojera, rodillas que se flexionan, cuerpo que se bambolea y brazos que cuelgan y se arrastran. **No verificada en Play.**
- **Cómo se aplica y se revisa (Unity abierto):** crear `Library/aula0_monster.request` (o menú `Aula 0 > Capturas del monstruo`): aplica el aspecto a `Teacher_Hostile.prefab` y `Teacher_Harmless.prefab` **en su sitio** (conserva IA, NavMeshAgent y referencias de las escenas), ajusta el volumen (NavMeshAgent 2.9 m; CharacterController del inofensivo 2.7 m), deja `Prefabs/Enemies/Monster_Tall.prefab` como copia solo visual y escribe `Logs/aula0_monster_report.txt` con las medidas y `Logs/shots_monster/*.png` (frente, perfil, tres cuartos, cabeza, mano, contrapicado e inofensivo). Solo aplicar sin capturas: menú `Aula 0 > Aplicar aspecto a los profesores`. Guardias: `Aula 0 > Construir Nivel 7 (Estacionamiento)` (con `nobake` tarda segundos; ya ejecutado).
- **Después de reconstruir el Nivel 5** (genera el prefab del inofensivo con su modelo antiguo) hay que volver a ejecutar el aspecto.
- **Ajustes** (todos en `SpecOf` al inicio de `TeacherModelBuilder`): altura de la pelvis y muslo (`thigh`), largo de brazo, antebrazo, palma y dedos, inclinación del torso y del cuello, ladeo (`headRoll`), giro (`headYaw`) y levante (`headPitch`) de la cabeza, apertura de los brazos, hombros caídos, balanceo y cojera, ritmo de paso, posición de los ojos de la IA y altura del volumen. Colores: constantes `SkinColor`, `ShirtColor`, `DarkColor`, `StainColor`; manchas: umbrales de `SurfaceTexture`.
- **Pendiente de revisar en juego:** que la cabeza (~2.7 m) no choque con los marcos de las puertas, que los brazos no atraviesen el suelo al caminar y cómo se ve con la luz real de los niveles.
- **Coordinación con la Fase 4:** el cuerpo de `GuardPrefab` ya usa `TeacherModelBuilder`; la Fase 4 no debe tocarlo (solo los valores de IA del Nivel 7). Las capturas de los guardias salen en `Logs/shots_monster/09_*` y `10_*`.
- **Susto del guardia:** su cara de primer plano (`BuildScreamerRig`) ya usa el aspecto de la criatura (piel gris verdosa, ojos blancos brillantes sin pupila, lentes torcidos, boca con dientes, cabeza ladeada 25° con `GuardScreamer.headTilt`); captura en `Logs/shots_monster/09_guardia_hostil_screamer.png`. La Fase 6 debe hacer la del profesor con el mismo aspecto.

### Fase 1: Dificultad en la IA y el jugador, Nivel 2 y verificador (L) — Persona 1

1. **Perfil de dificultad.** `DifficultyInfo.Profile(Difficulty)` devuelve un `DifficultyProfile` de solo lectura con la tabla §3.5 (excepto el alcance de la cámara, que es de la Fase 6).
2. **`TeacherAI`** lee `SaveSystem.CurrentDifficulty` en `Start` y usa valores **efectivos** (`definition.viewDistance * profile.view`…) con los límites de §3.2. **No muta el `EnemyDefinition`**: es un asset compartido y el cambio quedaría guardado. Aplica también al guardia del N7 y al jefe.
3. `PlayerStamina` y `Flashlight` leen el perfil (aguante y consumo). `MainMenuController`: el resumen de cada dificultad describe lo que cambia de verdad.
4. **Nivel 2** (`Level02Builder`): **1 hostil y ningún inofensivo** (hoy 2 hostiles); `EnemyDefinition` según §3.4 (visión 11, alerta 0.85, persecución 3.0, pérdida de vista 3.5 s); 2 firmas. Se actualiza `Level02PlayTest` (cuenta de profesores y perfil).
5. **`DetectionProbe`** (editor): coloca un profesor y al jugador a distancias crecientes y mide a qué distancia empieza la alerta por dificultad. Informe en `Logs/`.
6. **`CurveVerifier`** (menú `Aula 0 > Verificar curva de dificultad`), **independiente**: lleva su propia copia de las tablas §3.3, §3.4 y §5. Calcula el ID de §3.1 y comprueba §3.2 en las tres dificultades. Además lee los `EnemyDefinition` y `LevelDefinition.teacherCount` reales y lista cada diferencia contra la tabla como «pendiente» (informativo: no falla). Comprueba que solo `Level_06` tiene `isCheckpoint` y que coincide con `SaveSystem.CheckpointLevel`. Informe en `Logs/aula0_curva.txt`.

**Estado: HECHA (2026-12-01).** `DifficultyInfo.Profile(Difficulty)` / `CurrentProfile`, `TeacherAI.Effective` (aplicado en `Awake`), `PlayerStamina`, `Flashlight`, resumen del menú, Nivel 2 con 1 hostil (`Route_Unica`; visión 11, alerta 0.85, persecución 3.0, pérdida 3.5 s), `DetectionProbe` (`Aula 0 > Medir detección por dificultad`, `Logs/aula0_detection.txt`) y `CurveVerifier` (`Logs/aula0_curva.txt`: pasa con márgenes 1.9 / 2.5 / 2.6 y lista 30 valores pendientes de las fases 2-5). Además, `Level02Builder` valida la visibilidad de cada punto de firma (`ValidateSignatureVisibility`) y se corrigieron las firmas de los conectores que quedaban detrás de los casilleros.

**Hecho cuando:** `DetectionProbe` muestra ×0.65 / ×1 / ×1.25 de la visión de cada nivel, `CurveVerifier` pasa con los márgenes de §3.3 y `Level02PlayTest` está en verde con 1 hostil.
`Core/Difficulty.cs` y `TeacherAI.cs` son de alto riesgo: avisar antes de tocarlos.

### Fase 2: Docencia 4 (Nivel 3) (L) — Persona 2

1. **Profesores:** 1 hostil + 1 inofensivo (hoy 2 + 1). `EnemyDefinition` según §3.4 (visión 11, alerta 0.90, persecución 3.0, pérdida de vista 3.5 s).
2. **Misión:** objetivos `shutdown_monitors` + `return_library`; se elimina `pull_breaker`. `Mission_Level03` se regenera.
3. **Monitores:** de 12 a **3** (1 por sala de la planta alta, `MonitorMissionPicker`).
4. **Apagón:** `BlackoutController` pasa a dispararse con `shutdown_monitors`; el chispazo atrae a los hostiles como hoy. La salida se traba hasta cumplir los monitores (`requiredObjectiveId = shutdown_monitors`). El breaker del auditorio queda como decorado, sin función.
5. **`Level03PlayTest`** (hoy valida el breaker y los 12 monitores): 3 monitores, 2 profesores, el apagón se dispara con el último monitor, la salida está trabada antes y abierta después, y el regreso a la biblioteca.

**Hecho cuando:** `Level03PlayTest` pasa en las tres dificultades y la escena se reconstruyó con `Level03Builder`.
Reconstruir el Nivel 3 reescribe su escena (3-4 min): avisar antes; nunca ejecutar `BuildAll`.

### Fase 3: Cafetería y CECADEC (Niveles 4 y 5) (L) — Persona 3

1. **Cafetería, profesores:** 1 hostil + 1 inofensivo (hoy 3 + 1). `EnemyDefinition` según §3.4 (visión 12, campo 90°, alerta 1.00, persecución 3.2, investigación 3.5 s, pérdida de vista 3.5 s).
2. **Cafetería, misión:** objetivos `pay_bill` + `return_library`; tickets de 4 a **3**; se quita `ApplianceGoal` de la misión y los 5 equipos quedan como señuelos de ruido. `Level04PlayTest` (hoy exige 3 + 1 profesores y equipos como objetivo) se actualiza.
3. **CECADEC:** terminales de 4 a **3**; `EnemyDefinition` según §3.4 (visión 12, campo 90°, alerta 1.00, persecución **3.3**, hoy 4.2, pérdida de vista 3.5 s). Profesores sin cambio (1 hostil + 1 inofensivo).
4. **CECADEC no tiene prueba de flujo:** se verifica con el informe de construcción (alcanzabilidad por NavMesh) y un recorrido manual de principio a fin.
5. **No se cambia cómo se genera `Teacher_Harmless.prefab`** (lo crea `Level05Builder` y lo cargan otros niveles).

**Hecho cuando:** `Level04PlayTest` pasa, el informe de construcción del Nivel 5 no tiene errores y ambos niveles se completan a mano.

### Fase 4: Rectoría, Estacionamiento y checkpoint (Niveles 6 y 7) (L) — Persona 4

1. **Rectoría, profesores:** 1 hostil + **2 inofensivos nuevos** (cada uno con ruta propia y el prefab `Teacher_Harmless`). `EnemyDefinition` según §3.4 (visión 14, alerta 1.10, persecución 3.5, pérdida de vista 3.5 s).
2. **Rectoría, misión:** objetivos `stamp_expediente` + `return_library`; los 3 pasos (registro → expediente → sello) se encadenan con bloqueos físicos y `ObjectiveGate`; se añade `LevelExitDoor` con `return_library`.
3. **Estacionamiento:** `EnemyDefinition` según §3.4 (visión 15, alerta 1.10, persecución 3.5, pérdida de vista 3.0 s, aviso de linterna 18 m). Profesores y 4 firmas sin cambio.
4. **Checkpoint (§7):** nuevo `Level06PlayTest` que cubre entrar al Nivel 6 (checkpoint alcanzado) → ser atrapado → reinicio en el Nivel 6 con el equipo conservado → completar el Nivel 6 → regreso a la biblioteca → puerta al nivel siguiente. Se corrige la aserción de `Level07PlayTest` que supone que el Nivel 6 no existe, y el comentario obsoleto de `SaveSystem` («aunque el Nivel 6 aún no exista»).

**Hecho cuando:** `Level06PlayTest` y `Level07PlayTest` pasan, y Rectoría se completa a mano con 3 profesores en escena.

### Fase 5: CDS: renumeración y Profesor Principal (Nivel 8) (L) — Persona 5

1. **Renumeración a 8 niveles** (con `AssetDatabase.MoveAsset`, que conserva los GUID): `Level_10.asset` → `Level_08.asset` con `levelIndex = 8`; escena `Level_10_CDS` → `Level_08_CDS` (y su carpeta, `Level_08_NavMesh`, `Mission_Level08`, `Enemy_*_Nivel8`); `Level10Builder` → `Level08Builder`. Se borran los placeholders `Level_08` y `Level_09` actuales con sus misiones vacías.
2. **Catálogo y Build Settings:** `LevelCatalog.asset` con 8 entradas; `DataAssetBuilder` con listas de 8 elementos (si no, la próxima construcción recrea los niveles 9 y 10); `EditorBuildSettings` con la escena renombrada. Un guardado antiguo con `currentLevel = 10` cae al Nivel 1 con un aviso (`LoadLevel`); se acepta.
3. **`PauseMenu`:** «Nivel N / 10» pasa a usar `LevelCatalog.Instance.levels.Length`.
4. **Hostil del CDS:** valores explícitos (visión 14, alerta 1.20, persecución 3.5, pérdida de vista 2.5 s); **no se derivan** del asset del Nivel 2 como hoy.
5. **Profesor Principal:** un objeto llamado **`ProfesorPrincipal`** con `TeacherAI` y su `EnemyDefinition` (visión 16, alerta 1.40, persecución 3.8, pérdida de vista 3.0 s), prefab hostil a escala ×1.25 con material distorsionado. Para que «conozca la posición aproximada del jugador» usa `DynamicPatrolRoute` (radio 4-10 m, se recoloca cada 25 s), sin tocar `TeacherAI`. Aparece a más de 30 m del jugador. La secuencia de sigilo guiado no se hace (§9).
6. **1 profesor inofensivo** nuevo (`Teacher_Harmless`, ruta propia): el CDS queda con hostil + inofensivo + jefe = 3 y `teacherCount = 3`. La validación de NavMesh incluye las rutas nuevas. Misión y piezas sin cambio (5 firmas + panel + salida).
7. **`Level08PlayTest`** nuevo: 3 profesores en escena (hostil, inofensivo y `ProfesorPrincipal`), ser atrapado reinicia en el checkpoint del Nivel 6, y se llega a la salida.

**Hecho cuando:** el juego carga con 8 niveles y `Level_08_CDS` es el último, `Level08PlayTest` pasa y el CDS tiene 3 profesores.
`LevelCatalog.asset`, `EditorBuildSettings.asset` y `PauseMenu` son compartidos y de alto riesgo: avisar antes.

### Fase 6: Cámara que revela al hostil y susto de captura (L) — Persona 6

Todo son **archivos nuevos** que se enganchan solos (`TeacherAddonBootstrap`: al cargar cada escena recorre `TeacherAI.All` y añade los complementos). No se edita `TeacherAI.cs`, ningún prefab ni ningún constructor. Los modelos y el grito se generan en tiempo de ejecución (primitivas y un grito sintetizado), sin assets ni `Resources`.

1. **Cámara (`HostileCameraReveal`):** con `HandCamera` encendida, el hostil muestra un brillo rojo pulsante y un halo con parpadeo estilo VHS visible a través de paredes (shader `Aula0/CameraAura`, que ya forma parte de la build porque lo usan los objetos que brillan con la cámara); el inofensivo no cambia. Alcance 25 / 15 / 8 m según `SaveSystem.CurrentDifficulty` (los tres valores viven en el propio componente). Aplica al guardia del N7 y al jefe. **Sin icono, marcador ni cambio en el HUD.**
2. **Susto (`CaptureScreamer`):** al ser atrapado por un hostil, durante ~1.9 s su cara embiste la cámara con estrobo rojo, estática y un grito sintético, y después aparece la pantalla de captura (misma secuencia que `GuardScreamer`). Se añade a todo hostil que no tenga ya `GuardScreamer`; los inofensivos nunca lo tienen. Si el objeto se llama `ProfesorPrincipal`, usa la variante grande con grito grave. La cara de primer plano replica el aspecto del profesor hostil (§6.2): piel gris verdosa, lentes, ojos blancos brillantes y sonrisa con dientes. Solo ocurre **al ser atrapado**, igual en las tres dificultades; no cambia el reinicio ni el checkpoint.
3. ~~**Opción «Reducir parpadeos»** en Opciones~~ (**quitada de Opciones el 2026-12-03**; `GameSettings.ReduceFlashing` sigue en el código, solo en memoria y apagado): el estrobo (hoy unos 13 destellos por segundo) se sustituye por un tinte rojo fijo. Aplica solo al nuevo `CaptureScreamer`; `GuardScreamer` no se modifica.
4. **`CaptureAddonsPlayTest`** nuevo: carga la escena del Nivel 2 y comprueba que el hostil se revela con la cámara y el inofensivo no, que ser atrapado dispara el susto (`PlayCount` +1, capa retirada después) y que el reinicio funciona.

**Hecho cuando:** `CaptureAddonsPlayTest` pasa y a mano se ve la diferencia hostil/inofensivo con la cámara y el susto al ser atrapado en el Nivel 2.

### Fase 7: Biblioteca: pantalla negra, linterna azul y figuras (L) — Persona 7

1. **Pantalla negra tras perder:** `LevelManager.Start` quita el velo de `ScreenFade` si no hay un fundido de entrada pendiente; `RestartAfterCapture` llama a `ScreenFade.RequestFadeIn()`; `GameState.ResetForScene` también reinicia los estáticos que sobreviven a la recarga (`_Aula0HaloDim`, sacudida y filtro de la cámara).
2. **Linterna azul al volver de un nivel.** Fuentes de azul que existen hoy: `L07_BlueHour_PostProcess`, el cielo de `BlueHourAtmosphere`, el Volume de apagón del N3 y el filtro VHS; la linterna es cálida (1, 0.97, 0.85). Pasos: reproducir volviendo desde **N2, N3 y N7 por separado**; con el *Rendering Debugger* (pestaña *Volume*) comparar los Volumes activos, y en Play comparar `RenderSettings` y el `Light` de la linterna entre la primera visita y el regreso; corregir en el origen. **No se edita `Flashlight.cs`**: si la causa está ahí, se corrige con un componente propio de la biblioteca que reasigna color e intensidad.
3. **Figuras inmóviles** de aspecto humano pero equivocado (muy altas y pálidas, sin rasgos, cabeza ladeada; de espaldas entre estanterías o sentadas leyendo con el libro al revés). Modelo y materiales propios generados por código con prefijo `L01_Figura_`, **sin tocar `Level01Builder.BuildAll`**.
   - Con los componentes que ya existen (`UnseenTurner`, `UnseenMover`) giran o se acercan 1-2 m cuando el jugador no las ve. **No persiguen, no dañan y no llevan `TeacherAI` ni `NavMeshAgent`.** Su silueta es distinta a la del profesor hostil.
   - `FigureAnchor` repartidos y un `LibraryFigureSpawner` en tiempo de ejecución; la escena solo recibe **un objeto nuevo** (`_LibraryFigures`). A 3 m o más de las puertas-portal y de la recepción.
   - Cantidad: 3 en la primera visita y +1 por cada nivel completado (`levelsCompleted`), hasta 8. No cambia con la dificultad.
   - Audio: drones, crujidos y silencios, **sin voces ni susurros hablados** (GDD §23).
4. **Prueba de regresión nueva** (`LibraryLookTest`, archivo propio): carga la biblioteca (a) como primera visita, (b) después de cargar el Nivel 3 y de cargar el Nivel 7, y (c) tras simular una captura y reiniciar; compara luminancia media (dentro de ±20 % de la primera visita) y relación azul/rojo (no mayor a 1.15 veces la de la primera visita). Falla si reaparece el defecto.

**Hecho cuando:** `LibraryLookTest` pasa, hay capturas con 3, 6 y 8 figuras (`Capturas del Nivel 1`) y la prueba de flujo N1-2 sigue en verde.
La escena de la biblioteca tiene ~58 000 líneas de YAML: un solo dueño y cambios mínimos.

## 7. Revisión del checkpoint del Nivel 6

**Lo que ya funciona (leído en el código):**
- `SaveSystem.CheckpointLevel = 6`; `SetCurrentLevel` marca `checkpointReached` al **entrar** a cualquier nivel ≥ 6.
- `RestartLevelIndex` devuelve 6 si el checkpoint se alcanzó y 1 si no. `EndScreens` y `LevelManager.RestartAfterCapture` lo usan: sin checkpoint llaman a `RestartRun()` (equipo inicial de la dificultad); con checkpoint conservan el equipo.
- La pantalla de captura dice «Reinicias desde el checkpoint del Nivel 6». `PauseMenu` muestra el estado del checkpoint. `Level07PlayTest` comprueba que una captura en N7 reinicia en el Nivel 6.
- `NewGame` crea un guardado nuevo, así que una partida nueva reinicia el checkpoint.

**Huecos encontrados y quién los arregla:**

| # | Hueco | Decisión y arreglo | Fase |
|---|---|---|---|
| 1 | El GDD dice «superado el checkpoint»; el código lo marca al **entrar** | **Decidido: se marca al entrar al Nivel 6.** Ser atrapado dentro de Rectoría reinicia Rectoría. GDD corregido | hecho |
| 2 | No existe prueba del Nivel 6; `Level07PlayTest` aún asume que el Nivel 6 no existe | Crear `Level06PlayTest` y corregir esa aserción | 4 |
| 3 | Nada prueba que, tras reiniciar en el 6 y completarlo, la biblioteca lleve al siguiente nivel | `Level06PlayTest` lo cubre; la captura en el CDS la cubre `Level08PlayTest` | 4 y 5 |
| 4 | `SaveSystem` conserva un comentario obsoleto | Reescribirlo | 4 |
| 5 | `LevelDefinition.isCheckpoint` no lo lee ningún código y repite el 6 de `SaveSystem` | Se conserva como dato informativo; `CurveVerifier` comprueba que solo `Level_06` lo tiene y que coincide con `CheckpointLevel` | 1 |
| 6 | `PauseMenu` dice «Nivel N / 10» | Usa el tamaño del catálogo (8) | 5 |
| 7 | `RestartAfterCapture` no pide fundido de entrada (también afecta al reinicio en el 6) | Se corrige junto con la pantalla negra | 7 |
| 8 | Modo Hardcore (sin checkpoint) del GDD §20 | Fuera de alcance (§9); el checkpoint no se puede desactivar | — |

La renumeración no cambia el checkpoint: Rectoría sigue siendo el Nivel 6.

## 8. Verificación y entrega

**Criterios de aceptación (todos obligatorios, se comprueban al final):**
1. `Verificar curva de dificultad` pasa: 2 < 3 < 4 < 5 < 6 < 7 < 8 en Fácil, Medio y Difícil con margen ≥ 1.0, y sin diferencias «pendientes» contra los `EnemyDefinition` reales.
2. `DetectionProbe`: la distancia de detección sale ×0.65 / ×1 / ×1.25 de la visión de cada nivel.
3. Los niveles 2-7 cumplen «1 tarea + 1 salida» y el 8 «2 tareas + salida»; las piezas son 2, 3, 3, 3, 3, 4, 5 (niveles 2 a 8) en las tres dificultades.
4. Los profesores por nivel son **0, 1, 2, 2, 2, 3, 3, 3** (niveles 1 a 8), iguales en las tres dificultades y nunca más de 3; el CDS tiene hostil + inofensivo + `ProfesorPrincipal`.
5. `LibraryLookTest` pasa (luminancia y azul/rojo en las tres visitas).
6. `Level06PlayTest` pasa (checkpoint, reinicio y regreso).
7. Con la cámara se identifica al hostil y no al inofensivo, en cualquier nivel.
8. Ser atrapado por un hostil en cualquier nivel del 2 al 8 muestra el susto de captura y reinicia donde corresponde.
9. Jugar una partida completa del Nivel 1 al 8 en cada dificultad. En Fácil, un jugador nuevo termina los niveles 1-5 sin ser atrapado más de 3 veces por nivel.

**Cada fase entrega:** código, su prueba actualizada o nueva, capturas en `Logs/` y, si cambia algo, las líneas de su nivel en AGENTS.md y el PRD (solo las suyas).

**Riesgos:**
- Reconstruir un nivel reescribe su escena (3-4 min): cada persona reconstruye solo el suyo, avisa antes y no ejecuta `BuildAll`.
- Renombrar la escena y el constructor del CDS (Fase 5) rompe referencias si no se usa `MoveAsset`.
- `Shader.Find("Aula0/CameraAura")` solo funciona si el shader está en la build: lo está, pero hay que comprobarlo en una build.
- Terminar todo en un día es apretado: por eso cada fase ordena sus tareas de más a menos valor y no hay trabajo compartido que bloquee.
- Desde la IA no se puede abrir Unity: compilación, NavMesh, capturas y pruebas de Play las ejecuta el equipo con las herramientas de AGENTS.md.

## 9. Fuera de este plan (decidido)

- Niveles «Salas de cómputo» y «Auditorio»: **cancelados**.
- **Cantidades de piezas distintas según la dificultad** (Fácil −1, Difícil +1): requieren cambiar scripts compartidos (`SignatureSpawner`, `MissionItemGoal`…) y crearían dependencias entre fases. Hoy la dificultad se nota en la percepción de los profesores, el aguante, la batería y el alcance de la cámara.
- **Una tabla de balance común** (`BalanceTable`) y un menú para aplicarla: se sustituyen por los números escritos en cada fase y por `CurveVerifier`.
- Compartir código entre `GuardScreamer` y `CaptureScreamer`: queda duplicado; unificarlos es una tarea posterior.
- Modos Historia y Hardcore: no se hacen.
- «Secuencia de sigilo guiado» del Profesor Principal (RF-27): no se hace; el jefe se evita escondiéndose y rompiendo la línea de visión. Solo se implementa su conciencia aproximada del jugador.
- Pantalla de victoria real y créditos (RF-55), splash, «contener la respiración» y build Web: siguen pendientes con su estado actual en el PRD.
- Balance manual fino: el plan fija los valores iniciales; los ajustes tras jugar se hacen en cada nivel y `CurveVerifier` impide romper el orden.

## 10. Documentación actualizada con este plan

Se actualizaron: **AGENTS.md** (8 niveles, dificultad en profesores, sección «Balance y dificultad», regla de «no construir» de la cámara), **PRD** (versión 0.3, tablas de niveles, requisitos RF-70 a RF-79 y §10 #21-#27) y **BRIEF**. El **GDD** conserva su texto original con una nota de vigencia y las cifras de niveles y profesores corregidas.
