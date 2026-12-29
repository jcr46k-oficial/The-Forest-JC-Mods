# JCBP 2.4 para The Forest x64

## Instalación y reversión

Cierra el juego. Extrae el paquete completo junto a TheForest.exe, conserva tus carpetas Respaldo y Guardados y el archivo JCMods/Opciones.ini. Si ya usas la suite, ejecuta **JCBP-Better Performance/Activar.cmd**. Para una instalación nueva, **JCMods/Instalar-todos.cmd** activa también los otros módulos de la suite, incluido el inventario ampliado. JCBS sigue siendo independiente. Para revisar el perfil ejecuta Estado.cmd.

El instalador comprueba los hashes de entrada y salida, compila con csc x64 y usa Mono.Cecil sobre una copia. Solo después de verificar el resultado sustituye Assembly-CSharp.dll y JCForest.dll en TheForest_Data/Managed. No se distribuyen las bibliotecas del juego. El ZIP contiene las fuentes y el compilador local genera el binario compatible. No mezcles archivos de versiones distintas. Si el gestor no identifica la versión, detente y conserva tus copias.

**Desactivar.cmd** en la carpeta JCBP elimina los parches de rendimiento y conserva los demás mods. Para quitar la suite usa JCMods/Restaurar-original.cmd con el juego cerrado. Si reduces capacidad, retira antes el exceso del inventario y guarda en otra ranura. El modo de ventana de JCBS se revierte desde su propio Desactivar.cmd. El ajuste JCBP de Opciones.ini solo controla la caché de tiempo. Editar ese valor no sustituye al desinstalador.

## Cambios y diagnóstico técnico

Base comprobada en Steam, build 20229486 según el manifiesto local. Unity 5.6.5p4, Mono incluido en TheForest_Data/Mono, metadatos v2.0.50727. La compatibilidad se determina con huellas de archivos, sin inferir un número comercial de versión. Equipo de prueba Intel Iris Xe, controlador 32.0.101.7088. No se modifican el controlador, el sistema operativo, el registro ni la calidad seleccionada.

Se compararon los 45 archivos de distribución 2.3 con el proyecto instalado. El análisis estático registra 38.101 métodos con cuerpo y 1.072 callbacks de actualización o renderizado seleccionados. Auditoria24.txt compara con 2.3 y AuditoriaAcumulada.txt con la DLL original, incluidos otros mods de la suite. Los recuentos son sitios en código y pueden incluir ejemplos, VR y rutas inactivas. No expresan tiempo ni frecuencia de ejecución.

**Implementación.** Codigo/Perf24.cs en JCBP aplica los cambios al enlazar. JCMods/Codigo/Enlazar.cs los activa solo en el perfil con rendimiento. JCMods/Suite/Perf24.cs contiene los auxiliares de ejecución. Opciones.cs carga JCMods/JCBP.ini. Gestionar.ps1 reconoce la versión anterior y verifica las fuentes y hashes nuevos. Pruebas/Suite.cs, Auditoria.cs e InterfazOriginal.cs validan los cambios. La verificación de interfaz permite exclusivamente consultar ancho y alto desde Measure.

### Perfil Lossless predeterminado

Se preservan los parámetros de imagen y la simulación. Las comprobaciones son de código y motor simulado. La equivalencia visual en una partida real queda pendiente de validar.

