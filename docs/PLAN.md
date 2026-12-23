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
  - La interfaz la diseña Angel. Por ahora, a petición suya, Claude ha hecho una más limpia y con iconos (pasos UI-01 y UI-02).
  - Commits: Claude hace un commit por paso y Angel revisa cada diff. Angel permite a Claude hacer también el push; mientras Claude no tenga permiso de escritura en GitHub, lo hace Angel.

## Fuera de alcance
- macOS y Linux.
- Drivers y componentes de Windows (no se desinstalan desde Drydock).
- Datos en la nube o en cuentas online al deshacer una operación.
- Telemetría o cualquier envío de datos fuera del PC.
- Descubrir e instalar apps nuevas desde un catálogo (por ahora; se puede replantear).

## Fases

### F0 — Estructura del proyecto (estado: hecha)
| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F0-01 | Solución `Drydock.slnx` con los 6 proyectos en `src/` y `tests/`, y sus referencias | Angel | hecho | Las dependencias apuntan hacia Core |
| F0-02 | Ajustes comunes (`Directory.Build.props`, `Directory.Packages.props`, `global.json`) y versión de .NET de cada proyecto | director | hecho | Core/Data/Tests en `net11.0`; Windows/Elevator/App en `net11.0-windows10.0.19041.0` |
| F0-03 | App con la plantilla Avalonia MVVM y tests con xUnit | director | hecho | La app arranca y el test de ejemplo pasa |
| F0-04 | CI, Dependabot, README, `docs/PLAN.md`, `AGENTS.md`, `CLAUDE.md` y `.validar` | director | hecho | Archivos en el repo |
| F0-05 | Primer commit de la estructura y push forzado (el primer commit se corrigió con el correo personal) | Angel | hecho | `main` en GitHub con la estructura completa |
| F0-06 | `.gitattributes` para que los finales de línea sean iguales hagan el commit quien lo haga | director | hecho | `git ls-files --eol` muestra LF en el repo |
| F0-99 | Prueba manual: compila, pasan los tests y la app arranca en local; CI en verde | Angel | hecho | Local comprobado y CI en verde en GitHub |
| F0-EX | Examen de la fase 0 | Angel | hecho | Resultado en el baúl |

### F1 — MVP: inventario y desinstalación básica (estado: hecha)
En esta fase Drydock solo lanza el desinstalador oficial de cada app: no borra nada por su cuenta. La cuarentena llega en F3 y los puntos seguros en F4. La base de datos (SQLite) entra en F2; en F1 no hace falta.

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F1-01 | Modelos e interfaces de Core: `InstalledApp`, `AppSource`, `InstallScope`, `IAppSource`, `IAppLauncher`, `IAppUninstaller`, `IFolderSizeCalculator` | director | hecho | Compila; Core sigue sin referencias |
| F1-02 | Traductor de entradas del registro en Core: `RawUninstallEntry` → `InstalledApp`. Descarta parches y entradas sin nombre, marca los componentes del sistema y convierte fechas y tamaños | director | hecho | Tests con entradas inventadas (normales, raras y rotas) pasan |
| F1-03 | Inventario en Core: une las fuentes y quita duplicados (la misma app en HKLM, WOW6432Node y HKCU) | director | hecho | Tests pasan |
| F1-04 | Búsqueda, filtros y orden en Core: sin distinguir mayúsculas ni tildes; por origen y ámbito; componentes del sistema ocultos por defecto; por nombre, tamaño o fecha | director | hecho | Tests pasan |
| F1-05 | Lectura del registro en `Drydock.Windows` (`RegistryAppSource`, las 3 claves `Uninstall`) | director | hecho | Devuelve las apps del PC (prueba manual) |
| F1-06 | Lectura de las apps de la Microsoft Store/MSIX en `Drydock.Windows` (`MsixAppSource`, sin frameworks ni paquetes de recursos) | director | hecho | Aparecen las apps de la Store (prueba manual) |
| F1-07 | Tamaño real de la carpeta en segundo plano (`FolderSizeCalculator`: cancelable, ignora accesos denegados y enlaces) | director | hecho | Tests con una carpeta temporal pasan |
| F1-08 | Abrir y desinstalar en `Drydock.Windows` (`AppLauncher` y `AppUninstaller`: desinstalador oficial, `msiexec /x` y MSIX) | director | hecho | Abre y desinstala una app de prueba (prueba manual) |
| F1-09 | Idiomas en la App: recursos es/en/ca, cambio en caliente, idioma del sistema por defecto y se recuerda el elegido (archivo de ajustes local) | director | hecho | Cambiar de idioma actualiza la ventana sin reiniciar |
| F1-10 | Composición de la App con inyección de dependencias (`Microsoft.Extensions.DependencyInjection`, **dependencia nueva**) | director | hecho | La app arranca con los servicios reales |
| F1-11 | Interfaz provisional: lista, buscador, filtros, panel de detalles, botones Abrir y Desinstalar (con confirmación) y selector de idioma | director | hecho | Todo se puede usar con teclado y ratón |
| F1-99 | Compilar en Rider, pasar todos los tests y prueba manual de la fase | Angel | hecho | La lista se parece a la de Configuración → Aplicaciones; buscar, filtrar, ver detalles, abrir, desinstalar una app de prueba y cambiar de idioma funcionan |
| F1-EX | Examen de la fase 1 | Angel | hecho | Resultado en el baúl; lo fallado vuelve a salir en F2-EXa |

