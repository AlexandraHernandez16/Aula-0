# Aula 0 — PRD (Documento de requisitos de producto)

- **Fuente de verdad de diseño:** [GDD.md](GDD.md) (las referencias «GDD §N» de este documento apuntan a sus secciones). Este PRD lo convierte en requisitos verificables y registra **qué está hecho en el código** y **dónde el GDD se contradice**.
- **Resumen ejecutivo:** [BRIEF.md](BRIEF.md). **Reglas para quien programe (humano o IA):** [../AGENTS.md](../AGENTS.md).
- **Versión:** 0.2 (añade dificultades, bucle de la biblioteca y Nivel 2; revisar en equipo antes de congelar).

## Cómo leer este documento

- Cada requisito tiene un ID (`RF-` funcional, `RNF-` no funcional) y una prioridad: **MVP**, **Deseable** o **Extra** (las categorías del GDD §25).
- **Estado** refleja el código al momento de escribir esto: ✅ implementado · 🟡 parcial · ⬜ pendiente. Lo verifiqué leyendo los scripts, no jugando cada caso; el *Estado* del Nivel 1 debe confirmarse con la prueba de humo (`Aula 0 > Prueba de humo (Play)`).
- Donde el código **difiere** del GDD se indica como **Δ GDD**.

---

## 1. Objetivos y no-objetivos

### Objetivos
1. Entregar un juego de terror en primera persona jugable de principio a fin, con 10 niveles ambientados en áreas reales de la UTEZ.
2. Que la tensión surja del sigilo, la información limitada y el sonido, **no** del combate ni de jumpscares constantes.
3. Que el equipo pueda construir niveles en paralelo sin pisarse (ver `AGENTS.md`).

### No-objetivos (explícitos en el GDD)
- Combate, armas, vida del jugador, economía, tienda o mejoras (GDD §19).
- Diálogos hablados o voces (GDD §23).
- Minimapa, brújula o marcador que distinga profesores hostiles de inofensivos (GDD §16).
- Partidas múltiples en el MVP (GDD §26). *Selector de dificultad:* el GDD §20 lo excluía del MVP; el equipo decidió añadir 3 dificultades que solo cambian el equipo inicial (ver RF-45).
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
| RF-02 | Correr con resistencia: 5 s continuos, 8 s para recuperar; correr genera ruido que los profesores pueden oír | MVP | ✅ (`PlayerStamina`: 5 s / 8 s, umbral de reanudación 20 %) |
| RF-03 | Agacharse (Ctrl / B) para reducir ruido y visibilidad | MVP | ✅ (`PlayerMotor`) |
| RF-04 | Esconderse (E cerca de casillero/escritorio/cubículo): duración indefinida, 0.5 s de vulnerabilidad al salir | MVP | ✅ (`PlayerHide`, `HideSpot`) |
| RF-05 | Contener la respiración al esconderse (reduce ruido) | Deseable | ⬜ (GDD §4 la lista como acción; no aparece en §14) |
| RF-06 | Interactuar con E / Y: puertas, notas, objetos | MVP | ✅ (`PlayerInteractor`, `Interactable`) |
| RF-07 | Head-bob sutil y *camera shake* leve cuando hay un profesor hostil cerca | MVP | ✅ (`PlayerLook`, `GameEvents.CameraShake`) |
| RF-08 | Controles de teclado y gamepad según la tabla de GDD §14 | MVP | ✅ (`PlayerInput`, `InputSystem_Actions`). El remapeo es Extra ⬜ |

