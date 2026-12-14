using Abyss.Core;
using Abyss.Systems;
namespace Abyss.UI
{
    /// <summary>Localized quest captions shared by the Elder board and the HUD tracker.</summary>
    public static class QuestText
    {
        /// <summary>Localized display name of a quest target id.</summary>
        public static string Target(QuestSO quest, InventoryComponent inventory, ExpeditionController expedition)
        {
            string id = quest.TargetId;
            if (string.IsNullOrEmpty(id)) return Loc.Get("quest.any");
            switch (quest.Objective)
            {
                case QuestObjective.KillCreature: return Loc.Get("fauna." + id);
                case QuestObjective.ReachPlace: return Loc.Get("place." + id);
                case QuestObjective.FoundCamp:
                    for (int i = 0; i < expedition.CampCount; i++) if (expedition.GetCamp(i).CampId == id) return Loc.Get(expedition.GetCamp(i).NameKey);
                    return id;
                default: ItemDataSO item = inventory.ResolveItem(id); return item != null ? Loc.Get(item.NameKey) : id;
            }
        }
        /// <summary>One-line objective with progress, e.g. "Extract Ancient bronze 1/3".</summary>
        public static string Objective(CampaignController campaign, int index, InventoryComponent inventory, ExpeditionController expedition)
        {
            QuestSO quest = campaign.GetQuest(index);
            string line = string.Format(Loc.Get("quest.objective." + (int)quest.Objective), Target(quest, inventory, expedition), campaign.GetProgress(index), quest.Amount);
            return campaign.GetStatus(index) == QuestStatus.ReadyToTurnIn ? Loc.Get("quest.return_elder") : line;
        }
        /// <summary>Reward summary.</summary>
        public static string Rewards(QuestSO quest)
        {
            string text = string.Format(Loc.Get("quest.rewards"), quest.RewardExperience, quest.RewardCoins);
            for (int i = 0; i < quest.RewardItems.Length; i++)
                if (quest.RewardItems[i].item != null) text += ", " + quest.RewardItems[i].amount + "x " + Loc.Get(quest.RewardItems[i].item.NameKey);
            return text;
        }
    }
}
