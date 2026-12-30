# JCBV-Better Visuals 1.5

## Perfil Bosque

Abre F6 y entra en **Luz** o **Sombras**. El botón **Perfil Bosque** selecciona Natural + y ajusta la exposición, la luz indirecta, las hojas y la bruma. También desactiva el resplandor y Aire limpio. Revisa los cambios antes de aplicar. **Deshacer** cancela todos los cambios pendientes del panel.

| Ajuste de F6 | Clave en JCBV.ini | Efecto |
|---|---|---|
| Calidez solar | Calidez | De 0 a 1. Aumenta el tono dorado en exteriores despejados. |
| Brillo de la bruma | BrilloBruma | De 0.65 a 1. Atenúa el color de la niebla y el halo solar. Mantén Aire limpio desactivado para conservar la bruma. |
| Intensidad de sombras | FuerzaSombra | De 0.60 a 1. Reduce el peso de las sombras solares de día. |
| Alcance de sombras | AlcanceSombra | 0 usa el perfil Motor. De 24 a 110 m añade un límite sin ampliar el alcance del perfil. |

Para controlar las sombras activa JCBP, elige un perfil Motor distinto de Anterior y activa las mejoras visuales. Con el juego abierto, **Aplicar al salir** espera al cierre y los cambios se ven en el siguiente inicio.

The Forest para Windows x64 · Unity 5.6.5p4 · compilación de Steam 20229486

**Natural Lite** es el perfil inicial para gráficos integrados. El sol, el cielo, la luz que rellena las sombras y la niebla comparten altura solar y clima. El mod usa los shaders y la tabla de color del juego. Mantiene la resolución de salida y las texturas. El perfil Motor regula varios alcances y transiciones. Ajusta el TAA existente y la resolución interna. La pantalla de diagnóstico permanece oculta hasta que la abras.

## Optimización del mundo en 1.5

Con JCBP activo, usa Motor 1 a 3 y un perfil visual activo. Para volver a las reglas anteriores de mundo pon Mundo=0 en JCBV.ini con el juego cerrado. El escalado tiene su propio control en F6. Los interruptores siguientes aceptan 0 o 1.

| Ajuste | Trabajo que reduce |
|---|---|
| HierbaVisible | Usa la consulta de celdas visibles del motor para la cámara principal. Omite el dibujo de hierba GPU en cuevas cerradas tras la transición y lo reanuda al salir. En FPS y Máximo deja de recibir sombras en celdas centradas a más de 64 y 46 m respectivamente. Reutiliza los seis planos de cámara del terreno cuando el motor admite rellenarlos. |
| DetalleLejano | Adelanta el cambio de modelo intermedio en árboles y arbustos. Mantiene el primer y último umbral de esas plantas. Adelanta el uso del modelo ligero y de la representación plana de tramos de pared. Pueden notarse las transiciones. |
| SolAdaptativo | En exteriores con la cámara casi inmóvil, Sunshine en modo de actualización continua puede conservar el mapa un cuadro. Respeta peticiones de refresco explícitas. |
| AguaAdaptativa | En el reflejo plano estándar de Ceto puede ahorrar una pasada de cámara, copia y desenfoque. Conserva la publicación de la textura. La opción WaterReuse de JCMods es independiente. |
| ObjetosLejanos | Corrige el margen derecho de la prueba visual de mutantes a más de 35 m, espacia las comprobaciones visuales de animales a más de 50 m y omite el limitador de velocidad en cuerpos ya dormidos. |
| FuegoLejano | Alterna por objeto el parpadeo de FireLight y FlickerLight a más de 40 m. |

El sol y el agua nunca reutilizan dos cuadros consecutivos. Se exige un dibujo previo con la misma cámara, textura y dimensiones. El movimiento de objetos puede verse con un cuadro de retraso. Si observas saltos, desactiva el ajuste correspondiente.

## Lectura del panel F8