Cambios sobre el plan inicial:
- El proyecto `Drydock.Windows.Tests` se creó en F1-05 (no en F1-07), para probar la lectura del registro con una clave temporal.
- F1-09 añadió el proyecto `Drydock.Data.Tests` para el archivo de ajustes.
- Las reglas de qué es una app (registro y MSIX), qué comando lanzar para desinstalar, qué significa cada código de salida y qué ejecutable abrir están en Core con tests; `Drydock.Windows` solo lee datos y lanza procesos.
- Los pasos F1-10 y F1-11 (Avalonia, toolkit MVVM e inyección de dependencias) no se pudieron compilar en el entorno de Claude; Angel los compiló y los probó en Rider en F1-99, sin errores.

### F2 — WinGet y actualizaciones (estado: hecha)
En esta fase Drydock usa WinGet para saber qué apps tienen una versión nueva y las actualiza en una cola. Quien actualiza es el instalador de cada app, lanzado por WinGet: si pide admin, Windows enseña su UAC (el helper elevado llega en F3). La base de datos SQLite entra aquí, para la cola y las versiones ignoradas.

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F2-01 | Modelos e interfaces de Core para actualizaciones: `PackageUpdate` (paquete de WinGet, versión instalada y nueva, notas de versión), `IUpdateSource`, `IPackageUpdater` y los estados de la cola | director | hecho | Compila; Core sigue sin referencias |
| F2-02 | Cruce en Core: unir cada `InstalledApp` con su paquete de WinGet (código de producto MSI, clave del registro o familia MSIX; si no, nombre y editor) | director | hecho | Tests con cruces seguros, dudosos y sin cruce pasan |
| F2-03 | Lectura de WinGet en `Drydock.Windows` con la API COM (`Microsoft.WindowsPackageManager.ComInterop`, **dependencia nueva**): paquetes instalados y si tienen actualización, como datos crudos para Core | director | hecho (sin compilar) | Salen las mismas actualizaciones que en `winget upgrade` (prueba manual) |
| F2-04 | Sin WinGet o si la API COM falla: aviso claro con enlace a App Installer y, si F2-03 demuestra que hace falta, respaldo con el CLI de `winget` | director | hecho | El resto de Drydock sigue funcionando sin WinGet |
| F2-05 | Base de datos en `Drydock.Data` con EF Core + SQLite (**dependencias nuevas**) en `%LocalAppData%\Drydock\drydock.db`, con migraciones | director | hecho (sin compilar) | Tests con SQLite en memoria pasan |
| F2-06 | Cola de actualizaciones en Core: de una en una; reordenar, pausar, cancelar y reintentar. Se guarda en la base de datos y, al arrancar, lo que se cortó vuelve a pendiente | director | hecho | Tests con un actualizador falso pasan |
| F2-07 | Actualizar en `Drydock.Windows` con la API COM: progreso de descarga e instalación, cancelar y resultados (reinicio necesario, UAC cancelado, error del instalador) | director | hecho (sin compilar) | Actualiza una app de prueba (prueba manual) |
| F2-EXa | Examen a mitad de fase (repasa también lo fallado en F1-EX) | Angel | hecho | Resultado en el baúl (5/10) |
| F2-08 | Versiones ignoradas: saltar esta versión y no actualizar nunca, con su lista para deshacerlo. Se guardan en la base de datos de Drydock (no se usa `winget pin`) | director | hecho (sin compilar) | Tests pasan |
| F2-09 | Buscar actualizaciones al arrancar y cada cierto tiempo (ajuste, 6 h por defecto) sin bloquear la interfaz | director | hecho | Tests con un reloj falso (`TimeProvider`) pasan |
| F2-10 | Notas de versión antes de actualizar (las del manifiesto de WinGet o su enlace), en la confirmación | director | hecho (sin compilar) | Se ven antes de confirmar (prueba manual) |
| F2-11 | Avisos de actualizaciones nuevas y de cola terminada (según la decisión 1) | director | hecho (sin compilar) | Prueba manual |
| F2-12 | Interfaz provisional: filtro «Con actualización», versión nueva en la lista y en los detalles, Actualizar y Actualizar todo, panel de la cola | director | hecho (sin compilar) | Todo se puede usar con teclado y ratón |
| F2-13 | Generar la migración inicial: `dotnet ef migrations add Inicial --project src/Drydock.Data --startup-project src/Drydock.Data --output-dir Database/Migrations` | Angel | hecho | Drydock arranca y crea `drydock.db` |
| F2-99 | Prueba manual de la fase | Angel | hecho | Las actualizaciones coinciden con `winget upgrade`; la cola actualiza, se puede reordenar, pausar, cancelar y reintentar, y sigue ahí después de cerrar Drydock |
| F2-EX | Examen final de la fase 2 | Angel | hecho | Resultado en el baúl |

