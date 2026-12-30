# JC Mods 2.5 y JCBV 1.5 para The Forest

Mods para **Windows x64**. El paquete reúne JCBP 2.5, JCBV 1.5 con FSR 1, el gestor F6 y el diagnóstico F8, el inventario ampliado, las mejoras de comodidad y el modo sin bordes. El HUD y el mapa originales se conservan. Los cambios de imagen y la ventana sin bordes se activan por separado.

[Descargar el paquete de la rama principal](https://github.com/jcr46k-oficial/The-Forest-JC-Mods/archive/refs/heads/main.zip) · [Guía de la suite](JCMods/LEEME.txt) · [Qué cambia en rendimiento](JCBP-Better%20Performance/Informe-2.5.md)

## Novedades de JCBV 1.5

La cámara puede reutilizar un cuadro de sombras y reflejos cuando apenas se mueve. El motor ajusta el detalle de vegetación y muros lejanos, omite la hierba GPU en cuevas cerradas y puede precargar archivos del mundo. El escalado dinámico intenta recuperar nitidez si reducir la resolución interna apenas mejora el tiempo de cuadro.

| Tecla | Función |
|---|---|
| F6 | Abre el gestor de mods en una ventana de Windows. También se puede abrir JCMods/PanelJC.exe con el juego cerrado. |
| F8 | Muestra FPS, 1 % bajo, P95, resolución y contadores. Mayús + F8 cambia la vista. |
| F9 | Alterna entre resolución nativa y FSR 1 durante la partida. |
| F10 | Inicia la interpolación experimental en ventana sin bordes. Es opcional. |

## Instalación y actualización

1. Cierra el juego. Si ya tienes una versión previa de JCBV instalada, ejecuta **Desinstalar.cmd de esa versión antes de sobrescribir su carpeta**. Así se recupera el gestor anterior y se conserva el resto de la suite.
2. Copia las seis carpetas del paquete junto a **TheForest.exe**. El ZIP de GitHub contiene una carpeta exterior. En una actualización, conserva JCMods/Respaldo, JCMods/Guardados, JCBV-Better Visuals/Respaldo y tus archivos INI personalizados.
3. En una instalación nueva, ejecuta **JCMods/Instalar-todos.cmd**. Para actualizar una suite que ya usas sin cambiar tus opciones de inventario y comodidad, ejecuta **JCBP-Better Performance/Activar.cmd**.
4. Para activar la iluminación y el panel F8, ejecuta **JCBV-Better Visuals/Instalar.cmd**. El perfil inicial es Natural Lite. El modo sin bordes se activa con **JCBS-Borderless Fullscreen/Activar.cmd** y la casilla de pantalla completa del juego.
5. Si conservas un JCBV.ini anterior, revisa las [opciones de mundo y escalado](JCBV-Better%20Visuals/LEEME.md). Para habilitar las novedades añade las claves que falten del archivo nuevo, en especial Mundo=1, Motor=2 y Memoria=1. Escalado=4 habilita el modo dinámico.
6. Ejecuta **JCMods/Estado.cmd** para comprobar los módulos. Si un instalador rechaza la versión, conserva los respaldos. Se requiere la compilación compatible de The Forest x64 y .NET Framework de 64 bits.

## Módulos

| Módulo | Función |
| --- | --- |
| [JCBP · Better Performance](JCBP-Better%20Performance/Informe-2.5.md) | Reutiliza arreglos de proyección por componente y reduce consultas repetidas en sombras, vegetación y posprocesamiento. Respeta los ajustes gráficos. |
| [JCBV · Better Visuals](JCBV-Better%20Visuals/LEEME.md) | Coordina cielo, iluminación, niebla y color. F8 abre o cierra el diagnóstico. Mayús + F8 alterna entre vista compacta y completa. |
| [JCMIC · More Item Cap](JCMIC-More%20item%20Cap/LEEME.txt) | Amplía 49 límites. Con 5× permite llevar 50 palos sin bolsa y 25 unidades de dinamita. |
| [JCQOL · Quality of Life](JCQOL-Quality%20of%20Life/LEEME.txt) | Reduce de 200 a 80 ms la espera para ver las fichas del inventario. |
| [JCBS · Borderless Fullscreen](JCBS-Borderless%20Fullscreen/LEEME.txt) | Ventana sin bordes con activación y reversión independientes. |

La suite incluye construcción (JCBH), transferencias (JCSM), luz y batería de la linterna (JCL), recursos (JCRR), reaparición de suministros de cueva en un jugador (JCCR) y copias de partidas (JCAS). Consulta las opciones en la [guía](JCMods/LEEME.txt).

## Reversión

Para retirar solo la parte visual, usa **JCBV-Better Visuals/Desinstalar.cmd**. Para retirar solo las optimizaciones, usa **JCBP-Better Performance/Desactivar.cmd**. Si vas a reducir la capacidad o retirar la suite completa, aparta primero los objetos sobrantes y guarda en otra ranura. Con el juego cerrado, **JCMods/Restaurar-original.cmd** devuelve la biblioteca original. El modo sin bordes se retira por separado desde su carpeta.

## Pruebas y distribución

[Pruebas de rendimiento](JCBP-Better%20Performance/Resultados25.txt) · [Comparación en partida](JCBP-Better%20Performance/Banco-de-pruebas.md) · [Pruebas de JCBV](JCBV-Better%20Visuals/PRUEBAS.md)

Las pruebas de código se realizaron en .NET x64 con llamadas del motor simuladas. En 1.200 preparaciones de cámara se obtuvieron las mismas 3.600 matrices usando 6 arreglos de esquinas en lugar de 2.400. El resultado mide asignaciones en esa prueba. Faltan mediciones de FPS y tiempos reales de GPU en partida.

La suite compila localmente. JCBV incluye sus fuentes, biblioteca y enlazador. Los instaladores verifican los archivos por SHA-256. El paquete incorpora [Mono.Cecil con su licencia](JCMods/Codigo/Mono.Cecil.LICENSE.txt). No se distribuyen archivos originales del juego, copias de partidas ni opciones personales.
