# AGENTS.md — Drydock

App de escritorio para Windows 10/11 (C# + Avalonia) que detecta las apps instaladas y permite abrirlas, actualizarlas y desinstalarlas sin residuos. Se publica como release en GitHub.

## Stack
- C# con .NET 11 (`net11.0` o `net11.0-windows10.0.19041.0`), Avalonia 12 con MVVM (CommunityToolkit.Mvvm), EF Core + SQLite, API COM de WinGet.
- Tests: xUnit (`[Fact]`, `[Theory]`; `using Xunit` ya es global en el proyecto de tests).
- Entorno Windows. Comandos: `dotnet build`, `dotnet test`, `dotnet run --project src/Drydock.App`.
- Las versiones de los paquetes van solo en `Directory.Packages.props`; en los `.csproj`, `PackageReference` sin `Version`.
- Los ajustes comunes (Nullable, ImplicitUsings, avisos como errores) están en `Directory.Build.props`: no los repitas en los `.csproj`.

## Estructura
- `src/Drydock.Core/` — modelos, interfaces y lógica pura. No usa APIs de Windows ni referencia a otros proyectos (`net11.0`).
- `src/Drydock.Windows/` — implementa las interfaces de Core con APIs de Windows (registro, MSIX, WinGet, UserAssist, disco). Solo referencia a Core.
- `src/Drydock.Data/` — persistencia con EF Core + SQLite (caché, cola, historial, cuarentena). Solo referencia a Core.
- `src/Drydock.Elevator/` — helper que se ejecuta con permisos de admin. Solo acepta una lista cerrada de operaciones, nunca comandos arbitrarios.
- `src/Drydock.App/` — interfaz Avalonia: vistas (`.axaml`) y ViewModels. La lógica no va aquí: va en Core.
- `tests/Drydock.Core.Tests/` — tests de Core con datos inventados (nunca rutas reales).
- Las dependencias apuntan siempre hacia Core. Nadie referencia a `Drydock.App`.

## Estilo
- Las vistas las diseña Angel: no cambies el diseño de una vista si la tarea no lo pide.
- Los textos visibles van en los recursos de idioma (es, en, ca), nunca escritos directamente en el código ni en el XAML.

## Reglas
1. Haz **solo** lo que pide la tarea y toca **solo** los archivos de "Archivos a modificar".
   Si necesitas tocar otro, para y devuelve `ESTADO: bloqueado` explicando por qué.
2. **No instales ni quites paquetes NuGet** salvo que la tarea lo diga. Si lo dice, la versión va en `Directory.Packages.props`.
3. Código y nombres en inglés; comentarios en español.
4. Los avisos son errores: arréglalos, no los ocultes. Nada de `#pragma warning disable`, `!` para callar un nulo sin motivo, `Console.WriteLine` de depuración, tests desactivados (`Skip`) ni código muerto.
5. Las acciones peligrosas (desinstalar, borrar residuos, tocar HKLM) pasan siempre por el flujo de confirmación y por la cuarentena o un punto seguro. Nunca borres directamente.
6. Identifica los paquetes por su ID de WinGet, nunca por el nombre.
7. Antes de terminar, ejecuta `dotnet build` y `dotnet test` una sola vez; si fallan, corrige y repite.
8. No hagas commits: los hace el director después de validar, y Angel revisa cada uno.
9. No hagas peticiones a internet.
10. Nada sensible en el repo: rutas locales, nombres de máquina o de usuario del sistema, credenciales, documentos personales ni logs. Sí se permite la autoría (nombre del autor y créditos).

## Respuesta final
Termina SIEMPRE con este bloque exacto:

```
ESTADO: hecho | bloqueado
ARCHIVOS: <lista de archivos creados/modificados>
TESTS: <resultado de dotnet build y dotnet test>
NOTAS: <dudas, decisiones tomadas o motivo del bloqueo; "ninguna" si no hay>
```