Decisiones de Angel (2026-12-20):
1. Avisos: el usuario elige si Drydock sigue en la bandeja del sistema al cerrar la ventana (busca de fondo y avisa con notificaciones de Windows). Por defecto no: solo busca mientras está abierto.
2. Admin hasta F3: vale que cada actualización que pida admin enseñe su propio UAC, también en «Actualizar todo».
3. Apps con versión desconocida: se enseñan, como «puede que haya actualización».

Cambios sobre la propuesta:
- F2-04: el respaldo con el CLI de `winget` no se ha hecho; la API COM cubre lo mismo. Se decide tras probar F2-03 en Windows.
- F2-08: «fijar en una versión» se queda en «no actualizar nunca», que hace lo mismo (Angel preguntó justo por ese caso). Su interfaz va en el commit de F2-12.
- F2-05: la migración inicial la genera Angel (F2-13); si falta, Drydock avisa al arrancar con el comando exacto.
- Si al abrir Drydock quedan actualizaciones pendientes de la vez anterior, la cola empieza en pausa: no se instala nada sin que el usuario lo vea.
- Los enlaces de las notas de versión solo se abren si son páginas web o la Microsoft Store (`LinkPolicy`).

### F3 — Residuos (estado: hecha)
Drydock empieza a quitar cosas por su cuenta, así que todo pasa por la cuarentena (se puede restaurar) y por `ProtectedPaths` (lo que nunca se toca). Método nuevo de aprendizaje (decisión de Angel): antes de cada paso, Claude explica la idea con código de Drydock y, al terminarlo, hace dos preguntas sobre ella.

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F3-01 | Modelos de residuos (`Leftover`, confianza y motivo), `KnownFolders` y `ProtectedPaths` en Core | director | hecho | Tests de rutas y claves protegidas pasan |
| F3-02 | Escáner en Core: a partir de la app desinstalada y de lo que hay en disco y registro, propone residuos con su confianza | director | hecho | Tests con casos seguros, dudosos y peligrosos |
| F3-03 | Lectura de candidatos en `Drydock.Windows` (solo lectura): carpetas en Program Files, AppData y ProgramData, y claves de SOFTWARE | director | hecho | Prueba manual |
| F3-04 | Cuarentena en Core: manifiesto de lo movido, restaurar y retención (1, 3, 7, 15, 30 o 90 días, o nunca; 7 por defecto) | director | hecho | Tests |
| F3-05 | Cuarentena en disco: mover carpetas y archivos, exportar y borrar claves, y restaurarlas | director | hecho | Tests con carpetas y una clave temporales |
| F3-06 | Helper elevado `Drydock.Elevator`: named pipes y una lista cerrada de operaciones, que vuelve a comprobar `ProtectedPaths` | director | hecho | Tests de que rechaza lo que no está en la lista |
| F3-07 | La App usa el helper: un solo UAC por lote para lo que necesita admin | director | hecho | Prueba manual |
| F3-08 | Modo simulación: enseña qué se haría sin tocar nada | director | hecho | Tests |
| F3-09 | Desinstalación por lotes: elegir varias apps, desinstalarlas en cola y buscar residuos al final | director | hecho | Prueba manual |
| F3-10 | Interfaz: ventana de residuos con casillas por confianza y vista de la cuarentena | director | hecho | Todo se puede usar con teclado y ratón |
| F3-99 | Prueba manual de la fase | Angel | hecho | Desinstalar una app de prueba deja limpio el PC y todo se puede restaurar |
| F3-EX | Examen final de la fase 3 (repaso de las preguntas de cada paso) | Angel | hecho | Resultado en el baúl (7/12); lo fallado vuelve a salir en el examen a mitad de la F4 |