- **P95 / cámara** muestra el percentil 95 del tiempo de cuadro en la ventana reciente y el intervalo medio entre los eventos previos al descarte y posteriores al renderizado de la cámara principal. Ese intervalo puede incluir esperas y trabajo de otros componentes. La carga exacta de la GPU requiere un perfilador externo.
- **Sol / agua**, **Hierba / fuego** y **Terreno / GC** cuentan las pasadas ahorradas, las omisiones de hierba en cuevas y de parpadeo lejano, las reutilizaciones de planos y las recolecciones de generación 0 desde la apertura del panel para GC. Los contadores de mundo se reinician con la atmósfera. Cero es normal si la escena carece del efecto.
- **Escalado** muestra el modo y el porcentaje activo. El modo dinámico descarta el peor cuadro aislado de cada intervalo, prueba un nivel inferior ante lentitud sostenida y deshace ese paso si la reducción media de tiempo es inferior o igual al 3 %. Pausa nuevos descensos 30 s en ese caso. El modo nativo sigue disponible con F9.
- Para comparar, utiliza el mismo punto de guardado y dirección de cámara durante 45 s en cada modo, con F10 apagado. Compara FPS, P95 y 1 % bajo en bosque, agua y cueva.

## Carga gráfica en F6 → Mods

Elige un perfil de carga gráfica con Rendimiento activado. Pulsa Aplicar cambios con el juego cerrado o Aplicar al salir y deja el panel minimizado hasta cerrar el juego. El perfil se aplica al iniciar una partida. F8 permite comprobar el perfil y los tiempos de cuadro.

| Perfil | Alcance de sombras | Cascadas de Unity | Hierba | Agua | Oclusión ambiental |
|---|---:|---:|---:|---|---|
| Anterior (0) | Del menú | Del menú | Del menú | Del menú | Como en 1.3 |
| Equilibrado (1) | 110 m | Hasta 2 | 128 m | Oleaje bajo | Como en 1.3 |
| FPS (2) | 76 m | Hasta 2 | 96 m | Oleaje bajo | Desactivada |
| Máximo (3) | 52 m | Sin división | 68 m | Plana | Desactivada |

Los alcances son máximos. Los tres perfiles nuevos evitan el render adicional de sombras lejanas y sustituyen el relieve POM del terreno por PM. Máximo también limita la densidad de hierba a 0,33 y reduce la resolución de las sombras. Pueden apreciarse cambios de sombra o de hierba a distancia. Si ves aparecer hierba demasiado cerca, usa Equilibrado. Para recuperar la configuración previa usa Anterior. El ajuste se guarda como Motor en JCBV.ini y requiere el enlace JCBV 1.5 con JCBP activo. Las preferencias del menú del juego permanecen intactas.

La luz indirecta diurna gana un poco de calidez y el sol produce sombras menos densas según la nubosidad. LuzEnSombras controla esta corrección. El cálculo conserva el fundido original según la altura. Las modificaciones de luz se anulan de noche y dentro de cuevas. La oclusión ambiental y los límites de carga siguen el perfil seleccionado también en interiores.

## Controles de imagen

| Tecla | En partida |
|---|---|
| F8 | Muestra los FPS del juego antes de interpolar. La fila Cámara indica la resolución interna y la de salida cuando FSR está activo. |
| F9 | Alterna entre resolución nativa y FSR 1 durante la sesión. Si hay errores de imagen, vuelve a nativa. |
| F10 | Inicia o detiene la interpolación experimental en ventana sin bordes a pantalla completa. Se detiene al cambiar de ventana o de tamaño. |

Los cambios persistentes se hacen en JCBV.ini con el juego cerrado. La configuración inicial usa Escalado=4. A 1600 × 900, los niveles 1, 2 y 3 procesan 1360 × 765, 1280 × 720 y 1120 × 630 respectivamente. El nivel 4 ajusta el nivel según el tiempo de cuadro. El 0 arranca a resolución nativa. Se requiere Direct3D 11. Los menús usan resolución nativa y el juego conserva su configuración de pantalla.

**TaaNitido=1** ajusta la nitidez y la mezcla temporal si TAA está seleccionado. **OclusionLigera=1** reduce el coste y la oscuridad de Amplify. **LuzEnSombras=1** recupera luz indirecta y transmisión en hojas. Pon 0 en un ajuste para omitirlo.

**PermitirF10=1** habilita el atajo. El proceso Fotogramas.exe solo se abre al solicitarlo. Usa la captura de ventana de Windows para procesar la imagen de The Forest en memoria. No guarda grabaciones ni envía imágenes. Windows puede mostrar un borde de captura. El HUD también se interpola, y los giros rápidos pueden producir estelas. Si aumenta el retardo o cae el rendimiento, vuelve a pulsar F10 o cambia de ventana. Los cuadros intermedios no aceleran la simulación del juego.

