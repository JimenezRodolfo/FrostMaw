using System;
namespace Abyss.Core
{
    public sealed partial class GameEvents
    {
        /// <summary>Raised after camp, stash, bag or persistence state changes.</summary>
        public event Action ExpeditionChanged;
        /// <summary>Requests a camp screen by stable ID; empty closes it.</summary>
        public event Action<string> CampOpened;
        /// <summary>Broadcasts camp screen ownership.</summary>
        public void RaiseCampOpened(string id) => CampOpened?.Invoke(id);
        /// <summary>Broadcasts a completed expedition transaction.</summary>
        public void RaiseExpeditionChanged() => ExpeditionChanged?.Invoke();
    }
}

