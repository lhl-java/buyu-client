#if UNITY_EDITOR
using System.Collections;
using System.IO;
using BuyuClient.Fishing;
using UnityEditor;
using UnityEngine;

namespace BuyuClient.UI
{
    /// <summary>
    /// Editor-only PlayMode visual capture driver that renders live screenshots of
    /// Start, Harbor Lobby, Modal Shop, and Populated Multiplayer Table (16:9 + 21:9).
    /// </summary>
    public sealed class BuyuUiVisualAuditRunner : MonoBehaviour
    {
        private string _outDir;
        private Camera _cam;

        private IEnumerator Start()
        {
            _outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/UiVisualAudit"));
            Directory.CreateDirectory(_outDir);

            BuyuOnlineGameController ctrl = null;
            for (int i = 0; i < 60; i++)
            {
                ctrl = FindAnyObjectByType<BuyuOnlineGameController>();
                if (ctrl != null && ctrl.IsVisualAuditReady) break;
                yield return null;
            }
            if (ctrl == null || !ctrl.IsVisualAuditReady)
            {
                Debug.LogError("[BuyuUiVisualAudit] Controller never became ready.");
                Finish(1);
                yield break;
            }

            _cam = Camera.main;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.isRootCanvas)
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = _cam;
                    c.planeDistance = 10f;
                    break;
                }
            }

            // 1. Start Screen (1920x1080)
            ctrl.VisualAuditShowStart();
            yield return WaitFrames(3);
            Capture(1920, 1080, "01-start-1920x1080.png");

            // 2. Harbor Lobby (1920x1080)
            ctrl.VisualAuditShowLobby();
            yield return WaitFrames(3);
            Capture(1920, 1080, "02-lobby-1920x1080.png");

            // 3. Modal Window (Shop Cosmetics 1920x1080)
            ctrl.VisualAuditOpenShopModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "03-modal-shop-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 4. Populated Multiplayer Table (1920x1080 16:9)
            ctrl.VisualAuditShowPopulatedTable();
            yield return WaitFrames(4);
            Capture(1920, 1080, "04-table-1920x1080.png");

            // 5. Populated Multiplayer Table (1920x900 ultrawide matching Free Aspect!)
            Capture(1920, 900, "05-table-ultrawide-1920x900.png");

            Debug.Log($"[BuyuUiVisualAudit] Captured all 5 live UI renders to {_outDir}");
            Finish(0);
        }

        private static IEnumerator WaitFrames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        private void Capture(int width, int height, string fileName)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            _cam.targetTexture = rt;
            _cam.aspect = (float)width / height;
            Canvas.ForceUpdateCanvases();
            _cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            File.WriteAllBytes(Path.Combine(_outDir, fileName), tex.EncodeToPNG());
            Destroy(tex);
            _cam.targetTexture = null;
            rt.Release();
            Destroy(rt);
        }

        private static void Finish(int exitCode)
        {
            if (Application.isBatchMode)
                EditorApplication.Exit(exitCode);
            else
                EditorApplication.isPlaying = false;
        }
    }
}
#endif
