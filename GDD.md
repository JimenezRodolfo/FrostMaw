# Echoes of the Frost Maw (Ecos de las Fauces Heladas)

Documento de Diseño de Juego (GDD) v2.0 · Unity 3D (URP) · Acción, supervivencia y extracción vertical en 3ra persona

## 1. Visión general

**Pitch.** Un cráter gigantesco se abre bajo una ciudad nevada de pinos. Los exploradores descienden 3000 m por un abismo vertical dividido en seis biomas, extraen reliquias, sobreviven al clima y a la fauna, y vuelven a escalar para venderlas y mejorarse. Al fondo late algo que nadie ha visto.

**Pilares de diseño.**

- **Verticalidad como identidad:** la coordenada Y define bioma, clima, riesgo y valor del botín.
- **Preparación antes que reflejos:** el equipo correcto para cada capa (abrigo, impermeable, ligero, silencioso) decide si sobrevives.
- **Riesgo y retorno:** cuanto más profundo extraes, más vale, pero más difícil es volver.
- **Todo se desgasta:** herramientas, armas y armaduras tienen durabilidad; reparar y fabricar es parte del bucle.
- **Cada capa enseña una regla nueva:** frío, humedad, calor, fragilidad, engaño y silencio.

**Plataforma:** PC (Windows) con mando y teclado. **Cámara:** 3ra persona. **Sesión típica:** una expedición de 30 a 60 min. **Duración total estimada:** 8 a 12 h.

## 2. Dirección artística

- **3D:** Stylized Low-Poly / Mid-Poly (referencias: Risk of Rain 2, Jusant, Valheim). Geometría facetada, flat shading con PBR estilizado y paleta vibrante por bioma. Entre 1.500 y 5.000 tris por asset; personajes hasta 8.000.
- **Personajes:** exploradores adolescentes y adultos jóvenes/veteranos, proporciones ligeramente estilizadas, equipo visible (mochila grande, pico, linterna, cuerda). Las armaduras cambian la silueta pieza por pieza.
- **2D (diálogos y HUD):** retratos Neo-Cartoon de alto contraste (bordes negros gruesos, cel-shading duro) con varias expresiones.
- **Iconos:** Pixel Art de 64x64 / 128x128 para inventario, equipo y estados.
- **Iluminación por capa:** nieve azulada (1), verde húmedo con niebla (2), naranja rojizo seco (3), cristal bioluminiscente con bloom (4), colores pastel engañosos (5), negro casi total con pulsos pálidos (6).

## 3. El mundo

Cilindro vertical de 3000 m. Escala: 1 unidad Unity = 1 metro. La profundidad es la coordenada Y negativa.

| Zona | Profundidad | Bioma y clima | Peligros y mecánica única | Recursos clave | Frío base (Warmth requerido) |
| --- | --- | --- | --- | --- | --- |
| 0. Ciudad de Escarcha (Frostpine Hub) | 0 a -50 m | Pinos gigantes y nieve perpetua en el borde del cráter | Zona segura, frío leve; tiendas, fogatas, forja, árbol de habilidades | Madera de pino helado, hierbas básicas | 30 |
| 1. Garganta de Escarcha | -50 a -300 m | Roca congelada, raíces nevadas, ventiscas | Hipotermia, hielo resbaladizo, lobos y aves rapaces blancas | Cuarzo de escarcha, carne magra, bronce antiguo | 100 |
| 2. Dosel del Deshielo | -300 a -700 m | Jungla vertical hiperhúmeda, lluvia y cascadas | +30% gasto de estamina en roca mojada; el abrigo se empapa; insectos gigantes y acechadores | Plantas medicinales raras, resina impermeable, ídolos de jade | 50 (más Waterproof) |
| 3. Caldera Árida | -700 a -1200 m | Desierto subterráneo, corrientes térmicas, tormentas de arena | Golpe de calor: Sed x2; visibilidad reducida; escorpiones y gusanos de duna | Quitina, núcleos solares, oasis escasos | Calor: Heat Resist 80 |
| 4. Cavernas de Resonancia | -1200 a -1800 m | Cueva de cristales bioluminiscentes | Paredes de cristal dañan el pico x2 sin mejora; gólems minerales y murciélagos sónicos | Cristales de éter, titanio, prismas de memoria | 40 |
| 5. Jardín Engañoso | -1800 a -2400 m | Pradera subterránea idílica | Sin penalización climática; depredadores alfa muy rápidos con sangrado severo | Néctar real, núcleos ancestrales, oro blanco | 30 |
| 6. El Pulso Oscuro | -2400 a -3000 m | Oscuridad abismal, venas que laten con luz pálida | Detección por vibración; criaturas ciegas y jefe final | Reliquias Abisales Primordiales | 60 |
| Descenso Final | menos de -3000 m | Fosa bajo el altar del jefe | Al vencer o evadir al Guardián se activa el final | Evento de fin de juego | n/a |

