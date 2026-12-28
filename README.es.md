# MouseGuard

[English](README.md) · [Русский](README.ru.md) · **Español**

¿El cursor choca con una pared invisible después de salir de un juego o una aplicación? MouseGuard comprueba si Windows sigue limitando el cursor a un rectángulo. Puede quitar el límite automáticamente o mediante un atajo de teclado.

**[Descargar MouseGuard.exe](https://github.com/ksandorx/MouseGuard/releases/latest/download/MouseGuard.exe)** · [Todas las versiones](https://github.com/ksandorx/MouseGuard/releases)

Windows 10 y 11 · .NET Framework 4.8 · Sin instalación ni permisos de administrador

![Panel de estado de MouseGuard con tres contadores](docs/status-es.png)

## Primeros pasos

1. Guarda `MouseGuard.exe` en una carpeta permanente y ejecútalo. El archivo no tiene firma digital. Puedes comparar su hash SHA-256 con el publicado en las notas de la versión o compilar el código fuente.
2. Busca la marca verde junto al reloj. Si no la ves, abre los iconos ocultos. Haz clic con el botón izquierdo para ver el estado o con el derecho para abrir los ajustes, pausar la protección o salir.
3. Si no puedes llegar al icono, pulsa **Ctrl+Alt+F9** para liberar el cursor. Si el atajo ya está en uso, MouseGuard prueba **Ctrl+Alt+Mayús+F9**. La ventana muestra el atajo disponible.
4. La aplicación usa el idioma de Windows. Si no está disponible, utiliza el inglés. Puedes cambiarlo al instante en **Idioma**, en la ventana o en el menú del icono. El inicio automático es opcional y viene desactivado.

## [101 idiomas](docs/LANGUAGES.md) y dos modos extra

Abre **Idioma** desde la ventana o el menú del icono. Busca por nombre local, en inglés, en ruso o por código. Prueba con `eo` para ver el esperanto. **Intro** confirma la selección, **Esc** la cancela y **Windows** restaura el idioma del sistema.

En el modo **Pirate** puedes echar el ancla para pausar la protección. **Emoji** sustituye casi todo el texto por símbolos. El menú del icono siempre muestra la palabra **Language** para que puedas volver a tu idioma.

Los idiomas están incluidos en el programa y funcionan sin conexión. No todas las traducciones han pasado por una revisión de hablantes nativos. [Agradecemos las correcciones](docs/LANGUAGES.md#contributing).

## Cómo funciona

- MouseGuard vuelve a comprobar cada límite persistente antes de quitarlo. La ayuda automática espera mientras arrastras, usas menús o una aplicación captura el ratón. También espera si detecta una ventana a pantalla completa o si el cursor está oculto. La liberación manual sigue disponible.
- La ayuda para el cursor atascado viene activada. Si el ratón sigue enviando movimiento en una dirección y el cursor se queda quieto dentro de la pantalla, MouseGuard puede desplazarlo hasta 12 píxeles por eje. Desactiva esta opción si solo quieres comprobar los límites.
- Se respetan los bordes físicos de la pantalla. La aplicación no lleva el cursor al lado opuesto, no cambia la sensibilidad ni restablece una conexión inalámbrica perdida. Si una aplicación necesita limitar el cursor, pausa la protección desde el menú.

## Comprobar la señal

Mueve el ratón con la ventana de estado abierta. Si el indicador no responde, comprueba el sensor, la pila y el receptor USB. El contador de desconexiones registra las retiradas de dispositivos detectadas por Windows. Una pérdida breve de señal puede pasar inadvertida. El icono naranja indica que la supervisión está limitada o que una aplicación ha capturado el cursor. El gris indica una pausa.

## Privacidad y desinstalación

MouseGuard procesa el movimiento en memoria y mantiene los contadores durante la sesión. No guarda la trayectoria, no intercepta las pulsaciones del teclado ni usa la red. Windows gestiona el atajo global.

Sal de la aplicación antes de sustituir el archivo. Para desinstalarla, desactiva el inicio automático, selecciona «Salir» y elimina el EXE. Las preferencias se guardan en `HKCU\Software\MouseGuard`. El inicio automático utiliza el valor `MouseGuard` de `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

## Compilación y pruebas

En Windows con .NET Framework 4.8, abre PowerShell en la carpeta del proyecto y ejecuta `.\build.ps1`. El script usa el compilador de C# incluido con .NET Framework y ejecuta las pruebas sin descargar paquetes. Las pruebas no mueven ni limitan el cursor.

Si detectas un fallo, indica tu versión de Windows, la disposición de los monitores, la aplicación activa y qué contador cambió. Omite los datos personales.

[Licencia MIT](LICENSE) · © 2026 ksandorx
