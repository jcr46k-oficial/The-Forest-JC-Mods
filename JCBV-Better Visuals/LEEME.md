# JCBV-Better Visuals 1.1.1

The Forest para Windows x64 · Unity 5.6.5p4 · compilación de Steam 20229486

**Natural Lite** es el perfil inicial para gráficos integrados. El sol, el cielo, la luz que rellena las sombras y la niebla comparten altura solar y clima. El mod usa los shaders y la tabla de color del juego. Mantiene la resolución, calidad de texturas, densidad, distancias, sombras y ajustes de pantalla. La pantalla de diagnóstico permanece oculta hasta que la abras.

## Pantalla de diagnóstico

Durante la partida pulsa **F8** para abrir o cerrar el panel. Con **Mayús + F8** alternas entre vista completa y compacta. Ese mismo atajo abre directamente la vista compacta si el panel estaba oculto. El juego sigue en movimiento y conserva el control del ratón. El panel se descarta al salir del mundo.

- Los FPS y los milisegundos son medias de intervalos de Unity en bloques de al menos 0,25 segundos. El 1 % bajo espera 100 cuadros y usa la media del 1 % más lento de los últimos 300, redondeando la cantidad de cuadros hacia arriba antes de convertirla a FPS.
- Cada barra recoge el intervalo más largo del bloque. La escala llega a 50 ms. El ámbar señala picos superiores a 33,34 ms y el rojo indica que superan los 50 ms. El gráfico conserva hasta 60 bloques.
- La vista completa incluye resolución, modo que comunica Unity, renderizado, HDR, memoria asignada por Unity, modelo de GPU, estado de JCBP, perfil JCBV, día, clima, coordenadas y cámara. Si falta el dato de memoria de Unity se indica solo la memoria administrada de Mono. Una ventana sin bordes puede aparecer como ventana.
- Funciona también con el perfil Vanilla y con Diagnostico=0. La pantalla no escribe capturas ni archivos. Al cerrarla se retiran el objeto y su pequeña textura. Para desactivar el atajo, cambia TeclaDebug a 0 en JCBV.ini con el juego cerrado. Se admiten F5, F7 y F8.

Si actualizas manualmente desde 1.0 o 1.1, ejecuta primero Desinstalar.cmd de la versión anterior, conserva Respaldo, extrae la nueva carpeta y ejecuta Instalar.cmd. Recupera tus ajustes personalizados en el INI si corresponde.

## Uso

Cierra el juego antes de instalar, cambiar de perfil o desinstalar. Para una instalación desde el ZIP, extrae la carpeta **JCBV-Better Visuals** junto a **TheForest.exe** y ejecuta **Instalar.cmd** una sola vez. Si ya está instalado, **Estado.cmd** comprueba la DLL activa, la biblioteca y el respaldo. Conserva la carpeta completa mientras lo uses.

| Archivo | Resultado al iniciar el juego |
|---|---|
| Natural Lite.cmd | Mezcla del 72 %. Luz diurna algo más fría desde arriba, menos rebote del suelo y ajuste leve de altas luces. |
| Natural Enhanced.cmd | Mezcla del 100 % con las mismas rutas de renderizado. Pruébalo si el efecto de Lite te parece demasiado sutil. |
| Experimental.cmd | Añade una mezcla de verdes más fuerte y ajusta el recorte de blancos de Neutral en HDR lineal. Pendiente de validación visual. |
| Vanilla.cmd | Desactiva la intervención visual. Preserva JCBP y los demás mods, además de la reutilización matemática de valores idénticos. |
| Desinstalar.cmd | Devuelve la DLL exacta correspondiente al estado actual de JCBP, retira JCBV.dll y restaura el gestor 2.5 si se adaptó. |

Para comparar sin cambiar tus otros mods, usa **Vanilla.cmd** y **Natural Lite.cmd** con un reinicio entre ambos. Para medir el coste completo de los enlaces usa **Desinstalar.cmd**. No ejecutes Restaurar-original de JC Mods si solo quieres quitar JCBV. Esa acción también retira la suite de jugabilidad.

## Ajustes opcionales

Edita **JCBV.ini** con el juego cerrado. Los botones cambian únicamente la línea Perfil. Los ajustes se leen una vez al iniciar. Un perfil desconocido o un archivo ausente desactiva los efectos. Los valores no numéricos vuelven a su valor predeterminado y los que exceden los límites se recortan. Utiliza punto decimal.

- Mezcla controla todo. Cielo, Ambiente, Sol, Temperatura, Exposicion, Tonemapping, Color, Niebla, ColorAire, Nubes, Vegetacion, Reflejos y Noche aceptan de 0 a 1. Con 0 se anula la contribución directa del módulo. Los materiales todavía reciben la iluminación del resto del juego.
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
