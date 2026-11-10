# Batch 6 — pruebas en Play Mode

1. Fuera de Play Mode, ejecuta `Tools > Abyss > Build Batch 6 Playable` y después `Tools > Abyss > Validate Project`.
2. Abre `Assets/_Project/Scenes/Batch6_Heartbeat.unity`, pulsa Play y continúa desde el menú.
3. La consola se abre/cierra con **F1**. Los comandos siguientes requieren Editor o Development Build. Cierra la consola para recuperar el movimiento.

## Preparación rápida

- `resonance all`: completa los puntos pendientes del árbol. Aprende las habilidades junto al santuario del Hub; no se desbloquean automáticamente.
- `teleport 6`: entrada de la última capa. Espera a que termine la carga del terreno.
- `endgame`: plataforma del Guardián, cerca de -3000 m. No mata al jefe ni completa el final.
- `god`: alterna invulnerabilidad. Úsalo para recorrer el mundo; desactívalo para comprobar daño, desgaste y muerte.
- `set health 100` y `set stamina 100`: restauración para pruebas.
- `give crystal_sword 1`: arma de prueba; selecciónala con **R**. Clic derecho / RT ataca; clic izquierdo / LT sigue reservado para agarrarse.
- Libera al menos 3 kg de mochila en el alijo antes de concederte armadura o materiales.

## Latido y oscuridad — 6.1

- En el Hub no hay pulsos. En Capa 6, escucha el doble golpe y observa la luz pálida periódica. Valores iniciales: ciclo de 2,4 s; pico de 0,6 s.
- Sin **Sincronía Cardíaca**, el indicador permanece oculto. Aprende la habilidad: aparece el anillo en Capa 6; rojo durante el pico, pálido entre pulsos.
- Abre pausa: pulso, IA y movimiento se detienen. Reanuda: continúan desde su fase anterior.
- El viñeteado de oscuridad aparece en Capa 6. Efectos reducidos desactiva ese viñeteado y la expansión del anillo; conserva el indicador legible.
- Vuelve al Hub: desaparecen pulso e indicador, aunque conserves la habilidad.

## Vibración y cazadores ciegos — 6.2 / 6.3

- En la entrada de Capa 6 hay dos cazadores sobre una plataforma conectada al campamento.
- Permanecer quieto y visible no inicia persecución. Caminar/correr cerca, saltar, minar con pico o atacar sí emite vibración. Un golpe que no acierta también hace ruido.
- El enemigo investiga **el último lugar ruidoso**. Cambia de lugar en silencio: no debe seguir tu posición actual por vista.
- Pasados unos 5 s sin nueva vibración, pierde esa referencia. Los enemigos de otra profundidad no se activan.
- **Ctrl** reduce ruido. Paso Amortiguado reduce pasos/escalada un 40%; no reduce minería ni ataques. La armadura reduce todas las fuentes.
- Repite la aproximación durante el pico: el radio del ruido se multiplica por 3. Entre pulsos puedes acercarte más sin alertar.
- Observa el círculo de ataque: el impacto llega después del aviso. Sal del círculo silenciosamente: el golpe debe caer en el lugar anunciado.
- Los cadáveres tienen recursos finitos. Alejarse y volver no resucita al enemigo ni rellena los recursos extraídos durante esa sesión.

## Armadura Silente — 6.4

- Fabrica las cinco piezas con pieles alfa y fragmentos de cristal, junto a un campamento o en la ciudad. Deben verse ingredientes, receta y reparación en la UI existente.
- Para conceder piezas de prueba: `give silent_head 1`, `give silent_torso 1`, `give silent_legs 1`, `give silent_boots 1`, `give silent_gloves 1`. Equipa cada una desde inventario.
- Conjunto inicial completo: **Calor 60**, impermeabilidad 100%, amortiguación 75%, defensa 30 y peso 2,5 kg. Botas aportan 35% de amortiguación; pantalón 25%; las otras piezas, 5% cada una.
- Con las cinco piezas intactas, la exposición al frío de Capa 6 debe ser 0.
- Por debajo del 25% de condición aparece la variante gastada. A 0, la pieza pierde sus estadísticas y mantiene su peso; el ruido aumenta inmediatamente.
- Repara: recupera condición, aspecto y estadísticas. Guarda en campamento, modifica equipo y carga: deben volver piezas, condición, habilidades y puntos guardados.

