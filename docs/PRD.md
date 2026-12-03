# Aula 0 — PRD (Documento de requisitos de producto)

- **Fuente de verdad de diseño:** [GDD.md](GDD.md) (las referencias «GDD §N» de este documento apuntan a sus secciones). Este PRD lo convierte en requisitos verificables y registra **qué está hecho en el código** y **dónde el GDD se contradice**.
- **Resumen ejecutivo:** [BRIEF.md](BRIEF.md). **Reglas para quien programe (humano o IA):** [../AGENTS.md](../AGENTS.md). **Plan de balanceo y dificultad:** [PLAN_BALANCEO.md](PLAN_BALANCEO.md).
- **Versión:** 0.3 (2026-12-01: 8 niveles con el CDS como final, dificultad que afecta a los profesores, contrato de misión y plan de balanceo; revisar en equipo antes de congelar).

## Cómo leer este documento

- Cada requisito tiene un ID (`RF-` funcional, `RNF-` no funcional) y una prioridad: **MVP**, **Deseable** o **Extra** (las categorías del GDD §25).
- **Estado** refleja el código al momento de escribir esto: ✅ implementado · 🟡 parcial · ⬜ pendiente. Lo verifiqué leyendo los scripts, no jugando cada caso; el *Estado* del Nivel 1 debe confirmarse con la prueba de humo (`Aula 0 > Prueba de humo (Play)`).
- Donde el código **difiere** del GDD se indica como **Δ GDD**.

---

## 1. Objetivos y no-objetivos

### Objetivos
1. Entregar un juego de terror en primera persona jugable de principio a fin, con 8 niveles ambientados en áreas reales de la UTEZ (el último es el CDS).
2. Que la tensión surja del sigilo, la información limitada y el sonido, **no** del combate ni de jumpscares constantes.
3. Que el equipo pueda construir niveles en paralelo sin pisarse (ver `AGENTS.md`).

