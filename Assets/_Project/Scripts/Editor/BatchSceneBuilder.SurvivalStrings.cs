using Abyss.Core;
using Abyss.UI;
using UnityEditor;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void AddSurvivalStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty entries = s.FindProperty("entries");
            AddEntry(entries, "hud.hunger", "Hambre {0:0} / {1:0}", "Hunger {0:0} / {1:0}");
            AddEntry(entries, "hud.thirst", "Sed {0:0} / {1:0}", "Thirst {0:0} / {1:0}");
            AddEntry(entries, "inventory.title", "Mochila y fabricación", "Backpack and crafting");
            AddEntry(entries, "inventory.help", "Clic: equipar herramienta o usar consumible. Arrastrar: mover.\nClic derecho: dividir pila. I / Esc: cerrar.", "Click: select tool or use consumable. Drag: move.\nRight click: split stack. I / Esc: close.");
            AddEntry(entries, "inventory.weight", "Carga {0:0.0} / {1:0.0} kg", "Load {0:0.0} / {1:0.0} kg");
            AddEntry(entries, "inventory.condition", "Durabilidad {0:0} / {1:0}", "Durability {0:0} / {1:0}");
            AddEntry(entries, "inventory.selected", "Equipada", "Selected");
            AddEntry(entries, "survival.wheel", "Rueda del ratón: cambiar herramienta", "Mouse wheel: cycle tools");
            AddEntry(entries, "inventory.empty", "Vacío", "Empty");
            AddEntry(entries, "inventory.sort", "Ordenar", "Sort");
            AddEntry(entries, "inventory.no_tool", "Sin herramienta", "No tool");
            AddEntry(entries, "inventory.pickup_amount", "+{0:0}", "+{0:0}");
            AddEntry(entries, "inventory.full", "Mochila llena: libera una ranura.", "Backpack full: free a slot.");
            AddEntry(entries, "inventory.worn", "Herramienta desgastada: menos del 25%.", "Tool worn: below 25%.");
            AddEntry(entries, "inventory.broken", "Herramienta rota: repara o fabrica otra.", "Tool broken: repair or craft another.");
            AddEntry(entries, "survival.mine", "[E] Minar", "[E] Mine");
            AddEntry(entries, "survival.gather", "[E] Recolectar", "[E] Gather");
            AddEntry(entries, "survival.tool_required", "Selecciona una herramienta compatible sin romper.", "Select an unbroken compatible tool.");
            AddEntry(entries, "survival.no_stamina", "Sin estamina para extraer.", "Insufficient stamina to extract.");
            AddEntry(entries, "survival.controls", "I: mochila y fabricación | E: extraer / recolectar\n1: comer | 2: beber | 3: vendaje | 4: antídoto\nConsola: set hunger 0 / set thirst 0 / set bleeding 1 / set poison 1\nCocina/forja: acércate al bloque de estación.", "I: backpack and crafting | E: extract / gather\n1: eat | 2: drink | 3: bandage | 4: antidote\nConsole: set hunger 0 / set thirst 0 / set bleeding 1 / set poison 1\nCooking/forge: approach the station block.");
            AddEntry(entries, "craft.title", "Fabricación", "Crafting");
            AddEntry(entries, "craft.busy", "Fabricando...", "Crafting...");
            AddEntry(entries, "craft.complete", "Fabricación completada.", "Crafting complete.");
            AddEntry(entries, "craft.unavailable", "Revisa ingredientes, estación y espacio.", "Check ingredients, station and space.");
            AddEntry(entries, "craft.ingredient", "{0:0}/{1:0}", "{0:0}/{1:0}");
            AddEntry(entries, "station.backpack", "Mochila", "Backpack");
            AddEntry(entries, "station.camp", "Cocina", "Cooking station");
            AddEntry(entries, "station.city", "Forja", "Forge");
            AddEntry(entries, "status.bleeding", "Sangrado", "Bleeding");
            AddEntry(entries, "status.poison", "Veneno", "Poison");
            AddEntry(entries, "status.hypothermia", "Hipotermia", "Hypothermia");
            AddEntry(entries, "status.wet", "Mojado", "Wet");
            AddEntry(entries, "status.heat", "Calor", "Heat stroke");
            AddEntry(entries, "status.timer", "{0:0} s", "{0:0} s");
            AddEntry(entries, "status.bleeding.help", "Pierdes salud. Usa un vendaje.", "Loses health over time. Use a bandage.");
            AddEntry(entries, "status.poison.help", "Pierdes salud. Usa un antídoto.", "Loses health over time. Use an antidote.");
            AddEntry(entries, "status.hypothermia.help", "El frío reduce estamina y recuperación.", "Cold reduces stamina capacity and regeneration.");
            AddEntry(entries, "status.wet.help", "La ropa mojada pierde aislamiento.", "Wet clothing loses insulation.");
            AddEntry(entries, "status.heat.help", "El calor aumenta la sed.", "Heat increases thirst.");
            string[] ids = { "wood", "herb", "quartz", "raw_meat", "torch", "piton", "pickaxe", "improvised_pickaxe", "knife", "spear", "bronze_relic", "cooked_meat", "water", "bandage", "antidote" };
            string[] es = { "Pino helado", "Hierba medicinal", "Cuarzo de escarcha", "Carne cruda", "Antorcha", "Pitón", "Pico básico", "Pico improvisado", "Cuchillo", "Lanza", "Bronce antiguo", "Carne cocinada", "Agua", "Vendaje", "Antídoto" };
            string[] en = { "Frostpine wood", "Medicinal herb", "Frost quartz", "Raw meat", "Torch", "Piton", "Basic pickaxe", "Improvised pickaxe", "Knife", "Spear", "Ancient bronze", "Cooked meat", "Water", "Bandage", "Antidote" };
            string[] descriptionsEs = { "Material para herramientas y anclajes.", "Ingrediente de vendajes y antídotos.", "Mineral para fabricar y reparar.", "Cocina en una estación para obtener comida.", "Suministro de iluminación para una futura expedición.", "Se consume al colocar un anclaje en pared.", "Extrae mineral y reliquias. Se puede reparar.", "Extrae mineral básico; no sirve para reliquias antiguas.", "Permite recolectar carne de restos.", "Arma de alcance corto.", "Su valor aumenta con la profundidad de extracción.", "Restaura hambre y algo de salud.", "Restaura sed.", "Cura sangrado y restaura salud.", "Elimina el veneno." };
            string[] descriptionsEn = { "Material for tools and anchors.", "Bandage and antidote ingredient.", "Mineral for crafting and repair.", "Cook at a station to make food.", "Lighting supply for a future expedition.", "Consumed when placing a wall anchor.", "Extracts ore and relics. Repairable.", "Extracts basic ore; cannot extract ancient relics.", "Harvests meat from remains.", "Short-range weapon.", "Value increases with extraction depth.", "Restores hunger and some health.", "Restores thirst.", "Cures bleeding and restores health.", "Removes poison." };
            for (int i = 0; i < ids.Length; i++)
            {
                AddEntry(entries, "item." + ids[i], es[i], en[i]); AddEntry(entries, "description." + ids[i], descriptionsEs[i], descriptionsEn[i]);
                AddEntry(entries, "recipe." + ids[i], es[i], en[i]);
            }
            AddEntry(entries, "recipe.repair", "Reparar herramienta seleccionada", "Repair selected tool");
            for (int i = 1; i <= 4; i++) AddEntry(entries, "quick." + i, "[" + i + "]", "[" + i + "]");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}



