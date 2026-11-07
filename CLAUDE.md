# CLAUDE.md

@AGENTS.md

Las reglas del proyecto —arquitectura, comandos, convenciones, zonas de peligro y cómo agregar niveles— viven en `AGENTS.md`, que es la fuente única para todos los agentes. **No dupliques esas reglas aquí**: actualiza `AGENTS.md`.

Contexto adicional: `docs/GDD.md` (diseño, fuente de verdad), `docs/BRIEF.md` (resumen) y `docs/PRD.md` (requisitos, estado y contradicciones del GDD). Léelos antes de implementar una mecánica o un nivel.

## Notas específicas para Claude Code

- Responde y comenta en **español**, como el resto del repo.
- **Nunca ejecutes** `Aula 0 > Construir Nivel 1 (todo)` ni crees `Library/aula0_build.request`: reescribe escenas, prefabs y assets del equipo (detalle en `AGENTS.md`).
- Rutas con espacio: entrecomilla siempre `Aula 0` en PowerShell/Bash.
- No puedes abrir Unity ni pulsar Play. Cuando un cambio requiera verificarse en el editor (compilación, escena, NavMesh, prueba de humo), dilo explícitamente en lugar de darlo por comprobado.
- No edites archivos `.unity`, `.prefab` ni `.asset` a mano si el cambio se puede hacer en código; si es inevitable, avisa antes (son YAML sensibles a conflictos y los generados se pierden en la siguiente construcción).
- No crees commits, ramas ni PR salvo que se pida; el repo aún no tiene git.
