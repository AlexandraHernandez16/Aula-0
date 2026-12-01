# Game Design Document — Aula 0

**Universidad Tecnológica Emiliano Zapata del Estado de Morelos (UTEZ) · Tecnologías de la Información**

> Esta es la **fuente de verdad del diseño** del juego. Es la transcripción completa y fiel del documento original `Aula_0_GDD.docx.pdf` (30 secciones), que se retiró del repositorio. La portada llevaba el subtítulo «10 °C» y una imagen de un pasillo oscuro con fluorescentes verdosos.
>
> **Cómo se relaciona con el resto de la documentación:** el [BRIEF](BRIEF.md) lo resume, el [PRD](PRD.md) lo convierte en requisitos verificables con su estado de implementación y lista sus contradicciones (§10 del PRD). Cuando el juego ya no coincide con este documento, el PRD lo marca como «Δ GDD». **Si cambias una decisión de diseño, actualiza este archivo.**
>
> **Nota de vigencia (2026-12-01).** El texto original se conserva, con estas decisiones del equipo ya aplicadas: (1) el juego tiene **8 niveles** y el último es el **CDS (Nivel 8)**; Salas de cómputo y Auditorio se cancelan; (2) el selector de dificultad (Fácil/Medio/Difícil) existe y afecta a los profesores; (3) la cámara de mano revela al profesor hostil; (4) el checkpoint del Nivel 6 se marca al entrar a él; (5) Rectoría tiene 1 hostil; (6) todo profesor hostil muestra un susto (screamer) al atrapar al jugador, no solo el guardia del Nivel 7. El detalle está en el [plan de balanceo](PLAN_BALANCEO.md) y en el PRD §10.

## Integrantes

- Hernández Sánchez Katia Alexandra
- Higareda Vázquez María del Pilar
- León Flores Axel Daniel
- Aquino Flores Andrea
- Ramirez Salgado Karol Jozef
- Miranda Roldán Jose Luis
- Sanchez Martinez Danna Paola

---

## 1. Información general

| Elemento | Descripción |
|---|---|
| Nombre del juego | Aula 0 |
| Concepto / Pitch | Un estudiante se queda tarde en su universidad terminando un proyecto y, al salir, descubre que los pasillos ya no llevan a la salida: quedó atrapado en un espacio liminal que imita los edificios de su campus, cada vez más distorsionado. |
| Género | Terror / Exploración (Walking sim con elementos de survival horror) |
| Subgénero | Liminal space horror / Backrooms-like |
| Plataformas objetivo | Windows (PC) y Web (build ligera para navegador) |
| Audiencia objetivo | Adolescentes y adultos jóvenes (16+), jugadores familiarizados con la vida universitaria y fans del género de terror atmosférico (Backrooms, análogo de terror, walking sims). |
| Clasificación ESRB | T (Teen) — tensión, temática de terror psicológico, sin violencia gráfica explícita |
| Tipo de arte | 3D estilizado de baja poligonización (low-poly), paleta de colores desaturada con acentos fluorescentes verdosos/amarillentos. |

## 2. Visión del juego

### Concepto principal

Aula 0 coloca al jugador en la piel de un estudiante que se queda a trabajar tarde en su universidad. Al intentar salir, el edificio ha cambiado: los pasillos se repiten, las salidas no coinciden con la lógica del mapa real y las luces zumban con un patrón que no debería existir. El jugador debe explorar réplicas cada vez más distorsionadas de aulas, laboratorios, la cafetería y el estacionamiento, usando pistas cotidianas (horarios, gafetes, letreros de dirección) para encontrar el camino de regreso a la realidad.

Lo que distingue al juego es su anclaje emocional: en lugar de espacios genéricos de oficina como en los backrooms clásicos, usa la iconografía específica de la vida estudiantil (salones, cubículos de laboratorio, la sensación de estar solo en un edificio después de horario) para generar una incomodidad que el público objetivo reconoce de inmediato.

El jugador querrá jugarlo por la combinación de nostalgia/familiaridad (reconocer su propio entorno escolar) y la tensión de explorar ese mismo entorno vuelto irreconocible.

### Pilares de diseño

- **Familiaridad distorsionada:** todo el terror nace de reconocer lugares cotidianos ligeramente 'mal'.
- **Exploración con propósito:** cada nivel tiene misiones y pistas legibles que guían sin un mapa explícito.
- **Tensión sostenida, no jumpscares constantes:** el miedo viene de la anticipación y el sonido ambiental.
- **Progresión por capas de realidad:** cada nivel se ve 'más roto' que el anterior y añade más profesores patrullando.
- **Narrativa ambiental:** la historia se cuenta a través del entorno (pizarrones, pantallas, letreros), no de diálogos extensos.

## 3. Experiencia de juego

Se busca que el jugador sienta, en este orden de intensidad:

- Curiosidad inicial (algo no cuadra, pero no da miedo todavía).
- Incomodidad creciente (la repetición y el silencio empiezan a pesar).
- Tensión (el jugador empieza a anticipar que algo puede aparecer).
- Miedo (encuentros con profesores hostiles o eventos de scripted horror).
- Alivio/satisfacción al encontrar una salida o pista que confirma progreso real.

