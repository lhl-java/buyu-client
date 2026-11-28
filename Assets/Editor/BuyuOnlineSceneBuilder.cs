using System;
using System.IO;
using Buyu;
using BuyuClient.Art;
using BuyuClient.Fishing;
using BuyuClient.Net;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BuyuClient.Editor
{
    public static class BuyuOnlineSceneBuilder
    {
        public const string MainScenePath = "Assets/Scenes/BuyuOnlineMain.unity";

        [MenuItem("Buyu/Create or Open Online Game Scene")]
        public static void CreateOrOpenMainScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.09f, 0.11f, 1f);
            cam.orthographic = true;

            var appGo = new GameObject("BuyuOnlineApp", typeof(BuyuSessionCoordinator), typeof(BuyuOnlineGameController));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[Buyu] Created online multiplayer scene: {MainScenePath}");
        }

        /// <summary>
        /// Batchmode CI / local validation entrypoint:
        ///   Unity.exe -batchmode -quit -nographics -projectPath <buyu-client>
        ///     -executeMethod BuyuClient.Editor.BuyuOnlineSceneBuilder.ValidateOnlineProject
        /// </summary>
        public static void ValidateOnlineProject()
        {
            try
            {
                CreateOrOpenMainScene();
                var catalog = new BuyuArtCatalog();

                // Verify core UPM assets actually resolve in this Unity 6 project
                int checkedSprites = 0;
                foreach (var sea in catalog.PlayableSeas)
                {
                    if (catalog.LoadSprite(sea.SceneAssetId) == null)
                        throw new InvalidDataException($"Missing sea backdrop sprite: {sea.SceneAssetId}");
                    checkedSprites++;
                }
                if (catalog.LoadSprite(catalog.GetHarborSceneId()) == null)
                    throw new InvalidDataException("Missing harbor backdrop sprite");
                checkedSprites++;

                if (catalog.LoadSprite(catalog.Database.logoAssetId) == null)
                    throw new InvalidDataException("Missing official brand logo sprite");
                checkedSprites++;

                foreach (var cannon in catalog.Database.cannons)
                {
                    if (catalog.LoadSprite(cannon.baseAssetId) == null || catalog.LoadSprite(cannon.barrelAssetId) == null)
                        throw new InvalidDataException($"Missing cannon sprites for {cannon.id}");
                    checkedSprites += 2;
                }

                foreach (var sk in catalog.Skills)
                {
                    if (catalog.LoadSprite(sk.IconAssetId) == null)
                        throw new InvalidDataException($"Missing skill icon: {sk.IconAssetId}");
                    checkedSprites++;
                    if (!string.IsNullOrEmpty(sk.CastFxClipId) && catalog.GetClip(sk.CastFxClipId) == null)
                        throw new InvalidDataException($"Missing skill FX clip: {sk.CastFxClipId}");
                }

                if (catalog.FishSwimClips.Count != 36)
                    throw new InvalidDataException($"Expected 36 fish swim clips, got {catalog.FishSwimClips.Count}");
                if (catalog.PrimaryFont == null)
                    throw new InvalidDataException("Missing bundled Noto CJK font");

                string reportPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "BuyuOnlineValidation.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllText(reportPath,
                    $"OK\nScene={MainScenePath}\nCheckedCoreSprites={checkedSprites}\nFishSpecies={catalog.FishSwimClips.Count}\nCannons={catalog.Database.cannons.Length}\nSkills={catalog.Skills.Count}\n");
                Debug.Log($"[Buyu] Online client validation PASSED (sprites={checkedSprites}, fish={catalog.FishSwimClips.Count}, cannons={catalog.Database.cannons.Length}).");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }
    }
}