**Escala y recorrido.** Subir 3000 m a pie es agotador a propósito, pero se compensa con **anclajes y campamentos** (ver sección 5) y un **ascensor de reliquias** que se desbloquea por tramos. El mundo se construye en segmentos por capa con carga/descarga para mantener el rendimiento.

## 4. Bucle de juego

1. **Preparación en la ciudad:** vender reliquias, comprar y fabricar, reparar, equipar el set adecuado a la capa objetivo, gastar Puntos de Resonancia.
2. **Descenso:** escalar, plantar anclajes y fundar campamentos, gestionar estamina y vitales.
3. **Extracción:** minar, recolectar y cazar con herramientas que se desgastan.
4. **Decisión:** seguir bajando o volver con el botín; el peso de la mochila afecta la escalada.
5. **Retorno y venta:** el valor de las reliquias escala con la profundidad de extracción.
6. **Muerte:** se pierde la mochila en el punto de la caída (queda como bolsa recuperable) y se reaparece en la ciudad o en el último campamento. El equipo puesto se conserva con desgaste extra.

## 5. Locomoción y escalada

- **Movimiento:** caminar, esprintar, agacharse (sigilo), saltar, rodar.
- **Escalada libre** en superficies con layer Climbable. El salto en pared consume un bloque fijo de estamina, quedarse quieto consume poco y escalar bajo lluvia aumenta el drenaje.
- **Escalada en saliente (ledge):** subir al borde con animación y coste menor de estamina.
- **Caída:** el daño depende de la altura de caída; sin estamina se suelta la pared.
- **Anclajes y cuerdas:** pitones de escalada que se clavan en pared (consumibles) y permiten descanso sin gasto de estamina y un descenso controlado. Los **cuerdas fijas** permanentes cerca de campamentos acortan el regreso.
- **Campamentos:** fogata, cocina, guardado, punto de reaparición y almacén pequeño. Cada capa tiene lugares fijos posibles de campamento.
- **Peso:** la carga total (mochila más equipo) reduce velocidad y aumenta el drenaje de estamina.

## 6. Sistemas vitales y temperatura

- **Salud:** baja por daño, sangrado, sed en cero e hipotermia grave.
- **Hambre:** en cero limita la estamina máxima al 40%.
- **Sed:** en cero drena salud por segundo.
- **Estamina:** gastada por escalar, esprintar, saltar, combatir y minar.
- **Estados:** Sangrado (daño continuo, se cura con vendaje), Hipotermia, Mojado, Golpe de calor, Envenenado (insectos y antídotos).
- **Tick de 1 segundo** para todos los vitales y la exposición ambiental.

### Sistema de temperatura

Cada capa define un **Frío requerido** (ver tabla). El jugador suma **Warmth** de sus piezas equipadas.

