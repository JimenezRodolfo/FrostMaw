using System;
using UnityEngine;

namespace Abyss.UI
{
    /// <summary>Bilingual user-facing string table.</summary>
    [CreateAssetMenu(menuName = "Abyss/Localization Table", fileName = "Localization")]
    public sealed class LocalizationTableSO : ScriptableObject
    {
        /// <summary>One ES/EN translation pair.</summary>
        [Serializable]
        public struct Entry
        {
            /// <summary>Stable lookup key.</summary>
            public string key;
            /// <summary>Spanish translation.</summary>
            public string es;
            /// <summary>English translation.</summary>
            public string en;
        }
        [Header("Strings")]
        [SerializeField, Tooltip("ES and EN translations.")] private Entry[] entries = Array.Empty<Entry>();
        /// <summary>Looks up a translation, returning the key when missing.</summary>
        public string Get(string key, bool english)
        {
            for (int i = 0; i < entries.Length; i++)
                if (entries[i].key == key) return english ? entries[i].en : entries[i].es;
            return key ?? string.Empty;
        }
        /// <summary>Populates only an empty table, preserving authored translations.</summary>
        public void Initialize(Entry[] values) { if (entries.Length == 0) entries = values; }
    }
}
