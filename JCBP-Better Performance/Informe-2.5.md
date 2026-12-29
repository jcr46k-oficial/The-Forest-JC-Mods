# JCBP 2.5 para The Forest x64

La actualización se centra en preparar la iluminación y los parámetros de cámara con menos trabajo de CPU y menos basura administrada. Mantiene la resolución, sombras, distancias, texturas y frecuencia de efectos elegidas por el jugador. No introduce un nuevo pase ni omite el dibujo de objetos.

## Qué cambió frente a 2.4

| Segmento | Implementación en Codigo/Perf25.cs | Comprobación |
|---|---|---|
| Atmósfera | Dos arreglos de cuatro esquinas por componente. Se asignan al primer uso y se limpian antes de reutilizarlos, incluso si el motor deja puntos sin escribir. Se comparten la tangente, el plano lejano, la transformación y el vector frontal escalado dentro de cada llamada. | 3.600 matrices iguales a la referencia en 1.200 llamadas con tres componentes. El número de arreglos distintos pasó de 2.400 a 6. |
| Sunshine y vegetación | Cada cámara conserva su propio plano lejano. Se comparte la referencia de la cámara de luz y se obtiene una única vez el color del sol para los tres canales de AFS. | En ConfigureShaders se reduce de 21 a 2 el número de sitios de lectura del plano lejano en el código y de 23 a 1 el de consulta de la cámara adjunta. En afsLightingSettings se pasa de 3 consultas de color a 1. |
| Posprocesamiento | Se reutilizan las dimensiones de la misma fuente en la reconstrucción de movimiento, la profundidad de campo y los reflejos en pantalla. La textura de origen y el contexto de cámara se mantienen separados. Se conserva el tratamiento de planos infinitos. | Las lecturas de ancho y alto en los tres métodos pasan de 13 a 2, de 13 a 4 y de 4 a 2 respectivamente. |
| Propiedades de Sunshine | Siete llamadas usan ahora identificadores numéricos. Se reutilizan dos nombres ya presentes en la tabla y se resuelven cuatro nombres nuevos una vez por inicialización. | El validador verifica el nombre y orden de los 16 enlaces de OnPreCull. |

Las cantidades de instrucciones describen sitios estáticos, no llamadas garantizadas en todos los cuadros. Algunas pertenecen a ramas de renderizado opcionales. JCBP solo comparte expresiones equivalentes en rutas revisadas y verifica que la primera lectura preceda a los usos en todo camino posible. Cambiar de cámara, resolución o fotograma vuelve a calcular los valores. Se conservan por componente únicamente los dos arreglos que se vuelven a llenar.

## Instalación y comprobación

Consulta la guía de la raíz antes de sustituir una versión anterior. Con el juego cerrado, **Activar.cmd** aplica JCBP y **Desactivar.cmd** retira sus optimizaciones conservando el resto de la suite. El gestor vuelve a enlazar JCBV 1.1.1 cuando está instalado. Los perfiles de color y F8 se gestionan desde JCBV.

Con JCBP activo, ejecuta **Validar.ps1** en Windows PowerShell. Si JCBV está activo, el validador selecciona la copia de la base de rendimiento y verifica su SHA-256 antes de simular Unity. Después puedes ejecutar **Validar.cmd** en JCBV. Son pruebas de código y de integración. **Resultados25.txt** registra las pruebas locales y **Banco-de-pruebas.md** describe la medición en partida.

La prueba de proyección compara el cálculo administrado con una referencia que ya incluye RenderMod. Sustituye las funciones nativas por entradas controladas. La prueba del orden de pases compara las llamadas seleccionadas en el código de siete métodos. No compara imágenes ni mide FPS reales. Aún hace falta observar transiciones de costa, bosque, cuevas, cambios de resolución y sol bajo en una partida. No se han probado VR ni multijugador.

## Compatibilidad

La suite reconoce las bases anteriores admitidas, entre ellas la publicada 2.2 y la 2.4. Los archivos de configuración existentes tienen prioridad. No se deben sustituir los archivos de Respaldo por los de otra instalación. El código de 2.3 y 2.4 se conserva para las propiedades de shaders, la cola de hierba, las luces diferidas, las consultas de tiempo y sombras, los reflejos de agua y el diagnóstico opcional. WaterReuse sigue desactivado de fábrica.
