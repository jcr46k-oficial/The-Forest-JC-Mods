# JC Mods para The Forest

Mods para **The Forest en Windows x64**. La versión 2.2 conserva la interfaz original, sin añadir mapas, ventanas ni contadores de capacidad.

[Descargar el paquete 2.2](https://github.com/jcr46k-oficial/The-Forest-JC-Mods/releases/download/v2.2/The-Forest-JC-Mods-2.2-x64.zip) · [Guía de ajustes y restauración](JCMods/LEEME.txt)

## Módulos

| Módulo | Qué cambia |
| --- | --- |
| [JCBP · Better Performance](JCBP-Better%20Performance/LEEME.txt) | Reduce cálculos repetidos en vegetación, iluminación, animación e IA. Mantiene la calidad gráfica elegida en el juego. |
| [JCMIC · More Item Cap](JCMIC-More%20item%20Cap/LEEME.txt) | Amplía 48 límites del inventario. Con 5× puedes llevar 50 palos sin bolsa y 25 unidades de dinamita. |
| [JCQOL · Quality of Life](JCQOL-Quality%20of%20Life/LEEME.txt) | Reduce de 200 a 80 ms la espera para ver las fichas del inventario. |
| [JCBS · Borderless Fullscreen](JCBS-Borderless%20Fullscreen/LEEME.txt) | Ejecuta el modo de pantalla completa en una ventana sin bordes. Se activa por separado. |

El [gestor JC Mods](JCMods/LEEME.txt) también incluye ajustes para la construcción (JCBH), las transferencias a soportes (JCSM), la iluminación (JCL), la regeneración de recursos (JCRR) y las copias de partidas (JCAS).

## Instalación

1. Cierra el juego. Haz una copia de tu partida antes de modificar el inventario.
2. Extrae las cinco carpetas del paquete junto a `TheForest.exe`. Si actualizas una versión anterior, conserva `JCMods\Respaldo`, `JCMods\Guardados` y `JCMods\Opciones.ini`.
3. Ejecuta `JCMods\Instalar-todos.cmd` y comprueba los módulos con `JCMods\Estado.cmd`.
4. Para jugar sin bordes, ejecuta también `JCBS-Borderless Fullscreen\Activar.cmd` y deja marcada la opción **Pantalla completa** en el juego.

El instalador comprueba la versión local de las bibliotecas antes de modificarlas. Si no reconoce tu versión, detendrá la instalación. Para personalizar los módulos, edita `JCMods\Opciones.ini` con el juego cerrado.

## Restauración

Antes de reducir el multiplicador o quitar JCMIC, aparta los objetos que superen los límites originales y guarda en otra ranura. El juego puede recortar el exceso al cargar.

Con el juego cerrado, ejecuta `JCMods\Restaurar-original.cmd`. Para desactivar el modo sin bordes utiliza también `JCBS-Borderless Fullscreen\Desactivar.cmd`.

## Código y pruebas

Los instaladores compilan los mods localmente. Las [pruebas](JCMods/Pruebas) comprueban la interfaz, el inventario y varias rutas de rendimiento con llamadas de Unity simuladas. La mejora de FPS depende del equipo y la escena.

Los archivos de código conservan sus finales de línea porque el instalador verifica sus huellas SHA-256. El paquete incluye [Mono.Cecil y su licencia](JCMods/Codigo/Mono.Cecil.LICENSE.txt). Los archivos de The Forest y las partidas se quedan en el equipo del jugador.
