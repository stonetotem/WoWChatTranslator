<p align="center">
  <img src="assets/icon.png" width="128" height="128" alt="WoW Chat Translator" />
</p>

# WoW Chat Translator

Traductor de chat en tiempo real para **World of Warcraft**, ultraligero y 100% nativo para Windows 10/11, diseñado respetando las políticas de Blizzard.

## Características principales
- **Ultraligero y sin dependencias:** ejecutable nativo en C# (~132 KB, ~40–45 MB RAM, <1% CPU) usando el motor OCR integrado en Windows (`Windows.Media.Ocr`), sin Electron ni Python.
- **OCR adaptativo en tiempo real:** captura solo el rectángulo del chat, aplica *Frame-Skip* por hash de píxeles (0% CPU cuando el chat está quieto) y sustracción adaptativa de fondo para leer incluso sobre chat semitransparente.
- **Glosario de jerga WoW + Respuestas rápidas:** entiende abreviaturas del juego (`LFM`, `lust/bl`, `oom`, `omw`, `cr/br`, `kick`, `mb`, `rdy?`, etc.), sugiere respuestas contextuales en inglés listas para copiar y ofrece traductor inverso **ES → EN**.
- **3 motores de traducción:** modo gratuito sin API Key por defecto, soporte opcional para **Gemini API** y **Ollama local / OpenAI compatible**.
- **Ventana 100% translúcida:** texto contorneado estilo nativo de WoW, barra superior auto-ocultable al pasar el mouse, barra de escritura invisible hasta empezar a teclear y botón `▲` que pliega todo a un único botón flotante `💬▼` con contador de mensajes nuevos.
- **Máscaras raciales vectoriales:** elige en vivo entre **Tauren** (tótems), **Orco** (hachas cruzadas), **No-muerto** (calavera y huesos), **Cielonato** (nubes del Muro Celeste), **Troll** (máscara vudú y frascos mojo) o **Clásico**.
- **Personalización de letras:** tipografía, tamaño, negrita, grosor de contorno y color de texto con vista previa en vivo.
- **Control para transmisiones (Discord / OBS):** botón **`🎥` / `🚫`** (`Ctrl + Shift + S`) para mostrar u ocultar el overlay en pantalla compartida.

## Seguridad frente a Blizzard (EULA / ToS)
- **No lee memoria RAM** de `Wow.exe` ni inyecta código/DLLs.
- **No modifica archivos** del cliente de WoW.
- **Captura visual pasiva:** lee únicamente píxeles de la zona seleccionada (como un lector de pantalla o OBS).
- **Respuestas 100% manuales:** las respuestas sugeridas y traducciones ES → EN solo se copian al portapapeles para pegarlas manualmente en WoW (`Ctrl+V` + `Enter`).

## Compilar desde código fuente (Windows 10/11)
No requiere Visual Studio ni instalar SDKs adicionales; usa `csc.exe` incluido en Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -RunTest
```

Esto compila `WoWChatTranslator.exe` y ejecuta las pruebas automáticas de OCR, deduplicador, glosario y renderizado.

## Atajos globales
| Atajo | Acción |
| :--- | :--- |
| `Ctrl + Shift + L` | Activar/desactivar modo *Click-Through* (clics pasan a WoW) |
| `Ctrl + Shift + P` | Pausar/reanudar captura OCR |
| `Ctrl + Shift + H` | Mostrar/ocultar el overlay completo |
| `Ctrl + Shift + R` | Abrir y enfocar la barra de respuesta rápida (ES → EN) |
| `Ctrl + Shift + S` | Mostrar/ocultar en transmisiones (Discord / OBS) |
