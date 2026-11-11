using UnityEngine;
namespace Abyss.UI
{
    /// <summary>Shared portrait pairs ordered explorer, merchant, smith, tailor, cartographer and elder.</summary>
    [CreateAssetMenu(menuName = "Abyss/UI/Portrait Library", fileName = "PortraitLibrary")]
    public sealed class PortraitLibrarySO : ScriptableObject
    {
        [Header("Generated expression pairs")]
        [SerializeField, Tooltip("Neutral sprites by stable dialogue identity.")] private Sprite[] neutral = new Sprite[6];
        [SerializeField, Tooltip("Speaking sprites in the same identity order.")] private Sprite[] speaking = new Sprite[6];
        /// <summary>Number of supported portrait identities.</summary>
        public int Count => neutral.Length;
        /// <summary>Returns the requested expression without allocating or changing gameplay state.</summary>
        public Sprite Get(int identity, int expression)
        {
            if ((uint)identity >= neutral.Length) return null;
            return expression != 0 && (uint)identity < speaking.Length && speaking[identity] != null ? speaking[identity] : neutral[identity];
        }
    }
}
