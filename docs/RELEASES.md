# Publicar una versión de Drydock

Las versiones se publican solas con el workflow `.github/workflows/release.yml` (Velopack).

1. Escribe las notas en `docs/notas-version/X.Y.Z.md` (opcional; si no hay, se ponen unas genéricas).
2. Si la versión tiene que instalarse sí o sí (por ejemplo, un arreglo de seguridad), añade a las notas esta línea,
   que en GitHub no se ve:

   ```
   <!-- drydock:obligatoria -->
   ```

3. Haz commit y push, y crea y sube la etiqueta:

   ```
   git tag v0.1.0
   git push origin v0.1.0
   ```

El workflow compila, pasa los tests, publica la app y el helper elevado autocontenidos para x64 y crea la release
con `Neko0770.Drydock-win-Setup.exe` (instalador), `Neko0770.Drydock-win-Portable.zip` (sin instalar) y los paquetes de actualización.

## Cómo se actualiza Drydock

- Busca versión nueva al arrancar y cada 12 horas (solo en la versión instalada o la portable).
- Con «Actualizar Drydock automáticamente» activado, la descarga sola y la instala al cerrar Drydock.
- Si está desactivado, avisa en el panel de la izquierda y el usuario elige «Actualizar y reiniciar».
- Las obligatorias se descargan siempre y se instalan al cerrar, aunque esté desactivado.
- Drydock nunca se reinicia solo, y «Reiniciar ahora» espera a que termine la cola de actualizaciones.

## Por qué el paquete se llama `Neko0770.Drydock`

Velopack instala la app en `%LocalAppData%\<id del paquete>` y, al desinstalar, borra esa carpeta entera.
Los datos de Drydock (cuarentena, puntos seguros, ajustes, base de datos) están en `%LocalAppData%\Drydock`:
si el paquete se llamara `Drydock`, desinstalar borraría también la cuarentena. El id no se puede cambiar
después de la primera release, porque las versiones instaladas buscan las actualizaciones por él.
