using UnityEditor.SceneManagement;
namespace Abyss.EditorTools
{
    /// <summary>Isolates automated scene fixtures from the editor's current playable start scene.</summary>
    public static class Batch5TestPreparation
    {
        /// <summary>Starts command-line tests from an empty editor scene without modifying saved playable assets.</summary>
        public static void Prepare()
        {
            EditorSceneManager.playModeStartScene = null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
}
