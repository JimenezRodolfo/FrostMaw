using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void BuildWorldResources(GameObject generated, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            Transform root = new GameObject("PersistentDepthResources").transform; root.SetParent(generated.transform, false);
            CampDefinitionSO[] camps = SOGenerators.LoadCamps();
            for (int i = 1; i < camps.Length; i++)
            {
                DepthNode("Layer_" + i + "_Relic", "layer_" + i + "_relic", root, camps[i].Position + new Vector3(-2.05f, 0.55f, 0f), player, balance, theme, theme.Trail);
                if (i == 2 || i == 3) DepthNode(i == 2 ? "JungleResin" : "FossilChitin", i == 2 ? "resin" : "chitin", root, camps[i].Position + new Vector3(2.05f, 0.55f, 0f), player, balance, theme, theme.LayerAccent(i));
            }
        }
        private static void DepthNode(string name, string definition, Transform root, Vector3 position, Transform player, GameBalanceSO balance, UIThemeSO theme, Color tint)
        {
            GameObject model = Primitive(name, PrimitiveType.Cube, root, position, new Vector3(0.55f, 0.8f, 0.55f), EnsureMaterial("DepthResource_" + definition, tint), Constants.InteractableLayer);
            ExtractableNode node = model.AddComponent<ExtractableNode>(); node.Configure(AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + definition + ".asset"), model.GetComponent<Renderer>());
            model.AddComponent<DepthResourceVisibility>().Configure(node, player, balance);
        }
        private static void BuildNpcMarker(Transform npc, Camera view, TraderDefinitionSO data, UIThemeSO theme)
        {
            GameObject marker = new GameObject("NpcMarker", typeof(RectTransform), typeof(Canvas)); marker.transform.SetParent(npc, false);
            marker.transform.localPosition = Vector3.up * 2.6f; marker.transform.localScale = Vector3.one * 0.004f;
            RectTransform rect = (RectTransform)marker.transform; rect.sizeDelta = new Vector2(600f, 95f);
            Canvas canvas = marker.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = Constants.WorldCanvasOrder; canvas.worldCamera = view;
            TMP_Text label = UIBuilder.CreateLabel("Name", marker.transform, theme, data.NameKey); PresentationStretch(label.rectTransform); label.alignment = TextAlignmentOptions.Center; label.fontSize = 32f;
            marker.AddComponent<WorldNpcMarker>().Configure(view, label, data.NameKey);
        }
        /// <summary>Adds localized guidance, story NPCs and all six depth-specific relic clues.</summary>
        public static void AddCompletionStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath); SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            AddEntry(e, "npc.cartographer", "Cartógrafa de Frostpine", "Frostpine Cartographer"); AddEntry(e, "npc.elder", "Anciano de la expedición", "Expedition Elder");
            AddEntry(e, "dialogue.cartographer", "El abismo cambia con la profundidad. Marca los campamentos antes de seguir bajando.", "The abyss changes with depth. Establish camps before descending further.");
            AddEntry(e, "dialogue.cartographer.detail", "En la selva necesitas resina; en la caldera, quitina. Las cuerdas de un campamento fundado permanecen al volver.", "Use resin in the jungle and chitin in the basin. Founded camp ropes remain when you return.");
            AddEntry(e, "dialogue.elder", "No confundas el silencio con seguridad. Las capas inferiores conservan recuerdos de otras expediciones.", "Do not mistake silence for safety. The lower layers remember earlier expeditions.");
            AddEntry(e, "dialogue.elder.detail", "Los prismas de memoria de las cavernas repiten un pulso. Escucha, pero prepara el regreso.", "Memory prisms in the caverns repeat a pulse. Listen, but prepare your return.");
            AddEntry(e, "story.help", "Saltar completa la línea; pulsar de nuevo cambia al siguiente consejo. Cierra para volver a la expedición.", "Skip reveals the line; press again for the next hint. Close to return to your expedition.");
            AddEntry(e, "story.map", "0  Refugio: comercio, herrera, sastre y guardado\n1  Garganta helada: frío, hielo; set Frostpine\n2  Selva: lluvia, Mojado, resina y escalada más costosa\n3  Caldera: calor, sed ×2, arena y quitina\n4  Cavernas: cristales desgastan el pico ×2; prismas de memoria\n5  Prado: refugios entre claros engañosos\n6  El Latido: oscuridad y último campamento\n\nHay reliquias junto a cada campamento profundo. Recuerda su valor de origen y reserva espacio para traerlas de vuelta.", "0  Hub: trade, smith, tailor and saving\n1  Gorge: cold, ice; Frostpine gear\n2  Jungle: rain, Wet, resin and harder climbing\n3  Basin: heat, thirst ×2, sand and chitin\n4  Caverns: crystals wear pickaxes ×2; memory prisms\n5  Meadow: camps between deceptive clearings\n6  Heartbeat: darkness and the final camp\n\nRelics await beside every deep camp. Remember their origin value and leave room to bring them back.");
            AddEntry(e, "story.history", "Cada descenso deja un rastro. Las reliquias guardan su profundidad, y los prismas guardan algo más.\n\nFunda campamentos, conserva tus herramientas y escucha los cambios de cada capa. Si caes, tu ropa vuelve contigo; tu mochila espera donde la perdiste.\n\nLa Resonancia que ganes será útil al continuar tu preparación en el árbol de habilidades.", "Every descent leaves a trace. Relics retain their depth; prisms retain something more.\n\nFound camps, maintain your tools and listen to each layer. If you fall, worn gear stays with you; your backpack waits where it was lost.\n\nEarned Resonance will support further preparation through the skill tree.");
            string[] names = { "Reliquia de escarcha", "Reliquia de resina", "Reliquia de ceniza", "Prisma de memoria", "Reliquia del prado", "Reliquia del pulso" };
            string[] english = { "Frost relic", "Resin relic", "Ash relic", "Memory prism", "Meadow relic", "Pulse relic" };
            for (int i = 1; i <= 6; i++)
            {
                string id = i == 4 ? "memory_prism" : "layer_" + i + "_relic";
                AddEntry(e, "item." + id, names[i - 1], english[i - 1]);
                AddEntry(e, "description." + id, i == 4 ? "El prisma repite un pulso: el abismo recuerda a quienes descienden. Su precio conserva la profundidad de extracción." : "Reliquia de una capa profunda. El mercader paga por su profundidad de extracción original.", i == 4 ? "The prism repeats a pulse: the abyss remembers those who descend. Its price retains extraction depth." : "A deep-biome relic. The merchant pays for its original extraction depth.");
            }
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
