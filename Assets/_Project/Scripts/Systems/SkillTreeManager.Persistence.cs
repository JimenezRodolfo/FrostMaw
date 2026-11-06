using System;
using Abyss.Player;
using UnityEngine;
namespace Abyss.Systems
{
    public sealed partial class SkillTreeManager
    {
        /// <summary>Captures stable ownership, cooldown and undelivered material credits.</summary>
        public void Capture(ExpeditionSaveData data)
        {
            int count = 0; for (int i = 0; i < NodeCount; i++) if (unlocked[i]) count++;
            data.unlockedSkillIds = new string[count]; int next = 0;
            for (int i = 0; i < NodeCount; i++) if (unlocked[i]) data.unlockedSkillIds[next++] = nodes[i].SkillId;
            data.skillModifiers = BuildContribution(unlocked); data.secondWindRemaining = modifiers.SecondWindRemaining;
            data.scrapCredits = new SkillMaterialCredit[materials.Length];
            for (int i = 0; i < materials.Length; i++) data.scrapCredits[i] = new SkillMaterialCredit { itemId = materials[i].ItemId, amount = credits[i] };
        }
        /// <summary>Validates all node IDs, chains and ledger entries and rebuilds effects from current authored definitions.</summary>
        public bool CanRestore(ExpeditionSaveData data, out PlayerStatsModifier.Contribution contribution)
        {
            contribution = default;
            if (!ready || data == null || data.unlockedSkillIds == null || data.unlockedSkillIds.Length > NodeCount
                || !float.IsFinite(data.secondWindRemaining) || data.secondWindRemaining < 0f || data.secondWindRemaining > balance.SecondWindCooldown
                || data.scrapCredits == null || data.scrapCredits.Length > materials.Length) return false;
            bool[] staged = new bool[NodeCount];
            for (int i = 0; i < data.unlockedSkillIds.Length; i++)
            {
                int index = FindNode(data.unlockedSkillIds[i]); if (index < 0 || staged[index]) return false; staged[index] = true;
            }
            for (int i = 0; i < NodeCount; i++) if (staged[i] && i % 5 != 0 && !staged[i - 1]) return false;
            contribution = BuildContribution(staged);
            if (!PlayerStatsModifier.ValidSkillFields(contribution) || (data.secondWindRemaining > 0f && contribution.secondWindRecovery <= 0f)) return false;
            for (int i = 0; i < data.scrapCredits.Length; i++)
            {
                SkillMaterialCredit credit = data.scrapCredits[i];
                if (FindMaterial(credit.itemId) < 0 || !float.IsFinite(credit.amount) || credit.amount < 0f || credit.amount > int.MaxValue / 2f
                    || (credit.amount > 0f && contribution.scrapRecovery <= 0f)) return false;
                for (int j = 0; j < i; j++) if (data.scrapCredits[j].itemId == credit.itemId) return false;
            }
            return true;
        }
        /// <summary>Stages a validated restore before the expedition publishes combined equipment and skill state.</summary>
        public bool StageRestore(ExpeditionSaveData data)
        {
            if (!CanRestore(data, out PlayerStatsModifier.Contribution contribution)) return false;
            Array.Clear(unlocked, 0, unlocked.Length); Array.Clear(credits, 0, credits.Length);
            for (int i = 0; i < data.unlockedSkillIds.Length; i++) unlocked[FindNode(data.unlockedSkillIds[i])] = true;
            for (int i = 0; i < data.scrapCredits.Length; i++) credits[FindMaterial(data.scrapCredits[i].itemId)] = data.scrapCredits[i].amount;
            modifiers.StageSkillRestore(contribution); modifiers.RestoreSecondWind(data.secondWindRemaining); return true;
        }
        /// <summary>Reads pending material credit for diagnostics and verification.</summary>
        public float MaterialCredit(string itemId) { int i = FindMaterial(itemId); return i < 0 || credits == null ? 0f : credits[i]; }
    }
}