## Luz y rendimiento

El ajuste inicial reduce la luz directa, la exposición diurna y el halo al mirar hacia el sol. El aire se despeja de forma gradual al amanecer. Se conserva una contribución atmosférica con lluvia y se respeta la bruma de noche, en cuevas y bajo el agua.

Con el juego cerrado puedes cambiar tres opciones a la vez. Ambas conservan la corrección de luz del perfil Natural Lite.

| Archivo | Desenfoque de movimiento y bloom | Sombra lejana |
|---|---|---|
| Rendimiento.cmd | Desactivados en la cámara principal | Puede omitir un dibujo de cada dos cuando la vista es estable |
| Luz suave.cmd | Según el menú del juego, con el brillo del bloom atenuado de día | Frecuencia del juego |

Si ves saltos en las sombras, puedes cambiar solo **AlternarSombraLejana=0** en JCBV.ini. Los otros dos controles son **QuitarDesenfoque** y **QuitarBloom**. Cada opción acepta 0 o 1. El cambio se aplica al reiniciar el juego. Los controles del menú conservan sus valores.

## Pantalla de diagnóstico

Durante la partida pulsa **F8** para abrir o cerrar el panel. Con **Mayús + F8** alternas entre vista completa y compacta. Ese mismo atajo abre directamente la vista compacta si el panel estaba oculto. El juego sigue en movimiento y conserva el control del ratón. El panel se descarta al salir del mundo.

- Los FPS y los milisegundos son medias de intervalos de Unity en bloques de al menos 0,25 segundos. El 1 % bajo espera 100 cuadros y usa la media del 1 % más lento de los últimos 300, redondeando la cantidad de cuadros hacia arriba antes de convertirla a FPS.
- Cada barra recoge el intervalo más largo del bloque. La escala llega a 50 ms. El ámbar señala picos superiores a 33,34 ms y el rojo indica que superan los 50 ms. El gráfico conserva hasta 60 bloques.
- La vista completa incluye dimensiones en píxeles de la cámara, modo que comunica Unity, renderizado, HDR, memoria asignada por Unity, modelo de GPU, estado de JCBP, perfil JCBV, día, clima, coordenadas y cámara. Si falta el dato de memoria de Unity se indica solo la memoria administrada de Mono. Una ventana sin bordes puede aparecer como ventana.
- Funciona también con el perfil Vanilla y con Diagnostico=0. La pantalla no escribe capturas ni archivos. Al cerrarla se retiran el objeto y su pequeña textura. Para desactivar el atajo, cambia TeclaDebug a 0 en JCBV.ini con el juego cerrado. Se admiten F5, F7 y F8.

La fila Luz exterior muestra la corrección de exposición solicitada en EV. La fila Reutilizadas cuenta las invalidaciones de LUT evitadas y los dibujos de sombra lejana omitidos desde la última activación de la atmósfera. Los contadores pueden quedarse en cero cuando no se cumplen las condiciones.

Si actualizas manualmente desde una versión anterior, ejecuta primero Desinstalar.cmd de la versión anterior, conserva Respaldo, extrae la nueva carpeta y ejecuta Instalar.cmd. Recupera tus ajustes personalizados en el INI si corresponde.

## Uso

Cierra el juego antes de instalar, cambiar de perfil o desinstalar. Para una instalación desde el ZIP, extrae la carpeta **JCBV-Better Visuals** junto a **TheForest.exe** y ejecuta **Instalar.cmd** una sola vez. Si ya está instalado, **Estado.cmd** comprueba la DLL activa, la biblioteca y el respaldo. Conserva la carpeta completa mientras lo uses.

| Archivo | Resultado al iniciar el juego |
|---|---|
| Natural Lite.cmd | Mezcla de color al 72 %. Aire limpio y luz suave usan su propia intensidad. |
| Natural Enhanced.cmd | Mezcla del 100 % con las mismas rutas de renderizado. Pruébalo si el efecto de Lite te parece demasiado sutil. |
| Experimental.cmd | Añade una mezcla de verdes más fuerte y ajusta el recorte de blancos de Neutral en HDR lineal. Pendiente de validación visual. |
| Vanilla.cmd | Desactiva la intervención visual. Preserva JCBP y los demás mods, además de la reutilización matemática de valores idénticos. |
| Desinstalar.cmd | Devuelve la DLL exacta correspondiente al estado actual de JCBP, retira JCBV.dll y restaura el gestor 2.5 si se adaptó. |

