# Batch 7.0 y 7.1 — comprobación en Play Mode

Abre `Assets/_Project/Scenes/Batch6_Heartbeat.unity` y pulsa Play. Continúa la partida desde el menú inicial. El paso 7.2 también está completado; sus pruebas están en `BATCH7_ICONS_PLAYMODE_CHECKLIST.md`. Los pasos 7.3 en adelante siguen pendientes.

- Habla con mercader, herrera, sastre, cartógrafa y anciano. Cada uno debe mostrar su propio retrato, con contorno negro grueso y colores vivos, sin el rostro geométrico anterior encima.
- Durante la aparición del texto debe alternar la expresión de diálogo. Al terminar o saltar la línea debe volver a neutral. La herrera y la cartógrafa ya tienen variantes nuevas; no deben mostrar los placeholders de la revisión3.
- Pulsa avanzar: primero completa la línea y después muestra la siguiente. El NPC y su ropa deben seguir siendo los mismos al cambiar de expresión.
- Cierra y vuelve a hablar con otro NPC. El retrato debe actualizarse inmediatamente, sin conservar el anterior, duplicarse ni teñirse con el color del tema.
- Cambia ES/EN desde los ajustes disponibles y vuelve al diálogo. Comprueba texto localizado y funcionamiento de avanzar. Las expresiones también deben funcionar con tiempo de juego pausado.
- Comprueba el panel a 1920x1080: retrato proporcional, transparencia limpia, cabeza visible y botones accesibles. La ventana es compartida con la tienda; comprar/reparar/confeccionar debe seguir funcionando.
- Fuera de Play Mode, ejecuta `Tools > Abyss > Bind Generated Assets` dos veces. Debe conservar una sola superficie `GeneratedPortrait` por diálogo y los doce sprites asignados. No requiere configurar el Inspector.
- Ejecuta `Tools > Abyss > Validate Project`: sin referencias faltantes.

## Verificación automática realizada

- Unity6000.0.85f1: compilación C# sin errores ni advertencias del proyecto.
- Build acumulativo y conexión repetida: PASS; GUID de biblioteca y jerarquía estables; validación heredada PASS.
- Play Mode: 3/3 pruebas focalizadas, incluidos identidad de los cinco NPC, expresiones, pausa, salto e idioma.
- Editor: 4/4 pruebas existentes.
- Doce PNG RGBA1254x1254 distintos; seis parejas neutral/diálogo distintas; transparencia y hashes verificados.
- Pixel Snapper oficial WebAssembly: prueba local PASS, salida RGBA con16 colores y transparencia. La salida de prueba no se importa como retrato ni como icono.

Informes: `Tools/Validation/Batch7PortraitValidation.txt`, `Batch7PortraitPlayMode.xml`, `Batch7PortraitEditor.xml` y `Batch7PortraitDelivery.json`. Son comprobaciones focalizadas; no se ha repetido toda la batería histórica de112 pruebas.

Galería final: http://127.0.0.1:55544/final/review.html. Copia persistente: `Tools/AssetWork/Batch7/final/review.html`.
