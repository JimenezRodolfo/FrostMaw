# Batch 5: comprobación en Play Mode

Batch completo. Validación: **92/92 PlayMode**, **4/4 Editor**, sin errores ni warnings C#. Builder acumulativo ejecutado dos veces y referencias verificadas.

## Preparación y Resonancia

1. Ejecuta **Tools > Abyss > Build Batch 5 Playable** y **Tools > Abyss > Validate Project**. Abre `Assets/_Project/Scenes/Batch5_Wildlife.unity` y pulsa Play > **Continuar expedición**.
2. La expedición nueva empieza con **45 puntos de Resonancia**, suficientes para los 15 nodos con sus costes predeterminados: 1 + 2 + 3 + 4 + 5 por rama. El builder calcula el total real si editas los costes.
3. Si cargas una partida anterior, conserva sus puntos guardados. Para completar los que faltan: **F1**, escribe **`resonance all`**, Enter y cierra la consola. El comando no aprende habilidades ni altera las recompensas de reliquias.
4. Usa una partida de prueba. El guardado y la carga siguen siendo explícitos; los tests automáticos usan rutas distintas de tu partida.
5. Equipa el set Frostpine del cofre del Hub antes de combatir en la garganta. Para verificar daño o desgaste, deja `god` desactivado.

## Controles

| Acción | Teclado/ratón | Mando |
| --- | --- | --- |
| Atacar con el arma seleccionada | Clic derecho | Gatillo derecho |
| Cambiar lanza/arco/espada disponibles | R | D-pad derecha |
| Agarrar pared | Clic izquierdo | Gatillo izquierdo |
| Soltar pared | Q | Botón este |
| Cambiar herramienta de extracción | Rueda del ratón | Selección desde inventario |
| Interactuar / desollar | E | Acción de interacción configurada |
| Inventario / recetas | I | Select |
| Pausa / cerrar menú | Esc | Cancelar |
| Consola de desarrollo | F1 | — |

La herramienta y el arma se seleccionan por separado. Cambiar de lanza a arco no cambia el pico/cuchillo. Aparecen arma, condición y controles a la derecha de la barra rápida; el retículo indica dónde apuntas.

## Altar y habilidades

- El altar está a la izquierda del inicio del Hub. Acércate y pulsa E: tres ramas, cinco nodos por rama, conexiones, contador y descripción.
- Inspeccionar con ratón o teclado no gasta puntos. **Aprender** cobra una sola vez; exige el nodo anterior y puntos suficientes. Con los datos predeterminados, aprender todo deja 0 de los 45 puntos iniciales.
- Esc cierra y devuelve el control al juego. Comprueba navegación de teclado/mando, ES/EN, 16:9 y 21:9.
- Pulmones aumenta la capacidad de estamina un 20%; Resina reduce a la mitad el sobrecoste de hielo/lluvia; Impulso reduce el salto de pared un 35%.
- Con Descenso Rápido, mantén correr y abajo en una pared: desliza más rápido; aterrizar manteniendo apoyo no causa daño de caída. Soltarla vuelve a permitir caídas normales.
- Segundo Aliento recupera el 50% al agotarte escalando, una vez cada 5 minutos de expedición. Pausa detiene el enfriamiento; guardar/cargar conserva lo que falta.
- Metabolismo reduce hambre/sed un 20%. Manos de Herrero da +25% de máximo a nuevos objetos durables fabricados, incluidas armaduras; comprarlos o darlos con consola no aplica ese bono.
- Farmacología cura un 30% más con comida/medicina y detiene Hemorragia. Agua sola no la detiene.
- Golpe Preciso reduce a la mitad el desgaste de cristal. Maestría Chatarrera acumula el 30% de materiales al romper equipo; las fracciones y los materiales que no caben se conservan.
- Impacto Crítico añade 15% de daño cuerpo a cuerpo a fauna. Piel Curtida reduce 20% el daño de criaturas de capa 5.
- Ejecutor triplica ataques por la espalda o contra enemigos que no te han detectado y evita el desgaste de ese golpe. **Prueba desgaste antes de aprenderlo, o golpeando de frente a un enemigo que ya te detectó.** El muñeco no detecta: con Ejecutor aprendido, sus golpes no desgastan el arma.
- Paso Amortiguado y Sincronía Cardíaca se aprenden y guardan aquí; sus consumidores de vibración/latido corresponden a Batch 6.

## Combate y fauna