Decisiones de Angel (2026-12-20):
1. Residuos: los de confianza alta se marcan solos; los de media se ven sin marcar; los de baja, detrás de «Ver más».
2. Cuarentena: se guarda 7 días por defecto y luego se borra para siempre. En Ajustes se puede elegir 1, 3, 7, 15, 30 o 90 días, o nunca.

Cambios sobre la propuesta:
- La lista de la cuarentena se guarda en un JSON (`quarantine.json`) y no en la base de datos, para no necesitar otra migración.
- La carpeta de la cuarentena de la máquina (`%ProgramData%\Drydock\Quarantine`) solo la pueden tocar los administradores y no admite enlaces: si no, un programa sin permisos podría colar algo que luego el helper «restaurara» en Program Files.
- Al arrancar solo se borra lo caducado que no necesita administrador (para no pedir un UAC al abrir Drydock); lo de la máquina se borra con «Borrar ya».
- Si una app sigue apareciendo como instalada después de desinstalarla, no se buscan sus residuos.

### F4 — Puntos seguros (estado: hecha)
Antes de desinstalar o actualizar, Drydock copia lo necesario para volver atrás (configuración, claves del registro, versión e instalador). Nada se mueve: el punto seguro es una copia. Mismo método de aprendizaje que en la F3.

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F4-01 | Modelos en Core: `SafePoint`, sus elementos y qué se podrá deshacer (del todo, en parte o nada, con los motivos) | director | hecho | Tests |
| F4-02 | Reglas en Core: qué guardar de cada app (configuración en AppData, sus claves, versión, instalador) y cuánto ocupa | director | hecho | Tests |
| F4-03 | Guardar el punto seguro en disco (copiando, sin mover nada), reutilizando la exportación de claves de la cuarentena | director | hecho | Tests con carpetas y una clave temporales |
| F4-04 | Guardar el instalador de la versión actual con WinGet si la app viene de WinGet | director | hecho | Prueba manual |
| F4-05 | Punto seguro antes de cada desinstalación y actualización (también en lotes y en la cola) | director | hecho | Tests con fakes |
| F4-EXa | Examen a mitad de fase (repasa lo fallado en F3-EX) | Angel | hecho | Junto con F4-EX |
| F4-06 | Deshacer: restaurar la configuración y reinstalar la versión guardada | director | hecho | Prueba manual |
| F4-07 | Historial de acciones: desde ahí se deshace, avisando antes de si se podrá del todo, en parte o no | director | hecho | Tests |
| F4-08 | Punto de restauración de Windows antes de los lotes (ajuste, activado por defecto) | director | hecho | Prueba manual |
| F4-09 | Retención de los puntos seguros (la misma que la cuarentena) y espacio ocupado en Ajustes | director | hecho | Tests |
| F4-10 | Interfaz: historial y «Deshacer» | director | hecho | Todo se puede usar con teclado y ratón |
| F4-99 | Prueba manual de la fase | Angel | hecho | Desinstalar y actualizar una app de prueba y deshacerlo |
| F4-EX | Examen final de la fase 4 | Angel | hecho | Resultado en el baúl (7/12); lo fallado vuelve a salir en la F5 |