### 3.2 Linterna y pistas ambientales

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-10 | Linterna (F / X) con cono de luz, batería 0–100 %, consumo ≈1 % cada 2 s, recarga muy lenta apagada | MVP | ✅ (`Flashlight`: 0.5 %/s, recarga 0.12 %/s) |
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
| RF-24 | Parámetros de IA ajustables **por nivel** sin tocar código (velocidad, radio de detección, sensibilidad al ruido) | MVP | ✅ (`EnemyDefinition` como ScriptableObject; hoy solo existe `Enemy_ProfesorHostil_Nivel1`) |
| RF-25 | Profesor **inofensivo**: patrulla/permanece en ruta, ignora al jugador por completo, animación de rutina opcional; visualmente casi idéntico al hostil | MVP | 🟡 `HarmlessTeacherAI` + `Teacher_Harmless.prefab` compartido, usado en los niveles 3 y 5 (verificado con la prueba de flujo del Nivel 3); falta en el Nivel 2 |
| RF-26 | Diferencia visual sutil pero aprendible entre hostil e inofensivo (postura, ritmo de paso o un detalle de vestuario); sin indicador en HUD | MVP | 🟡 suéter distinto (`M_TeacherSweaterHarmless`) y, en el Nivel 3, andar calmado y sin tics (ajustes de `TeacherVisual` en la instancia) |
| RF-27 | Profesor Principal (jefe): más grande y distorsionado, conoce la posición aproximada del jugador, secuencia de sigilo guiado, solo en el Nivel 10 | MVP | ⬜ |
| RF-28 | Pasos de profesores distorsionados y direccionales (hostil) vs regulares (inofensivo) | MVP | 🟡 (existe `step_teacher_*`; falta la variante regular) |
| RF-29 | **Guardia de seguridad corrompido** (solo Nivel 7): enemigo propio del estacionamiento con la misma IA del profesor hostil (`TeacherAI` + `EnemyDefinition` propio, más rápido: Fase 3), modelo y animación propios (`GuardVisual`: cojera, brazos larguísimos, espasmos, linterna moribunda), radio que lo manda a revisar zonas *aproximadas* cerca del jugador (`GuardRadioSweep`) y **screamer** al capturar (`GuardScreamer`, solo presentación). 2 guardias inofensivos con el mismo modelo (diferencia sutil: sin espasmos, linterna estable). **Δ GDD** §7/§12: ver §10 #17 | — | ✅ (`Level07Builder`; prueba de flujo del Nivel 7) |

### 3.4 Misiones, niveles y progreso

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-30 | Cada nivel tiene una misión breve formada por objetivos ordenados; se comunican por notas, pizarrones y letreros | MVP | ✅ motor (`MissionManager`, `MissionDefinition`) · 🟡 contenido: misiones de los niveles 1 y 2 |
| RF-31 | Completar la misión habilita la salida al siguiente nivel | MVP | ✅ (`LevelManager.CompleteLevel`, `ExitTurnstile`) |
| RF-32 | Objetivo disparado antes de tiempo se difiere hasta que los anteriores terminen (sin softlocks) | MVP | ✅ |
| RF-33 | Contador de progreso del nivel (p. ej. 2/3) nunca excede el total ni baja de 0, y se reinicia con el nivel | MVP | ✅ |
| RF-34 | Escalado de profesores por nivel según la tabla de §5 | MVP | 🟡 `teacherCount` se guarda en `LevelDefinition` pero **ningún código lo lee**; cada escena coloca sus profesores a mano |
| RF-35 | 10 niveles temáticos según la tabla de §5, 5–8 min cada uno | MVP | 🟡 niveles 1 (Biblioteca), 2 (Docencia 1) y 4 (Cafetería) listos en develop/esta rama; 3 en su PR; resto pendientes |
| RF-36 | Notas opcionales de estudiantes que amplían el lore | Deseable | ✅ (4 notas en el Nivel 1) |
| RF-37 | Eventos scripted no letales (sustos ambientales) | Deseable | 🟡 (`UnseenMover`, `UnseenTurner`, `FlickerLight`, `GhostPaper`) |

