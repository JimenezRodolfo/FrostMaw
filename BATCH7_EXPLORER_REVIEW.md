# Batch 7.3: explorador, manos y animaciones

52 huesos: 28 nuevos para los cinco dedos de cada mano (pulgar con dos falanges; los demás con tres). 6.345 triángulos, textura original de 2K y máximo cuatro influencias por vértice. Marcha con manos relajadas; carrera con mayor flexión de dedos, palmas hacia el cuerpo y balanceo de brazos más amplio.

Coste adicional: **0 créditos**. Los 20 anteriores corresponden al modelo y rig originales de Meshy.

## Ver el resultado

[Galería de manos y animaciones](http://127.0.0.1:55546/hand_revision/review.html): comparación anterior, ciclos de perfil y manos abiertas/relajadas/en agarre.

Archivo local: `Tools/AssetWork/Batch7/explorer/hand_revision/review.html`. Fuentes normalizadas Blender, FBX y GLB: `hand_revision/delivery/`. Copia previa de assets: `hand_revision/before/assets/`.

El vídeo de YouTube no pudo visualizarse: falló la consulta web, no había navegador disponible y la revisión automática rechazó ejecutar la herramienta de consulta con el motivo «blocked by policy». Esta animación interpreta la dirección atlética solicitada; no se presenta como reproducción del vídeo.

## Pruebas en Play Mode

Abrir `Assets/_Project/Scenes/Batch7_ExplorerReview.unity` y pulsar Play:

1. **Aspecto:** izquierda camina; derecha corre. Cabello rojo y textura completos; ningún material rosa.
2. **Dedos:** acercar Scene a ambas manos. Cinco dedos distinguibles; flexión ligera al caminar y mayor al correr. Revisar pulgares, nudillos, puntas o aplastamientos visibles.
3. **Muñecas:** palmas hacia el cuerpo; brazos alternados con las piernas. Revisar de frente y perfil que las manos no se retuerzan al cambiar de dirección.
4. **Apoyos:** observar talón, planta y punta durante diez ciclos. Sin hundimientos ni saltos de rodilla. Son clips in-place; la integración futura debe ajustar la reproducción a la velocidad de desplazamiento.
5. **Repetición:** ningún salto al terminar cada clip. Los personajes permanecen en su zona.
6. **Transición:** seleccionar `Explorer_Walk`, abrir Animator y cambiar `Speed` de 1 a 2 y volver a 1. Debe alternar Walk/Run sin perder la articulación de dedos.
7. **Ropa:** comprobar codos, entrepierna y bajo del abrigo. Aún no hay simulación de tela ni prendas intercambiables.

`Tools > Abyss > Prepare Explorer Preview` regenera material, controladores, prefab y escena. Guardar primero cualquier escena nueva sin nombre. El modelo todavía no sustituye al jugador de las escenas jugables.

## Validación

- Caminar32f/1,067s y correr20f/0,667s a30fps; muestreo de curvas a60Hz. Extremos coincidentes.
- Blender4.4.3: todas las falanges tienen pesos; sumas normalizadas, cuatro influencias máximo y torso inmóvil al probar solo los dedos. Manos y poses completas revisadas en renders.
- Malla deformada sin penetración del suelo en muestras cada cuarto de fotograma. Deslizamiento del apoyo plano:0,149mm/0,553mm compensando velocidades nominales0,801/2,25m/s; excluye transiciones de talón/punta.
- Escala de centímetros heredada corregida. Auditoría de superficie para juego sin errores ni advertencias; diferencia frente a las poses autoradas inferior a0,004mm.
- Unity6000.0.85f1: importación, rig, material, referencias,28 falanges con pesos y poses efectivas, deformación de malla, suelo y repetición. Evidencia: `Tools/Validation/UnityBatch7HandRevisionFinal.log` y `Batch7HandRevisionDelivery.json`.

Skills: `scenario-blender-rigging`, `scenario-blender-animation` y `scenario-blender-expert`, de [scenario-labs/skills](https://github.com/scenario-labs/skills), MIT. Instaladas globalmente; las herramientas del proyecto no se modificaron. La nueva skill de rigging estará disponible automáticamente en el siguiente turno.

Escalada, combate, criaturas y pasos posteriores siguen pendientes. No se avanzó fuera de esta revisión del jugador.

Commit sugerido: `feat(batch7): 7.3 articulate explorer hands and refine locomotion`
