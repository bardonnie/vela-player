# Vela Player

[English](../README.md) · [简体中文](README.zh.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · **Español** · [Français](README.fr.md) · [Deutsch](README.de.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md)

Reproductor multimedia para Windows inspirado en [IINA](https://github.com/iina/iina): libmpv se encarga de la reproducción y la interfaz está escrita en C# / Avalonia. No utiliza código fuente de IINA.

## Instalación

Ejecuta `VelaSetup-<versión>.exe`. Requiere Windows 10 (2004) de 64 bits o posterior. No hace falta instalar .NET ni tener permisos de administrador.

- Se instala por defecto en `%LOCALAPPDATA%\Programs\Vela`. Los ajustes y el historial están en `%APPDATA%\Vela`; se conservan al actualizar y, al desinstalar, puedes elegir si eliminarlos.
- **Reproductor predeterminado**: el instalador registra todos los formatos de audio y vídeo. Deja marcada la opción «Usar Vela como reproductor predeterminado (abre Configuración)» en la última página para abrir la página Aplicaciones predeterminadas de Windows y elige allí «Establecer como predeterminado» o selecciona Vela para cada formato. Windows no permite que un programa lo haga por ti. Después puedes volver desde Ajustes → General → Reproductor predeterminado.
- **Miniaturas de vídeo**: tras la instalación, el Explorador muestra un fotograma de cada vídeo en lugar de un icono, en la vista de iconos medianos o mayores. Vela decodifica los fotogramas, así que también funcionan rmvb, flv y otros. Si no ves cambios, comprueba que «Mostrar siempre iconos, nunca vistas en miniatura» esté desmarcado en Opciones de carpeta → Ver.
- **Actualizaciones**: Vela consulta GitHub una vez al día y tú decides si actualizar. El instalador descargado se verifica con SHA-256 y no se ejecuta si no coincide. Puedes desactivarlo en Ajustes → General → Actualizaciones o comprobarlo a mano con «Buscar actualizaciones…» en el menú.
- Instalación silenciosa: `VelaSetup-<versión>.exe /S`. Desinstalación silenciosa: `Uninstall.exe /S`.
- Para reproducir sitios de vídeo, coloca el `yt-dlp.exe` de [yt-dlp](https://github.com/yt-dlp/yt-dlp) en la carpeta del programa o en PATH.
- Se necesita un controlador gráfico instalado: libmpv depende de su `vulkan-1.dll`. Si falta, Vela avisa al iniciarse.
- El programa no tiene firma de código, por lo que SmartScreen puede mostrar una advertencia la primera vez.

## Funciones

| Categoría | Detalles |
|---|---|
| Abrir | Archivos, carpetas, URL, arrastrar y soltar, línea de comandos, ventana única, reproductor predeterminado |
| Reproducción | Continuar donde lo dejaste, historial, capítulos, bucle A-B, repetir archivo/lista, aleatorio, fotograma a fotograma, velocidad de 0,25 a 4×, ir a un tiempo |
| Interfaz | Controles flotantes móviles o inferiores, ocultación automática, miniaturas en la barra de progreso, imagen en imagen, modo música, siempre visible, pantalla completa |
| Idiomas | 简体中文, 繁體中文, English, 日本語, 한국어, Español, Français, Deutsch, Português (Brasil), Русский; por defecto, el del sistema |
| Vídeo | Decodificación por hardware, relación de aspecto, recorte, rotación, volteo, desentrelazado, brillo/contraste/saturación/gamma/tono, capturas de pantalla |
| Audio | Varias pistas, pistas externas, dispositivo de salida, retardo, ecualizador de 10 bandas con preajustes |
| Subtítulos | Integrados/externos, dos a la vez, retardo, posición, estilo, codificación, búsqueda en línea (OpenSubtitles, assrt; con tu propia clave API) |
| Avanzado | Atajos personalizados, filtros de audio/vídeo, información del medio, registro, mpv.conf y scripts Lua/JS, controles multimedia del sistema (SMTC) |

No incluye, en comparación con IINA: el sistema de complementos JavaScript, las extensiones de navegador, Touch Bar / Force Touch, el recorte seleccionando con el ratón ni la salida HDR directa.

## Atajos habituales

`Espacio` reproducir/pausar · `←/→` 5 segundos · `↑/↓` volumen · `F`/doble clic pantalla completa · `[`/`]` velocidad · `,`/`.` fotograma a fotograma · `Ctrl+L` bucle A-B · `Ctrl+S` captura · `Ctrl+P` lista de reproducción · `Ctrl+E` ajustes de vídeo · `Ctrl+Shift+P` imagen en imagen · `Ctrl+M` modo música · `Ctrl+,` ajustes

Todos se pueden cambiar en Ajustes → Atajos de teclado. Un comando puede ser una acción del reproductor que empiece por `@` o cualquier comando de mpv.

## Línea de comandos

```
Vela.exe [archivo o URL…] [--append] [--new-window] [--cmd=comando]
```

`--cmd` se envía a la ventana ya abierta, por ejemplo `Vela.exe "--cmd=cycle pause"`.

## Compilación y desarrollo

Consulta las [instrucciones en inglés](../README.md#building).

## Licencia

Vela se publica bajo [GPL-3.0](../LICENSE). El archivo `libmpv-2.dll` incluido procede de [shinchiro/mpv-winbuild-cmake](https://github.com/shinchiro/mpv-winbuild-cmake) y es una compilación GPL; su redistribución también debe cumplir la GPL, incluida la entrega del código fuente. Los iconos son de Material Icons (Apache-2.0).
