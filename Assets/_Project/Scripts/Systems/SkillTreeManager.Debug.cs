using Abyss.Core;
namespace Abyss.Systems
{
    public sealed partial class SkillTreeManager
    {
        /// <summary>Development grant requested by the user: enough unspent points for every remaining node.</summary>
        public bool FillTreeResonance()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!ready) return false;
            long remaining = 0; for (int i = 0; i < NodeCount; i++) if (!unlocked[i]) remaining += nodes[i].Cost;
            return remaining <= int.MaxValue && economy.TopUpResonance((int)remaining);
#else
            return false;
#endif
        }
    }
}