Para comparar sin cambiar tus otros mods, usa **Vanilla.cmd** y **Natural Lite.cmd** con un reinicio entre ambos. Para medir el coste completo de los enlaces usa **Desinstalar.cmd**. No ejecutes Restaurar-original de JC Mods si solo quieres quitar JCBV. Esa acción también retira la suite de jugabilidad.

## Ajustes opcionales

Edita **JCBV.ini** con el juego cerrado. Los cuatro selectores de color cambian únicamente la línea Perfil. Los ajustes se leen una vez al iniciar. Un perfil desconocido o un archivo ausente desactiva los efectos. Los valores no numéricos vuelven a su valor predeterminado y los que exceden los límites se recortan. Utiliza punto decimal.

- AireLimpio=1 reduce la bruma diurna. LuzSuave=1 aplica toda la corrección de altas luces. Prueba 0.5 para reducirla a la mitad. ReutilizarLUT=1 evita recalcular el color al cambiar solo la exposición.
- Mezcla controla la intensidad. El apagado completo del pase de dispersión requiere la intensidad máxima y plena luz diurna. Cielo, Ambiente, Sol, Temperatura, Exposicion, Tonemapping, Color, Niebla, ColorAire, Nubes, Vegetacion, Reflejos y Noche aceptan de 0 a 1. Con 0 se anula la contribución directa del módulo. Los materiales todavía reciben la iluminación del resto del juego.
- IntensidadAmbiente va de 0.90 a 1.08. IntensidadSolar de 0.90 a 1.06. AjusteEV de −0.18 a +0.12 solo para exteriores diurnos.
- Contraste admite 0.96–1.04 y Saturacion 0.91–1.07. IntensidadNiebla admite 0.94–1.10 y afecta la dispersión. Transmision admite 0.85–1.15 en vegetación AFS. IntensidadReflejos admite 0.80–1.08 para la respuesta del cielo. IntensidadNocturna admite 0.90–1.00.
- Diagnostico=1 habilita una captura de tiempos de cuadro. Vuelve a 0 al terminar. Consulta **PRUEBAS.md**.

## Compatibilidad y seguridad de las copias

Se admiten el juego original exacto identificado en Reglas.ps1 y las variantes verificadas de JC Mods 2.5 con JCBP activo o inactivo. El instalador trabaja sobre una copia local, comprueba hashes SHA-256 y rechaza otras versiones. En un juego sin JC Mods no instala la suite. Si usas ambos, instala JC Mods primero. Los controles normales de JCBP siguen disponibles mediante su gestor.

La carpeta **Respaldo** contiene la DLL previa a JCBV con el nombre de su hash y, si corresponde, Gestionar.25.ps1.bak. No la elimines. Desinstala JCBV antes de actualizar la suite, verificar archivos de Steam o instalar otra modificación de Assembly-CSharp.dll. Si se interrumpe una operación, conserva Respaldo y las carpetas Etapa. Comprueba Estado.cmd antes de reintentar. Evita mezclar DLL de perfiles distintos.

## Contenido

- **INFORME.md** contiene la auditoría, los cambios técnicos, sus límites y la compatibilidad con JCBP.
- **PRUEBAS.md** recoge resultados, diagnóstico y comparación de escenas.
- **CAMBIOS.md** enumera las novedades de esta versión.
- **Codigo** contiene C# del mod, el enlazador y las pruebas. **Bin** contiene la biblioteca, el enlazador x64 y Mono.Cecil con su licencia. No se distribuyen binarios ni recursos originales de The Forest.
- **Compilar.ps1** genera una compilación de desarrollo independiente con .NET Framework y las referencias de Managed. Deja intactos Bin y la instalación. El compilador puede generar identificadores distintos. El instalador publicado valida únicamente los binarios probados. **Validar.cmd** utiliza una copia temporal y los valores de fábrica.