### 3.5 Derrota, checkpoint y guardado

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-40 | Ser atrapado reinicia desde el Nivel 1, o desde el Nivel 6 si ya se superó | MVP | ✅ (`SaveSystem.RestartLevelIndex`) |
| RF-41 | Autoguardado en JSON: nivel actual, checkpoint alcanzado, notas leídas | MVP | ✅ (`aula0_save.json` en `persistentDataPath`) |
| RF-42 | Quedarse sin batería en oscuridad total prolongada deja al jugador vulnerable | MVP | 🟡 por verificar (parpadeo de linterna a 0 % existe) |
| RF-43 | **Inventario entre niveles:** los objetos clave obtenidos (cámara, linterna, hoja de no adeudo) se conservan al pasar de nivel | MVP | ✅ (`SaveData.items`, `PlayerInventory`; las firmas del nivel no se conservan) |
| RF-45 | **Dificultad** al empezar partida: *Fácil* = cámara+linterna+hoja · *Medio* = solo cámara (con ella los otros dos brillan) · *Difícil* = nada, buscar los tres. Se elige en «Nueva partida» y se guarda | MVP | ✅ (`Difficulty`, `MainMenuController`). **Δ GDD**: el GDD §20 no tenía selector en el MVP |
| RF-46 | **Bucle de la biblioteca (hub):** con el equipo reunido, cualquier puerta se cierra sola y lleva al siguiente nivel; al terminar un nivel se vuelve a la biblioteca, en la zona de recepción, y cualquier puerta lleva al siguiente | MVP | ✅ niveles 1→2→3 (y salta al siguiente nivel construido, p. ej. 5). **Δ GDD**: el GDD describe avance lineal directo |
| RF-48 | **Guía de salida en el Nivel 2:** al reunir las firmas aparecen señales verdes luminosas de «SALIDA» con flecha (14, repartidas por pasillos y conectores) que llevan hasta el salón de inicio, y una sobre su puerta. Sin mapa ni brújula (diegético) | MVP | ✅ (`Level02Builder.BuildExitGuide`, activadas por `ObjectiveGate`) |
| RF-47 | Nivel 2 «Docencia 1»: pasillos y salones como las fotos de referencia (baldosa beige, columnas de terracota, banda de vidrio, ladrillo amarillo, pupitres con paleta), 2 profesores hostiles que persiguen, escondites, 2 firmas al azar (pared, suelo o mesa) que brillan con la cámara, distorsiones tipo Backrooms | MVP | ✅ (`Level02Builder`) |
| RF-49 | Nivel 7 «Estacionamiento infinito»: estacionamiento **sin bordes, generado por bloques alrededor del jugador y distinto en cada visita** (`ParkingWorld`: semilla por visita, bloques deterministas, reserva de objetos, NavMesh y luces en tiempo real), congelado en la hora azul (cielo, niebla baja, halos que atraviesan la niebla); zonas normales, escasas y anómalas (autos hundidos, flotando, cortados, sin ruedas, de pie…), alamedas y calles que no terminan, y piezas especiales al azar (plaza con la fuente de la UTEZ y sus estructuras rojas, fuente seca, hundida y desplazada, objetos transportados, acceso con muros de piedra y rojos); assets basados en fotos de los estacionamientos de la UTEZ (luminarias LED y faroles de globo, palmeras encaladas, árboles de hoja ancha, motos, guarniciones amarillas, barreras naranjas) además de la pieza de inicio (puerta de Docencia 1, fuente incompleta); **4 firmas que aparecen una a la vez** a 45-75 m (brillan con la cámara a través de la niebla); escondites bajo camionetas altas; al reunirlas, **la salida aparece lejos** y los **faros de los autos se encienden por delante del jugador** a lo largo de la ruta (diegético, sin mapa) hasta la avenida, la caseta y la pluma; salida a la biblioteca | — | ✅ construido y verificado con su prueba de flujo y la validación de 6 semillas (falta jugarlo a mano para balance y rendimiento en una build) |
| RF-44 | Modo Historia (sin captura) y modo Hardcore (sin checkpoint) | Deseable / Extra | ⬜ |

### 3.6 UI, HUD y flujo de pantallas

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-50 | HUD minimalista: batería de linterna (esquina inferior derecha), resistencia (solo al usarse), icono de interacción | MVP | ✅ (`HudController`) |
| RF-51 | Misión activa visible en pausa y con Tab; se actualiza al completar objetivos | MVP | ✅ |
| RF-52 | Menú principal: Nueva partida · Continuar · Opciones · Salir | MVP | ✅ (`MainMenuController`, `OptionsPage`) |
| RF-53 | Menú de pausa: Reanudar · Misión actual · Opciones · Salir, con «Nivel N / 10» y aviso de checkpoint | MVP | ✅ (`PauseMenu`) |
| RF-54 | Pantalla de captura (derrota) con reintento desde el punto correcto | MVP | ✅ (`EndScreens`) |
| RF-55 | Pantalla final de victoria → créditos → menú principal | MVP | 🟡 existe una pantalla de transición provisional («Fin de la demostración»); faltan victoria real y créditos |
| RF-56 | Splash screen con el logo del estudio | MVP | ⬜ |
| RF-57 | Introducción de nivel **mínima**: nombre, una frase con el objetivo y 5 teclas (sin párrafos) | — | ✅ (`BriefingPanel`; añadida por el equipo, no está en el GDD). No se repite al volver a la biblioteca |
| RF-58 | Tipografía tipo «letrero institucional» | MVP | ✅ (Latin Modern en `Resources/Fonts`) |

