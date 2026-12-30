# JCBV-Better Visuals 1.5

La [guía de uso](LEEME.md) describe las opciones de rendimiento, sus límites y los contadores de F8. [Pruebas](PRUEBAS.md) detalla la validación con escenas simuladas. A continuación se conserva el historial técnico.

# JCBV-Better Visuals 1.3

La entrega conserva JCBP 2.5. El enlazador verifica 55 llamadas en 33 métodos. Los cambios de TAA y Amplify actúan al consumir los parámetros de la cámara principal. Se atenúa hasta un 38 % la intensidad de oclusión diurna, se limita el desenfoque de oclusión a una pasada y se recupera parte de la luz del suelo. La reducción de niebla y la exposición de JCBV 1.2 permanecen activas.

Proyeccion.cs utiliza una textura de cámara y una cámara de presentación con máscara de dibujo vacía. Con Escalado=4, el nivel inicial es 85 %. Se reduce al promediar más de 18,9 ms durante dos ventanas de 1,2 s y se recupera al promediar menos de 17,4 ms durante cinco ventanas. Después de cambiar espera 7 segundos. Si no se puede preparar la ruta DX11, conserva la resolución nativa. F9 cambia el modo de la sesión.

RenderDX incluye EASU y RCAS de [AMD FidelityFX Super Resolution 1](https://github.com/GPUOpen-Effects/FidelityFX-FSR), con el permiso y la atribución en los encabezados ffx_a.h y ffx_fsr1.h. El cálculo usa precisión de 32 bits. La interpolación es independiente. El proceso externo usa una segunda cola de presentación, compara bloques de 8 × 8 y pondera la mezcla según el error de coincidencia. La imagen interpolada se presenta antes de la más reciente. En pantallas de 60 Hz puede descartar entradas antiguas para mantener el ritmo. La captura y el cálculo comparten recursos con el juego.

# JCBV-Better Visuals 1.2

## Exteriores

El perfil Natural Lite con cielo despejado y sol alto pasa de −0,0936 a −0,4086 EV de compensación. La corrección se reduce progresivamente con las nubes y la altura del sol. El factor de dispersión directa se anula en seco a plena luz. Con lluvia, Haze conserva un 34 % del resultado anterior. Solo se modifica la copia de la distancia atmosférica que consume el shader. Las reglas de visibilidad del juego, el clima, el plano lejano de la cámara y las distancias de dibujo se conservan.

SunshineCamera.Update e ImageEffectOptimizer.Update pueden fijar estados opuestos para el mismo posprocesamiento. PostPass coordina esas decisiones y redirige OnPreCull a su rama nativa de limpieza. Durante la transición solar, SunMist suaviza la intensidad en las dos rutas de Sunshine. Se conserva el modo de diagnóstico de cascadas. OnEnable reutiliza su material si continúa válido. La ruta de dispersión contiene cinco llamadas a Blit y tres reservas temporales. Su coste real depende del estado del juego.

## Rendimiento

- En ImageEffectOptimizer solo se escriben exposición y contraste en el bloque de gradación intervenido. La exposición se aplica mediante un parámetro independiente. La LUT se conserva si el contraste coincide y no había una invalidación pendiente. La comprobación de textura válida del juego sigue activa.
- Los controles de bloom y desenfoque afectan a la cámara principal. Se evita preparar las cadenas de posprocesamiento correspondientes. Las cámaras auxiliares conservan la decisión nativa.
- FarShadowCascade puede reutilizar una textura y su matriz mundial durante un solo cuadro. Se comprueban cámara, textura, tiempo, tamaño, posición, campo visual, orientación y los 16 elementos de la matriz. Se conserva el envío de la matriz y la textura al shader. Las cascadas cercanas y el número de cascadas permanecen intactos.
- Se comprueban 39 llamadas a JCBV y 25 métodos. Las mejoras de esta entrega están en la capa visual para poder retirarla con independencia de JCBP 2.5.

Los informes que siguen describen versiones anteriores.

# JCBV-Better Visuals 1.1.1

Actualización de compatibilidad con JC Mods 2.5. Se amplían las comprobaciones de la base y se adapta el enlace para conservar las optimizaciones de la atmósfera. Se verificaron en una copia las dos posiciones del interruptor de JCBP y la vuelta al original. El código de dibujo del panel y los perfiles son los de 1.1. Las secciones siguientes documentan las entregas previas.

# JCBV-Better Visuals 1.1 · diagnóstico

DebugPanel.cs atiende la tecla configurada desde Luz.Frame y crea un objeto temporal de Unity solo cuando se solicita la pantalla. El componente usa IMGUI en eventos Repaint y restaura matriz, color y profundidad de dibujo. FrameWindow.cs conserva hasta 300 intervalos y 60 máximos recientes. La gráfica usa una textura de 60 × 24 píxeles RGBA sin mipmaps que se actualiza como máximo cuatro veces por segundo. No se añaden cámaras ni render textures. El estado de JCBP corresponde a la presencia de sus identificadores de shader en el ensamblado cargado. El perfil procede de los ajustes de JCBV. La pantalla no requiere activar la captura de CSV.

# JCBV-Better Visuals · informe técnico 1.0

## Qué se comprobó

La inspección local abarcó el ejecutable x64 de Unity 5.6.5p4, sus ensamblados Mono, la escena level2, los objetos serializados de globalgamemanagers.assets y el código y DLL de JC Mods 2.4. Los hallazgos siguientes describen archivos, métodos y parámetros. La apariencia perceptiva sigue pendiente de una sesión jugable.

- El renderizador integrado usa uSkyManager, TheForestAtmosphere, Sunshine, SetupAdvancedFoliageShader (AFS), el sistema oceánico Ceto y UnityEngine.PostProcessing. El objeto de cámara 9994 tiene ruta 3 de renderizado diferido en el recurso serializado y enlaza el perfil Post_High 32952. La cámara 13968 enlaza Post_VR_High 32954 y la 10476 usa Post_Inventory 32953. Existen cámaras y perfiles separados para menú y otras escenas.
- uSkyManager en level2 figura activo con SkyUpdate y LinearSpace activados. La exposición del cielo es 0.84, Rayleigh 2 y Mie 0.16. Los valores serializados de longitud de onda son entradas de una función con SkyTint. El código usa el coeficiente ya calculado por Unity para evitar interpretarlos como la distribución espectral final.
- TheForestAtmosphere actualiza la luz direccional y la luna, la niebla y la sonda ambiental mediante armónicos esféricos. De día, el RGB de cielo es aproximadamente (0.206, 0.206, 0.206), el del horizonte (0.169, 0.153, 0.129) y el del suelo (0.213, 0.206, 0.193) antes de otros factores. El rebote inferior puede competir con el cielo, especialmente en objetos en sombra. Es una hipótesis visual basada en los datos. El color real también depende del material, la orientación, las sombras y el clima.
- ImageEffectOptimizer interviene en la exposición, LUT de usuario, antialiasing y oclusión. Post_High lleva gradación y la curva Neutral. El espacio de salida y HDR pueden cambiar según la cámara y el equipo. JCBV comprueba activeColorSpace e isHdr al generarse la LUT. El diagnóstico opcional registra la ruta efectiva. Respeta ajustes de gamma y efectos desactivados.
- Se encontraron shaders empaquetados y parámetros administrados. No se localizaron fuentes de shader editables de estos efectos. Se modifican los datos enviados a los shaders existentes. No se sustituyen archivos de shader ni se requieren texturas propias. No se añade ninguna cámara, RenderTexture, blit, paso de pantalla completa, lectura de GPU ni solicitud de reconstrucción de LUT.

## Técnicas implementadas

Cada fila corresponde a código real en **Codigo/Luz.cs**. **Codigo/Enlace.cs** conecta esos cálculos con el juego. **Codigo/Ajustes.cs** limita los controles de **JCBV.ini**. El coste de CPU aislado se desglosa en PRUEBAS.md. Los beneficios visuales son objetivos que deben contrastarse en el juego.

| Método y problema | Solución y beneficio buscado | Coste previsto, riesgo y siguiente prueba |
|---|---|---|
| Frame y Build. Transiciones incoherentes entre cielo y luz | Altura firmada de luz solar, cobertura nativa, lluvia amortiguada y fundido caveAmt. Las curvas cúbicas suavizan el paso por el horizonte. Los consumidores reutilizan el estado. | Una actualización por cuadro de atmósfera. Según el orden de Update, algún consumidor puede usar el estado del cuadro anterior. Revisar tormentas y entradas en cueva. |
| Rayleigh, Mie y Sky. Cielo saturado o plano | Ajuste de proporciones RGB de dispersión sobre el coeficiente base, conservando el verde como referencia. Se reduce el cromatismo con cobertura y se modula la bruma. uSky conserva su fase, gradiente, disco y movimiento. | Aritmética escalar en CPU. Reutiliza un vector de cada getter localmente. Validar horizonte y cénit en montaña. Un modelo distinto de cielo requeriría validar los shaders empaquetados. |
| Zenith, Horizon y Earth. Poca separación vertical de la luz | Redistribución cromática y de energía en los colores que alimentan RenderSettings.ambientProbe. Más cielo frío, rebote inferior más moderado y horizonte intermedio. Se comparte el valor de las cuatro direcciones laterales. | Tres colores por actualización de sonda. Conserva las contribuciones direccionales, de sol y rebote nativas. Vigilar pérdida de detalle en follaje denso y madera. |
| Sun, Direct, Moon y NightSky. Luz directa demasiado uniforme | Variación continua del equilibrio RGB con altura y nubosidad. El sol bajo recibe más calidez y el mediodía menos intensidad. Se conserva la atenuación meteorológica original. La rama nocturna limita el azul y nunca escala la luz lunar por encima del valor de partida. | Unas multiplicaciones antes de enviar valores. No se modifica la posición de los astros, el reloj ni los mapas de sombra. Revisar la conmutación nativa entre sol y luna. |
| Fog, Haze y Clouds. Diferencias entre horizonte, nubes y terreno | Recalibración del color de dispersión antes de Sunshine, del parámetro InscatteringIntensity en material y global, y del color de cielo recibido por DistanceCloud. La lluvia reduce el cromatismo. | Reutiliza la niebla nativa y su textura existente. Sin cambios de distancias ni recuento de partículas. Revisar bandas en costas y siluetas con lluvia. |
| Leaf y Specular. Translucidez y brillo de hojas | Ajuste de _AfsTranslucencyColor y _AfsSpecularReflectivity en la inicialización AFS. Conserva alfa, recorte, normales, mapas de terreno, viento y densidad. Ambos caminos de espacio de color respetan la conversión original. | Un ajuste por inicialización. Solo afecta a materiales que consumen esas variables. Validar el contraluz y el paso de mallas a billboards. |
| Reflection. Brillos del entorno que compiten con la iluminación | Atenuación de _SkyReflectionFinalColor ligada a altura y lluvia. Solo altera la contribución de cielo en materiales que la leen. Terreno y agua también reciben la iluminación general. | Un vector por InitMaterial. No altera reflejos planos de Ceto, calidad del océano ni WaterReuse. Revisar costa y roca húmeda antes de ampliar a materiales individuales. |
| Grade y Apply. Blancos duros y verdes dominantes | Se cambia la copia local de Settings durante GenerateLut. Neutral ajusta entrada y nivel de blancos únicamente si la cámara ya usa Neutral en HDR lineal. Se conservan los controles de negro. El mezclador verde mantiene la suma de su fila y se ajustan suavemente saturación y contraste. | Se aprovecha la LUT existente sin invalidarla por cuadro. Solo Post_High y sus clones previstos. No se fuerza ACES, HDR o el componente de color. Contrastar nieve, piel, fuego y negros. |
| Exposure. Cambios intensos al pasar del sol a la sombra | Corrección diurna en EV, antes del exponencial de Prepare, solo para la cámara principal. Está ligada al sol y clima, sin lectura de luminancia ni dependencia del centro de la mirada. En Lite son hasta unos −0.094 EV al mediodía despejado con los ajustes iniciales. | Una suma y comprobación de cámara. No sustituye la adaptación original. Revisar apertura de inventario y entradas en cueva. |

## Límites y decisiones

La variación de visibilidad en sombras procede de la luz ambiental y directa. Sunshine conserva cascadas, filtrado y distancia. Se conservaron el antialiasing configurado y la oclusión existente. No se encontró fundamento para añadir otra oclusión, cambiar PCF, forzar TAA, sustituir la curva por ACES o crear otra LUT atmosférica. Son candidatos para pruebas posteriores si las capturas muestran un problema concreto.

En cueva profunda la contribución atmosférica exterior se anula. El ajuste común de la LUT de Post_High y los parámetros AFS estáticos siguen presentes donde esos materiales o perfil se usen. No se modifican antorchas, linterna, duración de batería, alcance, comportamiento de enemigos, inventario, clima, red ni archivos de guardado. JCL conserva sus ajustes. No se ha validado VR ni multijugador. El cambio de gradación no se aplica al perfil VR, aunque el mundo comparte iluminación.

## Compatibilidad con JCBP-Better Performance

El enlace usa 23 llamadas en 15 métodos de Assembly-CSharp.dll. El instalador genera una copia y comprueba las firmas, saltos y alturas de pila antes de activar el resultado. JCBP ya interviene en Update de TheForestAtmosphere y en propiedades AFS. JCBV identifica campos y consumidores comprobados sin sustituir el método ni restaurar las búsquedas de cadenas que JCBP eliminó. Mantiene las llamadas JCPlay y los identificadores de shader. Las optimizaciones de agua, bloom, sombras y texturas temporales de JCBP quedan bajo su control.

| Entrada | Resultado |
|---|---|
| The Forest sin suite | Instalación, segunda instalación, perfiles, validación y retirada verificados en copia. |
| JC Mods 2.4 con JCBP desactivado | Enlace, JIT de prueba y detección de la base sin rendimiento verificados. |
| JC Mods 2.4 con JCBP activo | Enlace, JIT de prueba, desactivación y reactivación de JCBP, desinstalación y restauración de la suite verificados en copia. |

**Archivos de instalación.** Se añade TheForest_Data/Managed/JCBV.dll y se sustituye TheForest_Data/Managed/Assembly-CSharp.dll por el resultado local. En la suite 2.5 verificada también se adapta JCMods/Gestionar.ps1 para distinguir la base original de la copia con JCBV y reenlazarla antes de cada cambio de JCBP. La copia del gestor y las bases se comprueban por SHA-256 en Respaldo. El gestor vuelve a su contenido original al quitar JCBV. Los archivos JCForest.dll, JCBP.ini y Opciones.ini permanecen intactos durante la instalación de JCBV. Validar.ps1 de JCBP 2.5 comprueba ahora la base guardada aunque JCBV esté activado. Ejecuta también Validar.cmd de JCBV para verificar el enlace visual.

Los resultados anteriores son de archivos, pruebas de código y procedimientos del gestor. Queda por validar la carga en Mono de Unity, el comportamiento de cada material en pantalla y el coste en la GPU integrada.