1. Empiezas con lanza y arco. El muñeco de práctica está en el Hub, a la izquierda del altar. Ataca: baja su vida y la estamina; acertar gasta durabilidad salvo Ejecutor. El intervalo de ataque impide golpear cada frame. Un golpe fallado gasta estamina, pero no durabilidad.
2. Pulsa R para el arco, apunta con el retículo y dispara. Debes ver flechas; suelo y paredes bloquean impactos. Las flechas de este playable son reutilizables, sin un objeto de munición consumible.
3. Las armas cambian a variante desgastada bajo 25%; a 0% no atacan. Fabrícalas de nuevo o repáralas con la herrera. La espada de cristal se fabrica en campamento/ciudad.
4. Usa F1 > `teleport 1` a `teleport 5`. Desde cada campamento, camina hacia el centro del pozo: hay una plataforma de combate conectada a la cornisa. No hay fauna en el Hub ni en capa 6 en este batch.

| Destino | Encuentro y resultado esperado |
| --- | --- |
| 1 | Lobo de escarcha y rapaz blanca: patrulla, alerta visible antes de perseguir, ataque y huida con poca vida. |
| 2 | Insecto gigante y acechador arbóreo: cobertura de emboscada; los ataques aplican Veneno. |
| 3 | Escorpión de roca y gusano de duna: ocultos bajo cobertura, emergen tras alerta; ataque radial de mayor alcance. |
| 4 | Gólem mineral lento, resistente y fuerte; murciélago sónico rápido que reduce temporalmente el movimiento. |
| 5 | Dos depredadores alfa florales: camuflaje, persecución rápida y Hemorragia. El nombre/vida permanece oculto mientras están camuflados. |

- Al recibir daño, debe aparecer flash y flecha desde la dirección del atacante. **Reducir efectos** los suprime; no deben cubrir menús.
- Tras matar, el enemigo deja de atacar y su colisión de combate se desactiva. Selecciona el **cuchillo** y pulsa E junto a cada recurso del cadáver para obtener carne y pieles. Los gólems requieren pico y dan fragmentos de cristal; los alfa dan piel de depredador.
- No puedes obtener la misma carga dos veces. Sube y vuelve a esa profundidad en la misma sesión: no deben revivir ni duplicar recursos. Los encuentros se reinician al iniciar otra sesión; el guardado no persiste la fauna.
- Al alejarte en profundidad, su plataforma/colisión y criaturas se desactivan; la zona de destino debe conservar suelo estable y no duplicar jugador/campamento.

Para revisar materiales rápidamente con F1: `give crystal_shard 12`, `give chitin 10`, `give apex_pelt 12` y `give resin 10`. Reserva espacio en mochila o usa el almacén del campamento; la sobrecarga reduce movilidad y aumenta el gasto de estamina.

## Sets y fabricación

| Set | Datos predeterminados y prueba |
| --- | --- |
| Cristalino T4 | Warmth 45; defensa base 65, +8 con 3 piezas y +12 adicionales con 5: total 85. Torso/guantes intactos reducen desgaste de cristal 25%/15%. Romperlos retira su protección y puede perder el bono de set. |
| Cazador ligero T5 | Warmth 40; peso 1,8 kg; 65% de resistencia a Hemorragia por piezas, +10% con 3 y +10% adicional con 5: total 85%. Romper una pieza conserva su peso pero pierde su protección. |

- Consigue fragmentos en el depósito del extremo derecho del campamento de capa 4 o en gólems. Consigue piel alfa en capa 5. Fabrica ambos sets desde campamento o sastre del Hub.
- Confecciona con Manos de Herrero: deben conservar su máximo aumentado al equipar, reparar, guardar y cargar.
- Prueba reparación de campamento (kit, mitad del máximo) y herrera (servicio completo). Comprueba intacto, desgastado y roto en las cinco ranuras.
- Cristalino y Golpe Preciso se combinan una vez cada uno. Con ambas piezas protectoras y esa habilidad, el coste de cristal es `coste de cristal × 0,6 × 0,5`.

## Guardado y regresión

1. Guarda junto a un campamento fundado con habilidades aprendidas, arco seleccionado y equipo desgastado. Sal de Play y carga explícitamente: puntos/nodos, arma seleccionada, máximos/condiciones, materiales pendientes y enfriamiento de Segundo Aliento deben mantenerse.
2. Comprueba que una partida de Batch 4 sigue cargando: seleccionará automáticamente un arma si la mochila contiene una, sin exigir el nuevo campo de selección.
3. Muere con objetos: elige último campamento/Hub, conserva ropa con desgaste, mochila en una bolsa recuperable, habilidades conservadas. Recupera la bolsa una vez.
4. Revisa pausa, inventario, comercio, cocina, clima y teleports con la guía de Batch 4.
5. La consola de Unity debe permanecer sin excepciones ni referencias ausentes.

Los modelos de criaturas y equipo son placeholders de gameplay; el arte final se trabaja en Batch 7. IA de vibración, latido, jefe y final pertenecen a Batch 6.
