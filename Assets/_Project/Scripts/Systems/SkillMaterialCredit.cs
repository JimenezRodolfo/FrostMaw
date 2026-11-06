using System;
namespace Abyss.Systems
{
    /// <summary>Persistent fractional and undelivered Scrapper material quantity.</summary>
    [Serializable]
    public struct SkillMaterialCredit
    {
        /// <summary>Stable ingredient catalog identity.</summary>
        public string itemId;
        /// <summary>Fractional units owed, including whole units when the backpack is full.</summary>
        public float amount;
    }
}
