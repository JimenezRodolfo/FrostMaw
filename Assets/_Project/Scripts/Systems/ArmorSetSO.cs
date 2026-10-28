using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Data-driven three-piece and five-piece insulation set bonuses.</summary>
    [CreateAssetMenu(menuName = "Abyss/Equipment/Armor Set", fileName = "ArmorSet")]
    public sealed class ArmorSetSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Stable set identifier for saves and comparison.")] private string setId;
        [Header("Three pieces")]
        [SerializeField, Tooltip("Intact matching pieces for the minor bonus."), Range(1, 5)] private int minorPieces = 3;
        [SerializeField, Tooltip("Reduction of the additional hunger drain caused by cold."), Range(0f, 1f)] private float coldHungerReduction = 0.15f;
        [Header("Five pieces")]
        [SerializeField, Tooltip("Intact matching pieces for the major bonus."), Range(1, 5)] private int majorPieces = 5;
        [SerializeField, Tooltip("Suppresses the first hypothermia penalty level.")] private bool firstHypothermiaImmunity = true;
        [Header("Deep-set combat bonuses")]
        [SerializeField, Tooltip("Extra defense at the minor threshold."), Min(0f)] private float minorDefense;
        [SerializeField, Tooltip("Additional defense at the major threshold."), Min(0f)] private float majorDefense;
        [SerializeField, Tooltip("Bleeding resistance at the minor threshold."), Range(0f, 1f)] private float minorBleedResist;
        [SerializeField, Tooltip("Additional bleeding resistance at the major threshold."), Range(0f, 1f)] private float majorBleedResist;
        /// <summary>Minor matching-set defense.</summary>
        public float MinorDefense => minorDefense;
        /// <summary>Additional full-set defense.</summary>
        public float MajorDefense => majorDefense;
        /// <summary>Minor matching-set bleeding resistance.</summary>
        public float MinorBleedResist => minorBleedResist;
        /// <summary>Additional full-set bleeding resistance.</summary>
        public float MajorBleedResist => majorBleedResist;
        /// <summary>Stable set identity.</summary>
        public string SetId => setId;
        /// <summary>Required intact matching pieces for reduced cold hunger.</summary>
        public int MinorPieces => minorPieces;
        /// <summary>Required intact matching pieces for first-level immunity.</summary>
        public int MajorPieces => majorPieces;
        /// <summary>Fractional reduction of additional cold hunger.</summary>
        public float ColdHungerReduction => coldHungerReduction;
        /// <summary>Whether the major bonus protects the first hypothermia level.</summary>
        public bool FirstHypothermiaImmunity => firstHypothermiaImmunity;
    }
}
