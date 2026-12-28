# CursorSeam

[日本語](../../README.md) · [English](../en/README.md) · [한국어](../ko/README.md) · [简体中文](../zh-Hans/README.md) · [繁體中文](../zh-Hant/README.md) · [Deutsch](../de/README.md) · [Français](../fr/README.md) · **Español** · [Português (Brasil)](../pt-BR/README.md)

CursorSeam corrige la posición del puntero del ratón al pasar de una pantalla a otra en Windows. Funciona con dos o más pantallas, incluso si tienen tamaños o resoluciones diferentes.

![Disposición de pantallas verticales y horizontales. Las líneas verdes indican por dónde puede cruzar el puntero.](layout.png)

## Instalación

Descarga y ejecuta `CursorSeam-…-Setup.exe` desde la [última versión](https://github.com/nekomimiyks/CursorSeam/releases/latest). Al finalizar, selecciona **Sí** para abrir la aplicación o **No** para salir sin abrirla. Las actualizaciones conservan tus ajustes.

## Cómo se usa

1. Pulsa **Identificar pantallas** para comprobar sus números. Arrastra los marcos hasta que coincidan con la disposición de tus pantallas en el escritorio.
2. Pulsa **Calibrar tamaño** y arrastra un borde o una esquina para ajustar el tamaño físico. Mantén pulsada Mayús al arrastrar para alinear los bordes contiguos.
3. Pulsa **Guardar ajustes** y mueve el puntero de una pantalla a otra para comprobar el resultado.

## Novedades de la versión 1.1.11

CursorSeam guarda la posición y el tamaño de los monitores para cada combinación y orientación. Si cambias de puerto, recupera la disposición cuando puede identificar los monitores por su número de serie. Puedes restaurar las 30 últimas copias de seguridad automáticas, creadas antes de cada cambio.

![Calibración del tamaño](calibration.png)

En **Acerca de la app**, abajo a la derecha, puedes consultar la versión en ejecución y abrir las aplicaciones públicas de GitHub y Microsoft Store. Si Microsoft Store no se puede iniciar, la lista se abre en el navegador predeterminado.

## Copia y restauración de ajustes

Elige **Guardar copia** para guardar un archivo `.cursorseam`. Para restaurar, elige **Restaurar copia**, selecciona el archivo y confirma. Se restauran la disposición, los tamaños físicos, la opción de bandeja y el idioma. Configura el inicio con Windows por separado.

![Confirmación de restauración de los ajustes](backup.png)

## Búsqueda automática de actualizaciones

Con **Buscar actualizaciones automáticamente** activado, la versión de GitHub busca nuevas versiones al iniciarse y una vez al día mientras siga abierta. Selecciona **Actualizar** para descargar y verificar el instalador y después iniciarlo. El instalador permite elegir si quieres crear un acceso directo en el escritorio.

## Licencia

[Licencia MIT](../../LICENSE)
