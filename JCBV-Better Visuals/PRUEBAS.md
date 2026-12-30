# JCBV 1.5

## Validación de la revisión actual

Instalación limpia de la suite y de JCBV sobre una copia local del juego compatible. Se comprobaron los archivos enlazados y los cuatro perfiles de imagen. Se probaron pausas repetidas durante el ajuste dinámico y cambios de aspecto y plano cercano. Con 11 consultas por cuadro durante 300 cuadros, la simulación registró 300 accesos al gestor de detalle. El panel de Windows cargó sus seis pestañas y los 36 controles. Queda pendiente medir el rendimiento y evaluar la imagen en partida.

Validar.ps1 comprueba el enlace de 106 llamadas en 56 métodos y ejecuta pruebas de los cuatro perfiles en .NET x64. La simulación de 600 cuadros con cámara estable reutilizó 300 actualizaciones de sol y 300 de agua. Se comprueban cambios de cámara, textura, resolución, movimiento, zoom, entradas y salidas de cueva, visibilidad, el panel y la respuesta del escalado a cargas sostenidas y picos aislados.

Se verificó la activación y desactivación de JCBP y la reinstalación de JCBV en una copia. Estas pruebas no miden los FPS reales ni la calidad visual.

# JCBV 1.3

Validar.cmd incluye comprobaciones de TAA, oclusión y adaptación a tiempos de cuadro simulados. Se comprobó la instalación y desinstalación sobre una copia de JC Mods 2.5.

PruebaDX.c comprueba los tres tamaños de escalado a 1600 × 900, color uniforme e interpolación de un patrón que se desplaza 8 píxeles. El punto medio esperado está a 4 píxeles. Las pruebas pasaron con el dispositivo Direct3D 11 y con WARP. Fotogramas.exe test usa una ventana de prueba propia de 640 × 360 para comprobar la captura y la presentación.

Estas pruebas no miden FPS jugables. Al comparar en el mismo lugar, usa F8 y F9. Observa también las hojas al girar, la lectura del HUD, el horizonte y las sombras. Prueba F10 por separado.

# Validación de JCBV 1.2

Validar.cmd verifica en una copia los enlaces del juego y ejecuta el código administrado con las llamadas nativas de Unity aisladas. Cada perfil recorre 18.009 estados de iluminación y clima. También se prueban la cámara principal, una auxiliar, el contraste, la exposición, los cambios de perfil y las transiciones solares.

La simulación independiente de la sombra lejana usa el mismo Render.cs con cámaras y texturas de prueba. La secuencia estable de 600 cuadros da 300 dibujos y 300 reutilizaciones. Otros 15 casos comprueban cuándo se debe descartar la textura. La proporción en partida varía con el movimiento y la luz.

Para comparar los modos, usa el mismo punto de guardado, encuadre, clima y resolución. Espera a que termine la carga. Mide al menos 60 segundos por modo con F8, incluyendo un giro y una caminata. Para 60 FPS el objetivo es 16,67 ms por cuadro. Revisa también el 1 % bajo, sombras, cielo frente al sol, lluvia, agua y entradas de cueva. Los datos del simulador no miden los FPS de una partida.

# Validación de la pantalla de diagnóstico 1.1

Se comprobó la compilación contra las bibliotecas locales de Unity, el enlace y la preparación JIT en .NET x64 de los métodos de instancia y estáticos. Validar.cmd incluye la prueba del historial con intervalos sintéticos a 60 y 30 FPS y tres pausas de 100 ms. Una simulación local del ciclo de la interfaz comprobó apertura, cambio de vista, cierre, pérdida de cámara, liberación de objetos y límites de dibujo con alturas de 600, 720, 900, 1080 y 2160 píxeles. La simulación no evalúa la imagen final, los conflictos de teclas que añadan terceros ni el rendimiento real de Unity.

En partida, prueba F8, Mayús + F8 y F8 de nuevo. Verifica que el cursor y la cámara se siguen controlando con normalidad. Para medir la carga del panel, repite el mismo recorrido con el diagnóstico primero cerrado y después abierto. Las barras incluyen el coste del propio panel. Para comparar las rutas gráficas de la sección siguiente deja el panel cerrado.