### 3.7 Audio

| ID | Requisito | Prio | Estado |
|---|---|---|---|
| RF-60 | Sin música durante el juego: ambiente diegético (zumbido de fluorescentes, pasos, crujidos del edificio) | MVP | ✅ (`AmbientEmitter`, `AmbientCreaks`, `AudioService`) |
| RF-61 | Pasos del jugador según superficie | MVP | ✅ (`SurfaceTag`, `PlayerFootsteps`: mármol, alfombra, loseta) |
| RF-62 | Capas tensionales (drones ascendentes) en encuentros hostiles | MVP | 🟡 por verificar |
| RF-63 | Sonido de campana de cambio de clase sin nadie presente | MVP | ⬜ |
| RF-64 | Drone bajo con reverberación en el menú | MVP | 🟡 (hay zumbido y tono de sala; no un drone dedicado) |
| RF-65 | Tema breve y ambiguo para victoria/final | MVP | ⬜ |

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

Tabla consolidada del GDD §7, §9 y §20, contrastada con `DataAssetBuilder`. Las columnas **GDD** y **Código** difieren en varios puntos; ver §10.

| # | Área | Descripción (GDD §9) | Profesores (GDD §7) | `teacherCount` en código | Fase de IA (GDD §13/§20) | Estado |
|---|---|---|---|---|---|---|
| 1 | Biblioteca / Centro de información | Estanterías con libros de materias inexistentes; pasillos angostos | 1 hostil, patrullaje lento | **0** (Δ GDD) | 1 | ✅ jugable (hub) |
| 2 | Docencia 1 | Salones numerados sin lógica (205→340), fluorescentes parpadeantes | 2 (+1 inofensivo) | 2 (**ambos hostiles**: el inofensivo aún no existe, Δ GDD) | 1 | ✅ jugable |
| 3 | Docencia 4 | Réplica del edificio real (2 plantas, pasillo único, escalera en U con ventanal al bosque, salas de cómputo, auditorio, sala de internet, Soporte técnico con cancel de vidrio, baños, «salida» falsa al oeste); misión: apagar 12 monitores elegidos al azar (brillan con la cámara) → breaker (apagón y chispazo que atrae a los hostiles) → salida trabada hasta entonces | 3 (2 hostiles + 1 inofensivo) | 3 | 1 | ✅ construido y prueba de flujo en verde (falta jugarlo a mano para balance) |
| 4 | Cafetería | Cafetería «El Balcón» (con el acomodo del plano del equipo): plataforma elevada, 12 mesas largas, barra en L, cocina y cocina industrial; misión «cuenta pendiente»: apagar 5 equipos ruidosos (su ruido atrae a los hostiles) → juntar 4 tickets al azar → pagarlos en la caja (sello de la hoja de no adeudo) → salir por el acceso | 4 (3 hostiles + 1 inofensivo) | 4 | 2 | ✅ construido y prueba de flujo en verde (falta jugarlo a mano para balance) |
| 5 | CECADEC | Máquinas y computadoras que se encienden solas; monitores con código ajeno | 5 | 5 | 2 | ⬜ |
| 6 | Rectoría (**checkpoint**) | Oficinas silenciosas; documentos y fotos que cambian al no mirarlos | 5 | 5 | 2 | ⬜ |
| 7 | Estacionamiento infinito | Espacio abierto, autos ajenos, niebla baja; profesores más rápidos | 6 | **3**: 1 guardia hostil + 2 guardias inofensivos (Δ GDD, ver §10 #17) | 3 | ✅ construido (`Level07Builder`, mundo infinito generado por bloques, distinto en cada visita; decisión del equipo 2026-11-24, ver §10 #19) y prueba de flujo; falta jugarlo a mano para balance |
| 8 | Salas de cómputo | Monitores con código ajeno; ruido eléctrico; profesores reaccionan a ruido leve | 7 | 7 | 3 | ⬜ |
| 9 | Auditorio | El profesor principal «da clase» a butacas vacías; rutas alternativas | 8 | 8 | 3 | ⬜ |
| 10 | CDS | Estaciones de desarrollo con código que se modifica solo; confrontación final | 9–10 (incluye jefe) | **1** (Δ GDD §7, decisión del equipo 2026-11-12: con 10 docentes era injugable) | 4 | 🟡 jugable (`Level10Builder`, layout basado en croquis reales del CDS; ver §5.1) |

> El Nivel 1 en código es un **espacio seguro / punto de encuentro**: su misión es reunir la cámara, la linterna y la hoja de no adeudo antes de abrir ninguna puerta. Es una decisión del equipo que reemplaza el «1 profesor hostil» del GDD.

### 5.1 Orden de desarrollo (noviembre 2026)

Los niveles **se desarrollan en orden desde el Nivel 2**. El Nivel 10 (CDS) es la **excepción**: se construye antes que los niveles 3–9 porque se partió de los croquis reales del CDS (vista general 3D, planta cenital, vista aérea de oficinas, oficinas de Narváez y Mireles, pasillo entre islas, frente de oficinas, vista desde la entrada) y porque fija la victoria final y la confrontación con el Profesor Principal (GDD §13 Fase 4).

Estado al 2026-11-10:

- **Nivel 1** (Biblioteca / hub) — ✅ jugable.
- **Nivel 2** (Docencia 1) — ✅ jugable.
- **Niveles 3–9** — ⬜ pendientes, **a desarrollar en orden** (3 Docencia 4 → 4 Cafetería → 5 CECADEC → 6 Rectoría/checkpoint → 7 Estacionamiento → 8 Salas de cómputo → 9 Auditorio). Cada uno copia el patrón de `Level02Builder` (nunca extender `Level01Builder`).
- **Nivel 10** (CDS) — 🟡 en desarrollo: `Level10Builder` reutiliza el kit existente y el `ClassroomKit`, añade props propios del CDS (islas de 4 pupitres, oficinas con vidrio esmerilado, estantería de figurines + platos sucios en la oficina de Mireles, pila de hojas en la de Narváez, pared de cumpleaños con guirnalda que cambia, panel de recordatorios). 9 profesores hostiles reutilizan `Enemy_ProfesorHostil_Nivel2` y 1 `Enemy_ProfesorPrincipal_Nivel10` (jefe) patrulla el pasillo central. Victoria final al cruzar la puerta oculta tras la pared de cumpleaños.

Mientras falten los niveles 3–9, el bucle de la biblioteca sigue mostrando la pantalla provisional de «fin de la demostración» al intentar entrar a esos niveles (no se altera `LevelManager`).

### Definición de «nivel terminado» (aplica a cada uno de los 10)

Un nivel solo se da por terminado cuando cumple **todo** lo siguiente:

- [ ] Existe su escena en `Scenes/Levels/Level_NN_Nombre/` y está **habilitada en Build Settings**.
- [ ] Su `LevelDefinition` tiene `sceneName` correcto, misión asignada, briefing y mensaje de cierre.
- [ ] Su `MissionDefinition` tiene objetivos con IDs únicos y **cada ID tiene quien lo dispare** (nota, zona, objeto o evento).
- [ ] Tiene su NavMesh horneado, rutas de patrullaje y el número de profesores de la tabla de §5.
- [ ] Tiene salida que llama a `LevelManager.CompleteLevel()` solo cuando la misión está completa.
- [ ] No tiene softlocks: se probó completar, ser atrapado y reiniciar.
- [ ] Audio ambiental, iluminación y pistas legibles sin minimapa.
- [ ] Dura 5–8 minutos en un recorrido normal.
- [ ] Sin errores ni *warnings* nuevos en consola al jugarlo de principio a fin.

## 6. Flujo de pantallas

`Splash` ⬜ → `Menú principal` ✅ (Nueva partida / Continuar / Opciones / Salir) → `Gameplay` Nivel 1→10 → `Pausa` ✅ → `Captura` ✅ → `Victoria` 🟡 → `Créditos` ⬜ → `Menú principal`.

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
| 8 | Niveles 7–10 y confrontación final | Diseño de niveles | ⬜ |
| 9 | Audio, arte final, balance de profesores | Equipo | ⬜ |
| 10 | Testing, balance, bugs en los 10 niveles | Equipo | ⬜ |

## 8. Criterios de aceptación del juego (GDD §30)

1. Se inicia desde el menú principal y se completa hasta la pantalla final.
2. Los 10 niveles son completos y jugables de inicio a fin, incluido el checkpoint del Nivel 6.
3. Cada nivel tiene misión funcional y completable.
4. Linterna, esconderse, correr y pistas ambientales funcionan sin errores críticos.
5. El escalado de profesores por nivel está implementado según §5.
6. Hostiles e inofensivos se comportan de forma diferenciada y consistente.
7. No hay softlocks en ningún nivel.
8. Victoria clara (salida del CDS en el Nivel 10) y derrota clara con reinicio desde el Nivel 1 o el Nivel 6.
9. UI/HUD implementados según RF-50…RF-58.
10. Audio ambiental y efectos clave integrados en los 10 niveles.
11. Existe un ejecutable (o build web) generado y probado en la plataforma objetivo.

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
| La prueba de humo antigua está desactualizada; la vigente (`Level02PlayTest`) solo cubre los niveles 1-2 | Niveles nuevos sin validación automática | Ampliar `Level02PlayTest` o crear un validador genérico que recorra `LevelCatalog` |

## 10. Preguntas abiertas y contradicciones del GDD

Estas inconsistencias están **en el GDD**, no en el código. Conviene resolverlas en equipo y actualizar el GDD o este PRD.

| # | Tema | Qué dice el GDD | Sugerencia |
|---|---|---|---|
| 1 | **Cuántos niveles son MVP** | §25: «4 niveles jugables completos (Aulas, Laboratorios, Estacionamiento, CDS)». §10 y §30: «los 10 niveles del MVP». §28 propone priorizar 1, 6 y 10. §17: «Nivel 1 → 2 → 3 → 4» | Definir un **MVP de corte** (p. ej. 1, 6 y 10 + los que alcancen) y tratar el resto como completar la experiencia. Los 4 nombres de §25 no coinciden con la tabla de §9 |
| 2 | **Nivel final** | §9: Nivel 9 Auditorio es «nivel final con la confrontación y la salida real»; Nivel 10 es CDS. §13: «llegar a la salida del Auditorio» pero el jefe está en el Nivel 10. §6/§30: salida real en el CDS | **Decidido (2026-11-10):** la confrontación con el Profesor Principal y la salida real del juego ocurren en el **Nivel 10 (CDS)**. El Nivel 9 (Auditorio) es antesala sin jefe. Reflejar en GDD §9 y §13 |
| 3 | **Nombre de áreas en la tabla de profesores** | §7, Nivel 4 dice «espacios más abiertos (estacionamiento)» pero el Nivel 4 es Cafetería y el estacionamiento es el 7 | Corregir la nota del Nivel 4 en §7 |
| 4 | **Ruido de máquinas** | §20 dice que el Nivel 4 introduce ruido de máquinas; en §9 las máquinas están en CECADEC (5) y las salas de cómputo (8) | Decidir en cuál nivel entra |
| 5 | **Checkpoints** | §6, §7, §10: el **único** checkpoint real es el Nivel 6. §26: «un checkpoint al inicio de cada nivel y 1–2 intermedios por nivel» | Aclarar: ¿checkpoint de *guardado* (progreso) vs checkpoint de *reinicio tras captura*? El código implementa solo el segundo |
| 6 | **Baterías extra** | §18 las lista como objeto «opcional/deseable»; §19 dice «no MVP» | Mantener como Deseable |
| 7 | **Gafete** | §18: se obtiene al inicio y abre puertas marcadas. El código lo eliminó y usa «hoja de no adeudo» | Actualizar GDD §18 con la hoja de no adeudo y la cámara de mano |
| 8 | **Cámara de mano (VHS)** | No aparece en el GDD. Es una mecánica central: en el Nivel 2 hace brillar las firmas | Confirmar que es oficial y actualizar el GDD (ya se conserva entre niveles, RF-43) |
| 9 | **Cantidad de profesores en el Nivel 1** | §7: 1 hostil. Código: 0 (espacio seguro) | Actualizar §7 o devolver un profesor |
| 10 | **Plataforma Web** | §1: Windows y Web. Nada en el proyecto configura WebGL; algunas decisiones (NavMesh en runtime, lightmaps, post-proceso) afectan el rendimiento web | Decidir si Web es requisito o Extra, y fijar presupuesto de rendimiento |
| 11 | **Contener la respiración** | §4 la lista; §14 (controles) no le asigna tecla | Asignar tecla o retirarla |
| 12 | **Meta de rendimiento** | §29 pide «FPS estable» sin cifra | Fijar objetivo (p. ej. 60 FPS en un equipo de referencia) |
| 13 | **Cómo termina el Nivel 1** | GDD §7: completar la misión «habilita la puerta o pasillo de salida» | **Decidido por el equipo (implementado):** con el equipo reunido, cualquier puerta de la biblioteca es un portal. Falta reflejarlo en el GDD |
| 14 | **Bucle de regreso a la biblioteca** | El GDD describe avance lineal 1→2→3… sin volver atrás | **Decidido (implementado):** cada nivel termina devolviendo al jugador a la recepción de la biblioteca; desde ahí, cualquier puerta lleva al siguiente. Confirmar que se mantiene en los niveles 3–10 y en el checkpoint del Nivel 6 |
| 15 | **Dificultad** | GDD §20: sin selector en el MVP; «Historia» y «Hardcore» como extras | **Decidido (implementado):** Fácil/Medio/Difícil que solo cambian el equipo inicial. Definir si la dificultad debe afectar también a los profesores en niveles posteriores y cómo se relaciona con los modos Historia/Hardcore |
| 16 | **Profesores del Nivel 2** | §7: 2 profesores = 1 hostil + 1 inofensivo | Hoy son 2 **hostiles** (el inofensivo no existe). Cuando exista (RF-25), sustituir uno |
| 17 | **Enemigos del Nivel 7** | §7: 6 profesores (hostiles e inofensivos, más rápidos). §11-§12: los enemigos son profesores | **Decidido (2026-11-23):** en el estacionamiento el enemigo es un **guardia de seguridad corrompido** (1 hostil) y hay **2 guardias inofensivos** casi idénticos; total 3. Conserva la duda hostil/inofensivo del GDD con la identidad propia del nivel. Su captura muestra un screamer: es un único susto en el momento de perder (no contradice «sin jumpscares constantes», §2). Reflejar en GDD §7 y §12 si el equipo lo confirma |
| 19 | **Nivel 7 infinito y distinto en cada visita** | §9: «estacionamiento infinito» (no precisa si es literal). La primera versión era un mapa fijo cercado de 160×120 m | **Decidido (2026-11-24):** infinito de verdad: se genera por bloques alrededor del jugador con una semilla nueva en cada visita (las piezas especiales aparecen al azar) y las firmas aparecen **una a la vez** cerca del jugador; con la última, la salida aparece lejos y los faros guían hasta ella. Luz en tiempo real (sin lightmaps) |
| 18 | **Checkpoint del Nivel 6 sin escena** | §6: después del Nivel 6 la captura reinicia en el checkpoint | Comportamiento actual (sin cambios): `SaveSystem.SetCurrentLevel` marca el checkpoint al entrar a cualquier nivel ≥ 6, así que una captura en el Nivel 7 (o el 10) «reinicia desde el checkpoint del Nivel 6»; como esa escena aún no existe, `LevelManager.LoadLevel` avisa y carga la biblioteca conservando equipo y progreso. Cuando se construya el Nivel 6 reiniciará ahí. Verificado por la prueba de flujo del Nivel 7 |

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