Decisiones de Angel (2026-12-20):
1. El instalador se guarda siempre, pero solo durante el tiempo de retención; luego se borra con el resto del punto seguro.
2. Los puntos seguros se guardan el mismo tiempo que la cuarentena (el mismo ajuste: 7 días por defecto).
3. El punto de restauración de Windows se crea antes de los lotes (desinstalación por lotes y «Actualizar todo»); se puede desactivar en Ajustes. Drydock no cambia los límites de Windows: los puntos de restauración los borra el propio Windows cuando se llena el espacio que les reserva, y solo deja crear uno cada 24 horas.

Cambios sobre la propuesta (Claude, 2026-12-21):
- Solo se copia la configuración del usuario (AppData y `HKCU`). La de toda la máquina (ProgramData, `HKLM`) se cuenta y deja el punto seguro en «en parte»: devolverla necesitaría el helper elevado y guardar la copia en una carpeta solo de administradores; además, la vuelve a crear el instalador.
- El instalador se guarda de las apps que WinGet conoce (tengan actualización o no; F4-13). Al deshacer una desinstalación, si esa versión ya no está, se instala la última, también en las de la Store. Si no se puede reinstalar, Drydock no lo da por deshecho.
- Al deshacer una desinstalación, primero se saca de la cuarentena lo que se quitó al desinstalar (F4-15). Se reinstala con el mismo tipo de instalador con el que estaba (F4-14: 7-Zip tiene .exe y .msi y con el otro salía otra app).
- Si el punto seguro falla, la acción sigue igual y el historial dice «sin punto seguro».
- Deshacer: primero WinGet con esa versión (`--force`); si ya no está, se abre el instalador guardado con su interfaz normal.
- El historial se guarda en `history.json` (con los puntos seguros dentro), como la cuarentena, y está en Ajustes.
- El punto de restauración lo crea el helper elevado con `Checkpoint-Computer` (un UAC más antes del lote), solo para lotes de 2 apps o más: Windows tarda alrededor de un minuto y una sola app ya tiene su punto seguro (Angel, 2026-12-21: con una app tardaba 1 min y medio en desinstalar).

### F5 — Último uso y extras (estado: hecha)
Drydock sabe cuándo se usó cada app por última vez (aproximado, con su fuente), enseña las olvidadas, gestiona los programas que arrancan con Windows, exporta e importa la lista de apps y mantiene los accesos directos del escritorio al actualizar.

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F5-01 | Último uso en Core: señales (UserAssist, BAM, Prefetch, Drydock), cruce con cada app y la más reciente gana | director | hecho | Tests |
| F5-02 | Leer UserAssist y BAM sin administrador, y apuntar cuándo abre Drydock cada app | director | hecho | Prueba manual |
| F5-03 | Último uso preciso: Prefetch con el helper elevado, un UAC por sesión (ajuste, desactivado por defecto) | director | hecho | Prueba manual |
| F5-04 | Apps olvidadas (sin uso en 90 días, por tamaño) y ordenar por último uso | director | hecho | Tests |
| F5-05 | Gestor de inicio: leer lo que arranca con Windows (Run de usuario y de máquina, carpetas de Inicio) y si está activado | director | hecho | Tests |
| F5-06 | Gestor de inicio: activar y desactivar como el Administrador de tareas (lo de la máquina, con el helper) | director | hecho | Prueba manual |
| F5-07 | Exportar e importar la lista de apps en el formato de `winget export` | director | hecho | Tests |
| F5-08 | Acceso directo del escritorio: si al actualizar desaparece, volver a crearlo apuntando a la versión nueva | director | hecho | Prueba manual |
| F5-09 | Interfaz: último uso en los detalles, filtro «Olvidadas», inicio de Windows, exportar e importar | director | hecho | Todo se puede usar con teclado y ratón |
| F5-99 | Prueba manual de la fase | Angel | hecho | El último uso tiene sentido, se puede desactivar un programa de inicio y volver a activarlo, y la lista exportada se importa con `winget import` |
| F5-EX | Examen de la fase 5 (repasa lo fallado en F4-EX) | Angel | hecho | Resultado en el baúl (8/12); lo fallado vuelve a salir en el examen de la F6 |

