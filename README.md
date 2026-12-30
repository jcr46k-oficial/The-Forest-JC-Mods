![JC Mods para The Forest · Windows x64](docs/bosque.svg)

<div align="center">

**JC Mods 2.5 &nbsp; · &nbsp; Better Visuals 1.5 &nbsp; · &nbsp; The Forest para Windows x64**

Ajusta la luz del bosque, mejora el rendimiento y amplía tu mochila sin reemplazar el mapa ni el HUD del juego.

[![Descargar JC Mods en ZIP](docs/descargar.svg)](https://github.com/jcr46k-oficial/The-Forest-JC-Mods/archive/refs/heads/main.zip)

[Instalación](#instalación) &nbsp; · &nbsp; [Gestor](#gestor) &nbsp; · &nbsp; [Mods](#mods) &nbsp; · &nbsp; [Rendimiento](#rendimiento) &nbsp; · &nbsp; [Reversión](#reversión)

</div>

## Instalación

Necesitas **The Forest para Windows de 64 bits**, compilación de Steam `20229486`, y .NET Framework de 64 bits. Cierra el juego y el gestor antes de instalar.

> [!IMPORTANT]
> **Si ya usas Better Visuals**, ejecuta el `Desinstalar.cmd` de tu versión actual **antes** de sustituir su carpeta. Conserva tus archivos INI y las carpetas `Respaldo` y `Guardados`. Si el instalador rechaza la versión, comprueba la compilación del juego.

1. [Descarga el ZIP](https://github.com/jcr46k-oficial/The-Forest-JC-Mods/archive/refs/heads/main.zip) y extráelo. Abre la carpeta exterior y copia las seis carpetas que empiezan por **JC** junto a `TheForest.exe`.
2. Para una instalación nueva ejecuta **`JCMods/Instalar-todos.cmd`**. Si estás actualizando, usa `JCBP-Better Performance/Activar.cmd` para mantener tus opciones de mochila y comodidad.
3. Ejecuta **`JCBV-Better Visuals/Instalar.cmd`** para habilitar los ajustes de iluminación, el gestor en partida y el diagnóstico.
4. Comprueba los módulos con `JCMods/Estado.cmd`. Si quieres pantalla completa sin bordes, ejecuta `JCBS-Borderless Fullscreen/Activar.cmd` y deja marcada **Pantalla completa** en el juego.

<details>
<summary>¿Conservaste un JCBV.ini antiguo?</summary>

Compara el archivo con [la configuración incluida](JCBV-Better%20Visuals/JCBV.ini). Con el juego cerrado, añade las claves que falten. Usa `Mundo=1`, `Motor=2` y `Memoria=1` para probar las optimizaciones del mundo. Elige `Escalado=0` para resolución nativa o `Escalado=4` para FSR dinámico.

</details>

## Gestor

Pulsa <kbd>F6</kbd> en una partida o abre `JCMods/PanelJC.exe` con el juego cerrado. El gestor recuerda tus opciones y permite aplicar los cambios al salir.

<p align="center">
  <img src="docs/panel-0.png" width="32%" alt="Activación de mods y capacidad de la mochila">
  <img src="docs/panel-4.png" width="32%" alt="Pestaña Luz con los controles de sol, exposición y bruma">
  <img src="docs/panel-5.png" width="32%" alt="Pestaña Sombras con alcance y luz ambiental">
</p>

**Prueba el perfil Bosque.** En **Luz** o **Sombras**, pulsa **Perfil Bosque** y aplica los cambios. Tendrás luz solar cálida, sombras menos densas y niebla visible. Si el horizonte se ve demasiado blanco, baja **Brillo de la bruma**. Para aclarar los árboles, sube **Luz ambiental**.

| Atajo | Función |
| :-- | :-- |
| <kbd>F6</kbd> | Abre el gestor de mods. |
| <kbd>F8</kbd> | Muestra FPS, tiempos de cuadro y resolución interna. <kbd>Mayús</kbd> + <kbd>F8</kbd> cambia la vista. |
| <kbd>F9</kbd> | Alterna entre resolución nativa y FSR 1 durante la sesión. En partidas individuales también puede solicitar una copia local de JCAS. |
| <kbd>F10</kbd> | Inicia o detiene la interpolación experimental a pantalla completa sin bordes. Puede añadir retardo y estelas. |

## Mods

| Módulo | Qué puedes hacer |
| :-- | :-- |
| [**JCBP** · Better Performance](JCBP-Better%20Performance/Informe-2.5.md) | Reducir el trabajo de cámara, vegetación, sombras y posprocesamiento. |
| [**JCBV** · Better Visuals](JCBV-Better%20Visuals/LEEME.md) | Ajustar el cielo, la niebla, la iluminación, las sombras y el escalado. |
| [**JCMIC** · More Item Cap](JCMIC-More%20item%20Cap/LEEME.txt) | Ampliar 49 límites. Con 5× puedes llevar 50 palos sin bolsa y 25 unidades de dinamita. |
| [**JCQOL** · Quality of Life](JCQOL-Quality%20of%20Life/LEEME.txt) | Ver las fichas del inventario en 80 ms en lugar de 200 ms. |
| [**JCBS** · Borderless Fullscreen](JCBS-Borderless%20Fullscreen/LEEME.txt) | Jugar en ventana sin bordes y cambiar de aplicación con más facilidad. |

La [guía de la suite](JCMods/LEEME.txt) explica cómo ajustar la construcción, las transferencias rápidas, la linterna, la regeneración de recursos, los suministros de cuevas en solitario y las copias de partidas.

## Rendimiento

Para gráficos integrados, empieza con **Mods → Carga gráfica → FPS** e **Imagen → Escalado FSR 1 → Dinámico**. Si la imagen pierde demasiada nitidez, prueba **Calidad** o **Nativa**.

La última revisión corrige las pruebas de escalado interrumpidas por el inventario o la pérdida de foco. También reutiliza la textura de salida al cambiar la resolución interna y actualiza las sombras y los reflejos cuando cambia la proyección de cámara.

En una simulación de 300 cuadros, 3.300 consultas de vegetación necesitaron 300 accesos al gestor de detalle. Para medir el efecto en tu equipo, compara el mismo recorrido con F10 apagado y revisa el **1 % bajo** y el **P95** en F8.

[Cómo comparar en partida](JCBP-Better%20Performance/Banco-de-pruebas.md) · [Pruebas de JCBV](JCBV-Better%20Visuals/PRUEBAS.md) · [Historial de cambios](JCBV-Better%20Visuals/CAMBIOS.md)

## Reversión

Antes de reducir la mochila, guarda los objetos sobrantes en soportes y salva la partida en otra ranura. Cierra el juego.

- **Iluminación y panel en partida** · `JCBV-Better Visuals/Desinstalar.cmd`
- **Rendimiento** · `JCBP-Better Performance/Desactivar.cmd`
- **Ventana sin bordes** · `JCBS-Borderless Fullscreen/Desactivar.cmd`
- **Suite completa** · Retira primero JCBV y JCBS si están activos y ejecuta `JCMods/Restaurar-original.cmd`.

---

Proyecto independiente de la comunidad. El paquete incluye código fuente y herramientas de instalación con comprobaciones SHA-256. Requiere tu propia copia del juego.

[Mono.Cecil](JCMods/Codigo/Mono.Cecil.LICENSE.txt) · [AMD FidelityFX FSR 1](JCBV-Better%20Visuals/Codigo/RenderDX/ffx_fsr1.h) · [Volver arriba](#instalación)
