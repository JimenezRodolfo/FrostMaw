using System.Collections.Generic;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        /// <summary>Playtest fixes after the polish pass: the explorer controller gains its axe chop (scenes copied from older
        /// batches lacked the state), woodcutting and mining strike sounds, cooking recipes listed first, and the J quest log
        /// cloned from the Elder board, birds plucked for feathers. Idempotent.</summary>
        private static void BuildPlaytestFixes(GameObject generated, GameBalanceSO balance)
        {
            AddPlaytestStrings();
            UIManager manager = generated.GetComponentInChildren<UIManager>(true);
            Transform rig = manager.transform, menus = rig.Find("Menus/SafeArea");
            RefreshExplorerAnimator(generated, balance);
            WireGatherSounds(generated);
            OrderRecipes(rig);
            BuildQuestLog(generated, manager, menus);
            SortCreatureLoot(generated);
            BuildPropModels();
        }

        // ------------------------------------------------------------------------------------- explorer animator
        // the Batch 6 explorer controller predates the axe: add the chop state in place (same asset, same GUID) and
        // rebuild the one-shot durations so they line up with PlayerAnimatorDriver.StateNames again
        private static void RefreshExplorerAnimator(GameObject generated, GameBalanceSO balance)
        {
            foreach (PlayerAnimatorDriver driver in generated.GetComponentsInChildren<PlayerAnimatorDriver>(true))
            {
                SerializedObject s = new SerializedObject(driver);
                Animator animator = s.FindProperty("animator").objectReferenceValue as Animator;
                AnimatorController controller = animator != null ? animator.runtimeAnimatorController as AnimatorController : null;
                if (controller == null || controller.layers.Length == 0) continue;
                AnimatorStateMachine machine = controller.layers[0].stateMachine;
                if (StateNamed(machine, "AxeChop") == null)
                {
                    AnimatorState swing = StateNamed(machine, "PickaxeSwing");
                    if (swing != null && swing.motion is AnimationClip clip)
                    {
                        AnimatorState chop = machine.AddState("AxeChop", new Vector3(520f, 620f, 0f)); chop.motion = clip;
                        chop.speed = balance.AxeChopSeconds > 0f ? clip.length / balance.AxeChopSeconds : swing.speed; // short woodcutter chop
                        EditorUtility.SetDirty(controller);
                    }
                }
                AnimatorStateMachine upper = controller.layers.Length > PlayerAnimatorDriver.UpperLayer ? controller.layers[PlayerAnimatorDriver.UpperLayer].stateMachine : null;
                int count = PlayerAnimatorDriver.StateNames.Length;
                SerializedProperty durations = s.FindProperty("durations"); durations.arraySize = count + PlayerAnimatorDriver.UpperStateNames.Length;
                for (int i = 0; i < count; i++) durations.GetArrayElementAtIndex(i).floatValue = StateSeconds(StateNamed(machine, PlayerAnimatorDriver.StateNames[i]), 1f);
                for (int i = 0; i < PlayerAnimatorDriver.UpperStateNames.Length; i++)
                {
                    string name = PlayerAnimatorDriver.UpperStateNames[i];
                    durations.GetArrayElementAtIndex(count + i).floatValue = name == "UpperEmpty" ? 0f : StateSeconds(upper != null ? StateNamed(upper, name) : null, 1f);
                }
                s.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
        }

        private static AnimatorState StateNamed(AnimatorStateMachine machine, string name)
        {
            foreach (ChildAnimatorState child in machine.states) if (child.state != null && child.state.name == name) return child.state;
            return null;
        }

        // played length of a one-shot (clip length over state speed); blend trees loop, so they keep the fallback
        private static float StateSeconds(AnimatorState state, float fallback)
            => state != null && state.motion is AnimationClip clip ? clip.length / Mathf.Max(0.01f, Mathf.Abs(state.speed)) : fallback;

        // ------------------------------------------------------------------------------------- gathering sounds
        private static void WireGatherSounds(GameObject generated)
        {
            AudioClip chop = Sfx("chop", CombatSfx.Chop), pick = Sfx("pick", CombatSfx.Pick);
            foreach (CombatImpactEffects effects in generated.GetComponentsInChildren<CombatImpactEffects>(true)) effects.ConfigureGather(chop, pick);
        }

        // ------------------------------------------------------------------------------------- recipes
        // cooking first, then medicine, then tools/weapons/gear, repairs last (the list was alphabetical: meat hid among repairs)
        private static void OrderRecipes(Transform rig)
        {
            foreach (CraftingUI ui in rig.GetComponentsInChildren<CraftingUI>(true))
            {
                SerializedProperty list = new SerializedObject(ui).FindProperty("rows");
                List<CraftingRecipeView> rows = new List<CraftingRecipeView>();
                for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue is CraftingRecipeView view) rows.Add(view);
                if (rows.Count < 2) continue;
                List<Vector2> slots = new List<Vector2>(); List<int> siblings = new List<int>();
                foreach (CraftingRecipeView row in rows) { slots.Add(((RectTransform)row.transform).anchoredPosition); siblings.Add(row.transform.GetSiblingIndex()); }
                slots.Sort((a, b) => b.y.CompareTo(a.y)); siblings.Sort();
                List<int> order = new List<int>(); for (int i = 0; i < rows.Count; i++) order.Add(i);
                int[] priority = new int[rows.Count];
                for (int i = 0; i < rows.Count; i++) priority[i] = RecipePriority(rows[i]);
                order.Sort((a, b) => priority[a] != priority[b] ? priority[a].CompareTo(priority[b]) : ((RectTransform)rows[b].transform).anchoredPosition.y.CompareTo(((RectTransform)rows[a].transform).anchoredPosition.y));
                for (int k = 0; k < order.Count; k++)
                {
                    RectTransform rect = (RectTransform)rows[order[k]].transform;
                    rect.anchoredPosition = slots[k]; rect.SetSiblingIndex(siblings[k]);
                }
            }
        }

        private static int RecipePriority(CraftingRecipeView view)
        {
            SerializedObject s = new SerializedObject(view);
            CraftingManager crafting = s.FindProperty("crafting").objectReferenceValue as CraftingManager;
            CraftingRecipeSO recipe = crafting != null ? crafting.GetRecipe(s.FindProperty("index").intValue) : null;
            if (recipe == null || recipe.Result == null) return 3; // repairs
            if (recipe.Result is ConsumableItemSO food) return food.Food > 0f ? 0 : 1;
            return 2;
        }

        // ------------------------------------------------------------------------------------- quest log (J)
        private static void BuildQuestLog(GameObject generated, UIManager manager, Transform menus)
        {
            QuestBoardScreen board = menus != null ? menus.GetComponentInChildren<QuestBoardScreen>(true) : null;
            if (board == null) return;
            foreach (string stale in new[] { "QuestLog", "QuestLogBackdrop" }) { Transform old = FindDeep(menus, stale); if (old != null) Object.DestroyImmediate(old.gameObject); }
            SerializedObject b = new SerializedObject(board);
            GameObject boardVeil = b.FindProperty("backdrop").objectReferenceValue as GameObject;
            GameObject veil = null;
            if (boardVeil != null) { veil = Object.Instantiate(boardVeil, boardVeil.transform.parent); veil.name = "QuestLogBackdrop"; veil.SetActive(false); }
            GameObject log = Object.Instantiate(board.gameObject, board.transform.parent); log.name = "QuestLog";
            if (veil != null) veil.transform.SetAsLastSibling(); // the veil sits right under its window
            log.transform.SetAsLastSibling();
            Object.DestroyImmediate(log.GetComponent<QuestBoardScreen>());
            foreach (UILocalizedLabel label in log.GetComponentsInChildren<UILocalizedLabel>(true))
                if (string.IsNullOrEmpty(new SerializedObject(label).FindProperty("key").stringValue)) Object.DestroyImmediate(label); // texts written by the log itself
            Transform root = log.transform;
            TMP_Text title = Text(root, "Title");
            if (title != null) { UILocalizedLabel heading = title.GetComponent<UILocalizedLabel>(); if (heading == null) heading = title.gameObject.AddComponent<UILocalizedLabel>(); heading.Configure("quest.log", title); title.text = "Quests"; }
            List<Button> rows = new List<Button>(); List<TMP_Text> labels = new List<TMP_Text>();
            for (int i = 0; ; i++)
            {
                Transform row = FindDeep(root, "Quest" + i); if (row == null) break;
                Button button = row.GetComponent<Button>(); if (button == null) break;
                rows.Add(button); labels.Add(button.GetComponentInChildren<TMP_Text>(true));
            }
            if (rows.Count == 0) { Object.DestroyImmediate(log); if (veil != null) Object.DestroyImmediate(veil); return; }
            Button action = Control(root, "Action"), previous = Control(root, "Previous"), next = Control(root, "Next"), close = Control(root, "Close");
            QuestLogScreen screen = log.AddComponent<QuestLogScreen>();
            screen.Configure(log.GetComponent<CanvasGroup>(), rows[0].gameObject);
            screen.ConfigureLog(manager, b.FindProperty("campaign").objectReferenceValue as CampaignController, b.FindProperty("inventory").objectReferenceValue as InventoryComponent,
                b.FindProperty("expedition").objectReferenceValue as ExpeditionController, generated.GetComponentInChildren<ObjectiveCompass>(true),
                rows.ToArray(), labels.ToArray(), Text(root, "DetailTitle"), Text(root, "DetailBody"), Text(root, "DetailObjective"), Text(root, "DetailRewards"), Text(root, "Level"),
                action, action != null ? action.GetComponentInChildren<TMP_Text>(true) : null, previous, next, close, veil);
            AddScreenOnce(manager, screen); screen.Hide();
        }

        private static TMP_Text Text(Transform root, string name) { Transform t = FindDeep(root, name); return t != null ? t.GetComponent<TMP_Text>() : null; }
        private static Button Control(Transform root, string name) { Transform t = FindDeep(root, name); return t != null ? t.GetComponent<Button>() : null; }

        // ------------------------------------------------------------------------------------- strings
        private static void AddPlaytestStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            SetEntry(e, "quest.log", "Misiones", "Quests");
            SetEntry(e, "quest.track", "Seguir esta misión", "Follow this quest");
            SetEntry(e, "quest.following", "Siguiendo", "Following");
            SetEntry(e, "quest.tracked_mark", "» ", "» ");
            SetEntry(e, "quest.tracked", "Misión seguida: la brújula (V) te guía", "Quest followed: the compass (V) shows the way");
            SetEntry(e, "quest.log_help", "J: seguir la resaltada  ·  Esc: cerrar", "J: follow highlighted  ·  Esc: close");
            SetEntry(e, "quest.log_empty", "Sin misiones activas. Habla con el anciano del pueblo.", "No active quests. Talk to the village Elder.");
            SetEntry(e, "travel.budget", "Hambre disponible: {0}  ·  Comida en la mochila: {1}", "Spare hunger: {0}  ·  Food in backpack: {1}");
            SetEntry(e, "travel.no_food", "Te falta hambre o comida para subir.", "Not enough hunger or food to climb.");
            Tut(e, "tutorial.travel", "Piedras de paso",
                "Hay una piedra en el pueblo y otra al empezar cada capa. Acércate para despertarla y úsala para viajar entre las que conoces. Bajar es gratis; subir gasta hambre (y comida de la mochila si no basta).",
                "Waystones",
                "There is one stone in the village and one at the start of every layer. Walk up to wake it and use it to travel between the ones you know. Going down is free; climbing costs hunger (and backpack food if that is not enough).",
                "[E] Viajar", "[E] Travel");
            SetEntry(e, "tutorial.travel.caps", "E=Viajar|Bajar=Gratis|Subir=Hambre", "E=Travel|Down=Free|Up=Hunger");
            SetEntry(e, "tutorial.compass.caps", "V=Objetivo|J=Misiones", "V=Objective|J=Quests");
            AddLootStrings(e);
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
