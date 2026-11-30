# Paso 7.2 — iconos de inventario

Galería: http://127.0.0.1:55545/review.html. Copia persistente: `Tools/AssetWork/Batch7/icons/review.html`.

64 iconos pixel art de64x64:35 piezas de armadura y29 artículos. Contornos negros gruesos, colores vivos y sombras duras, siguiendo los retratos. Cada icono tiene transparencia binaria y una paleta compartida de hasta32 colores.

## Qué comprobar en Play Mode

Abre `Assets/_Project/Scenes/Batch6_Heartbeat.unity`, pulsa Play y continúa la partida.

- Pulsa **I**: los objetos del inventario deben mostrar sus iconos nuevos, con proporciones correctas y sin cuadrados de fondo o bordes borrosos.
- Arrastra un objeto: la imagen de arrastre debe coincidir con su icono y desaparecer al soltar o cancelar.
- Equipa y desequipa una prenda: inventario y ranura anatómica deben actualizar el icono correcto. Comprueba que las cinco ranuras conservan sus barras de durabilidad.
- Compara prendas de varios conjuntos: ciudad, Frostpine, resina, quitina, cristalino, cazador y silente. Cada conjunto tiene cinco piezas y una identidad visual propia.
- El conjunto inicial de ciudad debe parecer ropa cotidiana de una aldea fría: capucha, abrigo cruzado con faja, pantalones con cordón, botas cosidas y guantes completos. Comprueba que ya no aparezcan el gorro con pompón, las grandes hebillas o los guantes sin dedos del diseño anterior.
- Compara pico normal/improvisado, cuchillo, arco/lanza/espada, agua/antídoto, carne cruda/cocinada y las reliquias. Deben ser distinguibles por forma y color.
- Comprueba que ordenar, dividir pilas, consumir y comerciar mantienen su comportamiento. Este paso cambia arte y referencias de iconos; no modifica estadísticas, costes ni reglas de juego.
- Habla con un NPC: los retratos y sus expresiones deben seguir funcionando.

Si necesitas artículos para revisar, la consola de desarrollo admite `give <itemId> <cantidad>`. Ejemplos: `give crystal_sword 1`, `give silent_head 1`, `give bandage 2`. Usa una partida de prueba.

## Comprobación de Editor

- Selecciona un PNG de `Assets/_Project/Sprites/Icons/`: debe ser Sprite Single,64x64, Filter Mode **Point**, Compression **None**, sin mipmaps y con alpha.
- Ejecuta `Tools > Abyss > Bind Generated Assets` dos veces: debe conservar los mismos sprites y referencias.
- Ejecuta `Tools > Abyss > Validate Project`: sin errores.
- Reconstruir `Build Batch6 Playable` debe conservar los iconos finales, sin volver a los placeholders.

Informes de esta entrega en `Tools/Validation/Batch7IconValidation.txt`, `Batch7IconPlayMode.xml`, `Batch7IconEditor.xml` y `Batch7IconDelivery.json`. No se repite toda la batería histórica.

**Alcance: solo7.2. No se inicia7.3 ni se generan modelos3D.**

Commit sugerido: `feat(batch7): 7.2 add portrait-styled pixel inventory icons`.
