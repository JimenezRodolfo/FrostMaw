# Batch 4 — comprobación en Play Mode

Validación automática final: **63/63 PlayMode**, **4/4 Editor**, sin errores ni advertencias C#. Builder acumulativo ejecutado dos veces y referencias verificadas.

## Preparación
1. Ejecuta **Tools → Abyss → Build Batch 4 Playable** y después **Tools → Abyss → Validate Project**. Debe terminar sin errores ni referencias ausentes.
2. Abre `Assets/_Project/Scenes/Batch4_World.unity` y pulsa Play. Debe aparecer el menú principal; **Continuar expedición** debe mostrar el Hub y bloquear el cursor para jugar.
3. Comprueba la consola de Unity durante todo el recorrido: ningún error C#, excepción o referencia ausente.

## Menús y diálogo
- **Esc** en juego abre pausa: salud/hambre/sed y movimiento quedan detenidos. **Esc** vuelve a jugar. Con inventario/tienda abiertos, el primer Esc cierra esa pantalla.
- **I** abre mochila/equipo y su pestaña de fabricación. I no debe cubrir el menú principal ni la pantalla de muerte.
- En pausa prueba **Español / English** y **Alternar efectos reducidos**. El cambio de idioma actualiza textos; los efectos reducidos ocultan el feedback ambiental sin eliminar las penalizaciones de supervivencia.
- Busca los cinco nombres sobre los NPC del borde: Mercader, Herrera, Sastre, Cartógrafa y Anciano. Acércate y pulsa **E**.
- El retrato debe tener contorno/sombra y mover su expresión. **Saltar / seguir** primero completa el texto y después muestra el siguiente consejo. Cartógrafa/Anciano muestran información, sin botones comerciales activos.

## Comercio y equipo
- Mercader: compra agua y confirma que disminuyen las monedas y aumenta el inventario. Una operación sin monedas o espacio no debe quitar nada.
- Vende una reliquia: desaparece la pila completa y recibes monedas. Una reliquia extraída más abajo debe valer más. Las primeras extracciones y ventas grandes conceden Resonancia; mover una mochila o cargar la partida no concede premios adicionales.
- Cofre azul del Hub: contiene el set Frostpine, pieles y kits. Equipa sus cinco piezas desde I; el total de Warmth debe ser **100**. La ropa inicial suma **52**.
- Herrera: repara una herramienta y una pieza equipada dañadas. Cobra una vez y restaura su máximo real; una pieza ya intacta no debe cobrar.
- Sastre: confecciona una pieza y espera a que termine. Verifica ingredientes, resultado y estación; cancelar o alejarse de la estación antes de terminar no gasta ingredientes.
- Set de resina completo: **Warmth 60**, cada pieza **Waterproof 100%**. Mojado no reduce ese aislamiento. Set de quitina completo: **Heat Resist 80**. Su capucha intacta reduce la pérdida de visibilidad por arena; al romperse deja de hacerlo.

## Descenso rápido y clima
**F1** abre/cierra la consola de desarrollo. Escribe un comando y pulsa Enter; cierra F1 antes de interactuar. `teleport 0` vuelve al Hub; `teleport 1` … `teleport 6` llevan a una plataforma de campamento dentro de cada bioma. Espera a que cargue la colisión.

| Comando | Qué comprobar |
|---|---|
| `teleport 1` | Nieve/hielo, nombre/profundidad y frío. Con ropa inicial la exposición es aproximadamente 0.48: aumenta hambre, pero la hipotermia necesita perder más aislamiento. Quítate piezas para superar 0.5; Frostpine reduce la exposición. |
| `teleport 2` | Lluvia, estado Mojado, gotas en pantalla y coste adicional de escalada. La resina conserva su aislamiento. |
| `teleport 3` | Arena/calor, feedback cálido y sed ×2. Quitina reduce la exposición al calor; su capucha mejora visibilidad. La sed del desierto sigue siendo ×2. |
| `teleport 4` | Ambiente de cristales y bloom; un nodo de cristal consume el doble de durabilidad de pico. El nodo de entrenamiento está en la plataforma de entrada de la capa, 25 m por encima del campamento. |
| `teleport 5` | Cambio de ambiente, iluminación y profundidad. Criaturas/combate se implementan en Batch 5. |
| `teleport 6` | Oscuridad, nuevo nombre/profundidad y campamento. IA por vibración, jefe y final se implementan en Batch 6. |

- Comprueba frío y aislamiento fuera del radio cálido de una fogata fundada; puedes subir varios metros por su cuerda/pared para salir del radio. El calor del campamento puede ocultar la falta de abrigo.
- Cruza límites o usa los teleports varias veces: cambia el banner; cargan/descargan escenas de segmentos. No debe duplicarse el jugador ni faltar el suelo de destino.
- Al lado izquierdo de cada campamento profundo hay una reliquia propia de esa capa. Muévete hacia el extremo de la plataforma para que E seleccione el nodo en lugar de la fogata; usa un pico tier 1.
- En el extremo derecho de la selva hay resina (cuchillo) y en el de la caldera, quitina fósil (pico tier 1). Los nodos distantes no deben atraer el prompt ni conservar colisión visible. Su desgaste de cargas no se reinicia por subir y bajar dentro de la misma sesión.

## Campamento, muerte y recuperación
1. En una fogata pulsa E: debe fundarla/abrirla, encender el fuego, desbloquear su cuerda y establecer la reaparición.
2. Deposita y retira una pila en el almacén. Deben mantenerse cantidad, condición y profundidad; si falta espacio, ninguna parte pierde objetos.
3. **Cocinar / fabricar** abre la pestaña de recetas. Cerca de una fogata fundada hay calor adicional; al alejarte desaparece.
4. Con objetos en mochila y ropa equipada, usa `set health 0` en F1. Debe aparecer muerte, sin reaparición automática. Esc/I no deben cerrar esa pantalla.
5. Elige último campamento o refugio. Debes reaparecer con recursos restaurados y tu ropa, con desgaste adicional. La mochila queda en la posición de muerte; vuelve y recupérala con E. No debe poder recogerse dos veces.

## Guardado y carga
1. En el campamento guarda con objetos dañados, equipo, monedas y contenido en almacén. Cambia algo y pulsa **Cargar guardado**.
2. Deben restaurarse inventario, equipo/durabilidad, monedas/Resonancia, campamentos, almacenes, mochila perdida y posición/profundidad. Una carga repetida no duplica objetos ni recompensas.
3. Sal de Play, vuelve a entrar y usa **Cargar guardado** desde el menú principal. Abrir el Hub sin cargar no debe sobrescribir una partida existente.
4. Los nodos cosechados se conservan durante la sesión y el streaming; su agotamiento no forma parte del JSON y se reinicia en una nueva sesión de Play.

## Atajos opcionales para probar
- `set armor 20`: deja las piezas equipadas gastadas; `set armor 0` las rompe. Comprueba modelo gastado y pérdida de estadísticas, y después repara.
- Para probar recetas sin recolectar todo: `give resin 20`, `give chitin 20`, `give wolf_pelt 15`, `give wood 30`, `give quartz 30`. Deja espacio en la mochila; almacena prendas antiguas.
- `set hunger 100`, `set thirst 100`, `set health 100`, `set stamina 100`: restauran valores para continuar las pruebas.

El arte de NPC, retratos y objetos es provisional. El objetivo de este batch es verificar el bucle jugable; arte final, audio final, enemigos, habilidades gastables y jefe pertenecen a los siguientes batches.


