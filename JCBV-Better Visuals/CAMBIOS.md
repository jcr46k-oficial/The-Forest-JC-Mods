# JCBV-Better Visuals 1.5

## Revisión de luz y estabilidad

- Dos pestañas nuevas en F6 con doce controles y el perfil Bosque.
- La niebla permanece visible de forma predeterminada y admite ajustar su brillo por separado.
- El escalado dinámico revierte ensayos interrumpidos y conserva la textura de salida cuando solo cambia el tamaño interno.
- El gestor de detalle se consulta una vez por cuadro durante la actividad normal. Las cachés de sol y agua comprueban también la relación de aspecto y el plano cercano.

- Mundo, vegetación, sombras, reflejos y luces ajustables con JCBP activo.
- Escalado dinámico con comprobación de mejora y vuelta al nivel anterior.
- Diagnóstico F8 ampliado y gestor de escritorio F6.

# JCBV-Better Visuals 1.4

Perfiles de carga gráfica, precarga del mundo y búfer de texturas ampliado. Consulta los ajustes en [la guía](LEEME.md).

# JCBV-Better Visuals 1.3

- FSR 1 con nitidez adaptativa y resolución interna ajustable. F9 vuelve a nativa.
- TAA ajustado, oclusión ambiental de Amplify a media resolución y luz indirecta más fuerte en exteriores de día.
- Generación experimental de un cuadro intermedio por par mediante estimación del movimiento por bloques. Activación manual con F10.
- F8 indica resolución interna y de salida. Los FPS corresponden al motor.

# JCBV-Better Visuals 1.2

- Ajuste de luz, halo solar, niebla y brillo diurno para Natural Lite y los demás perfiles activos.
- Reutilización de la tabla de color y del material de Sunshine. Se evita activar el efecto cuando la dispersión está anulada.
- Dos modos reversibles para desenfoque, bloom y cadencia de la sombra lejana.
- F8 muestra las dimensiones de la cámara, la exposición y el trabajo reutilizado.

# JCBV-Better Visuals 1.1.1

Actualización de compatibilidad con JC Mods 2.5. Se amplían las comprobaciones de la base y se adapta el enlace para conservar las optimizaciones de la atmósfera. Se verificaron en una copia las dos posiciones del interruptor de JCBP y la vuelta al original. El código de dibujo del panel y los perfiles son los de 1.1. Las secciones siguientes documentan las entregas previas.

# JCBV-Better Visuals 1.1

- Panel de diagnóstico opcional en juego. F8 para mostrar u ocultar, Mayús + F8 para cambiar de vista.
- Historial de picos, lectura de FPS, tiempo de cuadro y 1 % bajo. Contexto de renderizado, cámara y mundo sin cambiar el HUD habitual.
- Se reutiliza el enlace de atmósfera existente y el enlazador 1.0. Sin nuevas modificaciones en Assembly-CSharp.dll. El gestor de la suite reconoce la biblioteca actualizada.
- Pruebas de tiempo de cuadro con muestras sintéticas y preparación JIT de los métodos del panel.

# JCBV-Better Visuals 1.0

- Primera versión independiente de JCBP-Better Performance.
- Estado ambiental compartido para sol, cielo, luz indirecta, niebla, nubes y reflejos.
- Ajuste de transmisión y especular de vegetación AFS. Exposición diurna y ajuste local de la LUT nativa. Curva Neutral condicionada a HDR lineal.
- Reutilización local de coeficientes atmosféricos y de la luz del horizonte sin retener datos de otras escenas.
- Perfiles Natural Lite, Natural Enhanced, Experimental y Vanilla. Experimental permanece apagado de fábrica.
- Instalación reversible con comprobación de firmas, respaldo y adaptación específica de JC Mods 2.4. Compatibilidad con las propiedades de shader identificadas por número en JCBP.
- Validación aislada de código, registro opcional de tiempos y herramientas de análisis de muestras y capturas.

## Pendiente de evaluación

Medición dentro del juego en gráficos integrados, validación visual de las transiciones, ajuste selectivo de materiales húmedos y revisión del filtrado de sombra si se observan defectos. Experimental prueba una mezcla de verdes del 5.6 % y un aumento del 3.6 % del parámetro de recorte de blancos en Neutral HDR lineal.