| Cambio frente a 2.3 | Trabajo evitado y coste residual | Comprobación y riesgo |
| --- | --- | --- |
| Hierba, GrassManager | Sustituye List.RemoveAt(0) por Queue de enteros por gestor. Peek y Dequeue conservan el orden y evitan desplazar el resto de índices. Capacidad proporcional al máximo de posiciones disponibles. Reduce copias de CPU sobre memoria compartida. No altera mallas, instancias ni envíos de GPU. | 100.000 operaciones con reinicios y orden de salida cotejado. Se revisaron constructor, inicialización, carga inicial, eventos de visibilidad y dibujo. Incompatible con parches que dependan por reflexión del tipo anterior de ese campo privado. |
| Luces diferidas | Once expresiones concatenaban sufijos para seis propiedades. Guarda hasta 120 enteros y 120 indicadores por proceso bajo demanda. Las sobrecargas de Unity se verifican al enlazar. El color se consulta una vez en lugar de seis y la posición y dirección una vez en lugar de tres por luz procesada. Se conserva el cálculo en coma flotante. | 12.000 consultas simuladas produjeron los mismos identificadores en 120 conversiones. Prueba de la caché, no del resultado de cada píxel. Presupone lotes nativos de 20, vinculados al hash del juego. |
| Sombras Sunshine | En modo manual sin petición, o en fotogramas excluidos por el intervalo ya configurado, evita preparar el volumen de cámara. En los demás casos se conserva NeedsRefresh. Se comparte la lectura de la ruta de renderizado dentro de la consulta. Sin caché de mapas ni cambios de frecuencia. | 9.600 combinaciones del predicado, 4.071 descartes esperados. La prueba del predicado no demuestra que el juego utilice esos modos en cada escena. Sin ahorro de mapas de sombra garantizado. |
| Reflejos Ceto | Dos referencias locales de Transform en vez de ocho consultas por llamada. No se guardan posiciones entre lecturas ni referencias entre cámaras. Sin cambios de precisión, planos o frecuencia. | Comprobación de flujo y compilación JIT. Validar reflejos y movimiento en costa. No se elimina ninguna cámara. |
| ForceLocalPosZero y animalSoundDetect | Reutiliza el vector por origen del rayo y la entidad y posición por iteración antes de avisar al animal. No atraviesa llamadas de alerta. Sin consultas físicas ni entidades omitidas, sin caché persistente. | 2.000 orígenes equivalentes y 50 alertas en pruebas con transformaciones simuladas, incluidas entradas nulas y distancias en el umbral. Faltan partidas en red. |

Los cambios son principalmente de CPU y tráfico de RAM. El efecto sobre GPU y tiempos de presentación es desconocido. Si el límite es el sombreado por píxel, los FPS pueden variar poco. El modo de renderizado y los materiales activos determinan qué rutas se usan.

### Experimental, apagado

**WaterReuse=1** alterna dos destinos dentro de Ceto.ImageBlur.Blur para evitar solicitar y devolver uno en cada iteración. Para N iteraciones positivas se pasa de N+1 solicitudes a dos. En ambos casos el máximo simultáneo es dos. Mismos tamaños, formatos, pasadas y destino final. Se liberan antes de terminar. En 39 casos simulados con 0 a 12 iteraciones se verificaron el orden y la vida de los destinos. Mantener un destino puede cambiar el coste de descarte en el controlador. Desactívalo ante artefactos o regresión. No hay opciones de pérdida visual.

### Lo que queda por medir

- No hay fuentes .shader, .compute ni .cginc en el proyecto. Se optimizaron los enlaces de materiales en C#. No se recompiló código GPU. No hay datos reales de overdraw, draw calls, latencia de GPU, memoria compartida ni transferencias. La presencia de una clase no prueba que se renderice en esta instalación.
- La hierba ya usa dibujo por instancias. El agua marca reflejos ya actualizados. Agrupar transparencias, ocultar objetos por cámara, cambiar el orden de hojas o quitar pases puede afectar reflejos, sombras y profundidad. El SSR usa una cadena de cinco niveles. Sin confirmar las lecturas de los shaders no se adelanta la liberación.
- Las consultas de colisión que devuelven arrays requieren verificar saturación y orden antes de usar buffers limitados. No se cambian capas, hitboxes, root motion ni tiempos de física, IA o red.
- El gestor de trabajo ya combina tareas e hilos. Se mantienen sus barreras, el orden de avisos y los accesos a Unity. Falta una traza de carga de sectores para justificar precarga, cambios de streaming, reorganización de tareas o nuevos hilos. No se fuerza el recolector.
- Priorizar capturas de tiempos durante carga de cuevas, bosques y agua. Registrar qué cámaras y componentes se ejecutan antes de tocar más rutas. Sin pruebas de sesiones prolongadas, perfiles alternativos de hardware, VR ni multijugador. Las partidas no se han abierto ni editado.

Resultados24.txt contiene la última prueba local en .NET Framework x64 con Unity simulado. Las medidas de cola son medianas de ocho repeticiones alternadas, después de una de calentamiento, con 100.000 extracciones y reinserciones por serie. Son tamaños sintéticos. No extrapolar esos tiempos por fotograma ni asumir esa población de hierba en el mapa. Ver Banco-de-pruebas.md para validar en el juego.
