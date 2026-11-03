using System;
using Abyss.Player;
using UnityEngine;
namespace Abyss.Systems
{
    public sealed partial class ExpeditionController
    {
        /// <summary>Captures the complete implemented expedition state with stable catalog and camp IDs.</summary>
        public ExpeditionSaveData CaptureState()
        {
            CampRecord[] camps = new CampRecord[definitions.Length];
            for (int i = 0; i < camps.Length; i++) camps[i] = new CampRecord { campId = definitions[i].CampId, founded = founded[i], stash = stashes[i].Capture() };
            LootBagRecord[] dropped = new LootBagRecord[BagCount]; int index = 0;
            for (int i = 0; i < bags.Count; i++) if (bags[i] != null && bags[i].HasLoot) dropped[index++] = bags[i].Capture();
            ExpeditionSaveData captured = new ExpeditionSaveData
            {
                saveVersion = ExpeditionSaveSerializer.CurrentVersion, combatDataVersion = 1, backpack = inventory.CaptureState(), selectedTool = inventory.SelectedToolIndex, selectedWeapon = inventory.SelectedWeaponIndex,
                equipment = equipment.CaptureState(), camps = camps, bags = dropped, lastCampId = definitions[lastCamp].CampId,
                deepestDepth = Mathf.Max(DeepestDepth, Mathf.Max(0f, -inventory.transform.position.y)), position = inventory.transform.position,
                health = vitals.Health, hunger = vitals.Hunger, thirst = vitals.Thirst, stamina = stamina.Current,
                statuses = vitals.CaptureStatuses(), hypothermia = temperature.State.Hypothermia, heatStroke = temperature.State.HeatStroke,
                skillModifiers = modifiers.SkillState, trainingChestOpened = !trainingChest.Available,
                coins = progression.coins, resonancePoints = progression.resonancePoints,
                unlockedSkillIds = (string[])progression.unlockedSkillIds.Clone(), soldRelicIds = (string[])progression.soldRelicIds.Clone(), extractedRelicIds = (string[])progression.extractedRelicIds.Clone()
            };
            if (services.TryGet(out EconomyComponent economy)) economy.Capture(captured);
            if (services.TryGet(out SkillTreeManager skills)) skills.Capture(captured);
            if (services.TryGet(out CampaignController campaign)) captured.campaign = campaign.Capture();
            if (services.TryGet(out FastTravelNetwork travel)) captured.waystones = travel.Capture();
            return captured;
        }
        /// <summary>Writes a last-good atomic save only at the currently founded respawn camp.</summary>
        public bool SaveNow()
        {
            if (vitals.IsDead || !world.IsReady || !NearCamp(lastCamp, balance.InteractionRadius)) return false;
            ExpeditionSaveData data = CaptureState();
            bool saved = ValidateState(data, out _, out _, out _, out _) && ExpeditionSaveSerializer.TryWrite(savePath, data, balance.MaximumSaveBytes);
            if (saved) allowAutosave = true; return saved;
        }
        /// <summary>Loads one explicit file; corrupt or future payloads leave the running expedition unchanged.</summary>
        public bool LoadNow()
        {
            savePending = false;
            bool loaded = ExpeditionSaveSerializer.TryRead(savePath, balance.MaximumSaveBytes, out ExpeditionSaveData data) && TryApplyState(data);
            if (!loaded) allowAutosave = false;
            return loaded;
        }
        private bool ValidPosition(Vector3 point)
        {
            float horizontal = balance.ShaftRadius * 4f;
            return float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z) && Mathf.Abs(point.x) <= horizontal && Mathf.Abs(point.z) <= horizontal
                && point.y <= balance.ShaftSegmentHeight && point.y >= -world.WorldDepth - balance.ShaftSegmentHeight;
        }
        private static bool ValidSkills(PlayerStatsModifier.Contribution value)
        {
            return PlayerStatsModifier.ValidSkillFields(value) && float.IsFinite(value.staminaBonus) && value.staminaBonus >= -1f && value.staminaBonus <= 100f
                && float.IsFinite(value.regenBonus) && float.IsFinite(value.drainReduction) && float.IsFinite(value.vitalDrainReduction)
                && float.IsFinite(value.durabilityReduction) && float.IsFinite(value.damageBonus) && float.IsFinite(value.vibrationReduction)
                && float.IsFinite(value.warmth) && float.IsFinite(value.heatResist) && float.IsFinite(value.defense) && float.IsFinite(value.bleedResist)
                && float.IsFinite(value.sandProtection) && value.sandProtection >= 0f && value.sandProtection <= 1f
                && float.IsFinite(value.grip) && float.IsFinite(value.carryBonus) && float.IsFinite(value.environmentalPenaltyReduction);
        }
        private bool ValidateState(ExpeditionSaveData data, out bool[] active, out ItemStorage[] storage, out ItemStorage[] cargo, out int respawn)
        {
            active = null; storage = null; cargo = null; respawn = -1;
            if (!ExpeditionSaveSerializer.TryMigrate(data) || !ValidPosition(data.position) || !float.IsFinite(data.deepestDepth) || data.deepestDepth < Mathf.Max(0f, -data.position.y)
                || data.deepestDepth > world.WorldDepth + balance.ShaftSegmentHeight || data.coins < 0 || data.resonancePoints < 0 || !ValidSkills(data.skillModifiers)) return false;
            if (services.TryGet(out EconomyComponent economy) && !economy.CanRestore(data)) return false;
            PlayerStatsModifier.Contribution restoredSkills = data.skillModifiers;
            if (services.TryGet(out SkillTreeManager skills) && !skills.CanRestore(data, out restoredSkills)) return false;
            if (!vitals.CanRestoreState(data) || data.stamina > balance.MaxStamina * Mathf.Max(1f, 1f + restoredSkills.staminaBonus)
                || !inventory.CanRestoreState(data.backpack, data.selectedTool) || !inventory.CanRestoreWeapon(data.backpack, data.selectedWeapon) || !equipment.CanRestoreState(data.equipment)) return false;
            if (data.camps == null || data.camps.Length != definitions.Length || data.bags == null) return false;
            active = new bool[definitions.Length]; storage = new ItemStorage[definitions.Length];
            for (int i = 0; i < data.camps.Length; i++)
            {
                CampRecord camp = data.camps[i]; if (camp == null) return false;
                int index = FindCamp(camp.campId); if (index < 0 || storage[index] != null || camp.stash == null || camp.stash.Length != balance.CampStashSlots) return false;
                ItemStorage stash = new ItemStorage(balance.CampStashSlots); if (!stash.TryRestore(camp.stash, inventory) || (!camp.founded && !stash.IsEmpty)) return false;
                storage[index] = stash; active[index] = camp.founded;
            }
            respawn = FindCamp(data.lastCampId); if (respawn < 0 || !active[0] || !active[respawn]) return false;
            cargo = new ItemStorage[data.bags.Length];
            for (int i = 0; i < data.bags.Length; i++)
            {
                LootBagRecord bag = data.bags[i]; if (bag == null || !ValidPosition(bag.position) || bag.items == null || bag.items.Length != inventory.SlotCount) return false;
                cargo[i] = new ItemStorage(inventory.SlotCount); if (!cargo[i].TryRestore(bag.items, inventory) || cargo[i].IsEmpty) return false;
            }
            return true;
        }
        /// <summary>Validates all player, camp and bag records before committing any live state or emitting restore events.</summary>
        public bool TryApplyState(ExpeditionSaveData data)
        {
            if (!ValidateState(data, out bool[] active, out ItemStorage[] storage, out ItemStorage[] cargo, out int respawn)) return false;
            jobs.Cancel();
            savePending = loadPending = deathPending = respawnPending = respawning = false;
            founded = active; stashes = storage; lastCamp = respawn; DeepestDepth = data.deepestDepth; openedCamp = -1;
            events.RaiseCampOpened(string.Empty);
            for (int i = 0; i < bags.Count; i++) if (bags[i] != null) { bags[i].ReplaceContents(new ItemStorage(inventory.SlotCount)); bags[i].gameObject.SetActive(false); }
            for (int i = 0; i < cargo.Length; i++)
            { LootBag bag = AcquireBag(); bag.ReplaceContents(cargo[i]); bag.transform.position = data.bags[i].position; bag.gameObject.SetActive(true); }
            inventory.TryRestoreState(data.backpack, data.selectedTool, false); equipment.TryRestoreState(data.equipment, false); inventory.RestoreWeaponSelection(data.selectedWeapon);
            progression = new ExpeditionSaveData { coins = data.coins, resonancePoints = data.resonancePoints, unlockedSkillIds = (string[])data.unlockedSkillIds.Clone(), soldRelicIds = (string[])data.soldRelicIds.Clone(), extractedRelicIds = (string[])data.extractedRelicIds.Clone() };
            if (services.TryGet(out EconomyComponent economy)) economy.TryRestore(data, false);
            trainingChest.RestoreOpened(data.trainingChestOpened);
            if (services.TryGet(out SkillTreeManager skills)) skills.StageRestore(data);
            else modifiers.StageSkillRestore(data.skillModifiers);
            equipment.PublishRestoredState();
            Teleport(data.position); vitals.TryRestoreState(data); temperature.RestoreIllness(data.hypothermia, data.heatStroke); stamina.SetCurrent(data.stamina);
            if (services.TryGet(out CampaignController campaign)) campaign.Restore(data.campaign);
            if (services.TryGet(out FastTravelNetwork travel)) travel.Restore(data.waystones);
            allowAutosave = true; inventory.PublishRestoredState(); events.RaiseEconomyChanged(); events.RaiseSkillsChanged(); events.RaiseExpeditionChanged(); return true;
        }
    }
}