### No-objetivos (explícitos en el GDD)
- Combate, armas, vida del jugador, economía, tienda o mejoras (GDD §19).
- Diálogos hablados o voces (GDD §23).
- Minimapa, brújula o marcador **en pantalla o en el HUD** que distinga profesores hostiles de inofensivos (GDD §16). Excepción decidida: la cámara de mano revela al hostil con un efecto en el lente (RF-73, §10 #22).
- Partidas múltiples en el MVP (GDD §26). *Selector de dificultad:* el GDD §20 lo excluía del MVP; el equipo decidió añadir 3 dificultades que cambian el equipo inicial y, en todos los niveles, la percepción de los profesores y la carga de cada misión (ver RF-45 y RF-70). Los modos Historia y Hardcore **no se hacen**.
- Tercera persona o zoom manual (GDD §15).

## 2. Usuarios

| Perfil | Qué busca | Implicación de diseño |
|---|---|---|
| Estudiante universitario (16+) | Reconocer su campus vuelto extraño | Iconografía real: letreros, horarios, gafetes, pizarrones |
| Fan del terror atmosférico (Backrooms, P.T., Outlast) | Tensión sostenida sin combate | Sigilo, sonido espacial, recurso limitado (linterna) |
| Evaluadores académicos | Build funcional y mecánicas del GDD sin bugs críticos | Criterios de «terminado» (§8) |

## 3. Requisitos funcionales

### 3.1 Jugador y controles

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-01 | Movimiento en primera persona con `CharacterController` (caminar, cámara libre 360° con clamp vertical), independiente del framerate | MVP | ✅ |
| RF-02 | Correr con resistencia: 5 s continuos en Medio (Fácil 7 s, Difícil 4 s), 8 s para recuperar; correr genera ruido que los profesores pueden oír | MVP | ✅ `PlayerStamina` lee `DifficultyInfo.CurrentProfile.runSeconds` (7 / 5 / 4 s), recuperación 8 s, umbral de reanudación 20 % (Fase 1; lo confirma `Level02PlayTest`) |
| RF-03 | Agacharse (Ctrl / B) para reducir ruido y visibilidad | MVP | ✅ (`PlayerMotor`) |
| RF-04 | Esconderse (E cerca de casillero/escritorio/cubículo): duración indefinida, 0.5 s de vulnerabilidad al salir | MVP | ✅ (`PlayerHide`, `HideSpot`) |
| RF-05 | Contener la respiración al esconderse (reduce ruido) | Deseable | ⬜ (GDD §4 la lista como acción; no aparece en §14) |
| RF-06 | Interactuar con E / Y: puertas, notas, objetos | MVP | ✅ (`PlayerInteractor`, `Interactable`) |
| RF-07 | Head-bob sutil y *camera shake* leve cuando hay un profesor hostil cerca | MVP | ✅ (`PlayerLook`, `GameEvents.CameraShake`) |
| RF-08 | Controles de teclado y gamepad según la tabla de GDD §14 | MVP | ✅ (`PlayerInput`, `InputSystem_Actions`). El remapeo es Extra ⬜ |

### 3.2 Linterna y pistas ambientales

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-10 | Linterna (F / X) con cono de luz, batería 0–100 %, consumo ≈1 % cada 2 s en Medio (×0.7 en Fácil, ×1.3 en Difícil), recarga muy lenta apagada | MVP | ✅ `Flashlight`: 0.5 %/s × `batteryDrainMul` (0.7 / 1 / 1.3), recarga 0.12 %/s (Fase 1; lo confirma `Level02PlayTest`) |
| RF-11 | Batería baja: indicador blanco → amarillo → rojo parpadeante; a 0 % no se puede encender | MVP | ✅ (`HudController`: blanco >40 %, amarillo >15 %, rojo parpadeante) |
| RF-12 | La luz cerca de un profesor hostil aumenta la probabilidad de detección | MVP | ✅ (`EnemyDefinition.lightMultiplier`, `lightNoticeRange`) |
| RF-13 | Objetos importantes (letreros, horarios, gafetes) resaltan al iluminarlos con la linterna y se leen con E: **única guía de navegación** | MVP | ✅ resaltado con linterna (`FlashlightReveal`, `ReadableNote.requiresFlashlight`). **Δ GDD:** además existe la **cámara de mano** (`CameraRevealable`, filtro VHS, resalta a través de paredes), que no está en el GDD. Decidir si es mecánica oficial (ver §10) |
| RF-14 | Baterías extra que recargan parcialmente la linterna | Deseable | ⬜ |

### 3.3 Enemigos e IA

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-20 | Profesor hostil con máquina de estados: Patrulla → Investiga → Persigue → Busca → Regresa a patrulla; captura al contacto | MVP | ✅ (`TeacherAI`: `Patrol, Investigate, Chase, Search, ReturnToPatrol, Capture`) |
| RF-21 | Detección por visión (distancia, campo de visión, instantánea cerca), luz y ruido, con multiplicadores por correr, agacharse y linterna | MVP | ✅ (`EnemyDefinition`) |
| RF-22 | Navegación con NavMesh y rutas por waypoints con variación aleatoria | MVP | ✅ (`LevelNavMesh`, `PatrolRoute`). Cada escena necesita su NavMesh horneado |
| RF-23 | Si el jugador se esconde a tiempo, el profesor pierde el rastro y vuelve a patrullar | MVP | ✅ |
| RF-24 | Parámetros de IA ajustables **por nivel** sin tocar código (velocidad, radio de detección, sensibilidad al ruido) | MVP | ✅ `EnemyDefinition` como ScriptableObject, uno por nivel (2-7 y CDS) y uno para el Profesor Principal. Cada constructor escribe los valores de su nivel según el plan §3.4 |
| RF-25 | Profesor **inofensivo**: patrulla/permanece en ruta, ignora al jugador por completo, animación de rutina opcional; visualmente casi idéntico al hostil | MVP | 🟡 `HarmlessTeacherAI` + `Teacher_Harmless.prefab` compartido, usado en los niveles 3, 4 y 5 (verificado con la prueba de flujo del Nivel 3) y se añade a los niveles 6 y 8 (Fases 4 y 5); el Nivel 2 no lo usa (los inofensivos aparecen desde el Nivel 3, §10 #25) |
| RF-26 | Diferencia visual sutil pero aprendible entre hostil e inofensivo (postura, ritmo de paso o un detalle de vestuario); sin indicador en HUD | MVP | 🟡 suéter distinto (`M_TeacherSweaterHarmless`) y, en el Nivel 3, andar calmado y sin tics (ajustes de `TeacherVisual` en la instancia). Hostil, inofensivo y guardias del Nivel 7 comparten el aspecto de la imagen de referencia del equipo (criatura alta y flaca, encorvada con la pose horneada, andar torcido, lentes; `TeacherModelBuilder` y `GuardPrefab`): el hostil tiene garras, ojos blancos brillantes y sonrisa de dientes; el inofensivo, manos normales, ojos apagados y boca cerrada (ver plan §6.2) |
| RF-27 | Profesor Principal (jefe): más grande y distorsionado, conoce la posición aproximada del jugador, solo en el Nivel 8 (CDS). **La secuencia de sigilo guiado queda fuera** (§10 #24) | MVP | ⬜ existe su `EnemyDefinition` pero no está en la escena; se implementa en la Fase 5 |
| RF-28 | Pasos de profesores distorsionados y direccionales (hostil) vs regulares (inofensivo) | MVP | 🟡 (existe `step_teacher_*`; falta la variante regular) |
| RF-29 | **Guardia de seguridad corrompido** (solo Nivel 7): enemigo propio del estacionamiento con la misma IA del profesor hostil (`TeacherAI` + `EnemyDefinition` propio, más rápido), modelo y animación propios (`GuardVisual`: cojera, brazos larguísimos, espasmos, linterna moribunda), radio que lo manda a revisar zonas *aproximadas* cerca del jugador (`GuardRadioSweep`) y **screamer** al capturar (`GuardScreamer`, solo presentación). 2 guardias inofensivos con el mismo modelo (diferencia sutil: sin espasmos, linterna estable). **Δ GDD** §7/§12: ver §10 #17 | — | ✅ (`Level07Builder`; prueba de flujo del Nivel 7) |

### 3.4 Misiones, niveles y progreso

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-30 | Cada nivel tiene una misión breve formada por objetivos ordenados; se comunican por notas, pizarrones y letreros | MVP | ✅ motor (`MissionManager`, `MissionDefinition`) · 🟡 contenido: misiones de los niveles 1 y 2 |
| RF-31 | Completar la misión habilita la salida al siguiente nivel | MVP | ✅ (`LevelManager.CompleteLevel`, `ExitTurnstile`) |
| RF-32 | Objetivo disparado antes de tiempo se difiere hasta que los anteriores terminen (sin softlocks) | MVP | ✅ |
| RF-33 | Contador de progreso del nivel (p. ej. 2/3) nunca excede el total ni baja de 0, y se reinicia con el nivel | MVP | ✅ |
| RF-34 | Escalado de profesores por nivel según la tabla de §5 | MVP | 🟡 `teacherCount` se guarda en `LevelDefinition` pero **ningún código lo lee**; cada escena coloca sus profesores a mano. cada constructor sigue la plantilla del plan §3.4 y `Verificar curva de dificultad` (Fase 1) lo comprueba |
| RF-35 | 8 niveles temáticos según la tabla de §5, 5–8 min cada uno | MVP | 🟡 los 8 están construidos (1-7 y el CDS, hoy Nivel 10 en código). Falta validar en Unity el 6 y balancear todos (ver §5.1) |
| RF-36 | Notas opcionales de estudiantes que amplían el lore | Deseable | ✅ (4 notas en el Nivel 1) |
| RF-37 | Eventos scripted no letales (sustos ambientales) | Deseable | 🟡 (`UnseenMover`, `UnseenTurner`, `FlickerLight`, `GhostPaper`) |

### 3.5 Derrota, checkpoint y guardado

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-40 | Ser atrapado reinicia desde el Nivel 1, o desde el Nivel 6 si ya se **entró** a él (el checkpoint se marca al entrar, §10 #18) | MVP | ✅ `SaveSystem.RestartLevelIndex`; verificado con `Level06PlayTest` (RF-76) y `Level07PlayTest` |
| RF-41 | Autoguardado en JSON: nivel actual, checkpoint alcanzado, notas leídas | MVP | ✅ (`aula0_save.json` en `persistentDataPath`) |
| RF-42 | Quedarse sin batería en oscuridad total prolongada deja al jugador vulnerable | MVP | 🟡 por verificar (parpadeo de linterna a 0 % existe) |
| RF-43 | **Inventario entre niveles:** los objetos clave obtenidos (cámara, linterna, hoja de no adeudo) se conservan al pasar de nivel | MVP | ✅ (`SaveData.items`, `PlayerInventory`; las firmas del nivel no se conservan) |
| RF-45 | **Dificultad** al empezar partida (Fácil / Medio / Difícil), se elige en «Nueva partida» y se guarda. Decide el equipo inicial (Fácil = cámara+linterna+hoja · Medio = solo cámara, con ella los otros dos brillan · Difícil = nada) y, **en todos los niveles**, el perfil de RF-70 | MVP | 🟡 el equipo inicial está hecho (`Difficulty`, `MainMenuController`); el perfil, en implementación (Fase 1). **Δ GDD**: el GDD §20 no tenía selector en el MVP |
| RF-46 | **Bucle de la biblioteca (hub):** con el equipo reunido, cualquier puerta se cierra sola y lleva al siguiente nivel; al terminar un nivel se vuelve a la biblioteca, en la zona de recepción, y cualquier puerta lleva al siguiente | MVP | ✅ niveles 1–7 y CDS disponibles (el CDS pasa a Nivel 8 con la Fase 5). **Δ GDD**: el GDD describe avance lineal directo |
| RF-48 | **Guía de salida en el Nivel 2:** al reunir las firmas aparecen señales verdes luminosas de «SALIDA» con flecha (14, repartidas por pasillos y conectores) que llevan hasta el salón de inicio, y una sobre su puerta. Sin mapa ni brújula (diegético) | MVP | ✅ (`Level02Builder.BuildExitGuide`, activadas por `ObjectiveGate`) |
| RF-47 | Nivel 2 «Docencia 1»: pasillos y salones como las fotos de referencia (baldosa beige, columnas de terracota, banda de vidrio, ladrillo amarillo, pupitres con paleta), 1 profesor hostil que persigue (decisión del plan de balanceo, Fase 1), escondites, 2 firmas al azar (pared, suelo o mesa) que brillan con la cámara, distorsiones tipo Backrooms | MVP | ✅ (`Level02Builder`) |
| RF-49 | Nivel 7 «Estacionamiento infinito»: estacionamiento **sin bordes, generado por bloques alrededor del jugador y distinto en cada visita** (`ParkingWorld`: semilla por visita, bloques deterministas, reserva de objetos, NavMesh y luces en tiempo real), congelado en la hora azul (cielo, niebla baja, halos que atraviesan la niebla); zonas normales, escasas y anómalas (autos hundidos, flotando, cortados, sin ruedas, de pie…), alamedas y calles que no terminan, y piezas especiales al azar (plaza con la fuente de la UTEZ y sus estructuras rojas, fuente seca, hundida y desplazada, objetos transportados, acceso con muros de piedra y rojos); assets basados en fotos de los estacionamientos de la UTEZ (luminarias LED y faroles de globo, palmeras encaladas, árboles de hoja ancha, motos, guarniciones amarillas, barreras naranjas) además de la pieza de inicio (puerta de Docencia 1, fuente incompleta); **4 firmas que aparecen una a la vez** a 45-75 m (brillan con la cámara a través de la niebla); escondites bajo camionetas altas; al reunirlas, **la salida aparece lejos** y los **faros de los autos se encienden por delante del jugador** a lo largo de la ruta (diegético, sin mapa) hasta la avenida, la caseta y la pluma; salida a la biblioteca | — | ✅ construido y verificado con su prueba de flujo y la validación de 6 semillas (falta jugarlo a mano para balance y rendimiento en una build) |
| RF-44 | Modo Historia (sin captura) y modo Hardcore (sin checkpoint) | Deseable / Extra | ⬜ |

### 3.6 UI, HUD y flujo de pantallas

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-50 | HUD minimalista: batería de linterna (esquina inferior derecha), resistencia (solo al usarse), icono de interacción | MVP | ✅ (`HudController`) |
| RF-51 | Misión activa visible en pausa y con Tab; se actualiza al completar objetivos | MVP | ✅ |
| RF-52 | Menú principal: Nueva partida · Continuar · Opciones · Salir | MVP | ✅ (`MainMenuController`, `OptionsPage`) |
| RF-53 | Menú de pausa: Reanudar · Misión actual · Opciones · Salir, con «Nivel N / 8» y aviso de checkpoint | MVP | 🟡 `PauseMenu` (hoy dice «/ 10» fijo; usa el tamaño del catálogo tras la Fase 5) |
| RF-54 | Pantalla de captura (derrota) con reintento desde el punto correcto | MVP | ✅ (`EndScreens`) |
| RF-55 | Pantalla final de victoria → créditos → menú principal | MVP | 🟡 existe una pantalla de transición provisional («Fin de la demostración»); faltan victoria real y créditos |
| RF-56 | Splash screen con el logo del estudio | MVP | ⬜ |
| RF-57 | Introducción de nivel **mínima**: nombre, una frase con el objetivo y 5 teclas (sin párrafos) | — | ✅ (`BriefingPanel`; añadida por el equipo, no está en el GDD). No se repite al volver a la biblioteca |
| RF-58 | Tipografía tipo «letrero institucional» | MVP | ✅ (Latin Modern en `Resources/Fonts`) |

### 3.7 Audio

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-60 | Ambiente diegético (zumbido de fluorescentes, pasos, crujidos del edificio) **y música** en el menú, la biblioteca, cada nivel y la persecución (Δ GDD, ver §10 #28) | MVP | ✅ (`AmbientEmitter`, `AmbientCreaks`, `AudioService`, `MusicDirector`) |
| RF-61 | Pasos del jugador según superficie | MVP | ✅ (`SurfaceTag`, `PlayerFootsteps`: mármol, alfombra, loseta) |
| RF-62 | Capas tensionales (drones ascendentes) en encuentros hostiles | MVP | 🟡 por verificar |
| RF-63 | Sonido de campana de cambio de clase sin nadie presente | MVP | ⬜ |
| RF-64 | Drone bajo con reverberación en el menú | MVP | 🟡 (hay zumbido y tono de sala; no un drone dedicado) |
| RF-65 | Tema breve y ambiguo para victoria/final | MVP | ⬜ |

### 3.8 Balance y dificultad (decidido 2026-12-01)

Detalle y fases en [PLAN_BALANCEO.md](PLAN_BALANCEO.md).

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-70 | **Perfil de dificultad** que se aplica en todos los niveles: visión ×0.65 / ×1 / ×1.25, aviso de linterna ×0.6 / ×1 / ×1.2, oído ×0.7 / ×1 / ×1.2, alerta ×0.8 / ×1 / ×1.2, pérdida de vista ×0.8 / ×1 / ×1.2, búsqueda ×0.8 / ×1 / ×1.25, persecución ×0.95 / ×1 / ×1, aguante 7 / 5 / 4 s, batería ×0.7 / ×1 / ×1.3, alcance de la cámara sobre el hostil 25 / 15 / 8 m (ni el número de profesores ni el de piezas forman parte de la dificultad) | MVP | 🟡 Fase 1 hecha (`DifficultyInfo.Profile`, `TeacherAI.Effective`, aguante, batería, resumen del menú; `DetectionProbe` y `Level02PlayTest` lo comprueban); falta el alcance de la cámara (Fase 6) |
| RF-71 | **Curva creciente:** el índice de dificultad sube en cada nivel (2 < 3 < 4 < 5 < 6 < 7 < 8) en Fácil, Medio y Difícil con margen ≥ 1.0, y el CDS es el más difícil; lo verifica una herramienta de editor | MVP | 🟡 `CurveVerifier` (`Aula 0 > Verificar curva de dificultad`) ya pasa con márgenes 1.9 / 2.5 / 2.6; los niveles 3-8 aún tienen valores «pendientes» que corrigen las fases 2-5 |
| RF-72 | **Contrato de misión:** niveles 2-7 con una tarea principal + salida explícita; Nivel 8 con dos tareas + salida. **Piezas** de la tarea principal en Medio: 2, 3, 3, 3, 3, 4, 5 (niveles 2-8), sin bajar de un nivel al siguiente e iguales en las tres dificultades (hoy 2, 12, 4, 4, 1, 4, 5) | MVP | ⬜ Fases 2 a 5 |
| RF-73 | La **cámara de mano revela al profesor hostil** (contorno rojo con distorsión VHS) y no al inofensivo, sin marcador en el HUD | MVP | ✅ `HostileCameraReveal` + `TeacherAddonBootstrap` (tinte rojo, luz y halo VHS a través de paredes; 25 / 15 / 8 m); `CaptureAddonsPlayTest` en verde |
| RF-74 | **Biblioteca de terror:** figuras inmóviles extrañas (3 + 1 por nivel completado, máx. 8) que no persiguen ni dañan, sin voces | MVP | 🟡 Fase 7 en código (`LibraryFigureSpawner`, `FigureAnchor`, `LibraryFigureAudio`, `Aula 0 > Biblioteca: colocar figuras`); falta ejecutar la herramienta en Unity y revisar las capturas |
| RF-75 | Al volver a la biblioteca (tras un nivel o tras una captura) no hay pantalla negra ni tinte azul en la linterna; hay prueba de regresión | MVP | 🟡 Fase 7 en código (velo de `ScreenFade`, `RestartAfterCapture`, `LibraryLookGuard`, `LibraryLookTest`); falta correr la prueba en Unity. El origen exacto del azul no está confirmado: la prueba lista lo que cambia entre visitas |
| RF-76 | Checkpoint del Nivel 6 verificado con `Level06PlayTest`: entrar, ser atrapado, reiniciar en el 6, completar y volver a la biblioteca | MVP | ✅ `Level06PlayTest` en verde (incluye la puerta de la biblioteca al Nivel 7) |
| RF-77 | El juego tiene 8 niveles: se renumera el CDS a Nivel 8 y se eliminan los niveles 8 y 9 originales del catálogo | MVP | ⬜ Fase 5 |
| RF-78 | **Plantilla de profesores:** máximo 3 por nivel y nunca menos que en el nivel anterior: 0, 1, 2, 2, 2, 3, 3, 3 (niveles 1-8), iguales en las tres dificultades; 1 hostil por nivel hasta el 7, y el CDS con hostil + inofensivo + Profesor Principal | MVP | ⬜ Fases 1 a 5 (hoy 0, 2, 3, 4, 2, 1, 3, 1) |
| RF-79 | **Susto de captura** para todo profesor hostil (guardia del Nivel 7, profesores y Profesor Principal): al ser atrapado el jugador, la cara del enemigo embiste la cámara con estrobo rojo, estática y un grito sintético (~1.9 s) antes de la pantalla de captura; solo al capturar, igual en las tres dificultades; opción «Reducir parpadeos» | MVP | ✅ guardia del Nivel 7 (`GuardScreamer`) y todo hostil (`CaptureScreamer`, variante grande para `ProfesorPrincipal`); la opción «Reducir parpadeos» se quitó de Opciones (2026-12-03; el código la conserva para la prueba); `CaptureAddonsPlayTest` en verde. Falta verlo a mano en una build |

## 4. Requisitos no funcionales

| ID | Requisito | Estado |
|---|---|---|
| RNF-01 | FPS estable en la plataforma objetivo (meta a definir, ver §10) | ⬜ sin medir |
| RNF-02 | Build Windows funcional y probada | ⬜ |
| RNF-03 | Build Web ligera y probada | ⬜ (no hay target ni ajustes de WebGL verificados) |
| RNF-04 | Ningún softlock en ningún nivel | 🟡 solo cubierto para el Nivel 1 por la prueba de humo |
| RNF-05 | Estilo visual: low-poly, paleta desaturada (grises, beige institucional) con acentos verdosos/amarillentos en luces; contraste oscuridad/fluorescente | ✅ en el Nivel 1 |
| RNF-06 | Construcción de niveles en paralelo sin conflictos de merge (un dueño por escena; sistemas compartidos en prefab) | ⬜ ver `AGENTS.md` y el diagnóstico de arquitectura |
| RNF-07 | Bitácora de testing compartida por el equipo (hoja de cálculo o tablero) | ⬜ |

## 5. Contenido por nivel

Tabla consolidada del GDD §7, §9 y §20 con las decisiones del equipo hasta 2026-12-01. **El juego tiene 8 niveles** (§10 #21): Salas de cómputo y Auditorio se cancelaron. «Profesores objetivo» son iguales en las tres dificultades y siguen la regla de máximo 3 por nivel y nunca menos que en el anterior (0, 1, 2, 2, 2, 3, 3, 3; §10 #25). La misión objetivo sigue el contrato de [PLAN_BALANCEO.md](PLAN_BALANCEO.md) §4 y la dificultad debe subir de un nivel al siguiente (§3 del plan).

| # | Área | Descripción | Profesores objetivo (Medio) | Misión objetivo | Estado |
|---|---|---|---|---|---|
| 1 | Biblioteca / Centro de información | Estanterías con libros de materias inexistentes; pasillos angostos | 0 hostiles (Δ GDD) + figuras inmóviles extrañas (RF-74) | Hub: reunir cámara, linterna y hoja | ✅ jugable (hub) |
| 2 | Docencia 1 | Salones numerados sin lógica (205→340), fluorescentes parpadeantes | 1 hostil (hoy 2) | 2 firmas (Difícil 3) + salida | ✅ jugable |
| 3 | Docencia 4 | Réplica del edificio real (2 plantas, pasillo único, escalera en U con ventanal al bosque, salas de cómputo, auditorio, sala de internet, Soporte técnico, baños, «salida» falsa al oeste) | 1 hostil + 1 inofensivo | 3 monitores + salida; el apagón y el chispazo se disparan al cumplirlos (breaker decorativo) | ✅ reconstruido con la Fase 2; `Level03PlayTest` en verde |
| 4 | Cafetería | «El Balcón»: plataforma elevada, 12 mesas largas, barra en L, cocina y cocina industrial | 1 hostil + 1 inofensivo | «Paga tu cuenta»: 3 tickets y pagar + salida; los 5 equipos ruidosos quedan como señuelos | ✅ reconstruido con la Fase 3; `Level04PlayTest` en verde |
| 5 | CECADEC | Edificio de 2 pisos; terminales anómalas con minijuego de cortacircuitos | 1 hostil + 1 inofensivo | 3 terminales + salida | 🟡 reconstruido con la Fase 3 (informe de NavMesh sin errores); falta el recorrido manual |
| 6 | Rectoría (**checkpoint**) | Oficinas silenciosas; documentos y fotos que cambian al no mirarlos | 1 hostil + 2 inofensivos (§10 #20 y #25) | `stamp_expediente`: consultar el registro, recoger el expediente 06-R y sellarlo en Secretaría (3 pasos encadenados por `MissionStepChain`, iguales en las tres dificultades) + `return_library` | ✅ construido; `Level06PlayTest` en verde |
| 7 | Estacionamiento infinito | Mundo infinito generado por bloques, hora azul, autos ajenos | 2 guardias hostiles (uno ronda la firma activa) + 2 inofensivos (§10 #17, #30) | 4 firmas + 3 autos + salida | ✅ construido (§10 #19) |
| 8 | CDS (**final**) | Estaciones de desarrollo con código que se modifica solo; confrontación final | 1 hostil + 1 inofensivo + Profesor Principal | 5 firmas + panel de recordatorios + salida real | 🟡 jugable; en código aún es el Nivel 10 y **no tiene al Profesor Principal** (Fase 5) |

> El Nivel 1 en código es un **espacio seguro / punto de encuentro**: su misión es reunir la cámara, la linterna y la hoja de no adeudo antes de abrir ninguna puerta. Es una decisión del equipo que reemplaza el «1 profesor hostil» del GDD.

### 5.1 Estado de desarrollo (diciembre 2026)

Los niveles se construyeron fuera de orden: el CDS se adelantó a partir de los croquis reales y el Nivel 7 se construyó antes que el 6. Desde 2026-12-01 el juego tiene **8 niveles** y el último es el CDS.

Estado al 2026-12-01:

- **Nivel 1** (Biblioteca / hub) — ✅ jugable.
- **Nivel 2** (Docencia 1) — ✅ jugable.
- **Nivel 3** (Docencia 4) — ✅ reconstruido con la Fase 2: 1 hostil + 1 inofensivo, 3 monitores (1 por sala arriba), apagón y chispazo con el último monitor y breaker decorativo; `Level03PlayTest` y `CurveVerifier` en verde.
- **Nivel 4** (Cafetería) — ✅ reconstruido con la Fase 3: misión `pay_bill` (3 tickets + pagar) + `return_library`, 1 hostil + 1 inofensivo y 5 equipos como señuelos; `Level04PlayTest` en verde.
- **Nivel 5** (CECADEC) — 🟡 reconstruido con la Fase 3: 3 terminales maestras (2 en PB, 1 en PA) y hostil con IA de §3.4; informe de construcción sin errores (3 terminales alcanzables). Falta completarlo a mano.
- **Nivel 6** (Rectoría/checkpoint) — 🟡 escena y misión construidas; falta validar en Unity y crear su prueba.
- **Nivel 7** (Estacionamiento infinito) — ✅ construido y prueba de flujo.
- **Nivel 8** (CDS, final) — 🟡 construido con `Level10Builder` (en código todavía es el Nivel 10): **1 profesor hostil** patrulla el pasillo central; **el Profesor Principal aún no está en la escena** (Fase 5). Victoria al cruzar la puerta oculta tras la pared de cumpleaños.
- **Salas de cómputo y Auditorio** — cancelados.

La biblioteca avanza al siguiente nivel disponible del catálogo. El balance entre niveles (curva creciente, perfil de dificultad) está planificado en [PLAN_BALANCEO.md](PLAN_BALANCEO.md): hoy Docencia 4 es el nivel más difícil del juego (índice 25.5) y el CDS queda por debajo de cuatro niveles (18.5).

### Definición de «nivel terminado» (aplica a cada uno de los 8)

Un nivel solo se da por terminado cuando cumple **todo** lo siguiente:

- [ ] Existe su escena en `Scenes/Levels/Level_NN_Nombre/` y está **habilitada en Build Settings**.
- [ ] Su `LevelDefinition` tiene `sceneName` correcto, misión asignada, briefing y mensaje de cierre.
- [ ] Su `MissionDefinition` tiene objetivos con IDs únicos y **cada ID tiene quien lo dispare** (nota, zona, objeto o evento).
- [ ] Tiene su NavMesh horneado, rutas de patrullaje y el número de profesores de la tabla de §5.
- [ ] Tiene salida que llama a `LevelManager.CompleteLevel()` solo cuando la misión está completa.
- [ ] Cumple el contrato de misión (una tarea principal + salida; el Nivel 8, dos tareas + salida) y sus valores de IA siguen el plan §3.4.
- [ ] Su dificultad respeta la curva: el verificador pasa con margen ≥ 1.0 sobre el nivel anterior en las tres dificultades.
- [ ] No tiene softlocks: se probó completar, ser atrapado y reiniciar.
- [ ] Audio ambiental, iluminación y pistas legibles sin minimapa.
- [ ] Dura 5–8 minutos en un recorrido normal.
- [ ] Sin errores ni *warnings* nuevos en consola al jugarlo de principio a fin.

## 6. Flujo de pantallas

`Splash` ⬜ → `Menú principal` ✅ (Nueva partida / Continuar / Opciones / Salir) → `Gameplay` Nivel 1→8 → `Pausa` ✅ → `Captura` ✅ → `Victoria` 🟡 → `Créditos` ⬜ → `Menú principal`.

## 7. Hitos y planeación

El GDD §27 propone 10 semanas. Se conserva como referencia; las fechas reales dependen del calendario del curso y deben fijarse en equipo.

| Semana | Actividad (GDD) | Responsable (GDD) | Estado |
|---|---|---|---|
| 1 | GDD y concepto | Equipo | ✅ |
| 2 | Prototipo de movimiento y cámara | Programación | ✅ |
| 3 | Linterna, esconderse, correr | Programación | ✅ |
| 4 | Niveles 1–3 en greybox + misiones básicas | Diseño de niveles | 🟡 Nivel 1 listo; 2–3 pendientes |
| 5 | IA del profesor hostil e inofensivo | Programación | 🟡 hostil sí; inofensivo no |
| 6 | Niveles 4–6 incl. checkpoint | Diseño de niveles | ⬜ |
| 7 | UI, HUD, menús, indicador de misión | UI / Programación | ✅ en su mayoría |
| 8 | Niveles 7–8 (CDS) y confrontación final | Diseño de niveles | 🟡 niveles construidos; falta el Profesor Principal |
| 9 | Audio, arte final, balance de profesores | Equipo | ⬜ |
| 10 | Testing, balance, bugs en los 8 niveles | Equipo | ⬜ ver [PLAN_BALANCEO.md](PLAN_BALANCEO.md) |

## 8. Criterios de aceptación del juego (GDD §30)

1. Se inicia desde el menú principal y se completa hasta la pantalla final.
2. Los 8 niveles son completos y jugables de inicio a fin, incluido el checkpoint del Nivel 6.
3. Cada nivel tiene misión funcional y completable.
4. Linterna, esconderse, correr y pistas ambientales funcionan sin errores críticos.
5. El escalado de profesores por nivel está implementado según §5.
6. Hostiles e inofensivos se comportan de forma diferenciada y consistente.
7. No hay softlocks en ningún nivel.
8. Victoria clara (salida del CDS en el Nivel 8) y derrota clara con reinicio desde el Nivel 1 o el Nivel 6.
9. UI/HUD implementados según RF-50…RF-58.
10. Audio ambiental y efectos clave integrados en los 8 niveles.
11. Existe un ejecutable (o build web) generado y probado en la plataforma objetivo.
12. La dificultad sube de nivel a nivel y el CDS es el más difícil en las tres dificultades (RF-71), y las tres dificultades se sienten distintas dentro de cada nivel (RF-70).

## 9. Riesgos

Los del GDD §28 siguen vigentes. Añadidos por el análisis del código:

| Riesgo | Impacto | Mitigación propuesta |
|---|---|---|
| ~~`DataAssetBuilder` reescribía los 10 `LevelDefinition`~~ | — | **Resuelto**: ya no sobrescribe niveles existentes |
| ~~`ConfigureBuildSettings` deshabilitaba el resto de escenas~~ | — | **Resuelto**: conserva el estado; `Level02Builder` añade y habilita el Nivel 2 |
| El repo git aún no se ha inicializado (ya hay `.gitignore`) | Pérdida de trabajo, imposible colaborar | `git init`, Force Text, merge de YAML |
| Cada nivel necesita montar a mano `_Systems` (audio, misión, UI…) | Niveles inconsistentes entre sí | Prefab `_LevelSystems` + escena plantilla |
| Escenas con lightmaps de miles de líneas de YAML no se pueden fusionar | Conflictos irresolubles | Un dueño por escena; dividir en escenas aditivas si hace falta |
| ~~Inventario no persistía entre niveles~~ | — | **Resuelto** (RF-43) |
| Curva de dificultad rota (hoy Docencia 4 es más difícil que el CDS) | Los niveles se sienten injustos o el final decepciona | `Verificar curva de dificultad` (RF-71) y los valores del plan §3.4 en cada constructor |
| La prueba de humo antigua está desactualizada; la vigente (`Level02PlayTest`) solo cubre los niveles 1-2 | Niveles nuevos sin validación automática | Ampliar `Level02PlayTest` o crear un validador genérico que recorra `LevelCatalog` |

## 10. Preguntas abiertas y contradicciones del GDD

Estas inconsistencias están **en el GDD**, no en el código. Conviene resolverlas en equipo y actualizar el GDD o este PRD.

| # | Tema | Qué dice el GDD | Sugerencia |
|---|---|---|---|
| 1 | **Cuántos niveles son MVP** | §25: «4 niveles jugables completos (Aulas, Laboratorios, Estacionamiento, CDS)». §10 y §30: «los 10 niveles del MVP». §28 propone priorizar 1, 6 y 10. §17: «Nivel 1 → 2 → 3 → 4» | **Decidido (2026-12-01):** el MVP son los **8 niveles** (1-7 y el CDS). Ver #21 |
| 2 | **Nivel final** | §9: Nivel 9 Auditorio es «nivel final con la confrontación y la salida real»; Nivel 10 es CDS. §13: «llegar a la salida del Auditorio» pero el jefe está en el Nivel 10. §6/§30: salida real en el CDS | **Decidido (2026-12-01):** el último nivel es el **CDS, Nivel 8**: ahí están la confrontación con el Profesor Principal y la salida real. El Auditorio se cancela. Ver #21 |
| 3 | **Nombre de áreas en la tabla de profesores** | §7, Nivel 4 dice «espacios más abiertos (estacionamiento)» pero el Nivel 4 es Cafetería y el estacionamiento es el 7 | Corregir la nota del Nivel 4 en §7 |
| 4 | **Ruido de máquinas** | §20 dice que el Nivel 4 introduce ruido de máquinas; en §9 las máquinas están en CECADEC (5) y las salas de cómputo (8) | Decidir en cuál nivel entra |
| 5 | **Checkpoints** | §6, §7, §10: el **único** checkpoint real es el Nivel 6. §26: «un checkpoint al inicio de cada nivel y 1–2 intermedios por nivel» | **Decidido (2026-12-01):** solo existe el checkpoint de *reinicio tras captura* del Nivel 6; no hay checkpoints por nivel ni intermedios. Se marca al entrar al Nivel 6 (ver #18) |
| 6 | **Baterías extra** | §18 las lista como objeto «opcional/deseable»; §19 dice «no MVP» | Mantener como Deseable |
| 7 | **Gafete** | §18: se obtiene al inicio y abre puertas marcadas. El código lo eliminó y usa «hoja de no adeudo» | Actualizar GDD §18 con la hoja de no adeudo y la cámara de mano |
| 8 | **Cámara de mano (VHS)** | No aparece en el GDD. Es una mecánica central: en el Nivel 2 hace brillar las firmas | Confirmar que es oficial y actualizar el GDD (ya se conserva entre niveles, RF-43) |
| 9 | **Cantidad de profesores en el Nivel 1** | §7: 1 hostil. Código: 0 (espacio seguro) | Actualizar §7 o devolver un profesor |
| 10 | **Plataforma Web** | §1: Windows y Web. Nada en el proyecto configura WebGL; algunas decisiones (NavMesh en runtime, lightmaps, post-proceso) afectan el rendimiento web | Decidir si Web es requisito o Extra, y fijar presupuesto de rendimiento |
| 11 | **Contener la respiración** | §4 la lista; §14 (controles) no le asigna tecla | Asignar tecla o retirarla |
| 12 | **Meta de rendimiento** | §29 pide «FPS estable» sin cifra | Fijar objetivo (p. ej. 60 FPS en un equipo de referencia) |
| 13 | **Cómo termina el Nivel 1** | GDD §7: completar la misión «habilita la puerta o pasillo de salida» | **Decidido por el equipo (implementado):** con el equipo reunido, cualquier puerta de la biblioteca es un portal. Falta reflejarlo en el GDD |
| 14 | **Bucle de regreso a la biblioteca** | El GDD describe avance lineal 1→2→3… sin volver atrás | **Decidido (implementado):** cada nivel termina devolviendo al jugador a la recepción de la biblioteca; desde ahí, cualquier puerta lleva al siguiente. Se mantiene en los niveles 3–7 y en el checkpoint del Nivel 6; el CDS (Nivel 8) es el final y no vuelve a la biblioteca |
| 15 | **Dificultad** | GDD §20: sin selector en el MVP; «Historia» y «Hardcore» como extras | **Decidido (2026-12-01):** Fácil/Medio/Difícil cambian el equipo inicial **y** la percepción de los profesores, el aguante, la batería y el alcance de la cámara sobre el hostil, en todos los niveles (RF-45, RF-70); el número de profesores y de piezas no cambia con la dificultad (#25, #26). Los modos Historia y Hardcore **no se hacen** |
| 16 | **Profesores del Nivel 2** | §7: 2 profesores = 1 hostil + 1 inofensivo | **Decidido (2026-12-01):** el Nivel 2 tiene 1 hostil y ningún inofensivo; los inofensivos aparecen desde el Nivel 3 (ver #25). Hoy tiene 2 hostiles y se corrige en la Fase 1 |
| 17 | **Enemigos del Nivel 7** | §7: 6 profesores (hostiles e inofensivos, más rápidos). §11-§12: los enemigos son profesores | **Decidido (2026-11-23):** en el estacionamiento el enemigo es un **guardia de seguridad corrompido** (1 hostil) y hay **2 guardias inofensivos** casi idénticos; total 3. Conserva la duda hostil/inofensivo del GDD con la identidad propia del nivel. Su captura muestra un screamer: es un único susto en el momento de perder (no contradice «sin jumpscares constantes», §2). Reflejar en GDD §7 y §12 si el equipo lo confirma |
| 19 | **Nivel 7 infinito y distinto en cada visita** | §9: «estacionamiento infinito» (no precisa si es literal). La primera versión era un mapa fijo cercado de 160×120 m | **Decidido (2026-11-24):** infinito de verdad: se genera por bloques alrededor del jugador con una semilla nueva en cada visita (las piezas especiales aparecen al azar) y las firmas aparecen **una a la vez** cerca del jugador; con la última, la salida aparece lejos y los faros guían hasta ella. Luz en tiempo real (sin lightmaps) |
| 18 | **Checkpoint del Nivel 6** | §6: «superado el checkpoint del Nivel 6» la captura reinicia en él | **Decidido (2026-12-01):** el checkpoint se marca **al entrar** al Nivel 6 (`SaveSystem.SetCurrentLevel` con nivel ≥ 6); ser atrapado dentro de Rectoría reinicia Rectoría. Verificado con `Level06PlayTest`; `Level07PlayTest` ya exige que «Reintentar» cargue Rectoría (Fase 4). Queda el «/ 10» del menú de pausa (Fase 5, ver [PLAN_BALANCEO.md](PLAN_BALANCEO.md) §7). La renumeración a 8 niveles no lo cambia |
| 20 | **Cantidad de profesores en Rectoría** | §7 especificaba 5 profesores para el Nivel 6 | **Decidido por el equipo (2026-12-01):** Rectoría tiene 1 profesor hostil, al que el plan de balanceo (§3.4) suma 2 inofensivos: 3 en total. `Level06Builder` coloca 1 hostil + 2 inofensivos y `LevelDefinition.teacherCount = 3` |
| 21 | **El juego tiene 8 niveles** | §9 y §10: 10 niveles, con Salas de cómputo (8) y Auditorio (9) | **Decidido (2026-12-01):** esos dos niveles se cancelan y el CDS pasa a ser el **Nivel 8**, el último. El Nivel 3 ya incluye salas de cómputo y un auditorio. En el código el CDS sigue siendo el Nivel 10 hasta la Fase 5 del plan de balanceo |
| 22 | **La cámara revela al hostil** | §16 y §12: el HUD no marca a los hostiles; distinguirlos es una habilidad del jugador | **Decidido (2026-12-01):** con la cámara de mano encendida, el hostil se ve con un contorno rojo y distorsión VHS (alcance 25 / 15 / 8 m según la dificultad). Es un efecto del lente, no un marcador del HUD |
| 23 | **Contrato de misión** | §7: las misiones «aumentan ligeramente en complejidad» | **Decidido (2026-12-01):** niveles 2-7 con una tarea principal + salida; Nivel 8 con dos tareas + salida. Docencia 4 pierde el objetivo del breaker y la Cafetería el de apagar equipos |
| 24 | **Profesor Principal** | §11 y §13: secuencia de sigilo guiado, conciencia de la posición aproximada | **Decidido (2026-12-01):** se implementa su presencia y su conciencia aproximada del jugador; **la secuencia de sigilo guiado no se hace**: se evita escondiéndose y rompiendo la línea de visión. Hoy no está en la escena del CDS |
| 25 | **Cantidad de profesores por nivel** | §7: 1, 2, 3, 4, 5, 1 (decisión), 6, 7, 8 y 9-10 profesores; sube de forma irregular y supera lo jugable | **Decidido (2026-12-01):** máximo **3** por nivel y nunca menos que en el nivel anterior: 0, 1, 2, 2, 2, 3, 3, 3 (niveles 1-8). 1 hostil por nivel hasta el 7; inofensivos desde el Nivel 3; el CDS tiene hostil + inofensivo + Profesor Principal. La dificultad no cambia estas cantidades. Sustituye al conteo del GDD §7 y a #9 y #16 en lo que se contradigan |
| 26 | **Cantidad de objetos por nivel** | §7: las misiones «aumentan ligeramente en complejidad» | **Decidido (2026-12-01):** las piezas de la tarea principal no bajan de un nivel al siguiente: 2, 3, 3, 3, 3, 4, 5, iguales en las tres dificultades (variarlas con la dificultad queda fuera del plan). Docencia 4 baja de 12 monitores a 3 y el CDS conserva 5 firmas. Ver [PLAN_BALANCEO.md](PLAN_BALANCEO.md) §4 |
| 27 | **Susto de captura en todos los niveles** | §2: «sin jumpscares constantes»; solo el guardia del Nivel 7 tiene screamer (#17) | **Decidido (2026-12-01):** todo profesor hostil muestra el susto al **capturar** al jugador (no al detectarlo), así sigue siendo un único susto por derrota. Se añade la opción «Reducir parpadeos» por el estrobo rojo. **(2026-12-03) Se quita de Opciones**, junto con la calidad gráfica |
| 28 | **Música** | §23: menú con drone; en el juego «predominantemente ausencia de música»; con hostiles, drones sin música melódica | **Decidido por el equipo (2026-12-03):** hay canciones en el menú, la biblioteca y cada nivel (todas al volumen máximo) y una pista propia mientras un hostil persigue al jugador. Las reparte `MusicDirector` con la `MusicLibrary` del catálogo; el jugador puede bajarlas con «Volumen de música» en Opciones |
| 29 | **Los 3 autos únicos del Nivel 7** | §7: cada nivel tiene su misión; el plan de balanceo (§4) fija una tarea principal + salida | **Decidido por el equipo (2026-12-03):** además de las 4 firmas, el estacionamiento esconde un sedán amarillo, un crossover azul y un hatch verde lima únicos (`CarHunt`). **(2026-12-03) Pasa a ser el segundo objetivo** (`find_cars`: 4 firmas → 3 autos → salida; Δ plan §4, el N7 tiene dos tareas como el CDS; ID del N7 en Medio 21.0 → 24.0, la curva se mantiene). Antes era un reto opcional: no era objetivo de la misión, no bloqueaba la salida, no contaba como pieza ni cambia la curva de dificultad. Los autos no brillan con la cámara; las copias normales de esos modelos son muy raras y nunca llevan su color |
| 30 | **Guardia de las firmas en el Nivel 7** | §3.4 del plan: máximo 3 profesores por nivel y nunca menos que en el anterior | **Decidido (2026-12-03):** un segundo guardia hostil (mismo modelo y valores que el corrompido) ronda la firma activa (`SignatureWatcher`) y se retira al recoger las 4. El N7 queda con **4** (2 hostiles + 2 inofensivos) y el CDS, con 3, tiene menos que el N7: excepciones registradas en el verificador. ID del N7: 20.3 / 26.0 / 30.1 (sigue por debajo del CDS)

## 11. Anexo: trazabilidad GDD → PRD

| GDD | PRD |
|---|---|
| §4, §5 Mecánicas | §3.1, §3.2 |
| §6 Derrota, §26 Guardado | §3.5 |
| §7 Progresión, §9 Mundo, §10 Niveles, §13 Jefes, §20 Dificultad | §3.3, §3.4, §5 |
| §11, §12, §21 Personajes, Enemigos, IA | §3.3 |
| §14 Controles, §15 Cámara | §3.1 |
| §16 HUD, §17 Pantallas | §3.6, §6 |
| §18 Objetos, §19 Economía | §3.2, §3.5 |
| §22 Arte, §23 Audio | §3.7, RNF-05 |
| §25 Alcance, §30 Terminado | §1, §8 |
| §27 Planeación | §7 |
| §28 Riesgos, §29 Testing | §9, RNF-07 |
