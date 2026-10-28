using Abyss.UI;
using UnityEditor;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void EquipmentEntry(SerializedProperty entries, string key, string es, string en)
        {
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty e = entries.GetArrayElementAtIndex(i); if (e.FindPropertyRelative("key").stringValue != key) continue;
                string current = e.FindPropertyRelative("es").stringValue;
                if (current.Contains("?") || current.Contains("\uFFFD"))
                { e.FindPropertyRelative("es").stringValue = es; e.FindPropertyRelative("en").stringValue = en; }
                return;
            }
            AddEntry(entries, key, es, en);
        }
        internal static void AddEquipmentStrings()
        {
            LocalizationTableSO table = SOGenerators.EnsureAsset<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty entries = s.FindProperty("entries");
            EquipmentEntry(entries, "equipment.menu", "Equipo y fabricación", "Equipment & crafting");
            EquipmentEntry(entries, "equipment.effects", "Reducir efectos de frío", "Reduce cold effects");
            EquipmentEntry(entries, "equipment.tab", "Mochila y equipo", "Backpack & gear");
            EquipmentEntry(entries, "equipment.title", "Equipo del explorador", "Explorer equipment");
            EquipmentEntry(entries, "equipment.help", "Clic en ropa: equipar. Clic en una pieza del cuerpo: quitar. Arrastra ropa sobre su ranura.", "Click clothing to equip. Click a worn piece to remove it. Drag armor onto its slot.");
            EquipmentEntry(entries, "equipment.summary", "Aislamiento {0:0}\nImpermeable {1:0}%\nDefensa {2:0} | Agarre +{3:0}%\nVibración -{4:0}%   Carga +{5:0} kg", "Warmth {0:0}\nWaterproof {1:0}%\nDefense {2:0} | Grip +{3:0}%\nVibration -{4:0}%   Capacity +{5:0} kg");
            EquipmentEntry(entries, "equipment.compare", "Cambio al equipar\nAislamiento {0:+0;-0;0}   Defensa {1:+0;-0;0}\nAgarre {2:+0;-0;0}%   Carga {3:+0;-0;0} kg", "Change when equipped\nWarmth {0:+0;-0;0}   Defense {1:+0;-0;0}\nGrip {2:+0;-0;0}%   Capacity {3:+0;-0;0} kg");
            EquipmentEntry(entries, "equipment.intact", "Buen estado", "Intact"); EquipmentEntry(entries, "equipment.worn", "Ropa desgastada (<25%)", "Armor worn (<25%)");
            EquipmentEntry(entries, "equipment.broken", "Rota: sin protección", "Broken: no protection");
            EquipmentEntry(entries, "equipment.empty", "Sin equipar", "Unequipped");
            EquipmentEntry(entries, "equipment.set3", "Frostpine 3/5: -15% hambre adicional por frío", "Frostpine 3/5: -15% extra cold hunger");
            EquipmentEntry(entries, "equipment.set5", "Frostpine 5/5: protección contra hipotermia inicial", "Frostpine 5/5: first-level hypothermia protection");
            EquipmentEntry(entries, "temperature.readout", "Frío {0:0}% | Aislamiento {1:0}", "Cold {0:0}% | Warmth {1:0}");
            EquipmentEntry(entries, "temperature.heat", "Calor {0:0}% | Aislamiento {1:0}", "Heat {0:0}% | Warmth {1:0}");
            EquipmentEntry(entries, "status.severity", "{0:0}%", "{0:0}%");
            EquipmentEntry(entries, "equipment.chest", "[E] Abrir cofre Frostpine", "[E] Open Frostpine chest");
            EquipmentEntry(entries, "equipment.chest_empty", "Cofre vacío", "Chest empty");
            EquipmentEntry(entries, "equipment.controls", "I: mochila/equipo o fabricación | Cofre azul: conjunto Frostpine\nConsola: give wolf_pelt 10 | set wet 1 | god\nRopa de ciudad: frío 48%. Quita una pieza para probar hipotermia.", "I: backpack/gear or crafting | Blue chest: Frostpine set\nConsole: give wolf_pelt 10 | set wet 1 | god\nCity clothes: 48% cold exposure. Remove a piece to test hypothermia.");
            string[] slots = { "head", "torso", "legs", "boots", "gloves" };
            string[] es = { "Cabeza", "Torso", "Piernas", "Botas", "Guantes" }, en = { "Head", "Torso", "Legs", "Boots", "Gloves" };
            string[] cityEs = { "Gorro de lana", "Chaqueta acolchada", "Pantalón de lana", "Botas de cuero", "Guantes de lana" };
            string[] cityEn = { "Wool cap", "Padded jacket", "Wool trousers", "Leather boots", "Wool gloves" };
            string[] frostEs = { "Capucha de lobo", "Abrigo Frostpine", "Pantalón forrado", "Botas con crampones", "Guantes de agarre" };
            string[] frostEn = { "Wolf hood", "Frostpine coat", "Lined trousers", "Crampon boots", "Grip gloves" };
            for (int i = 0; i < slots.Length; i++)
            {
                EquipmentEntry(entries, "equipment." + slots[i], es[i], en[i]);
                for (int tier = 0; tier < 2; tier++)
                {
                    string id = (tier == 0 ? "city_" : "frostpine_") + slots[i], nameEs = tier == 0 ? cityEs[i] : frostEs[i], nameEn = tier == 0 ? cityEn[i] : frostEn[i];
                    EquipmentEntry(entries, "item." + id, nameEs, nameEn); EquipmentEntry(entries, "recipe." + id, nameEs, nameEn);
                    EquipmentEntry(entries, "description." + id, tier == 0 ? "Ropa básica. Equipa desde la mochila y compara sus estadísticas." : "Ropa aislante Frostpine. Tres y cinco piezas intactas activan bonos.", tier == 0 ? "Basic clothing. Equip from the backpack and compare its stats." : "Frostpine insulation. Three and five unbroken pieces activate set bonuses.");
                    EquipmentEntry(entries, "recipe.repair_" + id + "_camp", "Kit 50%: " + nameEs, "Kit 50%: " + nameEn);
                    EquipmentEntry(entries, "recipe.repair_" + id + "_forge", "Forja 100%: " + nameEs, "Forge 100%: " + nameEn);
                }
            }
            EquipmentEntry(entries, "item.wolf_pelt", "Piel de lobo", "Wolf pelt"); EquipmentEntry(entries, "description.wolf_pelt", "Material de prendas Frostpine.", "Frostpine clothing material.");
            EquipmentEntry(entries, "item.repair_kit", "Kit de reparación", "Repair kit"); EquipmentEntry(entries, "description.repair_kit", "Repara media durabilidad máxima en una estación de campamento.", "Repairs half the maximum durability at a camp station.");
            EquipmentEntry(entries, "recipe.repair_kit", "Kit de reparación", "Repair kit");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
