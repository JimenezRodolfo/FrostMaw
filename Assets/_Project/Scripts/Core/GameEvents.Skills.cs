using System;
namespace Abyss.Core
{
    public sealed partial class GameEvents
    {
        /// <summary>Raised after skill ownership and all modifiers are committed.</summary>
        public event Action SkillsChanged;
        /// <summary>Raised once when a durable item crosses from usable to broken.</summary>
        public event Action<string> ItemBroken;
        /// <summary>Requests the shrine view after a gameplay interaction.</summary>
        public event Action SkillShrineOpened;
        /// <summary>Publishes committed skill ownership.</summary>
        public void RaiseSkillsChanged() => SkillsChanged?.Invoke();
        /// <summary>Publishes the stable definition of a newly broken item.</summary>
        public void RaiseItemBroken(string id) => ItemBroken?.Invoke(id);
        /// <summary>Requests shrine presentation.</summary>
        public void RaiseSkillShrineOpened() => SkillShrineOpened?.Invoke();
    }
}
