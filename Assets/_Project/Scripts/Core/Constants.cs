namespace Abyss.Core
{
    /// <summary>Shared physics, UI sorting and generated asset identifiers.</summary>
    public static class Constants
    {
        /// <summary>Unity built-in Default layer (props, buildings).</summary>
        public const int DefaultLayer = 0;
        /// <summary>Climbable surface layer.</summary>
        public const int ClimbableLayer = 8;
        /// <summary>Interactable object layer.</summary>
        public const int InteractableLayer = 9;
        /// <summary>Enemy layer.</summary>
        public const int EnemyLayer = 10;
        /// <summary>Player layer.</summary>
        public const int PlayerLayer = 11;
        /// <summary>Ground layer.</summary>
        public const int GroundLayer = 12;
        /// <summary>Death ragdoll bodies (collide with the world only).</summary>
        public const int RagdollLayer = 13;
        /// <summary>Soft landing volumes (snow drifts, canopies): trigger queries only, they collide with nothing.</summary>
        public const int SoftLandingLayer = 14;
        /// <summary>Built-in player tag.</summary>
        public const string PlayerTag = "Player";
        /// <summary>Camp tag.</summary>
        public const string CampTag = "Camp";
        /// <summary>Interaction tag.</summary>
        public const string InteractableTag = "Interactable";
        /// <summary>World marker sorting order.</summary>
        public const int WorldCanvasOrder = 0;
        /// <summary>HUD sorting order.</summary>
        public const int HudCanvasOrder = 10;
        /// <summary>Menu sorting order.</summary>
        public const int MenuCanvasOrder = 100;
        /// <summary>Overlay sorting order.</summary>
        public const int OverlayCanvasOrder = 200;
        /// <summary>Generated project root.</summary>
        public const string ProjectRoot = "Assets/_Project";
        /// <summary>Default balance asset path.</summary>
        public const string BalancePath = ProjectRoot + "/ScriptableObjects/Balance/GameBalance.asset";
        /// <summary>Generated UI prefab folder.</summary>
        public const string UiPrefabFolder = ProjectRoot + "/Prefabs/UI";
    }
}
