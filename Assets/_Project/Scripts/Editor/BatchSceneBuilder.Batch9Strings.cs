using Abyss.UI;
using UnityEditor;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        /// <summary>Batch 9 strings: title, options, new game, intro, tutorials, quests and progression (ES/EN). Overwrites on rebuild.</summary>
        private static void AddBatch9Strings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            // ---- title and flow
            SetEntry(e, "flow.newgame", "Nueva expedición", "New expedition"); SetEntry(e, "flow.options", "Opciones", "Options"); SetEntry(e, "flow.quit", "Salir del juego", "Quit game");
            SetEntry(e, "flow.help_title", "Continúa tu expedición guardada o empieza una nueva. Los ajustes de sonido, gráficos y fondo están en Opciones.", "Continue your saved expedition or start a new one. Sound, graphics and backdrop settings are in Options.");
            SetEntry(e, "flow.extreme_dead", "Fin de la expedición", "Expedition over");
            SetEntry(e, "flow.extreme_help", "En modo Extremo solo hay una vida. El abismo se ha quedado con tu historia: la partida guardada ha sido borrada.", "Extreme mode has a single life. The abyss has kept your story: the save has been erased.");
            SetEntry(e, "flow.extreme_title", "Volver al título", "Return to title");
            // ---- options
            SetEntry(e, "settings.title", "Opciones", "Options"); SetEntry(e, "settings.close", "Cerrar", "Close");
            SetEntry(e, "settings.tab.sound", "Sonido", "Sound"); SetEntry(e, "settings.tab.graphics", "Gráficos", "Graphics"); SetEntry(e, "settings.tab.backdrop", "Fondo", "Backdrop"); SetEntry(e, "settings.tab.general", "General", "General");
            SetEntry(e, "settings.master", "Volumen general", "Master volume"); SetEntry(e, "settings.music", "Música", "Music"); SetEntry(e, "settings.effects", "Efectos", "Effects"); SetEntry(e, "settings.ambience", "Ambiente", "Ambience");
            SetEntry(e, "settings.quality", "Calidad", "Quality"); SetEntry(e, "settings.resolution", "Resolución", "Resolution"); SetEntry(e, "settings.fullscreen", "Pantalla completa", "Fullscreen");
            SetEntry(e, "settings.vsync", "Sincronización vertical", "V-Sync"); SetEntry(e, "settings.framecap", "Límite de FPS", "Frame cap");
            SetEntry(e, "settings.language", "Idioma", "Language"); SetEntry(e, "settings.reduced", "Efectos de pantalla reducidos", "Reduced screen effects");
            SetEntry(e, "settings.tutorials", "Mostrar tutoriales", "Show tutorials"); SetEntry(e, "settings.sensitivity", "Sensibilidad de cámara", "Camera sensitivity");
            SetEntry(e, "settings.on", "Sí", "On"); SetEntry(e, "settings.off", "No", "Off"); SetEntry(e, "settings.unlimited", "Sin límite", "Unlimited");
            SetEntry(e, "settings.quality.0", "Baja", "Low"); SetEntry(e, "settings.quality.1", "Media", "Medium"); SetEntry(e, "settings.quality.2", "Alta", "High"); SetEntry(e, "settings.quality.3", "Ultra", "Ultra");
            SetEntry(e, "settings.backdrop_help", "Elige la escena fija de cada capa que se ve detrás del menú principal.", "Pick the still scene of a layer shown behind the title menu.");
            // ---- new game
            SetEntry(e, "newgame.title", "Nueva expedición", "New expedition");
            SetEntry(e, "newgame.difficulty.0", "Fácil", "Easy"); SetEntry(e, "newgame.difficulty.1", "Normal", "Normal"); SetEntry(e, "newgame.difficulty.2", "Difícil", "Hard");
            SetEntry(e, "newgame.desc.0", "<b>Fácil</b>\nRecibes menos daño, el hambre y la sed bajan más lento y la fauna es más débil.", "<b>Easy</b>\nLess damage taken, slower hunger and thirst, weaker wildlife.");
            SetEntry(e, "newgame.desc.1", "<b>Normal</b>\nEl abismo tal y como fue pensado: exigente pero justo.", "<b>Normal</b>\nThe abyss as intended: demanding but fair.");
            SetEntry(e, "newgame.desc.2", "<b>Difícil</b>\nMás daño, más desgaste y criaturas más feroces. Algo más de experiencia.", "<b>Hard</b>\nMore damage, faster drain and fiercer creatures. A little more experience.");
            SetEntry(e, "newgame.extreme", "Extremo: una sola vida", "Extreme: a single life");
            SetEntry(e, "newgame.warning", "Dificultad elegida: {0}. <color=#9A2A12>No podrás cambiarla después.</color> Empezar sustituye la partida guardada actual.", "Chosen difficulty: {0}. <color=#9A2A12>It cannot be changed later.</color> Starting replaces the current save.");
            SetEntry(e, "newgame.extreme_warning", "<color=#A51C10>Extremo: si mueres, la expedición termina y la partida se borra.</color>", "<color=#A51C10>Extreme: if you die, the expedition ends and the save is erased.</color>");
            SetEntry(e, "newgame.begin", "Comenzar el descenso", "Begin the descent"); SetEntry(e, "newgame.back", "Volver", "Back");
            // ---- intro
            SetEntry(e, "intro.1", "Durante siglos, el pueblo de Frostpine ha vivido al borde de las Fauces Heladas,\nun abismo tan hondo que nadie ha vuelto de su fondo.", "For centuries, the village of Frostpine has lived on the edge of the Frost Maw,\nan abyss so deep that no one has returned from its bottom.");
            SetEntry(e, "intro.2", "Sus pinos crecen sobre la nieve perpetua. Sus casas miran hacia abajo.\nCada familia guarda una reliquia, una cuerda vieja, un nombre que no regresó.", "Its pines grow on eternal snow. Its houses face downward.\nEvery family keeps a relic, an old rope, a name that never came back.");
            SetEntry(e, "intro.3", "Dicen que el abismo respira. Que cada capa cambia el aire, el clima y las reglas,\ny que lo que sube de ahí abajo vale más cuanto más hondo lo encontraste.", "They say the abyss breathes. That every layer changes the air, the weather and the rules,\nand that whatever comes up is worth more the deeper you found it.");
            SetEntry(e, "intro.4", "Los exploradores venden lo que traen, reparan sus cuerdas y vuelven a bajar.\nNadie en Frostpine ha dejado nunca de mirar hacia el fondo.", "Explorers sell what they bring back, mend their ropes and descend again.\nNo one in Frostpine has ever stopped looking toward the bottom.");
            SetEntry(e, "intro.5", "Tú acabas de recibir tu primera cuerda.\nEres un explorador novato, con las manos frías y el corazón acelerado.", "You have just received your first rope.\nYou are a rookie explorer, with cold hands and a racing heart.");
            SetEntry(e, "intro.6", "Hoy bajaste por primera vez a la Garganta de Escarcha.\nEl abismo te espera. Y tú, como todos, quieres saber qué hay más abajo.", "Today you climbed down into the Frost Gorge for the first time.\nThe abyss is waiting. And you, like everyone, want to know what lies below.");
            SetEntry(e, "intro.skip", "Enter: siguiente · Esc: saltar", "Enter: next · Esc: skip");
            // ---- arrival titles (DiscoveryDirector)
            SetEntry(e, "place.frostpine", "Frostpine", "Frostpine");
            SetEntry(e, "place.frostpine.sub", "Pueblo de exploradores al borde del abismo", "Explorers' village on the rim of the abyss");
            SetEntry(e, "place.camp.sub", "Campamento fijo · descanso y reaparición", "Fixed camp · rest and respawn");
            // ---- tutorials (title / body / keys)
            Tut(e, "tutorial.move", "Moverse", "Explora la garganta con cuidado. Correr gasta estamina.", "Movement", "Explore the gorge carefully. Sprinting spends stamina.", "[WASD] Moverse   [Ratón] Cámara   [Espacio] Saltar   [Shift] Correr   [Ctrl] Agacharse", "[WASD] Move   [Mouse] Camera   [Space] Jump   [Shift] Sprint   [Ctrl] Crouch");
            Tut(e, "tutorial.quest", "Tu primer encargo", "Vuelve al pueblo de Frostpine, arriba en el borde, y habla con el anciano. Sigue el encargo marcado en la esquina superior izquierda.", "Your first task", "Return to Frostpine village, up on the rim, and talk to the Elder. Follow the task shown in the top-left corner.", "[E] Hablar", "[E] Talk");
            Tut(e, "tutorial.climb", "Escalar", "Puedes trepar casi cualquier roca. Escalar consume estamina: si se agota, te sueltas.", "Climbing", "You can climb almost any rock. Climbing drains stamina: when it runs out, you let go.", "[Clic izq.] Agarrarse   [WASD] Trepar   [Espacio] Impulso   [Q] Soltarse", "[Left click] Grab   [WASD] Climb   [Space] Leap   [Q] Let go");
            Tut(e, "tutorial.stamina", "Estamina", "El círculo verde es tu aliento. Descansa en suelo firme o en un pitón para recuperarlo.", "Stamina", "The green ring is your breath. Rest on solid ground or on a piton to recover it.", "Deja de correr o escalar para recuperar", "Stop sprinting or climbing to recover");
            Tut(e, "tutorial.piton", "Pitones", "Clava un pitón en la pared para descansar sin gastar estamina y descender de forma controlada.", "Pitons", "Drive a piton into the wall to rest without spending stamina and descend under control.", "[P] Clavar pitón", "[P] Place piton");
            Tut(e, "tutorial.slide", "Pendientes", "Las laderas inclinadas te hacen deslizar. Una caída larga al final puede herirte.", "Slopes", "Steep slopes make you slide. A long drop at the end can hurt you.", "[WASD] Dirigir el deslizamiento", "[WASD] Steer the slide");
            Tut(e, "tutorial.gather", "Recolectar", "Mina, corta y recoge recursos. Cada herramienta se desgasta con el uso.", "Gathering", "Mine, chop and pick resources. Every tool wears down with use.", "[E] Extraer   [Rueda] Cambiar herramienta", "[E] Extract   [Wheel] Switch tool");
            Tut(e, "tutorial.inventory", "Mochila", "Lo que recoges pesa. Una mochila cargada te frena y cansa más al escalar.", "Backpack", "What you pick up has weight. A heavy backpack slows you and tires you when climbing.", "[I] Abrir mochila y equipo   [1-4] Consumibles rápidos", "[I] Open backpack and gear   [1-4] Quick consumables");
            Tut(e, "tutorial.combat", "Fauna hostil", "Algunas criaturas atacan al verte. Las aves atacan en picado desde el cielo.", "Hostile wildlife", "Some creatures attack on sight. Birds dive at you from the sky.", "[Clic der.] Atacar   [R] Cambiar arma   [Q] Esquivar", "[Right click] Attack   [R] Switch weapon   [Q] Dodge");
            Tut(e, "tutorial.skin", "Desollar", "Usa el cuchillo con las presas caídas para obtener carne y pieles.", "Skinning", "Use your knife on fallen prey to get meat and pelts.", "[E] Desollar", "[E] Skin");
            Tut(e, "tutorial.cold", "Frío", "La ropa abriga. Si el termómetro baja, el hambre sube y llega la hipotermia. Busca un campamento o mejor ropa.", "Cold", "Clothing keeps you warm. If the thermometer drops, hunger rises and hypothermia follows. Find a camp or better clothes.", "Mira el termómetro arriba a la derecha", "Watch the thermometer, top right");
            Tut(e, "tutorial.heat", "Calor", "El calor duplica la sed. Busca ropa que resista el calor.", "Heat", "Heat doubles thirst. Look for heat-resistant clothing.", "Bebe agua con [1-4]", "Drink water with [1-4]");
            Tut(e, "tutorial.camp", "Campamentos", "Las fogatas fijas son tu refugio: guardas, cocinas, almacenas y reapareces aquí.", "Camps", "Fixed campfires are your refuge: save, cook, store and respawn here.", "[E] Usar campamento", "[E] Use camp");
            Tut(e, "tutorial.camp_founded", "Campamento fundado", "Si mueres reaparecerás aquí. Tu mochila quedará donde caíste.", "Camp founded", "If you die you respawn here. Your backpack stays where you fell.", "", "");
            Tut(e, "tutorial.depth", "Profundidad", "El contador de arriba marca tus metros. Cuanto más hondo extraes una reliquia, más vale.", "Depth", "The counter above shows your meters. The deeper you extract a relic, the more it is worth.", "", "");
            Tut(e, "tutorial.relic", "Reliquia", "Las reliquias son lo único que da experiencia (además de los encargos). Véndelas en el pueblo.", "Relic", "Relics are the only thing that grants experience (besides tasks). Sell them in the village.", "", "");
            Tut(e, "tutorial.level", "¡Subiste de nivel!", "Cada nivel te da Puntos de Resonancia. Gástalos en el santuario del pueblo, en el árbol de habilidades.", "Level up!", "Each level grants Resonance Points. Spend them at the village shrine, in the skill tree.", "", "");
            Tut(e, "tutorial.quests", "Encargos del anciano", "Acepta encargos, cúmplelos en el abismo y vuelve para entregarlos. Dan experiencia, monedas y objetos.", "Elder's tasks", "Accept tasks, complete them in the abyss and come back to hand them in. They grant experience, coins and items.", "", "");
            Tut(e, "tutorial.elder_return", "Encargo listo", "Tienes un encargo que entregar o uno nuevo disponible. Habla con el anciano.", "Task ready", "You have a task to hand in or a new one available. Talk to the Elder.", "", "");
            Tut(e, "tutorial.hub", "Frostpine", "Bienvenido de vuelta. El pueblo vive del abismo: aquí vendes, compras, reparas y te preparas.", "Frostpine", "Welcome back. The village lives off the abyss: here you sell, buy, repair and get ready.", "", "");
            Tut(e, "tutorial.hub.elder", "El anciano", "En su casa grande, al este de la plaza. Da los encargos y conoce la historia del abismo.", "The Elder", "In the large lodge east of the square. Gives tasks and knows the abyss's history.", "", "");
            Tut(e, "tutorial.hub.merchant", "Puesto del mercader", "Al oeste de la plaza. Compra reliquias y recursos y vende provisiones.", "Merchant post", "West of the square. Buys relics and resources, sells supplies.", "", "");
            Tut(e, "tutorial.hub.smith", "Forja", "En el centro. El herrero repara herramientas, armas y armaduras.", "Forge", "In the centre. The smith repairs tools, weapons and armor.", "", "");
            Tut(e, "tutorial.hub.tailor", "Sastrería", "Al este de la forja. Confecciona ropa de abrigo y equipo para cada capa.", "Tailor", "East of the forge. Sews warm clothing and gear for every layer.", "", "");
            Tut(e, "tutorial.hub.cartographer", "Torre del cartógrafo", "En el borde del cráter. Sabe dónde están los campamentos y pasos de cada capa.", "Cartographer tower", "On the crater rim. Knows where each layer's camps and passages are.", "", "");
            Tut(e, "tutorial.hub.shrine", "Santuario de Resonancia", "Al noroeste. Gasta aquí los puntos que ganas al subir de nivel.", "Resonance shrine", "To the northwest. Spend the points you earn by leveling up here.", "", "");
            // ---- quests UI and progression
            SetEntry(e, "quest.board", "Encargos del anciano", "Elder's tasks"); SetEntry(e, "quest.accept", "Aceptar encargo", "Accept task"); SetEntry(e, "quest.turn_in", "Entregar", "Hand in");
            SetEntry(e, "quest.none", "No hay encargos por ahora", "No tasks for now"); SetEntry(e, "quest.any", "cualquiera", "any");
            SetEntry(e, "quest.rewards", "Recompensa: {0} EXP, {1} monedas", "Reward: {0} XP, {1} coins"); SetEntry(e, "quest.return_elder", "Vuelve con el anciano para entregar", "Return to the Elder to hand in");
            SetEntry(e, "quest.main_mark", "★ ", "★ ");
            SetEntry(e, "quest.status.0", "", ""); SetEntry(e, "quest.status.1", "[!] ", "[!] "); SetEntry(e, "quest.status.2", "[…] ", "[…] "); SetEntry(e, "quest.status.3", "[?] ", "[?] "); SetEntry(e, "quest.status.4", "[✓] ", "[✓] ");
            SetEntry(e, "quest.objective.0", "Desciende hasta {2} m ({1}/{2})", "Descend to {2} m ({1}/{2})");
            SetEntry(e, "quest.objective.1", "Extrae {0}: {1}/{2}", "Extract {0}: {1}/{2}");
            SetEntry(e, "quest.objective.2", "Vende reliquias ({0}): {1}/{2}", "Sell relics ({0}): {1}/{2}");
            SetEntry(e, "quest.objective.3", "Consigue {0}: {1}/{2}", "Gather {0}: {1}/{2}");
            SetEntry(e, "quest.objective.4", "Abate {0}: {1}/{2}", "Defeat {0}: {1}/{2}");
            SetEntry(e, "quest.objective.5", "Funda el campamento {0}", "Found camp {0}");
            SetEntry(e, "quest.objective.6", "Gana monedas vendiendo: {1}/{2}", "Earn coins by selling: {1}/{2}");
            SetEntry(e, "quest.objective.7", "Fabrica {0}", "Craft {0}");
            SetEntry(e, "quest.objective.8", "Entrega {0}: {1}/{2}", "Deliver {0}: {1}/{2}");
            SetEntry(e, "quest.objective.9", "Vuelve al pueblo de Frostpine", "Return to Frostpine village");
            SetEntry(e, "quest.accepted", "Encargo aceptado", "Task accepted"); SetEntry(e, "quest.ready", "Encargo cumplido: vuelve con el anciano", "Task done: return to the Elder");
            SetEntry(e, "quest.completed", "Encargo entregado", "Task handed in"); SetEntry(e, "quest.new_available", "El anciano tiene un nuevo encargo", "The Elder has a new task");
            SetEntry(e, "progress.level_up", "¡Subes de nivel! Nuevos Puntos de Resonancia", "Level up! New Resonance Points");
            SetEntry(e, "progress.level", "Nivel {0} · {1}/{2} EXP", "Level {0} · {1}/{2} XP"); SetEntry(e, "progress.level_short", "Nv. {0}", "Lv. {0}");
            SetEntry(e, "dialogue.merchant.detail", "Compro reliquias y recursos. Las reliquias valen más cuanto más hondo las sacaste, y son lo que te hace crecer como explorador.", "I buy relics and resources. Relics are worth more the deeper you dug them, and they are what makes you grow as an explorer.");
            // ---- quests
            Quest(e, "q_return_home", "El camino a casa", "Has bajado lo justo para asustarte. Sube de vuelta al pueblo; el anciano quiere conocer al nuevo explorador.", "The way home", "You went down just far enough to get scared. Climb back up to the village; the Elder wants to meet the new explorer.");
            Quest(e, "q_first_relic", "La primera reliquia", "Todo explorador recuerda su primera reliquia. En la Garganta de Escarcha hay restos de quienes bajaron antes. Trae una.", "The first relic", "Every explorer remembers their first relic. The Frost Gorge holds remains of those who went before. Bring one back.");
            Quest(e, "q_first_sale", "El valor de lo hondo", "Lleva tu reliquia al mercader. Aprenderás que el abismo paga mejor cuanto más profundo bajas.", "The worth of depth", "Take your relic to the merchant. You will learn the abyss pays better the deeper you go.");
            Quest(e, "q_firewood", "Leña para el invierno", "Las fogatas del pueblo no se apagan nunca. Tráeme diez troncos de pino.", "Wood for winter", "The village fires never go out. Bring me ten pine logs.");
            Quest(e, "q_wolf_pelts", "Pieles de lobo", "La sastra necesita pieles de lobo de escarcha para la ropa de abrigo. Consigue seis.", "Wolf pelts", "The tailor needs frost wolf pelts for warm clothing. Get six.");
            Quest(e, "q_frostpine_coat", "Abrigo de Frostpine", "Con esa ropa de ciudad no pasarás de la garganta. Pide a la sastra un abrigo de Frostpine.", "Frostpine coat", "With those city clothes you won't get past the gorge. Have the tailor make you a Frostpine coat.");
            Quest(e, "q_wolf_cull", "La manada", "Una manada ronda la ruta de los pioneros. Abate tres lobos antes de que alguien más caiga.", "The pack", "A pack prowls the pioneers' route. Bring down three wolves before someone else falls.");
            Quest(e, "q_harrier_skies", "Cielos de ventisca", "Los halcones de ventisca se lanzan en picado sobre quien cuelga de la pared. Derriba dos.", "Blizzard skies", "Blizzard harriers dive on anyone hanging from the wall. Bring down two.");
            Quest(e, "q_ram_path", "El paso del carnero", "Un carnero de risco ha tomado el paso de las cornisas. Despeja el camino.", "The ram's pass", "A crag ram has claimed the ledge pass. Clear the way.");
            Quest(e, "q_quartz_lamps", "Cuarzo para las lámparas", "El cuarzo de escarcha da luz a nuestras lámparas. Extrae doce piezas.", "Quartz for the lamps", "Frost quartz lights our lamps. Mine twelve pieces.");
            Quest(e, "q_gorge_relics", "Ecos de la garganta", "Ya sabes moverte. Ahora demuéstralo: trae tres reliquias de la Garganta de Escarcha.", "Echoes of the gorge", "You know how to move now. Prove it: bring three relics from the Frost Gorge.");
            Quest(e, "q_bronze_echo", "Bronce antiguo", "Entre las raíces nevadas hay piezas de bronce más viejas que el pueblo. Encuentra una.", "Ancient bronze", "Among the snowy roots lie bronze pieces older than the village. Find one.");
            Quest(e, "q_village_fund", "Fondo del pueblo", "Cada explorador aporta al pueblo. Gana quinientas monedas vendiendo lo que encuentres.", "Village fund", "Every explorer gives back. Earn five hundred coins selling what you find.");
            Quest(e, "q_gorge_floor", "El fondo de la garganta", "Pocos novatos llegan al fondo de la garganta. Baja hasta los 280 metros y vuelve para contarlo.", "The gorge floor", "Few rookies reach the gorge floor. Descend to 280 meters and come back to tell it.");
            Quest(e, "q_into_canopy", "Bajo el dosel", "Bajo la garganta, la Fauces se vuelven selva y llueve sin parar. Funda el campamento de la segunda capa.", "Beneath the canopy", "Below the gorge, the Maw turns into jungle and it never stops raining. Found the second layer's camp.");
            Quest(e, "q_resin_harvest", "Resina", "La resina de la jungla impermeabiliza la ropa. Recoge diez porciones.", "Resin", "Jungle resin waterproofs clothing. Gather ten portions.");
            Quest(e, "q_resin_cloak", "Capa de resina", "Empapado, tu abrigo no sirve. Haz que la sastra te confeccione un torso de resina.", "Resin cloak", "Soaked, your coat is useless. Have the tailor sew you a resin torso.");
            Quest(e, "q_canopy_relics", "Reliquias del deshielo", "La lluvia descubre reliquias entre las raíces. Trae dos de la segunda capa.", "Thaw relics", "The rain uncovers relics among the roots. Bring two from the second layer.");
            Quest(e, "q_healer_herbs", "Hierbas para la curandera", "La curandera prepara antídotos con las hierbas de la jungla. Entrégame quince.", "Herbs for the healer", "The healer brews antidotes from jungle herbs. Hand me fifteen.");
            Quest(e, "q_insect_nest", "El nido", "Insectos gigantes han anidado cerca del campamento. Abate tres.", "The nest", "Giant insects have nested near the camp. Bring down three.");
            Quest(e, "q_weeping_toads", "Sapos llorones", "Sus lágrimas son veneno. Abate tres sapos llorones y trae antídotos de sobra.", "Weeping toads", "Their tears are poison. Bring down three weeping toads and carry spare antidotes.");
            Quest(e, "q_moss_moths", "Polillas de musgo", "Las polillas de musgo revolotean sobre los exploradores dormidos. Derriba dos.", "Moss moths", "Moss moths flutter over sleeping explorers. Bring down two.");
            Quest(e, "q_stalker_hunt", "El acechador", "Algo caza desde los árboles. Abate dos acechadores arbóreos.", "The stalker", "Something hunts from the trees. Bring down two tree stalkers.");
            Quest(e, "q_canopy_trade", "Comercio del deshielo", "Vende cuatro reliquias de la segunda capa. El pueblo necesita lo que traes.", "Thaw trade", "Sell four relics from the second layer. The village needs what you bring.");
            Quest(e, "q_canopy_floor", "Bajo la lluvia", "Baja hasta los 680 metros, donde la jungla termina y empieza el calor. Luego vuelve.", "Beneath the rain", "Descend to 680 meters, where the jungle ends and the heat begins. Then come back.");
            // ---- new creatures
            SetEntry(e, "fauna.blizzard_harrier", "Halcón de ventisca", "Blizzard harrier"); SetEntry(e, "fauna.crag_ram", "Carnero de risco", "Crag ram");
            SetEntry(e, "fauna.weeping_toad", "Sapo llorón", "Weeping toad"); SetEntry(e, "fauna.moss_moth", "Polilla de musgo", "Moss moth");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
        private static void Tut(SerializedProperty e, string key, string titleEs, string bodyEs, string titleEn, string bodyEn, string keysEs, string keysEn)
        { SetEntry(e, key, titleEs, titleEn); SetEntry(e, key + ".body", bodyEs, bodyEn); SetEntry(e, key + ".keys", keysEs, keysEn); }
        private static void Quest(SerializedProperty e, string id, string titleEs, string descEs, string titleEn, string descEn)
        { SetEntry(e, "quest." + id, titleEs, titleEn); SetEntry(e, "quest." + id + ".desc", descEs, descEn); }
    }
}