Las mecánicas refuerzan esto limitando la información del jugador (sin minimapa, sin brújula), el audio usa capas de ambiente (zumbido de lámparas, eco de pasos) que se intensifican progresivamente, el arte usa la repetición de assets a propósito para generar desorientación, y la dificultad escala mediante la cantidad y frecuencia de apariciones de profesores hostiles y la complejidad del laberinto, no mediante daño o combate.

## 4. Gameplay

### Core Gameplay Loop

Explorar pasillos → Recibir/consultar la misión activa del nivel → Encontrar una pista ambiental (letrero, horario, gafete) → Evitar o esconderse de los profesores que patrullan → Completar la misión del nivel → Avanzar al siguiente nivel, más distorsionado y con más profesores.

### Acciones del jugador

- Caminar.
- Correr (con resistencia limitada).
- Agacharse / esconderse (bajo escritorios, dentro de cubículos).
- Interactuar (abrir puertas, leer letreros, tomar objetos).
- Usar linterna / celular como fuente de luz limitada.
- Contener la respiración (reduce ruido al esconderse).

## 5. Mecánicas

### Movimiento base (caminar / correr)

Movimiento en primera persona implementado sobre un Character Controller en los tres ejes que aplica el género (avance, lateral y vertical al subir escaleras/rampas), normalizado respecto al tiempo (deltaTime) para mantener velocidad consistente sin importar el framerate.

- **Activación:** WASD / stick izquierdo para movimiento, Shift para correr.
- **Colisión:** el Character Controller usa un collider tipo cápsula que interactúa correctamente con paredes, puertas, mobiliario y el suelo (colliders estáticos del escenario).
- **Duración de carrera:** barra de resistencia de 5 segundos continuos; regenera en 8 segundos de caminata o quietud (cooldown).
- **Restricción:** correr genera ruido que puede atraer a un profesor hostil si está cerca.

### Linterna / luz de celular

El jugador cuenta con una fuente de luz limitada que ilumina un cono frente a él.

- **Activación:** tecla F / botón X.
- **Efecto:** ilumina el entorno cercano y revela pistas ocultas en la oscuridad.
- **Restricción:** batería limitada (barra de 100%), se recarga muy lentamente al estar apagada.
- **Costo:** consumo constante mientras está encendida (~1% cada 2 segundos).
- **Interacción con otras mecánicas:** usar la luz cerca de un profesor hostil aumenta la probabilidad de ser detectado.

### Esconderse

El jugador puede meterse bajo escritorios, dentro de casilleros o cubículos de laboratorio.

- **Activación:** tecla E cerca de un mueble válido.
- **Duración:** indefinida mientras el jugador se mantenga quieto.
- **Cooldown:** ninguno, pero salir del escondite tiene 0.5s de vulnerabilidad (animación de salida).
- **Restricción:** un profesor hostil puede detectar al jugador si hace ruido (correr antes de esconderse, batería de linterna en 0 causando parpadeo).

### Detección de pistas ambientales

Ciertos objetos (letreros, horarios de clase, gafetes) brillan sutilmente al iluminarlos con la linterna, indicando que son interactuables e importantes para la ruta correcta.

- **Activación:** automática al enfocar el objeto con la linterna.
- **Efecto:** resalta el objeto y permite leerlo con E.
- **Interacción:** es la única guía de navegación del juego, reforzando el pilar de 'exploración con propósito'.

## 6. Condiciones de victoria y derrota

### ¿Cómo gana el jugador?

- Completando la misión de cada uno de los 8 niveles y llegando a la salida real en el Nivel 8 (CDS).

### ¿Cómo pierde?

- Es atrapado por un profesor hostil tras ser detectado y perseguido (no hay barra de vida; el contacto directo con un profesor hostil termina la partida).
- Quedarse sin batería de linterna en zonas de oscuridad total prolongada puede dejar al jugador vulnerable e indirectamente llevar a la derrota.

Al ser atrapado por un profesor hostil, el juego se reinicia por completo desde el Nivel 1, salvo que el jugador ya haya entrado al Nivel 6 (el checkpoint se marca al entrar), en cuyo caso el reinicio ocurre desde ese checkpoint. Este reinicio total es intencional: refuerza la tensión, en línea con el pilar de tensión sostenida.

No todos los profesores son hostiles: existen profesores que, aunque también patrullan y pueden acercarse al jugador, no persiguen ni reinician la partida si son vistos o se cruzan con el jugador (ver Sección 12). Distinguir a tiempo un profesor hostil de uno inofensivo es una habilidad central que el jugador debe desarrollar.

## 7. Progresión

La progresión es lineal a través de 8 niveles, el avance se desbloquea al completar la misión asignada (ver 'Sistema de misiones' más abajo), y la dificultad escala mediante la cantidad y el comportamiento de los enemigos definidos para cada nivel en la tabla siguiente.

### Escalado de profesores por nivel