Decisiones de Angel (2026-12-22):
1. Último uso preciso: el usuario elige en Ajustes. Sin administrador (UserAssist, BAM si se puede, lo que apunta Drydock) o preciso con Prefetch, que pide un solo UAC por sesión.
2. Gestor de inicio: solo activar y desactivar (como el Administrador de tareas), nunca borrar.
3. Claude hace toda la fase seguida; el examen, al final.

Cambios sobre la propuesta (Claude):
- El historial de acciones ya se hizo en la F4.
- El acceso directo vuelve a crearse, pero Windows decide su posición en el escritorio (moverlo de forma fiable no es posible sin tocar cómo guarda el Explorador las posiciones).

### UI-03 — Rediseño al estilo de los launchers (estado: hecho)
Petición de Angel (2026-12-22), con capturas del launcher nuevo de Epic Games como referencia.

| Paso | Título | Estado |
|------|--------|--------|
| UI-03a | Pantalla de inicio: el pato camina dentro de una franja con margen (aparece y desaparece con un degradado) y los fotogramas se redibujaron más limpios y a más resolución | hecho |
| UI-03b | Tema claro con los colores del pato y oscuro; por defecto el de Windows y se puede fijar en Ajustes | hecho |
| UI-03c | Biblioteca en tarjetas (predeterminada) o en lista; al pasar el ratón, marcar, «…» y «Abrir»; pestañas Todas, Actualizaciones y Olvidadas; «Filtrar y ordenar» en un desplegable | hecho |
| UI-03d | Página de detalles al hacer clic en una app (cabecera con su color e icono, acciones y datos) | hecho |
| UI-03e | Panel de acciones a la izquierda, plegable, con la velocidad de descarga (gráfica) y el espacio de los discos | hecho |
| UI-03f | Barra de abajo: «Recientes» (historial) y «Descargas» (cola con su línea de progreso) | hecho |
| UI-03g | Nuevas acciones: «Carpeta» (abrir en el Explorador) y «Web» (página de descarga: la de la Store, la que declara la app o una búsqueda) | hecho |
| UI-99 | Compilar en Rider y probarlo en los dos temas | hecho |

### F6 — Distribución (estado: hecha)
Drydock se instala, se usa sin instalar y se actualiza solo desde las releases de GitHub. Cómo publicar: `docs/RELEASES.md`.

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F6-01 | Reglas en Core: qué hacer con una versión nueva (automática, obligatoria o preguntar) y la marca de obligatoria en las notas | director | hecho | Tests |
| F6-02 | Velopack (**dependencia nueva**) en `Drydock.Windows` (`VelopackSelfUpdater`, releases de GitHub) y `VelopackApp` al empezar `Main` | director | hecho (sin compilar) | Compila |
| F6-03 | Interfaz: versión y «Actualizar Drydock automáticamente» en Ajustes; aviso en el panel con «Actualizar y reiniciar» o «Reiniciar ahora» (no con la cola en marcha); instalar al cerrar | director | hecho (sin compilar) | Prueba manual |
| F6-04 | Workflow `release.yml`: al subir una etiqueta `vX.Y.Z`, tests, publicar app y helper autocontenidos (x64) y crear la release con instalador, portable y paquetes de actualización | director | hecho (sin probar) | La release aparece en GitHub con sus archivos |
| F6-06 | Antes de la 0.1.0 (petición de Angel): versión visible (panel y Ajustes), tutorial con resalte y desenfoque (la primera vez y desde Ajustes), «Novedades» con las notas de cada versión (salen solas tras actualizar), comentarios (formularios de issues de GitHub), «Acerca de», un solo Drydock a la vez y `crash.log` | director | hecho (sin compilar) | Prueba manual |
| F6-07 | Legal y documentación: README nuevo, `PRIVACY.md`, `SECURITY.md`, `THIRD-PARTY-NOTICES.md`, avisos «sin garantías» y «sin relación con Microsoft» | director | hecho | Revisado por Angel |
| F6-08 | Activar en GitHub el aviso privado de vulnerabilidades, el grafo de dependencias y las alertas de Dependabot; confirmar de dónde sale el pato (ChatGPT) | Claude y Angel | hecho | Hecho |
| F6-05 | Primera release: `git tag v0.1.0` y `git push origin v0.1.0` | Angel | hecho | Release 0.1.0 en GitHub |
| F6-99 | Prueba manual: instalar con el Setup, abrir la portable, publicar una 0.1.1 de prueba y ver que se actualiza (automático y preguntando) | Angel | hecho | Las dos versiones se actualizan y la cuarentena sigue ahí |
| F6-EX | Examen de la fase 6 (repasa lo fallado en F5-EX) | Angel | hecho | Resultado en el baúl (10/12, aprobado) |

