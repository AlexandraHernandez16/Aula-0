# Aula 0 — Brief del proyecto

> Resumen ejecutivo de una página. El detalle de diseño está en el [GDD](GDD.md) y los requisitos verificables en [PRD.md](PRD.md).

## En una frase

Un estudiante se queda tarde en la UTEZ y descubre que los pasillos ya no llevan a la salida: está atrapado en una réplica cada vez más distorsionada del campus, patrullada por profesores que lo persiguen. Hay que **explorar, esconderse y sobrevivir sin combate**.

## Ficha

| | |
|---|---|
| Género | Terror / exploración en primera persona (walking sim con survival horror), *liminal space horror* estilo Backrooms |
| Plataformas | Windows (PC) y Web (build ligera). **Estado actual:** solo se ha probado el editor; ver PRD §9 |
| Audiencia | 16+, jugadores de terror atmosférico y estudiantes universitarios. ESRB objetivo: T (Teen) |
| Motor | Unity 6 (6000.6.0f1), URP 17.6, Input System 1.20 |
| Equipo | 7 integrantes (UTEZ, Tecnologías de la Información). Roles según GDD: programación, diseño de niveles, UI |
| Estructura | 10 niveles temáticos de 5–8 min cada uno; el Nivel 6 es el único checkpoint |

## Por qué funciona

El terror viene de **reconocer** un lugar cotidiano (biblioteca, docencia, cafetería, CECADEC, rectoría…) ligeramente «mal». Eso es lo que distingue al juego de unos Backrooms genéricos: iconografía universitaria real —horarios, gafetes, letreros, pizarrones— en lugar de oficinas anónimas.

## Pilares de diseño

1. **Familiaridad distorsionada**: el miedo nace de lugares conocidos ligeramente incorrectos.
2. **Exploración con propósito**: cada nivel tiene una misión y pistas legibles; no hay mapa ni brújula.
3. **Tensión sostenida, no jumpscares**: anticipación y sonido ambiental.
4. **Progresión por capas de realidad**: cada nivel más «roto» y con más profesores.
5. **Narrativa ambiental**: notas, letreros y pizarrones; sin diálogos ni voces.

## Mecánicas núcleo

Caminar · correr (5 s de resistencia, 8 s de recuperación; hace ruido) · agacharse · esconderse (casilleros/escritorios) · linterna (batería 0–100 %) · interactuar (E) · notas (Tab). Los profesores **hostiles** patrullan, detectan por luz y ruido, persiguen y, al alcanzar al jugador, reinician la partida. Los **inofensivos** patrullan sin reaccionar: su función es generar duda.

## Reglas de victoria y derrota

- **Gana:** completa la misión de cada nivel y llega a la salida real del Nivel 10 (CDS).
- **Pierde:** lo atrapa un profesor hostil. Reinicia desde el Nivel 1, o desde el Nivel 6 si ya lo superó.

## Alcance (resumen)

- **MVP:** movimiento, linterna, esconderse, IA hostil e inofensiva, sistema de misiones, escalado de profesores por nivel, checkpoint en Nivel 6, audio ambiental, menú/pausa/pantallas finales y una build jugable.
- **Deseable:** notas coleccionables, baterías extra, modo Historia, más eventos scripted.
- **Extra:** modo Hardcore, niveles post-final, pasillos semi-procedurales, remapeo de controles.

> El GDD es ambiguo sobre cuántos niveles son MVP (4 en §25, 10 en §10 y §30). Está registrado como pregunta abierta en el PRD §10 y debe resolverse en equipo.

## Dónde está el proyecto hoy

- **Niveles 1 y 2 jugables de punta a punta** (se construyen por código y se verifican con una prueba automática en Play):
  - **Nivel 1 – Biblioteca** (punto de encuentro, sin enemigos): se reúne el equipo y, con él, **cualquier puerta** lleva al siguiente nivel.
  - **Nivel 2 – Docencia 1:** pasillos y salones como en el campus real, 2 profesores que persiguen, escondites, y 2 firmas escondidas que brillan con la cámara. Al reunirlas se **regresa a la zona de recepción de la biblioteca**, desde donde las puertas llevan al Nivel 3.
- **Tres dificultades** (solo cambian el equipo inicial): *Fácil* = cámara, linterna y hoja de no adeudo · *Medio* = solo la cámara · *Difícil* = nada.
- **Instrucciones mínimas:** al empezar cada nivel solo se lee una frase y 5 teclas.
- **Sistemas listos:** jugador, linterna, esconderse, resistencia, IA del profesor hostil, misiones, HUD, menú, pausa, guardado (incluye equipo y progreso entre niveles), pantallas de captura y de transición.
- **Niveles construidos:** 3 (Docencia 4), 4 (Cafetería), 5 (CECADEC), 6 (Rectoría/checkpoint; 1 profesor hostil) y 7 (Estacionamiento infinito). El Nivel 6 requiere validación en Unity; el Nivel 7 está disponible.
- **Pendiente:** niveles 8–9, validación y balance manual de niveles construidos, Profesor Principal (jefe), «contener la respiración», splash y pantalla de créditos, build Web.
- **Desviaciones del GDD ya decididas por el equipo:** no hay profesores en el Nivel 1; el equipo es *cámara + linterna + hoja de no adeudo* (no gafete); existe la cámara de mano; se vuelve a la biblioteca tras cada nivel; hay selector de dificultad.

## Riesgos principales

| Riesgo | Mitigación |
|---|---|
| 10 niveles es mucho alcance | Priorizar 1, 6 y 10; reutilizar kit modular y variar disposición y cantidad de profesores |
| Varias personas construyendo niveles a la vez generan conflictos | Un dueño por escena, plantilla de nivel y reglas de colaboración (ver `AGENTS.md`) |
| Confusión hostil/inofensivo mal balanceada | Playtests tempranos centrados solo en reconocimiento visual |
| IA demasiado compleja | Máquina de estados mínima; ya existe para el hostil |
| Dependencia de assets externos | Hoy todo el arte y audio se genera por código/low-poly propio |

## Criterio de «terminado»

Se puede jugar desde el menú hasta la pantalla final sin softlocks, con misión, profesores diferenciados, checkpoint funcional, UI/HUD, audio y un ejecutable probado en la plataforma objetivo. Lista completa en el PRD §8.