- `exposicionFrio = max(0, fríoRequerido - warmthTotal) / fríoRequerido`.
- Exposición hasta 25%: sin efecto. De 25% a 50%: Hambre drena hasta x1.5. Más de 50%: se acumula Hipotermia (reduce estamina máxima y velocidad de recuperación). Al 100% de Hipotermia se pierde salud.
- **Mojado** (lluvia de la capa 2 o agua) reduce el Warmth efectivo un 30% salvo en piezas con Waterproof.
- Consumibles calientes (caldo, té de pino) y fogatas bajan la exposición temporalmente.
- En la capa 3 se aplica el espejo: **Heat Resist** de las piezas reduce el Golpe de calor.

## 7. Equipamiento y armaduras

### Ranuras

Cinco ranuras de armadura, más herramienta y arma en manos:

| Ranura | Función principal | Estadística secundaria |
| --- | --- | --- |
| Cabeza | Warmth, protección de golpes | Visión en tormenta (casco/máscara), resistencia a sed por calor |
| Torso | Mayor Warmth y defensa | Capacidad de carga (bolsillos y mochila) |
| Pantalones | Warmth, defensa a mordidas | Libertad de movimiento (reduce gasto al escalar) |
| Botas | Warmth, tracción | Agarre en hielo, amortiguación de vibración y caídas |
| Guantes | Warmth, agarre de escalada | Reducen el gasto de estamina al escalar, protegen del daño de cristal |

### Estadísticas de cada pieza (ArmorItemSO)

- **Warmth** (aislamiento térmico), **Waterproof** (0 a 100), **Heat Resist**, **Defense** física, **BleedResist**, **Grip** (agarre), **VibrationDampening**, **Weight**, **Durabilidad máxima**, **Tier**, **Set** y bono de set.
- **Durabilidad:** baja por golpes recibidos y por exposición dura (hielo, fuego). Bajo 25% cambia a modelo desgastado; en 0 se rompe y su bonificación se pierde hasta repararla.
- **Bono de set:** 3 piezas del mismo set dan un bono menor y las 5 un bono mayor.
- **Reparación:** en campamento con kit (mitad de eficacia) o en la forja de la ciudad (completa).

### Set de vestimenta de frío (primera implementación)

**Tier 0 – Ropa de la ciudad (Warmth total 52)**, comprable al inicio:

| Pieza | Nombre | Warmth |
| --- | --- | --- |
| Cabeza | Gorro de lana | 8 |
| Torso | Chaqueta acolchada | 18 |
| Pantalones | Pantalón de lana | 12 |
| Botas | Botas de cuero | 8 |
| Guantes | Guantes de lana | 6 |

**Tier 1 – Set Frostpine (Warmth total 100)**, fabricado con piel de lobo, madera de pino helado y cuarzo de escarcha. Cubre por completo la Capa 1:

| Pieza | Nombre | Warmth | Extra |
| --- | --- | --- | --- |
| Cabeza | Capucha de piel de lobo | 15 | Reduce daño por ventisca en la visión |
| Torso | Abrigo de piel y lana | 35 | +carga |
| Pantalones | Pantalón forrado | 25 | Defensa a mordidas |
| Botas | Botas de nieve con crampones | 15 | +Grip en hielo |
| Guantes | Guantes de piel con agarre | 10 | +Grip al escalar |

**Bono de set Frostpine:** con 3 piezas, -15% de drenaje de Hambre por frío; con las 5, inmunidad al primer nivel de Hipotermia.

### Progresión de sets por capa (siguientes sets)

| Tier | Set | Capa objetivo | Enfoque |
| --- | --- | --- | --- |
| 2 | Impermeable de resina | 2 | Waterproof alto, resiste el Mojado |
| 3 | Nómada de quitina | 3 | Heat Resist, protección de arena en cabeza |
| 4 | Cristalino | 4 | Guantes y torso que protegen de cristales, Defense alta |
| 5 | Cazador ligero | 5 | BleedResist alto, poco peso |
| 6 | Silente del abismo | 6 | VibrationDampening alto en botas y pantalones |

El jugador combina piezas de distintos sets; se equipa según la capa a visitar.