Decisiones de Angel (2026-12-22):
1. Instalador y versión portable.
2. «Actualizar automáticamente» lo marca el usuario: marcado, se actualiza solo; si no, avisa y elige. Las obligatorias se instalan siempre.
3. Solo x64 de momento.

Cambios sobre la propuesta (Claude):
- Las versiones nuevas se instalan al cerrar Drydock, nunca reiniciándolo solo (podría cortar una desinstalación o la cola).
- El id del paquete es `Neko0770.Drydock` y no `Drydock`: Velopack borra su carpeta al desinstalar y en `%LocalAppData%\Drydock` están la cuarentena y los puntos seguros.
- Conocido: instalado por usuario, el helper elevado está en una carpeta que el usuario puede modificar (`%LocalAppData%`). Un programa malicioso que ya corriera como el usuario podría cambiarlo; el UAC enseña qué se ejecuta. Se puede mejorar más adelante (firma de código o comprobar el hash del helper antes de lanzarlo).
- Más adelante: publicar en WinGet, firma de código y Native AOT.

Cada fase termina con su prueba manual (`F<N>-99`) y su examen (`F<N>-EX`). Las fases grandes (F2, F3 y F4) tienen además un examen a mitad. Los pasos de cada fase se detallan al empezarla.

## Registro
- 2026-12-19: idea y plan general (decisiones en la nota del proyecto en el baúl).
- 2026-12-20: plan creado. F0 en curso: estructura con .NET 11 + Avalonia 12, licencia GPL-3.0 y repo público.
- 2026-12-20: F0 hecha (falta ver el CI en verde) y examen F0. Desde F1, Claude hace los pasos y los commits y Angel revisa. Propuesta de pasos de F1.
- 2026-12-20: F1 implementada por Claude (un commit por paso; 160 casos de test en Core, Data y Windows, de los que 157 se comprobaron en el entorno de Claude y los 3 del registro solo se pueden ejecutar en Windows). Falta compilar la App en Windows y la prueba manual F1-99.
- 2026-12-20: F1-99 superada: compila, pasan los tests y todo funciona (la interfaz provisional se cambiará por el diseño de Angel). CI de F0 en verde. Dependabot abrió dos PR con el CI en verde: actions (checkout v7, setup-dotnet v6) y NuGet (coverlet 10, Microsoft.NET.Test.Sdk 18, xunit.runner.visualstudio 4, que sigue ejecutando los tests de xUnit v2); se aceptan después de subir la F1. Angel permite a Claude hacer también el push.
- 2026-12-20: PR de Dependabot aceptados (CI en verde en `main`) y examen F1. Propuesta de pasos de F2 y tres decisiones pendientes. Los pasos se documentan en este plan; `tasks/` es solo para pasos delegados.
- 2026-12-20: F2 implementada por Claude (un commit por paso; 210 casos de test en Core, de los que pasan todos en el entorno de Claude). WinGet (API COM), EF Core y la App no se pudieron compilar aquí: falta NuGet.
- 2026-12-20: F3 implementada por Claude (un commit por paso, 294 casos de test). Todo compila en el CI de GitHub, incluidos el helper elevado y la interfaz. Falta la prueba manual F3-99.
- 2026-12-20: Angel comprueba F2-99 y F3-99: todo bien. A petición suya, interfaz nueva: iconos de las apps (UI-01) y diseño más limpio con tarjetas, ajustes en su vista y acciones solo cuando hacen falta (UI-02).
- 2026-12-20: WG-01. Drydock fallaba al conectar con WinGet («Interface not registered»; no era por ser admin ni por la versión 1.30.320), mientras que Microsoft.WinGet.Client en PowerShell sí encuentra unas 36 actualizaciones. Ese módulo solo usa la librería en proceso como SYSTEM: con un usuario normal usa el servidor COM, crea los objetos con `Activator.CreateInstance` + `MarshalInterface<T>.FromAbi` y llama a `Connect()` y `FindPackages()` síncronos. Drydock hace ahora lo mismo; falta probarlo en Windows.
- 2026-12-20: WG-02 a WG-05. El error real era 0x80073D54 («el proceso no tiene identidad de paquete»): Windows lee el .winmd de WinGet para pasar sus interfaces entre procesos y, sin paquete MSIX, no lo encontraba. Descartado: hilo (falla igual en STA y MTA), IID, permisos del servidor y la identidad como requisito para activar. El módulo de PowerShell lo resuelve con winrtact.dll; Drydock, copiando `Microsoft.Management.Deployment.winmd` y la librería oficial `Microsoft.Management.Deployment.dll` (x64) junto al .exe. Probado: 36 actualizaciones, como el módulo.
- 2026-12-21: F4 implementada por Claude (un commit por paso, con tests en Core, Data y Windows), sin compilar. Falta compilar en Rider, la prueba manual F4-99 y los exámenes.
- 2026-12-21: Angel compila y prueba la F4 (F4-99): todo bien tras los arreglos F4-11 a F4-15 (desinstalar sin esperar al instalador, punto de restauración solo en lotes, reinstalar con el mismo instalador y sacar de la cuarentena al deshacer).
- 2026-12-22: examen de la F4 (7/12). F5 implementada por Claude entera, sin compilar: último uso (UserAssist, BAM, Prefetch preciso con un UAC por sesión, lo que abre Drydock), olvidadas, gestor de inicio (solo activar y desactivar), exportar e importar la lista y acceso directo del escritorio tras actualizar.
- 2026-12-22: Angel prueba la F5 (F5-99): todo bien. Rediseño UI-03 al estilo de los launchers (tarjetas, detalles, panel de acciones plegable, temas claro y oscuro, Recientes y Descargas abajo), sin compilar.
- 2026-12-22: Angel compila y prueba el rediseño UI-03: todo bien. Examen de la F5 (8/12).
- 2026-12-22: F6 implementada por Claude, sin compilar: actualizaciones de Drydock con Velopack (automáticas si se marca, obligatorias siempre, instalación al cerrar) y workflow de release con instalador y portable para x64.
- 2026-12-22: F6-06 y F6-07: versión visible, tutorial, Novedades, comentarios, instancia única, crash.log y documentos legales (PRIVACY, SECURITY, THIRD-PARTY-NOTICES). Sin compilar.
- 2026-12-22: primera release, Drydock 0.1.0, publicada en GitHub con el workflow: todo bien.
- 2026-12-23: 0.1.1 publicada y Drydock se actualiza solo desde la 0.1.0 (F6-99). La búsqueda de actualizaciones fallaba con 0x800703FA: era el servidor de WinGet en mal estado (se arregla reiniciando el PC), no Drydock. La 0.1.2 enseña el motivo completo y explica cómo arreglarlo. Aviso de antivirus en el README.
- 2026-12-23: 0.1.3 (actualizar marcadas, precaución con saltos grandes, abrir desde el menú Inicio, retoques). El CI falló en un test de PostgreSQL (16.4 → 16.6 se tomaba por cambio de rama): arreglado. Examen de la F6: 10/12, aprobado. Fin del plan inicial.
