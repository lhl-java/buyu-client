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
            foreach (var c in FindObjectsByType<Canvas>())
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

            // 6. Rotation-v4 10s Clone Vote Modal (1920x1080)
            ctrl.VisualAuditOpenCloneVoteModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "06-modal-clone-vote-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 7. Live 4-Player Shared Room Theme Switcher Modal (1920x1080)
            ctrl.VisualAuditOpenThemeModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "07-modal-theme-switch-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 8. Harbor Lobby + Encyclopedia 36-Fish Milestones Modal (1920x1080)
            ctrl.VisualAuditShowLobby();
            yield return WaitFrames(2);
            ctrl.VisualAuditOpenEncyclopediaModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "08-modal-encyclopedia-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 9. Weekly WuXing Tide + Free Sea Seal + Rotation Modes Modal (1920x1080)
            ctrl.VisualAuditOpenRotationModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "09-modal-rotation-seal-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 10. Rooms Panel with Private Friend Room CTA (1920x1080)
            ctrl.VisualAuditOpenRoomsModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "10-modal-rooms-private-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 11. Settings Modal with Left Sidebar & Real Taiji Sliders (1920x1080)
            ctrl.VisualAuditOpenSettingsModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "11-modal-settings-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 12. Cannons 3x2 Grid + Hero Detail Showcase Modal (1920x1080)
            ctrl.VisualAuditOpenCannonsModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "12-modal-cannons-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 13. Bag 5-Column Slot Grid + Detail Panel Modal (1920x1080)
            ctrl.VisualAuditOpenBagModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "13-modal-bag-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 14. 1:1 Loading Screen (1920x1080)
            ctrl.VisualAuditShowLoading();
            yield return WaitFrames(3);
            Capture(1920, 1080, "14-loading-1920x1080.png");
            ctrl.VisualAuditShowLobby();
            yield return WaitFrames(2);

            // 15. Skills 3x2 Circular Grid + Hero Detail Showcase (1920x1080)
            ctrl.VisualAuditOpenSkillsModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "15-modal-skills-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 16. Weekly Tasks & Career Achievements Sidebar + Progress Bars (1920x1080)
            ctrl.VisualAuditOpenTasksModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "16-modal-tasks-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 17. 7-Day Welcome Gift Hero + 4+3 Treasure Cards (1920x1080)
            ctrl.VisualAuditOpenSignInModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "17-modal-signin-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 18. Events Sidebar + Framed Banner & Milestones (1920x1080)
            ctrl.VisualAuditOpenEventsModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "18-modal-events-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 19. Mail 2-Column Inbox + Attachment Reader (1920x1080)
            ctrl.VisualAuditOpenMailModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "19-modal-mail-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 20. Friends 2-Column Roster + Scenic Pier Detail (1920x1080)
            ctrl.VisualAuditOpenFriendsModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "20-modal-friends-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 21. Ranking Table + 1:1 Champion Podium Showcase (1920x1080)
            ctrl.VisualAuditOpenRankingModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "21-modal-ranking-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 22. Profile Hero Showcase + Modernized Right Card & Faction Heroes (1920x1080)
            ctrl.VisualAuditOpenProfileModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "22-modal-profile-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 23. Catch Settlement 3-KPI Cards + Caught Fish Grid + Mascots (1920x1080)
            ctrl.VisualAuditOpenSettlementModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "23-modal-settlement-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 24. Gameplay-v5 Free 3-Choose-1 Rogue Perk Draft Modal over Live Table (1920x1080)
            ctrl.VisualAuditShowPopulatedTable();
            yield return WaitFrames(2);
            ctrl.VisualAuditOpenRogueDraftModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "24-modal-rogue-draft-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            // 25. Gameplay-v5 Free Dragon Palace Golden Egg Mini-Game Modal (1920x1080)
            ctrl.VisualAuditOpenBonusEggModal();
            yield return WaitFrames(3);
            Capture(1920, 1080, "25-modal-bonus-egg-1920x1080.png");
            ctrl.VisualAuditCloseModals();

            Debug.Log($"[BuyuUiVisualAudit] Captured all 25 live UI renders to {_outDir}");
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