# Validación y medición de JCBV 1.0

## Mediciones obtenidas aquí

**Validar.cmd** trabaja con copias, carga la biblioteca del mod y los ensamblados administrados en .NET Framework x64 y sustituye en memoria las llamadas internas de Unity por excepciones. Así se detecta un acceso nativo accidental en las pruebas. Prepara los 15 métodos editados y las funciones de la biblioteca para el compilador JIT. El proceso no carga una partida ni ejecuta el renderizador de Unity.

Se probaron 2.001 alturas solares de −1 a 1, tres coberturas y tres cantidades de cueva. Son 18.009 estados por perfil, con controles de continuidad, alfa, rangos, ausencia de aumento nocturno en las funciones examinadas, neutralidad del mezclador, bypass de Vanilla y protección de Neutral en LDR o ACES. Se comprobaron los cuatro perfiles en el juego base y en la variante de JC Mods con JCBP activo. También se probó Lite sobre la variante sin JCBP. Las pruebas pasaron. Esto no certifica la calidad artística.

### Comparación de CPU del cielo

Se midió la ejecución conjunta de get_mieConst y get_bottomTint del juego sobre el mismo objeto simulado. Se utilizaron los campos de cielo de level2 redondeados, altura 0.76, cobertura 0.20 y lluvia 0.10. Cada tanda usa calentamiento y la mediana de cinco bloques de 120.000 pares. Se informa la mediana de tres tandas, en nanosegundos por par.

| Configuración | Tanda 1 | Tanda 2 | Tanda 3 | Mediana |
|---|---:|---:|---:|---:|
| Juego original | 655.0 | 650.9 | 657.5 | 655.0 |
| JC Mods 2.4 con JCBP, sin JCBV | 1337.5 | 651.6 | 652.3 | 652.3 |
| Original con JCBV Lite | 204.5 | 202.2 | 203.7 | 203.7 |
| JC Mods 2.4 con JCBP y JCBV Lite | 205.6 | 202.1 | 202.6 | 202.6 |

La primera tanda de JCBP fue atípica y se conserva. La variante de JC Mods contiene el resto de la suite, cuyas funciones de jugabilidad no intervienen en este par. Una comprobación adicional de la variante con JCBP apagado dio 675.5 y 223.5 ns en una tanda antes y después. Se eliminan cinco evaluaciones redundantes del coeficiente en estos dos getters. El ahorro por par es de aproximadamente 0.45 microsegundos. No se debe extrapolar a la velocidad del juego.

En la tanda de Lite sobre el original, la mediana en nanosegundos de cada grupo de operaciones escalares fue de 14.3 para el estado, 26.5 para los tres colores de la sonda, 11.9 para los ajustes del cielo, 16.1 para sol y luna, 34.5 para niebla, nubes y reflejo, 36.6 para preparar la estructura y ajustar la LUT y 13.2 para AFS. No incluye acceso nativo, lectura de cámara, controlador gráfico ni el trabajo original de los shaders. Los grupos se invocan a frecuencias distintas. No se suman como coste por fotograma.

**Faltan mediciones en partida** de CPU y GPU totales, tráfico de memoria, RAM compartida, frametime, FPS, 1 % lows y estabilidad durante movimiento. El objetivo de Lite es limitar el aumento del tiempo medio por cuadro al 3 %. No se ha verificado. Tampoco hay capturas antes y después de una misma partida.

## Diagnóstico sin interfaz