## Guardián — 6.3

- Ejecuta `endgame`. Deben cargar plataforma con orificio central y un Guardián de **450 PV**.
- Quieto o agachado a distancia, no te persigue por vista. Provócalo con pasos/ataques: investiga el origen audible.
- Combate con invulnerabilidad desactivada: daño físico consume salud y se reduce por defensa; arma pierde condición al acertar.
- Fase 2 al bajar a 66% de vida: aumenta velocidad/daño/radio y acorta aviso. Fase 3 al bajar a 33%: golpe de área más grande y aviso más breve. Deben aparecer notificaciones de fase.
- El círculo queda fijado al lugar anunciado. Esquiva antes del impacto. El Guardián no debe caer por el orificio.
- Al vencerlo: desaparecen colisión/aviso/barra y aparecen recursos finitos. Volver a otra capa y regresar no lo resucita durante la sesión.

## Descenso final — 6.5

- **Ruta de sigilo:** deja al Guardián vivo y baja por el orificio central. El suelo alrededor debe sostenerte y el centro estar abierto.
- **Ruta de combate:** vence al Guardián y baja por el mismo orificio. No se requiere una llave ni activar un altar.
- Solo se completa el final al estar vivo y pasar estrictamente por debajo de -3000 m dentro del conducto. Llegar a -3000 exactos no basta.
- Se congela el juego y comienza una toma descendente de unos 6 s hacia el corazón luminoso, con texto localizado. El HUD normal se oculta.
- Después aparecen victoria y créditos. Escape no debe cerrar esta pantalla dejando al jugador sin control.
- Cambia ES/EN: título, texto, créditos y botones deben actualizarse.
- Pulsa **Volver al título** y continúa: reapareces a salvo en el Hub, con cámara, controles, mochila y progresión conservados. Este retorno no aplica muerte ni sobrescribe el perfil.

## Recorrido y regresión — 6.6

- Recorre Hub → capas 1–6 → conducto final. Usa campamentos, cuerdas y pitones; comprueba carga aditiva y ausencia de caídas a través de terreno pendiente.
- Inventario/equipo, fabricación, tiendas, santuario, combate, muerte/bolsa, guardado y carga mantienen el comportamiento del Batch 5.
- Prueba teclado/ratón y navegación de menús con mando, relación 16:9 y 21:9, pausa y efectos reducidos.
- Ejecuta el constructor otra vez: no duplica jugador, UI, cazadores ni jefe; conserva los ajustes existentes en ScriptableObjects.
- Modelos y audio son provisionales funcionales. Los recursos artísticos finales corresponden al Batch 7.

## Commits sugeridos por paso

- `feat(batch6): 6.1 heartbeat pulse audio and synchronized HUD`
- `feat(batch6): 6.2 action and traversal vibration emission`
- `feat(batch6): 6.3 blind hunters and phased guardian`
- `feat(batch6): 6.4 silent abyss armor and recipes`
- `feat(batch6): 6.5 final descent cinematic and credits`
- `feat(batch6): 6.6 cumulative endgame scene and validation`

## Validación automática completada

- Unity 6000.0.85f1, proyecto de validación aislado.
- Dos reconstrucciones acumulativas: identidad de escena, jerarquía y lista de escenas estables; validador heredado y de Batch 6 aprobado.
- Play Mode: **112/112** (92 anteriores y 20 de Batch 6); Editor: **4/4**.
- Sin errores ni avisos C# en la compilación final.
- Entrega verificada por SHA-256: **253** archivos de código/assemblies y **1401** recursos/configuraciones.
- Informes y manifiestos: `Tools/Validation/Batch6Final*`. Capturas: `Tools/Validation/Batch6FinalReview/`.
- No se ha iniciado el Batch 7.
