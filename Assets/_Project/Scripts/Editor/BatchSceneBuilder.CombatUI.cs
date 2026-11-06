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
        private static void BuildCombatHud(GameObject rig, Transform player, UIThemeSO theme)
        {
            Transform parent = rig.transform.Find("HUD/SafeArea");
            UnityEngine.UI.Image weaponPanel = UIBuilder.CreatePanel("WeaponDisplay", parent, theme);
            Place(weaponPanel.rectTransform, 1390f, -900f, 430f, 160f); weaponPanel.raycastTarget = false;
            TMP_Text weapon = DynamicShopLabel("WeaponReadout", parent, theme, 1390f, -905f, 420f, 35f); weapon.fontSize = 21f; weapon.enableAutoSizing = true; weapon.fontSizeMin = 16f; weapon.fontSizeMax = 21f;
            TMP_Text condition = DynamicShopLabel("WeaponCondition", parent, theme, 1390f, -945f, 420f, 35f); condition.fontSize = 21f;
            TMP_Text controls = DynamicShopLabel("CombatControls", parent, theme, 1390f, -985f, 420f, 70f); controls.fontSize = 19f;
            controls.gameObject.AddComponent<UILocalizedLabel>().Configure("combat.controls", controls);
            TMP_Text hit = DynamicShopLabel("CombatHit", parent, theme, 840f, -730f, 450f, 40f); hit.alignment = TextAlignmentOptions.Center;
            for (int i = 0; i < 2; i++)
            {
                UnityEngine.UI.Image cross = UIBuilder.CreatePanel("CombatReticle_" + i, parent, theme);
                cross.GetComponent<UIStyle>().Configure(theme, UIStyle.Role.Text, cross);
                cross.rectTransform.anchorMin = cross.rectTransform.anchorMax = Vector2.one * 0.5f; cross.rectTransform.anchoredPosition = Vector2.zero;
                cross.rectTransform.sizeDelta = i == 0 ? new Vector2(14f, 2f) : new Vector2(2f, 14f); cross.raycastTarget = false;
                Object.DestroyImmediate(cross.GetComponent<UnityEngine.UI.Outline>());
            }
            weapon.gameObject.AddComponent<CombatHUD>().Configure(player.GetComponent<InventoryComponent>(), weapon, condition, hit);
        }
        private static void AddCombatStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath); SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            AddEntry(e, "combat.weapon_controls", "[Clic derecho / RT] {0} · {1}% · {2}\n[R / D-pad derecha] Cambiar arma", "[Right click / RT] {0} · {1}% · {2}\n[R / D-pad right] Cycle weapon");
            AddEntry(e, "combat.condition", "Durabilidad: {0:0}%", "Durability: {0:0}%"); AddEntry(e, "combat.controls", "Clic derecho / RT: atacar\nR / D-pad derecha: cambiar arma", "Right click / RT: attack\nR / D-pad right: cycle weapon");
            AddEntry(e, "combat.target_health", "{0:0} / {1:0}", "{0:0} / {1:0}"); AddEntry(e, "combat.dummy", "Muñeco de práctica", "Practice dummy");
            SetEntry(e, "combat.no_weapon", "Sin arma: fabrica una lanza o una ballesta", "No weapon: craft a spear or crossbow"); AddEntry(e, "combat.ready", "Lista", "Ready");
            AddEntry(e, "combat.hit_amount", "Impacto: {0:0.0}", "Hit: {0:0.0}");
            SetEntry(e, "item.bow", "Ballesta de expedición", "Expedition crossbow"); AddEntry(e, "item.crystal_sword", "Espada de cristal", "Crystal sword");
            SetEntry(e, "description.bow", "Virotes de práctica reutilizables. Gasta estamina al disparar y durabilidad al acertar.", "Reusable practice bolts. Shooting spends stamina; hits spend durability.");
            AddEntry(e, "description.crystal_sword", "Hoja de aleación cristalina para fauna profunda.", "Crystal-alloy blade for deep wildlife.");
            SetEntry(e, "recipe.bow", "Fabricar ballesta", "Craft crossbow"); AddEntry(e, "recipe.crystal_sword", "Fabricar espada de cristal", "Craft crystal sword");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
