# Campaña DEAD CITY — índice

- `guion/CLAUDE.md` — planning del usuario: personajes y 18 misiones.
- `investigacion/arquitectura/CLAUDE.md`, `investigacion/audio/CLAUDE.md`, `investigacion/escenas/CLAUDE.md`,
  `investigacion/npc/CLAUDE.md`, `investigacion/lugares/CLAUDE.md` — informes previos con rutas y firmas.

## Criterio de cierre (goal)
- Sin parar ni pedir pruebas al usuario hasta acabar. No lanzar el juego.
- Copia en `backups/` antes de modificar sistemas existentes.
- Cada misión: activador, objetivos visibles, marcador, NPC, diálogos, final y paso a la siguiente; libre entre misiones.
- Progreso guardado con la partida; cinemáticas saltables; reanudar tras morir o recargar.
- No cambiar el comportamiento de los zombis. No inventar APIs ni grabaciones.
- `dotnet build -c Release` sin errores; prueba fuera del juego que recorra las 18 misiones y guardado/carga; revisión contra el guion; `python -I tools\check_docs.py` sin errores.
- Compilado e instalado; informe final con limitaciones y lista de lo que probar.
