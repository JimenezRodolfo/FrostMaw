using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        /// <summary>Adds localized GDD skill names, effects and shrine commands.</summary>
        public static void AddSkillStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            if (table == null) return;
            SerializedObject s = new SerializedObject(table); SerializedProperty entries = s.FindProperty("entries");
            string[] es = { "Pulmones de Escarcha", "Agarre de Resina", "Impulso Vertical", "Descenso Rápido", "Segundo Aliento", "Metabolismo Lento", "Manos de Herrero", "Farmacología de Campo", "Golpe Preciso", "Maestría Chatarrera", "Impacto Crítico", "Piel Curtida", "Paso Amortiguado", "Sincronía Cardíaca", "Ejecutor del Abismo" };
            string[] en = { "Frost Lungs", "Resin Grip", "Vertical Impulse", "Rapid Descent", "Second Wind", "Slow Metabolism", "Smith Hands", "Field Pharmacology", "Precise Strike", "Scrapper Mastery", "Critical Impact", "Tanned Skin", "Muffled Step", "Cardiac Synchrony", "Abyss Executor" };
            string[] descEs = {
                "+20% de estamina máxima.", "Reduce un 50% el coste extra de escalar hielo o lluvia.", "El salto desde la pared cuesta un 35% menos.",
                "Mantén correr y abajo al escalar para deslizarte rápido sin daño de caída mientras conservas el apoyo.", "Al agotar estamina escalando, recupera el 50%. Enfriamiento: 5 minutos de expedición.",
                "Hambre y sed decaen un 20% más despacio.", "Herramientas, armas y armaduras fabricadas nacen con un 25% más de durabilidad máxima.",
                "Las comidas y medicinas curan un 30% más y detienen Hemorragia.", "Minar cristal gasta la mitad de durabilidad del pico.",
                "Romper herramientas, armas o armaduras recupera el 30% de sus materiales. Las fracciones se acumulan; lo pendiente espera si no cabe.",
                "+15% de daño cuerpo a cuerpo contra fauna.", "Recibe un 20% menos de daño de criaturas de la Capa 5.",
                "Caminar y escalar emiten un 40% menos de vibración.", "Desbloquea el indicador sincronizado del latido de la Capa 6.",
                "Los golpes por la espalda o contra enemigos que no te detectan hacen daño triple sin gastar durabilidad." };
            string[] descEn = {
                "+20% maximum stamina.", "Halves the extra climbing cost caused by ice and rain.", "Wall jumps cost 35% less stamina.",
                "Hold sprint and down while climbing to slide rapidly without fall damage while supported.", "Recover 50% stamina when depleted while climbing. Cooldown: 5 expedition minutes.",
                "Hunger and thirst decay 20% slower.", "Crafted tools, weapons and armor start with 25% more maximum durability.",
                "Meals and medicine heal 30% more and stop Bleeding.", "Crystal mining uses half the pickaxe durability.",
                "Broken tools, weapons and armor recover 30% of their crafting materials. Fractions accumulate; owed items wait for backpack space.",
                "+15% melee damage against wildlife.", "Take 20% less damage from Layer 5 creatures.",
                "Walking and climbing emit 40% less vibration.", "Unlock the synchronized Layer 6 heartbeat indicator.",
                "Rear attacks or strikes against unaware enemies deal triple damage without spending durability." };
            for (int i = 0; i < es.Length; i++)
            {
                string id = ((SkillEffect)i).ToString().ToLowerInvariant();
                AddEntry(entries, "skill." + id, es[i], en[i]); AddEntry(entries, "skill.description." + id, descEs[i], descEn[i]);
            }
            AddEntry(entries, "skill.shrine", "[E] Altar de Resonancia", "[E] Resonance shrine");
            AddEntry(entries, "skill.title", "Árbol de habilidades", "Skill tree");
            AddEntry(entries, "skill.points", "Resonancia: {0}", "Resonance: {0}");
            AddEntry(entries, "skill.cost", "{0} Resonancia", "{0} Resonance");
            AddEntry(entries, "skill.branch.0", "Alpinista del Abismo", "Mountaineer"); AddEntry(entries, "skill.branch.1", "Superviviente y Artesano", "Survivor and Artisan"); AddEntry(entries, "skill.branch.2", "Cazador Silencioso", "Silent Hunter");
            AddEntry(entries, "skill.state.0", "Bloqueada", "Locked"); AddEntry(entries, "skill.state.1", "Disponible", "Available"); AddEntry(entries, "skill.state.2", "Aprendida", "Unlocked");
            AddEntry(entries, "skill.graph_help", "Aprende cada rama en orden. Selecciona un nodo para ver su efecto y pulsa Aprender para desbloquearlo. Solo puedes aprender junto al altar.", "Learn each branch in order. Select a node to inspect its effect, then press Learn to unlock it. Stay near the shrine to learn.");
            AddEntry(entries, "skill.learn", "Aprender", "Learn");
            AddEntry(entries, "skill.detail", "{0} - {2} - {3}\n{1}", "{0} - {2} - {3}\n{1}");
            AddEntry(entries, "skill.node", "{0}\n{1} · {2}", "{0}\n{1} · {2}");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
