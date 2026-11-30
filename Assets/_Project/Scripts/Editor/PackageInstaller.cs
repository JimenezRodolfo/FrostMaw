using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace Abyss.EditorTools
{
    /// <summary>Installs the project's extra Unity packages headless through the Package Manager (run in batch mode without -quit:
    /// the request resolves on later editor ticks and this class exits the editor itself).</summary>
    public static class PackageInstaller
    {
        private static readonly string[] PackagesToAdd = { "com.unity.animation.rigging" };
        private const double TimeoutSeconds = 600;
        private static AddAndRemoveRequest request;
        private static double deadline;

        /// <summary>Entry point: -executeMethod Abyss.EditorTools.PackageInstaller.Install (no -quit).</summary>
        public static void Install()
        {
            Debug.Log("[PackageInstaller] Adding: " + string.Join(", ", PackagesToAdd));
            request = Client.AddAndRemove(packagesToAdd: PackagesToAdd, packagesToRemove: new string[0]);
            deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (request == null) return;
            if (!request.IsCompleted)
            {
                if (EditorApplication.timeSinceStartup <= deadline) return;
                EditorApplication.update -= Poll;
                Debug.LogError("[PackageInstaller] Timed out waiting for UPM.");
                EditorApplication.Exit(2);
                return;
            }
            EditorApplication.update -= Poll;
            if (request.Status == StatusCode.Success)
            {
                Debug.Log("[PackageInstaller] Resolved: " + string.Join(", ", request.Result.Select(p => p.name + "@" + p.version)));
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError("[PackageInstaller] Failed: " + request.Error?.message);
                EditorApplication.Exit(1);
            }
        }
    }
}