La cantidad no aumenta de forma estrictamente progresiva: cada nivel tiene el conteo indicado en la tabla. Rectoría tiene un solo profesor hostil por decisión del equipo (2026-12-01), manteniendo el foco en el checkpoint y la misión. La dificultad creciente se mide con el índice del [plan de balanceo](PLAN_BALANCEO.md), no solo con la cantidad de profesores: cada nivel debe ser más difícil que el anterior y el CDS el más difícil. **Plantilla de profesores (2026-12-01): máximo 3 por nivel y nunca menos que en el nivel anterior (0, 1, 2, 2, 2, 3, 3, 3 en los niveles 1-8); la dificultad no cambia esa cantidad.**

| Nivel | Profesores | Notas |
|---|---|---|
| 1 | 0 | Espacio seguro y punto de encuentro (decisión del equipo; el diseño original pedía 1 hostil). |
| 2 | 1 hostil | Introducción: patrullaje lento y predecible; todavía no hay inofensivos. |
| 3 | 1 hostil + 1 inofensivo | Primer profesor inofensivo, para enseñar a distinguirlos; a partir de aquí siempre hay inofensivos. |
| 4 | 1 hostil + 1 inofensivo | Espacios más abiertos y ruido de señuelos en la cocina. |
| 5 | 1 hostil + 1 inofensivo | CECADEC: terminales anómalas; el hostil es más alerta y rápido que los anteriores. |
| 6 | 1 hostil + 2 inofensivos (checkpoint) | Decisión del equipo (2026-12-01): un solo hostil, en lugar de los 5 propuestos originalmente; los inofensivos mantienen la tensión sin añadir amenaza. Si el jugador es atrapado después de entrar aquí, el reinicio ocurre aquí y no desde el Nivel 1. |
| 7 | 1 guardia hostil + 2 inofensivos | Estacionamiento infinito: el enemigo es un guardia de seguridad corrompido (PRD §10 #17). |
| 8 | 1 hostil + 1 inofensivo + Profesor Principal | CDS: confrontación final; el Profesor Principal tiene conciencia aproximada del jugador. Es el máximo de 3 profesores. |

### Sistema de misiones

Cada nivel presenta al jugador una misión concreta y breve (ej. 'entrega la tarea en el salón 214', 'recupera tu gafete de la sala de profesores', 'encuentra el horario de exámenes en el pizarrón del laboratorio'). Completar la misión del nivel es lo que habilita la puerta o pasillo de salida hacia el siguiente nivel.

- Las misiones se comunican mediante notas, pizarrones o letreros (sin diálogos hablados), consistente con el pilar de narrativa ambiental.
- Cada misión obliga a recorrer una porción específica del nivel, lo que expone naturalmente al jugador a los profesores presentes y refuerza la necesidad de usar el sigilo.
- Las misiones aumentan ligeramente en complejidad (número de pasos u objetos a encontrar) conforme se avanza en los niveles, en paralelo al aumento de profesores.

### Sistema de progreso y validaciones

Como sistema de progreso medible (equivalente a puntuación/recursos), el juego lleva dos valores validados en todo momento:

- **Progreso de nivel:** contador de objetivos de misión completados dentro del nivel actual (ej. 2/3); no puede exceder el total de objetivos del nivel ni volverse negativo, y se reinicia a 0 al reiniciarse el nivel.
- **Batería de linterna:** valor porcentual entre 0% y 100%, con validación que impide que baje de 0 (bloqueando el encendido) o suba de 100 (al recargar).
- Ambos valores reaccionan de forma inmediata a las acciones del jugador (completar un objetivo, encender/apagar la linterna) y se reflejan en el HUD (Sección 16).

## 8. Historia y narrativa

### Sinopsis

Un estudiante se queda solo en su universidad terminando un proyecto de último momento. Al salir del salón, nota que el edificio está vacío de forma anormal y los pasillos no coinciden con el trayecto habitual. Mientras explora, descubre que quedó atrapado en una versión distorsionada del campus, habitada por una presencia que parece ser un reflejo corrompido de la rutina académica.

### Contexto

Ocurre en la UTEZ durante una noche cualquiera, poco después del horario de clases. El 'mundo' fuera del campus no existe para el jugador: no hay ventanas funcionales ni salida visible al exterior real hasta el final.

### Desarrollo de la historia

- **Inicio:** el jugador termina una tarea tarde y sale del salón.
- **Conflicto:** el pasillo no lleva a la salida esperada; las luces y sonidos comienzan a fallar.
- **Desarrollo:** el jugador explora niveles cada vez más distorsionados, encontrando notas y pistas que sugieren que otros estudiantes han quedado atrapados antes.
- **Clímax:** en el CDS (Nivel 8), el jugador se enfrenta al Profesor Principal en una secuencia de tensión sin combate directo (sigilo y huida).
- **Final:** el jugador encuentra la salida real, regresando a un campus que aparenta normalidad, con una pista final ambigua de que el ciclo puede repetirse.

## 9. Mundo del juego

El mundo se estructura en 8 niveles ambientados en distintas áreas del campus, con el Nivel 6 funcionando como punto de checkpoint narrativo y de guardado (ver Secciones 6, 7 y 10).

| Nivel | Área | Descripción |
|---|---|---|
| 1 | Biblioteca / centro de información | Estanterías con libros de materias que no existen en la carrera; pasillos angostos que dificultan esconderse. |
| 2 | Docencia 1 | Salones numerados sin lógica (205 a 340 sin transición), lámparas fluorescentes parpadeantes, pupitres vacíos acomodados. |
| 3 | Docencia 4 | Variación del ala A con salones distintos; primer nivel con un profesor inofensivo además del hostil. |
| 4 | Cafetería | Mesas y sillas acomodadas de forma casi normal, cocina industrial con sonidos intermitentes. |
| 5 | CECADEC | Máquinas y computadoras que se encienden solas, monitores con código no escrito por el jugador. |
| 6 | Rectoría (checkpoint) | Oficinas administrativas silenciosas, con documentos, fotografías y reconocimientos que parecen cambiar cuando el jugador deja de mirarlos. |
| 7 | Estacionamiento infinito | Espacio abierto, sensación de exposición, hileras de autos que no son del jugador, niebla baja. |
| 8 | CDS (nivel final) | Área de trabajo con estaciones de desarrollo y computadoras encendidas. Los monitores muestran código extraño y proyectos que parecen modificarse solos, mientras aparecen errores y mensajes que hacen referencia al jugador. El profesor principal 'da clase' a butacas vacías antes de notar al jugador; aquí están la confrontación y la salida real. |

## 10. Diseño de niveles

- **Cantidad de niveles (MVP):** 8 niveles temáticos, con el Nivel 6 funcionando como checkpoint y el CDS (Nivel 8) como final.
- **Duración aproximada por nivel:** 5 a 8 minutos.
- **Objetivo por nivel:** completar la misión asignada (ver Sección 7) usando las pistas ambientales del nivel.
- **Obstáculos:** oscuridad, pasillos en loop, ruido ambiental, y enemigos cuya cantidad y comportamiento dependen de cada nivel (ver tabla de escalado en Sección 7).
- **Enemigos:** múltiples profesores por nivel, combinando hostiles (persiguen y reinician la partida) e inofensivos (ver Sección 12).
- **Checkpoint principal:** el Nivel 6 es el único punto de guardado real; ser atrapado antes de entrar al Nivel 6 reinicia desde el Nivel 1; ser atrapado desde que se entra a él reinicia desde el Nivel 6.
- **Secretos:** notas opcionales de estudiantes anteriores que expanden el lore sin ser obligatorias.
- **Jefe:** el profesor principal se enfrenta directamente solo en el Nivel 8 (CDS); en el resto del juego los profesores hostiles se evitan mediante sigilo.

## 11. Personajes

### El Estudiante (protagonista, jugable)

- **Rol:** Protagonista.
- **Descripción:** estudiante de últimos semestres, sin rasgos definidos (se evita mostrar el rostro para favorecer inmersión en primera persona). Cansado, cargando su mochila.
- **Habilidades:** caminar, correr, esconderse, usar linterna, interpretar pistas ambientales.
- **Motivación:** salir del campus y entender qué está pasando.
- **Relación con otros personajes:** encuentra notas y rastros de otros estudiantes atrapados anteriormente, pero no los conoce directamente.

### Los Profesores (antagonistas)

- **Rol:** Obstáculo principal del juego; su cantidad y presencia por nivel siguen la Sección 7.
- **Descripción:** figuras humanoides distorsionadas inspiradas en profesores, con proporciones ligeramente incorrectas (brazos largos, movimiento antinatural). No tienen rostro definido. Existen dos tipos funcionales: hostiles e inofensivos (ver Sección 12), visualmente similares entre sí para mantener la incertidumbre.
- **Habilidades (profesores hostiles):** patrullaje por rutas fijas con variaciones, detección por luz y ruido, persecución si detectan al jugador, captura que reinicia la partida.
- **Habilidades (profesores inofensivos):** patrullaje o rutina fija sin ninguna reacción al jugador.
- **Motivación (narrativa):** parecen atados a repetir un ciclo de 'vigilancia' del campus, sin intención explícita de dañar más allá de 'corregir' a quien se sale de la rutina esperada; los inofensivos parecen simplemente continuar su rutina docente, ajenos al ciclo.

### El Profesor Principal (jefe final)

- **Rol:** Antagonista final, exclusivo del Nivel 8 (CDS).
- **Descripción:** versión más grande y notoriamente más distorsionada que el resto de los profesores hostiles; 'da clase' a butacas vacías antes de notar al jugador.
- **Habilidades:** mismo comportamiento base que un profesor hostil, pero con mayor conciencia de la posición del jugador y patrullaje adaptado específicamente al diseño del Nivel 8.

## 12. Enemigos

Los enemigos del juego son profesores distorsionados que patrullan cada nivel. Existen dos categorías claramente diferenciadas: profesores hostiles (persiguen y reinician la partida) y profesores inofensivos (no representan ningún peligro). El jugador debe aprender a distinguirlos mediante observación, ya que el HUD no los marca explícitamente (ver Sección 16).

### Profesor hostil (enemigo estándar)

| Elemento | Descripción |
|---|---|
| Nombre | Profesor hostil (variantes por materia/aspecto visual) |
| Tipo | Enemigo básico recurrente, aumenta en cantidad por nivel (ver Sección 7) |
| Vida | No aplica |
| Ataques | Persecución al detectar al jugador; captura instantánea al alcanzarlo, lo cual reinicia la partida (desde el Nivel 1 o desde el checkpoint del Nivel 6, según corresponda) |
| Comportamiento | Patrulla rutas con variación aleatoria; al detectar al jugador (por luz o ruido) comienza a perseguirlo; si el jugador se esconde a tiempo, pierde el rastro y regresa a patrullar |
| Debilidad | Evitar ruido y luz directa; usar escondites; aprender rutas de patrullaje |
| Recompensa | Progreso de nivel al evitarlo exitosamente mientras se completa la misión; no hay recompensa material |

### Profesor inofensivo

| Elemento | Descripción |
|---|---|
| Nombre | Profesor inofensivo (variantes por materia/aspecto visual, visualmente similares a los hostiles). |
| Tipo | NPC de ambiente, presente desde el Nivel 2 en adelante. |
| Vida | No aplica |
| Ataques | Ninguno; el contacto o cercanía con este tipo de profesor no tiene ninguna consecuencia negativa. |
| Comportamiento | Camina o permanece en rutas fijas dentro del nivel, ignorando por completo al jugador incluso si es visto directamente |
| Debilidad | No aplica; sirve como elemento de tensión falsa (el jugador no sabe con certeza si es hostil hasta observarlo). |
| Recompensa | Ninguna directa; su función de diseño es generar dudas y falsos sustos, reforzando la tensión sin penalizar al jugador |

> **Nota de diseño:** la distinción visual entre ambos tipos debe ser sutil pero aprendible (ej. postura, ritmo de caminar, o un detalle de vestuario), nunca obvia a primera vista, para mantener la tensión de 'no saber' como mecánica central del juego.

## 13. Jefes

Los profesores hostiles funcionan como 'enemigos ambientales'; su cantidad y agresividad se ajustan por nivel (ver Sección 7). El Profesor Principal aparece como confrontación directa únicamente en el Nivel 8 (CDS).

- **Fase 1 (Niveles 1-3):** patrullaje predecible, detección solo por proximidad directa y luz, pocos profesores hostiles.
- **Fase 2 (Niveles 4-6):** la detección también considera el ruido de pasos al correr; Rectoría tiene un profesor hostil por decisión del equipo y exige especial cuidado por ser checkpoint.
- **Fase 3 (Nivel 7):** patrullaje más errático y veloz, con hostiles e inofensivos mezclados.
- **Fase 4 (Nivel 8 — confrontación final):** el Profesor Principal es consciente de la posición aproximada del jugador; el nivel se resuelve con una secuencia de sigilo guiado (sin posibilidad de esconderse indefinidamente, hay que avanzar bajo presión) hasta alcanzar la salida, mientras un profesor hostil adicional patrulla el CDS. *(Decisión 2026-12-01: la secuencia de sigilo guiado no se implementa; el Profesor Principal solo tiene conciencia aproximada del jugador y se evita escondiéndose.)*

**Condición para 'derrotarlo':** no existe combate; la condición de éxito es llegar a la salida del CDS sin ser alcanzado por el Profesor Principal ni por los profesores hostiles adicionales de ese nivel.

## 14. Controles

| Acción | Teclado | Gamepad |
|---|---|---|
| Movimiento | WASD | Stick izquierdo |
| Cámara | Mouse | Stick derecho |
| Correr | Shift | L3 / Click stick izq. |
| Agacharse / Esconderse | Ctrl / E cerca de mueble | B |
| Linterna | F | X |
| Interactuar | E | Y |
| Inventario / Notas | Tab | Select / Back |
| Pausa | ESC | Start |

## 15. Cámara

Cámara en primera persona, fija a la altura de los ojos del personaje, sin opción de tercera persona. Se eligió primera persona para maximizar la inmersión y limitar la información visual del jugador (pilar de exploración con propósito y tensión).

- Sin zoom manual.
- Ligero head-bob al caminar/correr para reforzar presencia física.
- Camera shake sutil en encuentros cercanos con un profesor hostil.
- Sin límites artificiales de rotación (libre 360°), con clamp vertical para evitar que la cámara gire más allá de mirar directo arriba/abajo.
- La cámara está anclada al Character Controller del jugador y se valida contra colisiones (collision detection) para evitar que atraviese paredes, puertas o mobiliario al acercarse a superficies.

## 16. UI, HUD y GUI

El HUD se mantiene minimalista para reforzar la sensación de vulnerabilidad e inmersión, pero reacciona dinámicamente al estado del juego.

- Barra de batería de linterna (esquina inferior derecha, discreta), que cambia de color (blanco → amarillo → rojo parpadeante) conforme baja su nivel.
- Indicador sutil de resistencia al correr (aparece solo al usarse, se atenúa cuando está llena).
- Descripción breve de la misión activa del nivel, visible en el menú de pausa o al presionar Tab (no fija en pantalla, para no romper inmersión); se actualiza automáticamente al completar un objetivo.
- Sin minimapa ni brújula, y sin indicador que distinga a un profesor hostil de uno inofensivo.
- Icono de interacción (mano/ojo) al enfocar objetos interactuables, que aparece/desaparece dinámicamente según el objeto enfocado.
- Menú de pausa: Reanudar, Misión actual, Opciones, Salir.
- Notas/pistas leídas se archivan en un inventario simple accesible con Tab.
- Indicador visual del nivel actual (ej. 'Nivel 6 / 8') en el menú de pausa, incluyendo aviso de si el checkpoint ya fue alcanzado.

## 17. Flujo de pantallas

- Splash Screen (logo del estudio)
- Menú principal
  - Nueva partida
  - Continuar
  - Opciones
  - Salir
- Gameplay (Nivel 1 → 2 → 3 → 4)
- Pausa (accesible en cualquier momento del gameplay)
- Pantalla de Captura (derrota) → reintento desde checkpoint o inicio
- Pantalla Final (victoria) → créditos → regreso a Menú principal

## 18. Sistema de objetos

El sistema de objetos es narrativo, no de combate ni equipo, alineado con el género walking-sim/horror.

| Objeto | Función | Forma de obtenerlo |
|---|---|---|
| Gafete de acceso | Permite abrir ciertas puertas marcadas; también sirve como pista de identidad narrativa | Se obtiene al inicio del juego |
| Notas de estudiantes | Expanden el lore de forma opcional, no bloquean el progreso | Ocultas en los niveles como secretos |
| Horarios de clase | Pistas ambientales que indican la ruta correcta a seguir | Encontrados en pizarrones y puertas de salones |
| Batería extra (opcional/deseable) | Recarga parcial de la linterna | Encontradas ocasionalmente en el nivel |

## 19. Economía del juego

Aula 0 no cuenta con un sistema de economía tradicional (monedas, tienda o tienda de mejoras), ya que no es un pilar relevante para la experiencia de terror atmosférico buscada.

El único 'recurso' gestionable por el jugador es la batería de la linterna, la cual se consume con el uso y se recupera muy lentamente al estar apagada, o mediante baterías extra encontradas en el nivel (no MVP).

## 20. Sistema de dificultad

La dificultad escala de forma natural a través del diseño de niveles y de la cantidad y comportamiento de los enemigos definidos para cada nivel (ver tabla en Sección 7), con un selector de dificultad (Fácil / Medio / Difícil) añadido por el equipo (2026-12-01). El selector decide el equipo inicial y, en todos los niveles, la percepción de los profesores (visión, luz, oído, alerta), el aguante, la batería y el alcance de la cámara sobre el hostil (el número de profesores y de piezas de cada misión no cambia); ver el [plan de balanceo](PLAN_BALANCEO.md).

- **Niveles 1-3:** patrullaje lento y predecible, pocos profesores hostiles, pasillos más simples.
- **Niveles 4-6:** el Nivel 4 introduce ruido ambiental de máquinas que dificulta escuchar a los profesores hostiles; Rectoría tiene un profesor hostil y exige especial cuidado por ser el checkpoint.
- **Nivel 7:** el guardia hostil patrulla más rápido y ve más lejos; el mundo infinito aumenta la exposición.
- **Nivel 8:** el Profesor Principal y un profesor hostil adicional exigen avanzar bajo presión constante; es el nivel más difícil en las tres dificultades.

Como característica deseable, podría añadirse un modo 'Historia' (sin posibilidad de ser atrapado, enfocado en narrativa) y un modo 'Hardcore' (el checkpoint del Nivel 6 queda deshabilitado, reiniciando siempre desde el Nivel 1).

## 21. Inteligencia Artificial

### IA del profesor hostil

Se modela como una máquina de estados simple:

**Patrullaje** (ruta fija con variación aleatoria) → **Detecta estímulo** (luz o ruido cercano) → **Investiga** (se dirige al punto del estímulo) → **Persigue** (si detecta al jugador directamente) → **Captura** (si alcanza al jugador, dispara el reinicio de la partida) → **Pierde de vista** (si el jugador se esconde u obtiene distancia) → **Busca** (recorre el área cercana un tiempo breve) → **Regresa a patrullaje**.

Este comportamiento se mantiene consistente en todos los niveles, variando únicamente la velocidad de reacción, el radio de detección y la frecuencia de patrullaje según el nivel (ver Sección 20), así como la cantidad simultánea de profesores hostiles activos (ver Sección 7).

La navegación de todos los profesores (hostiles e inofensivos) se implementa sobre NavMesh, con rutas de patrullaje definidas por waypoints y recálculo automático de ruta al pasar de patrullaje a investigar/perseguir.

### IA del profesor inofensivo

Máquina de estados mucho más simple, sin estados de detección ni persecución:

**Patrullaje o permanencia en ruta/punto fijo** → (opcional) pequeña animación de rutina (ej. escribir en un pizarrón, revisar papeles) → **Regresa o continúa el ciclo**.

El profesor inofensivo nunca reacciona a la presencia, luz o ruido del jugador. Su única función es generar incertidumbre visual, por lo que su apariencia debe ser lo bastante similar a la del profesor hostil para no ser distinguible a simple vista desde lejos.

## 22. Arte

**Dirección visual:** 3D low-poly con iluminación realista pero limitada, priorizando el contraste entre la oscuridad y las luces fluorescentes. Paleta desaturada (grises, beige institucional) con acentos verdosos/amarillentos en las luces, similar a la estética clásica de 'Backrooms' pero aplicada a mobiliario escolar reconocible (bancas, pizarrones, casilleros).

- **Personajes:** los profesores (hostiles, inofensivos y el Profesor Principal) tienen diseño explícito; el protagonista no se muestra (primera persona).
- **Escenarios:** pasillos, salones, laboratorios, estacionamiento y auditorio, todos con variaciones de 'lo normal' ligeramente incorrectas (proporciones, repetición imposible, mobiliario duplicado).
- **Enemigos:** siluetas humanoides distorsionadas de profesor, sin rasgos faciales definidos; hostiles e inofensivos comparten silueta base con solo un detalle sutil distintivo.
- **UI:** minimalista, tipografía tipo 'letrero institucional' para reforzar la ambientación escolar.
- **Iluminación:** fluorescentes parpadeantes como recurso central de tensión y guía visual.
- **Animaciones:** movimiento del jugador con head-bob sutil; movimiento de los profesores hostiles ligeramente antinatural (velocidad inconsistente, sin transiciones suaves); profesores inofensivos con animaciones de rutina más naturales (escribir, revisar papeles).

## 23. Audio

### Música

- **Menú:** ambiente minimalista, drone bajo con reverberación.
- **Gameplay:** predominantemente ausencia de música, reemplazada por sonido ambiental (zumbido de lámparas, eco de pasos).
- **Encuentros con hostiles:** capas de sonido tensional (drones ascendentes) sin música melódica tradicional.
- **Victoria / Final:** tema breve, ambiguo, que no resuelve completamente la tensión.

### Efectos de sonido

- Pasos del jugador (varían según superficie: piso de aula, estacionamiento, auditorio).
- Zumbido y parpadeo de lámparas fluorescentes.
- Sonido de campana de cambio de clase, sin nadie presente.
- Pasos distorsionados de los profesores hostiles (direccionalidad clave para el sigilo); pasos regulares y reconocibles para los profesores inofensivos.
- Sonido de puertas, casilleros y mobiliario al interactuar.

### Voces

No se incluyen diálogos hablados. La narrativa se transmite mediante notas escritas, letreros y pistas ambientales, reforzando el pilar de la narrativa ambiental.

## 24. Referencias

| Juego / Medio | Elemento de referencia |
|---|---|
| Backrooms (fenómeno de creepypasta / juegos fan) | Concepto de espacio liminal y repetición imposible de pasillos |
| Visage / P.T. (Silent Hills) | Tensión mediante sonido ambiental y ausencia de combate directo |
| Outlast | Mecánica de esconderse y evitar al enemigo sin combate |
| Amnesia: The Dark Descent | Manejo de un recurso limitado (linterna/cordura) como presión constante |

## 25. Alcance del proyecto

### Obligatorio — MVP

- 8 niveles jugables completos (los de la Sección 9).
- Profesores hostiles e inofensivos funcionales, con IA de patrullaje/detección/persecución para los hostiles.
- Sistema de misiones funcional en los 8 niveles.
- Escalado de cantidad de profesores por nivel implementado (ver Sección 7).
- Checkpoint funcional en el Nivel 6.
- Mecánicas de linterna, esconderse y correr implementadas.
- Sistema de pistas ambientales legible en los 4 niveles.
- Condición de victoria y derrota funcionales, con reinicio por checkpoint.
- Audio ambiental básico y efectos de sonido clave.
- Menú principal, pausa y pantallas de fin de partida.

### Deseable

- Notas coleccionables opcionales que expanden el lore.
- Baterías extra para la linterna como recurso adicional.
- Modo 'Historia' sin posibilidad de captura.
- Mayor variedad de eventos scripted (sustos ambientales no letales).

### Extra

- Modo 'Hardcore' sin checkpoints intermedios.
- Niveles adicionales o secretos post-final.
- Generación semi-procedural de la disposición de pasillos para rejugabilidad.
- Soporte de gamepad completo y remapeo de controles.

## 26. Sistema de guardado

- **Información guardada:** nivel actual, checkpoint alcanzado, notas/pistas recolectadas.
- **Momento de guardado:** automático al alcanzar un checkpoint (inicio de nivel o puntos intermedios narrativos).
- **Checkpoints:** sí, uno al inicio de cada nivel y 1-2 intermedios por nivel.
- **Autoguardado:** sí, no existe guardado manual en el MVP.
- **Partidas múltiples:** no en el MVP; se considera como posible extra a futuro.

## 27. Planeación

| Semana | Actividad | Responsable |
|---|---|---|
| 1 | GDD y concepto definitivo | Equipo completo |
| 2 | Prototipo de movimiento y cámara en primera persona | Programador(es) |
| 3 | Mecánicas principales: linterna, esconderse, correr | Programador(es) |
| 4 | Diseño y bloqueo (greybox) de Niveles 1-3, sistema de misiones básico | Diseñador de niveles |
| 5 | IA del profesor hostil e inofensivo: máquinas de estado básicas | Programador(es) |
| 6 | Diseño y bloqueo de Niveles 4-6, incluyendo el checkpoint del Nivel 6 | Diseñador de niveles |
| 7 | UI, HUD, pantallas de menú e indicador de misión/nivel | Diseñador UI / Programador |
| 8 | Diseño y bloqueo del Nivel 7 y del Nivel 8 (CDS) con confrontación final | Diseñador de niveles |
| 9 | Integración de audio, arte final sobre greybox y balance del escalado de profesores | Equipo completo |
| 10 | Testing, balance de dificultad y corrección de bugs en los 8 niveles | Equipo completo |

## 28. Riesgos del proyecto

| Riesgo | Posible solución |
|---|---|
| IA de los profesores demasiado compleja para el tiempo disponible | Empezar con una máquina de estados mínima (patrullar/perseguir) para los hostiles y una aún más simple para los inofensivos; agregar investigar/buscar solo si el tiempo lo permite |
| Poca experiencia del equipo con diseño de terror atmosférico | Analizar referencias jugables (Sección 24) y realizar playtests tempranos enfocados solo en tensión/audio |
| 8 niveles completos son ambiciosos para el tiempo de desarrollo | Priorizar Niveles 1, 6 (checkpoint) y 8 (CDS) como núcleo jugable; el resto puede reutilizar mobiliario y layouts variando solo la disposición y la cantidad de profesores |
| Confusión del jugador entre profesores hostiles e inofensivos por mal balance visual | Playtesting temprano enfocado solo en reconocimiento visual, ajustando el detalle distintivo hasta que sea aprendible pero no obvio |
| Dependencia de assets 3D externos (mobiliario escolar, personaje) | Usar packs low-poly genéricos y reservar tiempo para adaptarlos visualmente al estilo institucional |
| Balance de dificultad (profesores hostiles muy fáciles o injustamente difíciles de evitar, especialmente en niveles con muchos profesores) | Playtesting iterativo por nivel antes de integrar todos los niveles juntos |

## 29. Testing

El testing se realizará de forma iterativa, nivel por nivel, evaluando:

- Bugs de colisión, IA e interacción con objetos.
- Claridad de controles (¿el jugador entiende cómo esconderse y usar la linterna sin tutorial extenso?).
- Dificultad y balance de los profesores hostiles (¿es evitable con habilidad, o injusta, sobre todo en niveles con muchos profesores?).
- Comprensión de objetivos (¿el jugador entiende hacia dónde ir sin minimapa?).
- Rendimiento (FPS estable en la plataforma objetivo).
- Experiencia del jugador (¿se logra la escalada de tensión descrita en la Sección 3?).

Los problemas encontrados y las correcciones realizadas se registran en una bitácora de testing compartida por el equipo (hoja de cálculo o tablero tipo Notion/Trello).

## 30. Criterios para considerar el juego terminado

- El juego puede iniciarse desde el menú principal y completarse hasta la pantalla final.
- Los 8 niveles del MVP están completos y son jugables de inicio a fin, incluyendo el checkpoint del Nivel 6.
- Cada nivel tiene su misión funcional y completable.
- Las mecánicas principales (linterna, esconderse, correr, pistas ambientales) funcionan sin errores críticos.
- El escalado de cantidad de profesores por nivel está implementado según la Sección 7.
- Los profesores hostiles e inofensivos se comportan de forma diferenciada y consistente.
- No existen bugs que impidan el progreso (softlocks) en ninguno de los 8 niveles.
- Existe condición de victoria clara (llegar a la salida del CDS en el Nivel 8).
- Existe condición de derrota clara (ser atrapado por un profesor hostil) con reinicio funcional desde el Nivel 1 o desde el Nivel 6, según corresponda.
- La UI/HUD está implementada según lo descrito en la Sección 16.
- El audio ambiental y los efectos de sonido clave están integrados en los 8 niveles.
- Existe un ejecutable (o build web) generado y probado en la plataforma objetivo.
- Se cumplen las condiciones mínimas de aprobación: build funcional, gameplay real (más allá de escenarios o menús), partida iniciable hasta victoria/derrota, mecánicas obligatorias del GDD implementadas y ausencia de errores críticos que interrumpan la demostración.