## 8. Herramientas, armas, durabilidad y crafteo

- **Herramientas:** picos, cuchillos de desuello, ganchos/pitones de escalada, antorchas.
- **Armas:** lanzas, espadas cortas, arcos.
- Durabilidad con modelo agrietado bajo 25% y rotura a 0 (reparable o reemplazable).
- **Crafteo rápido en mochila:** vendajes, antídotos, antorchas, picos improvisados, pitones.
- **Crafteo en campamento o ciudad:** comida cocinada, armaduras, armas de aleación de cristal, medicinas avanzadas.
- **Receta (CraftingRecipeSO):** ingredientes, estación requerida, tiempo y resultado.

## 9. Extracción y economía

- **Nodos extraíbles:** minerales, plantas, cadáveres de criaturas y reliquias; cada uno exige una herramienta mínima.
- **Reliquias:** su precio base se multiplica por la profundidad de extracción.
- **Moneda:** Monedas de ciudad y **Puntos de Resonancia** (primera extracción de cada reliquia y ventas grandes) para el árbol de habilidades.
- **Mercaderes:** compran reliquias, venden suministros y ropa básica; el herrero repara; el sastre fabrica armaduras.
- **Peso:** más reliquias significan mayor encumbramiento.

## 10. Árbol de habilidades (3 ramas, 15 nodos)

Se desbloquea en la ciudad o en altares con Puntos de Resonancia.

**Rama 1: Alpinista del Abismo (movilidad y estamina)**

1. Pulmones de Escarcha: +20% de estamina máxima.
2. Agarre de Resina: -50% de penalización por hielo y lluvia al escalar.
3. Impulso Vertical: el salto en escalada consume 35% menos.
4. Descenso Rápido: deslizarse por paredes sin daño de caída.
5. **Segundo Aliento (definitiva):** una vez cada 5 min recupera 50% de estamina al agotarse escalando.

**Rama 2: Superviviente y Artesano (durabilidad, hambre y medicina)**

1. Metabolismo Lento: Hambre y Sed 20% más lentas.
2. Manos de Herrero: lo fabricado nace con +25% de durabilidad máxima (aplica también a armaduras).
3. Farmacología de Campo: medicinas y comidas curan 30% más y cortan hemorragias.
4. Golpe Preciso: minar cristal consume la mitad de durabilidad del pico.
5. **Maestría Chatarrera (definitiva):** al romperse un arma, herramienta o armadura se recupera 30% de los materiales.

**Rama 3: Cazador Silencioso (combate y sigilo acústico)**

1. Impacto Crítico: +15% de daño cuerpo a cuerpo a fauna.
2. Piel Curtida: -20% de daño de criaturas de la Capa 5.
3. Paso Amortiguado: -40% de vibración al caminar y escalar.
4. Sincronía Cardíaca: indicador en HUD sincronizado con el latido de la Capa 6.
5. **Ejecutor del Abismo (definitiva):** ataques por la espalda o a enemigos sin detección infligen triple de daño sin gastar durabilidad.

## 11. Criaturas e IA

| Capa | Criaturas | Comportamiento |
| --- | --- | --- |
| 1 | Lobos de escarcha, aves rapaces blancas | Patrullan, persiguen, huyen con poca vida |
| 2 | Insectos gigantes, acechadores arbóreos | Emboscada desde la vegetación, veneno |
| 3 | Escorpiones de roca, gusanos de duna | Emergen de la arena, ataques de área |
| 4 | Gólems minerales, murciélagos sónicos | Gólems lentos y fuertes, murciélagos desorientan |
| 5 | Depredadores alfa florales | Camuflaje, emboscada, velocidad alta, sangrado |
| 6 | Criaturas ciegas, **Guardián del Latido** (jefe) | Solo detectan vibración |

IA con máquina de estados (Patrulla, Alerta, Persecución, Ataque, Huida) más estados especiales por capa. Las criaturas sueltan carne, pieles (para armaduras) y materiales.

