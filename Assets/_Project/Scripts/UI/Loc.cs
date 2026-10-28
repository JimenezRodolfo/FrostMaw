using System;
using Abyss.Core;

namespace Abyss.UI
{
    /// <summary>Session-local localization data.</summary>
    public sealed class LocalizationService
    {
        private readonly LocalizationTableSO table;
        /// <summary>Whether English is currently selected.</summary>
        public bool English { get; private set; }
        /// <summary>Raised when visible localized labels must refresh.</summary>
        public event Action Changed;
        /// <summary>Creates a service for a generated string table.</summary>
        public LocalizationService(LocalizationTableSO source) => table = source;
        /// <summary>Changes language and refreshes subscribers.</summary>
        public void SetEnglish(bool value) { if (English == value) return; English = value; Changed?.Invoke(); }
        /// <summary>Returns localized text or the key when no table exists.</summary>
        public string Get(string key) => table != null ? table.Get(key, English) : key ?? string.Empty;
    }
    /// <summary>Convenience string lookup through the active session holder.</summary>
    public static class Loc
    {
        /// <summary>Gets an ES/EN translation using a stable key.</summary>
        public static string Get(string key)
        {
            GameBootstrap bootstrap = GameBootstrap.Instance;
            return bootstrap != null && bootstrap.Services.TryGet(out LocalizationService service) ? service.Get(key) : key ?? string.Empty;
        }
    }
}
