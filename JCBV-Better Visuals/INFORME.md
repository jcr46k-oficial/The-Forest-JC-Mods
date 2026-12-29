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