## 12. Sigilo por vibración y latido (Capa 6)

- El **HeartbeatPulseManager** emite un pulso rítmico (luces pálidas y audio).
- El **VibrationEmitter** del jugador calcula ruido según velocidad, minería, combate y salto; agacharse y las habilidades lo reducen; **las botas con VibrationDampening** también.
- Moverse o golpear durante el pico del latido amplifica la vibración x3.
- Las criaturas ciegas se suscriben a los eventos de vibración y van al origen.
- **Guardián del Latido:** jefe con fases; se puede evadir bajando por el conducto o vencer por sigilo y combate.

## 13. Narrativa y ciudad

- La ciudad cuenta la historia con NPCs: el Mercader, la Herrera, el Sastre, la Cartógrafa y el Anciano de la expedición.
- Diálogos con retratos Neo-Cartoon y expresiones.
- Pistas en las reliquias de cada capa (prismas de memoria en la Capa 4) revelan qué es el Latido.
- **Final:** al descender por el conducto central se activa una cinemática. Se puede añadir un segundo final si se llega con todas las reliquias primordiales.

## 14. UI y HUD

- Barras de salud, hambre, sed, estamina y termómetro (exposición al frío/calor).
- Iconos de estados y de profundidad (medidor de metros y nombre de capa).
- Inventario en cuadrícula con barras de durabilidad y peso; **pantalla de equipo con 5 ranuras** y comparativa de Warmth/Defensa.
- Menú de crafteo, tienda, árbol de habilidades y diálogos.
- Indicador de latido (con Sincronía Cardíaca).

## 15. Audio

Ambientes por capa (viento, lluvia y cascadas, arena, resonancia de cristal, silencio con latido), crujidos de hielo, sonidos de herramientas, pasos según superficie y música minimalista que escala con la profundidad.

## 16. Controles (propuesta)

Movimiento (WASD / stick izq.), cámara (ratón / stick der.), correr, agacharse, saltar y soltar pared, agarrar/escalar, usar herramienta o arma, interactuar, inventario y equipo, acceso rápido a consumibles.

## 17. Guardado y progresión

- Guardado por JSON en campamentos y en la ciudad: inventario, equipo, durabilidades, habilidades, campamentos y cuerdas fijas, reliquias vendidas, capa más profunda alcanzada.
- Dificultad ajustable: opcionales sobre drenaje de vitales y rotura de equipo.

## 18. Requisitos técnicos Unity

- Unity 6 LTS (o versión LTS vigente) con URP, Input System, Cinemachine, AI Navigation y glTFast.
- Post-procesado con Global Volume y Bloom (Capas 4 y 6).
- Layers de física: Climbable, Interactable, Enemy, Player y Ground, definidos desde el índice 8 en adelante (los anteriores están reservados por Unity).
- Cero asignaciones de memoria en Update; eventos con `Action<T>`; datos con ScriptableObjects.
- Mundo en segmentos por capa con carga y descarga, y oclusión; mantener coordenadas con precisión suficiente (rango de 3000 m es seguro en float).

## 19. Plan de producción

Ocho batches jugables (ver PROGRESS.md): 1 locomoción, 2 vitales e inventario, 3 equipo y temperatura, 4 mundo y economía, 5 habilidades y combate, 6 capa 6 y final, 7 arte final por MCP, 8 audio, pulido y build.

## 20. Valores iniciales de balance (a ajustar en pruebas)

| Parámetro | Valor inicial |
| --- | --- |
| Estamina máxima | 100 |
| Regeneración de estamina (tras 1.5 s de pausa) | 15 por segundo |
| Escalada quieta / en movimiento | 1 / 4 por segundo |
| Salto en pared | 12 |
| Hambre y Sed (por minuto, sin penalización) | 1.0 y 1.4 |
| Daño de caída | desde 6 m, escalando linealmente; letal desde 30 m |
| Durabilidad pico básico | 60 usos |
| Durabilidad ropa Tier 1 | 150 por pieza |