1. Con el juego cerrado, selecciona el perfil y escribe Diagnostico=1 en JCBV.ini. El registro funciona incluso en Vanilla. Inicia el juego y carga una escena de prueba. No pauses ni cambies de ventana durante la muestra.
2. El registro omite 600 actualizaciones de atmósfera válidas y recoge 3.600 intervalos de Time.unscaledDeltaTime. El búfer contiene unos 86.400 bytes de datos, más la cabecera del array. Al terminar genera una sola vez **Muestra-perfil-fecha.csv** en esta carpeta. La escritura se realiza tras la última fila y puede ocasionar una pausa. Reinicia para otra captura.
3. **Analizar muestras.cmd** informa media, p95, p99, FPS medios, 1 % low y cambios mayores de 8 ms entre cuadros. Low1 es 1000 dividido por la media de los 36 intervalos más largos. El encabezado del CSV incluye GPU, versión, ruta de renderizado, HDR, espacio de color y detección de la LUT. Las demás columnas representan altura solar, cueva, cobertura, lluvia amortiguada y corrección EV calculada.
4. Comprueba las condiciones de cada par. Si la carga o una pausa cae dentro de la muestra, repítela. El intervalo interno del motor no mide el instante de presentación ni separa CPU y GPU. Si no se genera archivo, confirma que la carpeta permite escritura y que permaneciste en el mundo el tiempo suficiente. Desactiva Diagnostico al terminar.

## Cuatro comparaciones reales

Usa una partida de prueba sin objetos que excedan la capacidad original. No guardes sobre tu partida principal durante la comparación. Mantén constantes la resolución, modo de ventana, máximo gráfico, límite de FPS, sincronización, energía, temperatura y versión del controlador. Para medir sin residuos del enlace usa una herramienta externa de tiempos de presentación en las cuatro pasadas y desactiva los diagnósticos internos.

| Pasada | Preparación |
|---|---|
| A | Original limpio, sin JCBV ni JC Mods. |
| B | JCBP activo sin JCBV. Para aislar JCBP en la suite actual conserva los demás módulos idénticos a su control. |
| C | Original limpio con JCBV Natural Lite. |
| D | Misma instalación que B con JCBV Natural Lite. |

La suite 2.4 incluye más módulos. Para separar su efecto repite B y D con JCBP desactivado usando los controles de Better Performance. Así se puede comparar con y sin JCBP sin tocar inventario ni los otros módulos. Etiqueta las pasadas de la suite como tales. Vanilla permite revisar la estética rápidamente, pero conserva los enlaces y la reutilización de cálculos.

Repite al menos tres veces alternando el orden. Tras calentar el equipo, mide el mismo recorrido durante 90 segundos. Registra media, p95, p99 y 1 % low. Si la herramienta o el controlador lo permiten, anota tiempo de CPU, GPU ocupada, memoria privada, memoria de GPU compartida y ancho de banda. Cuando no haya contador de ancho de banda, déjalo sin dato. Calcula el impacto de JCBV como 100 × (C/A − 1) y 100 × (D/B − 1) usando los tiempos medios. Si alguna mediana supera el 3 %, revisa primero las condiciones y después desactiva un módulo por vez en el INI. Conserva cada muestra.

## Comparación de la imagen

- Carga el mismo punto y repite una orientación reconocible contra una roca o construcción. Captura a mediodía, amanecer, atardecer y noche. Repite en días despejados, nublados y lluviosos. Evita comparar climas diferentes.
- Incluye bosque denso, hojas a contraluz, playa, montaña, agua, construcciones grandes, boca e interior de cueva, antorchas y linterna. Compara verdes, blancos, sombras y horizonte. Prueba el encendido y apagado de la linterna y revisa que la cueva conserve su oscuridad.
- Haz un giro lento idéntico y una caminata lateral. Busca parpadeo, estelas, bandas, saltos de LOD, cambios repentinos de exposición y discontinuidades de clima. En estático examina detalle de nubes, espuma y nieve.
- Para datos auxiliares, guarda dos capturas opacas SDR sRGB del mismo tamaño como **Antes.png** y **Despues.png** junto al mod y ejecuta **Comparar capturas.cmd**. Informa luminancia media lineal, percentiles de luminancia codificada, proporción cerca de negro y blanco y píxeles con algún canal a 255. Produce un histograma CSV de 256 niveles. El análisis incluye el HUD. Un pico de luz legítimo, un cielo distinto o texto blanco pueden cambiar estas cifras. Usa las capturas y el movimiento para juzgar la imagen.

Se verificó el cálculo del analizador con una muestra sintética de intervalos conocidos y la lectura de imágenes con un par de control idéntico. No representan resultados del juego.
