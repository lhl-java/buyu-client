#if UNITY_EDITOR
using BuyuClient.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BuyuClient.Editor
{
    /// <summary>
    /// Launches PlayMode visual capture of Start, Harbor Lobby, Modal Shop, and
    /// Populated Multiplayer Table (16:9 + 21:9) into Logs/UiVisualAudit/.
    /// </summary>
    public static class BuyuUiVisualAudit
    {
        [MenuItem("Buyu/Visual Audit/Capture All UI Screens")]
        public static void Run()
        {
            BuyuOnlineSceneBuilder.CreateOrOpenMainScene();
            EditorSceneManager.OpenScene(BuyuOnlineSceneBuilder.MainScenePath, OpenSceneMode.Single);
            var runnerGo = new GameObject("BuyuUiVisualAuditRunner");
            runnerGo.AddComponent<BuyuUiVisualAuditRunner>();
            EditorApplication.isPlaying = true;
        }
    }
}
#endif
