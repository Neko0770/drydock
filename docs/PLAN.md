# PLAN — Drydock

## Objetivo
App de escritorio para Windows 10/11 que detecta sola todas las apps instaladas y permite abrirlas, actualizarlas (con cola) y desinstalarlas sin dejar residuos, con último uso, detalles, puntos seguros para deshacer y en tres idiomas (es, en, ca). Terminado = la versión 1.0 publicada como release en GitHub, con instalador y autoactualización.

## Entorno y restricciones
- Entorno: Windows (Rider).
- Stack: C# con .NET 11 · Avalonia 12 con MVVM (CommunityToolkit.Mvvm) · EF Core + SQLite · API COM de WinGet (con el CLI de respaldo) · xUnit · GitHub Actions.
- Restricciones:
  - Código 100 % propio: no se reutiliza código de BCU ni de UniGetUI (sus issues públicas sí sirven como lista de fallos a mejorar).
  - La interfaz nunca se ejecuta como administrador; las operaciones de admin van por `Drydock.Elevator`.
  - `Drydock.Core` no usa APIs de Windows.
  - Nada se borra directamente: todo pasa por la cuarentena o un punto seguro.
  - La interfaz la diseña Angel; hasta entonces se usa una interfaz provisional.
  - Commits y push: los hace Angel después de leer el diff.

## Fuera de alcance
- macOS y Linux.
- Drivers y componentes de Windows (no se desinstalan desde Drydock).
- Datos en la nube o en cuentas online al deshacer una operación.
- Telemetría o cualquier envío de datos fuera del PC.
- Descubrir e instalar apps nuevas desde un catálogo (por ahora; se puede replantear).

## Fases

### F0 — Estructura del proyecto (estado: en curso)
| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F0-01 | Solución `Drydock.slnx` con los 6 proyectos en `src/` y `tests/`, y sus referencias | Angel | hecho | Las dependencias apuntan hacia Core |
| F0-02 | Ajustes comunes (`Directory.Build.props`, `Directory.Packages.props`, `global.json`) y versión de .NET de cada proyecto | director | hecho | Core/Data/Tests en `net11.0`; Windows/Elevator/App en `net11.0-windows10.0.19041.0` |
| F0-03 | App con la plantilla Avalonia MVVM y tests con xUnit | director | hecho | La app arranca y el test de ejemplo pasa |
| F0-04 | CI, Dependabot, README, `docs/PLAN.md`, `AGENTS.md`, `CLAUDE.md` y `.validar` | director | en revisión | CI en verde en GitHub |
| F0-05 | Primer commit de la estructura y push forzado (el primer commit se corrigió con el correo personal) | Angel | pendiente | `main` en GitHub con la estructura completa |
| F0-99 | Prueba manual: compila, pasan los tests y la app arranca en local; CI en verde | Angel | pendiente | Las cuatro cosas comprobadas |
| F0-EX | Examen de la fase 0 | Angel | pendiente | 80 % o más |

### F1 — MVP: inventario y desinstalación básica (estado: pendiente)
- Detectar las apps del registro (las tres claves `Uninstall`) y de MSIX, sin duplicados ni parches.
- Lista con búsqueda y filtros, y panel de detalles (versión, editor, ubicación, peso real, fecha de instalación, origen).
- Abrir una app y desinstalarla con su desinstalador oficial, con confirmación.
- Idiomas es/en/ca con cambio en caliente.
- Interfaz provisional hasta que esté el diseño de Angel.

### F2 — WinGet y actualizaciones (estado: pendiente)
- Cruzar las apps con WinGet por ID y buscar actualizaciones (al arrancar y cada cierto tiempo).
- Cola de actualizaciones persistente (SQLite), de una en una: reordenar, pausar, cancelar y reintentar.
- Notificaciones, notas de versión antes de actualizar, e ignorar o fijar versiones.

### F3 — Residuos (estado: pendiente)
- Helper elevado (`Drydock.Elevator`) con named pipes y lista cerrada de operaciones.
- Escáner de residuos con niveles de confianza y rutas protegidas.
- Cuarentena restaurable, modo simulación y desinstalación por lotes.

### F4 — Puntos seguros (estado: pendiente)
- Punto seguro antes de cada desinstalación o actualización (versión, claves de registro, carpetas de configuración e instalador si cabe).
- Deshacer desinstalaciones y actualizaciones desde el historial, indicando antes si se podrá deshacer del todo, en parte o no.
- Punto de restauración de Windows opcional antes de operaciones grandes; retención configurable.

### F5 — Último uso y extras (estado: pendiente)
- Último uso combinando UserAssist, BAM, Prefetch y el registro propio de Drydock (dato aproximado, con su fuente).
- Apps olvidadas, gestor de inicio, exportar/importar la lista (compatible con `winget import`) e historial de acciones.

### F6 — Distribución (estado: pendiente)
- Instalador y versión portable con Velopack, publicados como release de GitHub al crear una etiqueta `vX.Y.Z`.
- Autoactualización desde las releases.
- Más adelante: publicar en WinGet, firma de código y Native AOT.

Cada fase termina con su prueba manual (`F<N>-99`) y su examen (`F<N>-EX`). Las fases grandes (F2, F3 y F4) tienen además un examen a mitad. Los pasos de cada fase se detallan al empezarla.

## Registro
- 2026-12-19: idea y plan general (decisiones en la nota del proyecto en el baúl).
- 2026-12-20: plan creado. F0 en curso: estructura con .NET 11 + Avalonia 12, licencia GPL-3.0 y repo público.
