# Comparación de rendimiento e imagen

## Pruebas sin abrir el juego

Con la suite 2.5 instalada y JCBP activo, abre PowerShell en JCBP-Better Performance y ejecuta **.\Validar.ps1**. Requiere .NET Framework x64 y la copia original creada por el gestor. Compila una referencia en una carpeta temporal y ejecuta las pruebas de interfaz, inventario, simulación y análisis de métodos. No guarda cambios en el juego. La referencia de la simulación incluye el primer parche RenderMod. La auditoría acumulada sí compara con el original. Los tiempos de cola miden el algoritmo aislado.

## Comparación en el equipo de juego

1. Mantén constantes API, alimentación, temperatura inicial, controlador, resolución, modo de ventana, sincronización, calidad máxima y demás mods. Usa la misma copia de una partida, sin guardar sobre ella. Evita jugar en red para el primer ensayo.
2. Cierra el juego. Para medir solo el efecto de JCBP usa Desactivar.cmd en esta carpeta para A y Activar.cmd para B. Comprueba Estado.cmd antes de cada ejecución. Mantén WaterReuse=0. Para C, opcional, utiliza B con WaterReuse=1. No uses Opciones.ini para simular la desinstalación.
3. En JCMods/JCBP.ini cambia Diagnostics=0 por Diagnostics=1. El siguiente inicio mide el primer tramo de 4.096 fotogramas consecutivos con el jugador activo en el mundo. La pausa con escala cero, muerte, pérdida de foco o un salto de callbacks reinician el tramo. Para elegir el punto de inicio, pausa y reanuda antes de completar la primera ventana. Solo se registra una ventana por proceso. Cierra el juego para repetir. Restaura Diagnostics=0 al terminar.
4. Repite al menos tres pares alternando A/B y B/A, separando primera carga y recorridos en caliente. Mide por separado el bosque denso, una carrera, claro, playa mirando el agua, cueva con linterna, base grande, enemigos, animales, transición día/noche y tormenta. Anota lo que no puedas reproducir, orientación, ruta y hora. Para tiempos de carga, sesiones largas y red usa trazas externas y partidas de prueba con permiso del anfitrión. No mezcles los resultados. Una ventana fija en fotogramas tiene duración variable en segundos.
5. Revisa JCMods/JCBP-*.csv. Las dos primeras líneas contienen la tabla. Las siguientes identifican el hardware local. No se envían datos. Para comparar, desde esta carpeta ejecuta **.\Comparar.ps1 -Antes rutaA.csv -Despues rutaB.csv**. Compara las medianas y la dispersión de varias ejecuciones. Si la diferencia es menor que la variación entre repeticiones, trátala como inconclusa. Una caída consistente de mínimos o un aumento del p99 requiere desactivar la variante y repetir.
6. Una línea base del juego completamente original requiere medición externa de presentación en ambas variantes con la misma herramienta y duración. Restaurar-original.cmd retira también el medidor y el inventario ampliado. Utiliza una instalación de prueba y una partida sin exceso de objetos. Para esa comparación retira JCBS en las dos variantes, deja desactivados los ajustes de jugabilidad y controla la resolución y el modo de pantalla.

## Qué mide el CSV

El medidor usa Time.unscaledDeltaTime observado en el callback del inventario. No es una traza de presentación ni separa CPU de GPU. Guarda un bloque de 16 KiB, lo ordena al terminar y escribe una vez. FPS = 1000 / media de milisegundos. p50, p95 y p99 usan rango entero superior. Los mínimos del 1 % y 0,1 % son 1000 dividido por el promedio de los 41 y 5 peores intervalos respectivamente. La columna gc0 cuenta colecciones informadas por Mono. La memoria administrada inicial y final en bytes no mide asignaciones totales. La memoria gráfica reportada es informativa. Nunca ajusta la calidad. El encabezado water_reuse refleja la opción solicitada, que solo actúa con JCBP instalado.

## Equivalencia visual

Toma dos PNG de control A/A y varios pares A/B desde la misma posición, con el mismo encuadre y estado del mundo. Ejecuta **.\Comparar.ps1 -Antes control.png -Despues candidato.png** en Windows PowerShell 5.1. Lee los píxeles RGB sin editar las imágenes. Informa píxeles distintos, diferencia máxima por canal y raíz del error cuadrático medio de 0 a 255. No mide SSIM. La prueba de la herramienta con una imagen idéntica solo verifica el cálculo.

Inspecciona también secuencias en movimiento. Revisa bordes de sombras, aparición de vegetación, reflejos, transparencias, luces cercanas, niebla, partículas, animación y cambios bruscos de detalle. El viento, la lluvia, la exposición y el ciclo solar introducen diferencias naturales. Si aparece un defecto reproducible, conserva el par de capturas, desactiva primero WaterReuse y después JCBP para aislarlo.
