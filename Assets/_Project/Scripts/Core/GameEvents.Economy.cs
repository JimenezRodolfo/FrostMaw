using System;
namespace Abyss.Core
{
    public sealed partial class GameEvents
    {
        /// <summary>Raised after a committed currency or relic-ledger change.</summary>
        public event Action EconomyChanged;
        /// <summary>Raised only after successful world extraction of a relic definition.</summary>
        public event Action<string> RelicExtracted;
        /// <summary>Requests a merchant screen using its stable definition ID.</summary>
        public event Action<string> TraderOpened;
        /// <summary>Publishes a completed economy transaction.</summary>
        public void RaiseEconomyChanged() => EconomyChanged?.Invoke();
        /// <summary>Publishes an actual relic extraction, excluding grants and bag recovery.</summary>
        public void RaiseRelicExtracted(string id) => RelicExtracted?.Invoke(id);
        /// <summary>Requests presentation for a reachable trader.</summary>
        public void RaiseTraderOpened(string id) => TraderOpened?.Invoke(id);
    }
}
