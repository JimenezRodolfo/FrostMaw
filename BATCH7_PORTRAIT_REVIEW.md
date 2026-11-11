# Batch 7 — retratos y preparación completados

**7.0 y7.1 terminados.** Autorización de cierre, correcciones e importación: «ok termina el7.0 y7.1 con las correciones que tengas que hacer». El paso 7.2 también está completado; consulta `BATCH7_ICON_REVIEW.md`. Los pasos 7.3–7.6 siguen pendientes.

## Retratos finales

Doce PNG, explorador y cinco NPC, con expresiones neutral/diálogo. Contornos negros gruesos, colores vivos y rostros suaves de la revisión2. Se mantienen las nueve generaciones válidas de la revisión3 y se completan ambas variantes de la cartógrafa y el diálogo de la herrera mediante GPT integrado. **No quedan placeholders en el conjunto final.** Las versiones anteriores se conservan.

Galería: **http://127.0.0.1:55544/final/review.html**. Archivo persistente: `Tools/AssetWork/Batch7/final/review.html`. Doce enlaces PNG verificados HTTP200. Prompts, informes, procedencia, manifiesto y QA en esa carpeta. La autorización actual permitió retomar los tres pendientes; los fallos anteriores permanecen en los informes históricos.

Importados en `Assets/_Project/Sprites/Portraits/`. La biblioteca `Assets/_Project/ScriptableObjects/PortraitLibrary.asset` mantiene el orden explorador, mercader, herrera, sastre, cartógrafa, anciano. `PortraitDialogueController` cambia sprites sin modificar las reglas de comercio o diálogo. El explorador queda disponible en la biblioteca; los cinco NPC usan sus propias parejas en el panel compartido.

`Tools > Abyss > Bind Generated Assets` conecta los retratos de 7.1 y los iconos de 7.2. Actualiza escenas/prefabs y referencias del catálogo de forma idempotente. `BatchSceneBuilder` también conecta el arte automáticamente al reconstruir. La conexión de modelos prevista en 7.6 sigue pendiente.

## Preparación local

sprite-gen3.5.0 funciona en `.venv` con la sesión GPT confirmada. Sin API de pago ni cambios en preferencias guardadas. Las skills originales permanecen intactas.

Pixel Snapper local carece de `SKILL.md`: es un checkout Rust con README. Se leyó su documentación y se habilitó la distribución WebAssembly oficial, ejecutada localmente con Node y sin subir imágenes. Worker y WASM originales en `Tools/AssetWork/Tooling/pixel-snapper-wasm/`; procedencia y hashes en `Tools/AssetWork/Batch7/setup_complete_report.json`. Prueba real PASS: PNG RGBA con16 colores y transparencia. La instalación CLI Rust no se completó: descarga detenida y faltan prerrequisitos MSVC; se sustituyó por la ruta WASM funcional.

Los retratos conservan su resolución y alpha originales. Pixel Snapper se utiliza en los iconos del paso 7.2, sin pixelizar los retratos Neo-Cartoon.

## Validación

Unity6000.0.85f1, copia aislada: compilación C# sin errores ni advertencias del proyecto; build acumulativo y validación heredada PASS; conexión repetida sin duplicados ni cambios de GUID. PlayMode3/3 y Editor4/4. Doce PNG RGBA1254x1254 distintos, parejas de expresión distintas y transparencia verificada. Artefactos entregados y verificados mediante hashes. No se ha repetido toda la batería histórica.

Pruebas manuales: `BATCH7_PLAYMODE_CHECKLIST.md`. Sigue pendiente la valoración artística habitual de algunos rellenos con variación leve y de la pequeña marca de hollín de la herrera; no impide el cableado o la alternancia de expresiones.

Commits sugeridos: `feat(batch7): 7.0 prepare local generation and pixel snapper pipeline`; `feat(batch7): 7.1 import and wire final cartoon portrait expressions`.
