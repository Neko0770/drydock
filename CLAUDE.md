# CLAUDE.md — Drydock

Reglas de código y estructura: ver `AGENTS.md`. Plan y estado: `docs/PLAN.md`.

## Flujo de trabajo
- Claude dirige; los pasos marcados `opencode` se delegan (skill `delegar-opencode`) y se validan (skill `validador`).
- Los pasos de cada fase están en `docs/PLAN.md` (tabla de la fase, con su estado). Solo los pasos delegados a OpenCode tienen además un archivo `tasks/<FASE>-<NN>.md` con las instrucciones; los que hace Claude se explican en el mensaje de su commit.
- Baúl de Angel: todo lo hecho y lo pendiente del proyecto está desglosado en su tarea «Desarrollar Drydock» (`002-Tareas/Desglosadas/`), no en la lista de tareas normales; se marca al terminar cada paso. Para mover o borrar notas del baúl se usa Google Drive, nunca el disco del PC.
- Commits: Claude hace un commit por paso (`<ID>: <resumen>`) y Angel revisa cada diff. Angel permite a Claude hacer también el push; mientras Claude no tenga permiso de escritura en GitHub, lo hace Angel. El autor del commit es Angel y Claude se pone como coautor con la línea `Co-authored-by: Claude <noreply@anthropic.com>` al final del mensaje.
- Exámenes: al cerrar cada fase y a mitad de las fases grandes, 6–10 preguntas sobre el proyecto (aprobado con 80 %). Lo fallado vuelve a salir en el siguiente. Los resultados van a la carpeta `Examenes/` del proyecto en el baúl.
- La interfaz la diseña Angel: no cambies el diseño de las vistas sin que lo pida.
- Deploy: release de GitHub al crear una etiqueta `vX.Y.Z`, con Velopack (se configura en F6).

## Plantilla de tarea

```markdown
# <ID> — <título>

## Objetivo
<1–3 líneas>

## Contexto
<rutas, firmas exactas de clases/interfaces que existen y hay que usar>

## Qué hacer
<pasos concretos, firmas a crear, constantes>

## Archivos a modificar
- ruta/archivo — qué cambia

## No tocar
- ruta/archivo

## Tests
<casos que deben existir>

## Criterios de aceptación
- [ ] `dotnet build` pasa (sin avisos)
- [ ] `dotnet test` pasa
- [ ] <criterio específico>
```
