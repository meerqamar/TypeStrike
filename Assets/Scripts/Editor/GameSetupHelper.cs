using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using TMPro;
using TypeStrike.Core;
using TypeStrike.Data;
using TypeStrike.Effects;
using TypeStrike.Enemies;
using TypeStrike.Infrastructure;
using TypeStrike.Player;
using TypeStrike.UI;
using TypeStrike.Waves;

namespace TypeStrike.Editor
{
    /// <summary>
    /// Editor utility for automatically generating all ScriptableObject game data assets
    /// and automatically setting up the HUD Canvas and Game Managers in the current active scene.
    /// </summary>
    public static class GameSetupHelper
    {
        private const string DataFolder = "Assets/Data";

        [MenuItem("TypeStrike/1. Quick Setup Game Data")]
        public static void GenerateAllGameData()
        {
            EnsureDataFolderExists();

            var wordBank = CreateOrLoadWordBank();

            string boltPath = "Assets/Prefabs/BoltPrefab.prefab";
            var boltPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(boltPath);
            if (boltPrefab == null)
            {
                var boltGO = new GameObject("BoltPrefab");
                var sr = boltGO.AddComponent<SpriteRenderer>();
                sr.color = Color.cyan;
                boltGO.AddComponent<Bolt>();
                if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                {
                    AssetDatabase.CreateFolder("Assets", "Prefabs");
                }
                boltPrefab = PrefabUtility.SaveAsPrefabAsset(boltGO, boltPath);
                Object.DestroyImmediate(boltGO);
            }

            var scoutPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ScoutEnemy.prefab");

            var scoutData = CreateEnemyData("ScoutData", "Scout", scoutPrefab, baseDamage: 1, score: 50, speed: 1.2f, minLen: 3, maxLen: 4);
            var raiderData = CreateEnemyData("RaiderData", "Raider", scoutPrefab, baseDamage: 1, score: 60, speed: 1.5f, minLen: 4, maxLen: 5);
            var tankData = CreateEnemyData("TankData", "Tank", scoutPrefab, baseDamage: 2, score: 150, speed: 0.8f, minLen: 5, maxLen: 6);
            var cruiserData = CreateEnemyData("CruiserData", "Shielded Cruiser", scoutPrefab, baseDamage: 1, score: 100, speed: 0.9f, minLen: 4, maxLen: 6);
            var escortPodData = CreateEnemyData("EscortPodData", "Escort Pod", scoutPrefab, baseDamage: 0, score: 0, speed: 1.0f, minLen: 4, maxLen: 5);

            CreateWaveData("Wave1", 1, new List<(EnemyData, float)>
            {
                (scoutData, 1.0f),
                (scoutData, 2.0f),
                (scoutData, 2.0f),
                (scoutData, 2.5f)
            });

            CreateWaveData("Wave2", 2, new List<(EnemyData, float)>
            {
                (scoutData, 1.0f),
                (raiderData, 2.0f),
                (scoutData, 2.0f),
                (raiderData, 2.0f),
                (tankData, 3.0f)
            });

            CreateWaveData("Wave3", 3, new List<(EnemyData, float)>
            {
                (raiderData, 1.0f),
                (cruiserData, 2.5f),
                (raiderData, 2.0f),
                (cruiserData, 3.0f),
                (tankData, 2.5f)
            });

            CreateWaveData("Wave4", 4, new List<(EnemyData, float)>
            {
                (scoutData, 1.0f),
                (escortPodData, 2.0f),
                (cruiserData, 2.5f),
                (raiderData, 2.0f),
                (tankData, 3.0f)
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "TypeStrike Setup Complete",
                "Successfully generated all Game Data assets in Assets/Data/!\n\n" +
                "• MainWordBank (180 words)\n" +
                "• EnemyData (Scout, Raider, Tank, Cruiser, EscortPod)\n" +
                "• WaveData (Waves 1 to 4)\n" +
                "• BoltPrefab (Assets/Prefabs/BoltPrefab.prefab)\n\n" +
                "Now click 'TypeStrike > 2. Auto-Setup Scene (HUD & Managers)' to wire up the scene!",
                "OK"
            );
        }

        [MenuItem("TypeStrike/2. Auto-Setup Scene (HUD & Managers)")]
        public static void AutoSetupScene()
        {
            // 1. Setup Canvas & HUD Texts
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                var canvasGO = new GameObject("HUD_Canvas");
                canvas = canvasGO.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            // Ensure Canvas Scale is strictly (1, 1, 1)
            canvas.transform.localScale = Vector3.one;

            // Ensure EventSystem exists
            if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var esGO = new GameObject("EventSystem");
                esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            // Create TMP Text elements
            var hullText = GetOrCreateTMPText(canvas.transform, "HullText", "LIVES: 8/8", 32,
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f),
                anchoredPos: new Vector2(40f, -40f), size: new Vector2(350f, 50f), TextAlignmentOptions.TopLeft);

            var waveText = GetOrCreateTMPText(canvas.transform, "WaveText", "WAVE 1", 28,
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f),
                anchoredPos: new Vector2(40f, -95f), size: new Vector2(350f, 50f), TextAlignmentOptions.TopLeft);

            var scoreText = GetOrCreateTMPText(canvas.transform, "ScoreText", "SCORE: 00000", 32,
                anchorMin: new Vector2(1f, 1f), anchorMax: new Vector2(1f, 1f), pivot: new Vector2(1f, 1f),
                anchoredPos: new Vector2(-40f, -40f), size: new Vector2(350f, 50f), TextAlignmentOptions.TopRight);

            var comboText = GetOrCreateTMPText(canvas.transform, "ComboText", "COMBO x1", 28,
                anchorMin: new Vector2(1f, 1f), anchorMax: new Vector2(1f, 1f), pivot: new Vector2(1f, 1f),
                anchoredPos: new Vector2(-40f, -95f), size: new Vector2(350f, 50f), TextAlignmentOptions.TopRight);

            var statsText = GetOrCreateTMPText(canvas.transform, "StatsText", "WPM: 0 | ACC: 100%", 26,
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f), pivot: new Vector2(0.5f, 1f),
                anchoredPos: new Vector2(0f, -40f), size: new Vector2(500f, 50f), TextAlignmentOptions.Top);

            var chargeText = GetOrCreateTMPText(canvas.transform, "ChargeText", "CHARGE: 0%", 28,
                anchorMin: new Vector2(0f, 0f), anchorMax: new Vector2(0f, 0f), pivot: new Vector2(0f, 0f),
                anchoredPos: new Vector2(40f, 40f), size: new Vector2(450f, 50f), TextAlignmentOptions.BottomLeft);

            var relayText = GetOrCreateTMPText(canvas.transform, "RelayText", "", 24,
                anchorMin: new Vector2(0.5f, 0f), anchorMax: new Vector2(0.5f, 0f), pivot: new Vector2(0.5f, 0f),
                anchoredPos: new Vector2(0f, 140f), size: new Vector2(900f, 60f), TextAlignmentOptions.Center);
            relayText.gameObject.SetActive(false);

            // Attach and link HUDController
            var hud = canvas.GetComponent<HUDController>() ?? canvas.gameObject.AddComponent<HUDController>();
            var soHud = new SerializedObject(hud);
            soHud.FindProperty("hullText").objectReferenceValue = hullText;
            soHud.FindProperty("waveText").objectReferenceValue = waveText;
            soHud.FindProperty("scoreText").objectReferenceValue = scoreText;
            soHud.FindProperty("comboText").objectReferenceValue = comboText;
            soHud.FindProperty("statsText").objectReferenceValue = statsText;
            soHud.FindProperty("chargeText").objectReferenceValue = chargeText;
            soHud.ApplyModifiedProperties();

            // 2. Setup GameManager & Systems
            var gmObj = GameObject.Find("GameManager");
            if (gmObj == null)
            {
                gmObj = new GameObject("GameManager");
                gmObj.AddComponent<GameManager>();
            }

            if (gmObj.GetComponent<ScoreTracker>() == null) gmObj.AddComponent<ScoreTracker>();
            if (gmObj.GetComponent<ChargeMeter>() == null) gmObj.AddComponent<ChargeMeter>();
            if (gmObj.GetComponent<GoogleAuthManager>() == null) gmObj.AddComponent<GoogleAuthManager>();
            if (gmObj.GetComponent<ScreenController>() == null) gmObj.AddComponent<ScreenController>();
            if (gmObj.GetComponent<EffectsManager>() == null) gmObj.AddComponent<EffectsManager>();
            if (gmObj.GetComponent<TypeStrike.Audio.AudioManager>() == null) gmObj.AddComponent<TypeStrike.Audio.AudioManager>();

            var relayAI = gmObj.GetComponent<RelayAI>() ?? gmObj.AddComponent<RelayAI>();
            var soRelay = new SerializedObject(relayAI);
            soRelay.FindProperty("dialogueText").objectReferenceValue = relayText;
            soRelay.ApplyModifiedProperties();

            var poolMgr = gmObj.GetComponent<PoolManager>() ?? gmObj.AddComponent<PoolManager>();
            var boltPrefabObj = AssetDatabase.LoadAssetAtPath<Bolt>("Assets/Prefabs/BoltPrefab.prefab");
            if (boltPrefabObj != null)
            {
                var soPool = new SerializedObject(poolMgr);
                soPool.FindProperty("boltPrefab").objectReferenceValue = boltPrefabObj;
                soPool.ApplyModifiedProperties();
            }

            var factory = gmObj.GetComponent<EnemyFactory>() ?? gmObj.AddComponent<EnemyFactory>();
            var wordBank = AssetDatabase.LoadAssetAtPath<WordBank>("Assets/Data/MainWordBank.asset");
            if (wordBank != null)
            {
                var soFactory = new SerializedObject(factory);
                soFactory.FindProperty("wordBank").objectReferenceValue = wordBank;
                soFactory.ApplyModifiedProperties();
            }

            var director = gmObj.GetComponent<WaveDirector>() ?? gmObj.AddComponent<WaveDirector>();
            var soDirector = new SerializedObject(director);
            soDirector.FindProperty("enemyFactory").objectReferenceValue = factory;

            var wave1 = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Wave1.asset");
            var wave2 = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Wave2.asset");
            var wave3 = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Wave3.asset");
            var wave4 = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Wave4.asset");
            var wave5 = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Wave5.asset");
            var wave6 = AssetDatabase.LoadAssetAtPath<WaveData>("Assets/Data/Wave6.asset");

            var wavesList = new List<WaveData> { wave1, wave2, wave3, wave4, wave5, wave6 };
            var wavesProp = soDirector.FindProperty("waves");
            wavesProp.arraySize = wavesList.Count;
            for (int i = 0; i < wavesList.Count; i++)
            {
                wavesProp.GetArrayElementAtIndex(i).objectReferenceValue = wavesList[i];
            }
            soDirector.ApplyModifiedProperties();

            // 3. Clean up hardcoded test scouts if present
            DeleteIfExists("Scout1");
            DeleteIfExists("Scout2");
            DeleteIfExists("Scout3");

            // Save active scene directly to disk so changes are permanent across restarts
            var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(activeScene);

            EditorUtility.DisplayDialog(
                "Scene Setup Successful! 🎉",
                "HUD Canvas, TextMeshPro elements, and all Game Managers have been completely wired up!\n\n" +
                "• HUDController linked to all 6 text displays\n" +
                "• GameManager linked with Waves 1-6, WordBank & PoolManager\n" +
                "• Test ships removed for clean wave spawning\n\n" +
                "Press Play (▶️) to play the game!",
                "Let's Play!"
            );

            Debug.Log("[GameSetupHelper] Scene Auto-Setup completed successfully!");
        }

        [MenuItem("TypeStrike/3. Apply Arcade Sci-Fi Polish (Theme & Ships)")]
        public static void ApplyArcadePolish()
        {
            // 1. Deep Space Camera Background
            var cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                cam.backgroundColor = new Color(0.04f, 0.06f, 0.11f, 1f); // Deep Space Black/Navy
                cam.clearFlags = CameraClearFlags.SolidColor;
                EditorUtility.SetDirty(cam);
            }

            // 2. Polish Player Ship Sprite
            var player = GameObject.Find("PlayerShip");
            if (player != null)
            {
                var sr = player.GetComponentInChildren<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = new Color(0.0f, 0.9f, 1.0f); // Glowing Neon Cyan
                }
            }

            // 3. Fix ScoutEnemy Prefab (Fix overlap: position at (0,0), text at (0, 0.85))
            string scoutPath = "Assets/Prefabs/ScoutEnemy.prefab";
            var scoutGO = PrefabUtility.LoadPrefabContents(scoutPath);
            if (scoutGO != null)
            {
                ConfigureShipVisuals(scoutGO, new Color(1.0f, 0.25f, 0.35f), new Vector3(0.5f, 0.5f, 1f)); // Crimson Red
                PrefabUtility.SaveAsPrefabAsset(scoutGO, scoutPath);
                PrefabUtility.UnloadPrefabContents(scoutGO);
            }

            // 4. Create Raider Prefab (Fast, Amber/Orange)
            CreateOrUpdateEnemyPrefab<Raider>("Assets/Prefabs/RaiderEnemy.prefab", scoutPath,
                new Color(1.0f, 0.65f, 0.0f), new Vector3(0.55f, 0.55f, 1f), "RaiderData");

            // 5. Create Tank Prefab (Heavy, Steel Blue/Bronze, Larger)
            CreateOrUpdateEnemyPrefab<Tank>("Assets/Prefabs/TankEnemy.prefab", scoutPath,
                new Color(0.6f, 0.7f, 0.85f), new Vector3(0.8f, 0.8f, 1f), "TankData");

            // 6. Create Shielded Cruiser Prefab (Deep Blue with Shield)
            CreateOrUpdateEnemyPrefab<ShieldedCruiser>("Assets/Prefabs/ShieldedCruiserEnemy.prefab", scoutPath,
                new Color(0.1f, 0.5f, 1.0f), new Vector3(0.7f, 0.7f, 1f), "CruiserData");

            // 7. Create Escort Pod Prefab (Emerald Green Ally!)
            CreateOrUpdateEnemyPrefab<EscortPod>("Assets/Prefabs/EscortPodAlly.prefab", scoutPath,
                new Color(0.0f, 1.0f, 0.5f), new Vector3(0.5f, 0.5f, 1f), "EscortPodData");

            // 8. Polish BoltPrefab
            string boltPath = "Assets/Prefabs/BoltPrefab.prefab";
            var boltGO = PrefabUtility.LoadPrefabContents(boltPath);
            if (boltGO != null)
            {
                var sr = boltGO.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = new Color(0.0f, 1.0f, 1.0f); // Bright Laser Cyan
                }
                boltGO.transform.localScale = new Vector3(0.15f, 0.5f, 1f);
                PrefabUtility.SaveAsPrefabAsset(boltGO, boltPath);
                PrefabUtility.UnloadPrefabContents(boltGO);
            }

            // 9. Generate and apply 6 custom retro arcade spaceship sprites
            ShipSpriteGenerator.GenerateAndApplyAll();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(activeScene);

            EditorUtility.DisplayDialog(
                "Arcade Sci-Fi Polish Applied! ✨🚀",
                "• Background set to Deep Space Dark Navy (#0B0F1C)\n" +
                "• Word positions centered cleanly ABOVE ships (no overlapping)\n" +
                "• Distinct colored enemy ships:\n" +
                "   - Scout: Crimson Red (#FF3355)\n" +
                "   - Raider: Amber Gold (#FFAA00)\n" +
                "   - Tank: Armored Steel (#8899AA)\n" +
                "   - Cruiser: Shield Blue (#00A2FF)\n" +
                "   - Escort Pod: Emerald Green Ally (#00FF88)\n" +
                "• Player Ship & Lasers set to Neon Cyan!\n\n" +
                "Press Play (▶️) to enjoy the arcade typing experience!",
                "Awesome!"
            );

            Debug.Log("[GameSetupHelper] Arcade polish applied successfully!");
        }

        private static void ConfigureShipVisuals(GameObject shipGO, Color shipColor, Vector3 shipScale)
        {
            var visual = shipGO.transform.Find("Visual");
            if (visual != null)
            {
                visual.localPosition = Vector3.zero; // Fix offset
                visual.localScale = shipScale;
                var sr = visual.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = shipColor;
                }
            }

            var wordDisp = shipGO.transform.Find("WordDisplay");
            if (wordDisp != null)
            {
                var rect = wordDisp.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchoredPosition = new Vector2(0f, 0.95f); // Position clearly ABOVE ship
                    rect.sizeDelta = new Vector2(6f, 1.2f);
                }

                var tmp = wordDisp.GetComponent<TextMeshPro>();
                if (tmp != null)
                {
                    tmp.fontSize = 5.5f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = Color.white;
                }
            }
        }

        private static void CreateOrUpdateEnemyPrefab<TScript>(string newPrefabPath, string sourcePrefabPath,
            Color shipColor, Vector3 shipScale, string targetDataAssetName) where TScript : EnemyShip
        {
            var go = PrefabUtility.LoadPrefabContents(sourcePrefabPath);
            if (go == null) return;

            // Remove existing enemy script (e.g. Scout) and attach new one
            var existing = go.GetComponent<EnemyShip>();
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }

            var newScript = go.AddComponent<TScript>();
            var wordDispComponent = go.GetComponentInChildren<WordDisplay>();

            // Wire serialized fields on new script
            var so = new SerializedObject(newScript);
            so.FindProperty("wordDisplay").objectReferenceValue = wordDispComponent;
            so.ApplyModifiedProperties();

            // Configure visual & word positioning
            ConfigureShipVisuals(go, shipColor, shipScale);

            // Save new prefab
            var savedPrefab = PrefabUtility.SaveAsPrefabAsset(go, newPrefabPath);
            PrefabUtility.UnloadPrefabContents(go);

            // Link to EnemyData asset in Assets/Data/
            string dataPath = $"{DataFolder}/{targetDataAssetName}.asset";
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
            if (data != null && savedPrefab != null)
            {
                var soData = new SerializedObject(data);
                soData.FindProperty("prefab").objectReferenceValue = savedPrefab;
                soData.ApplyModifiedProperties();
            }
        }

        private static TMP_Text GetOrCreateTMPText(Transform parent, string name, string initialText, float fontSize,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, TextAlignmentOptions alignment)
        {
            var child = parent.Find(name);
            GameObject go;

            if (child != null && child.GetComponent<RectTransform>() == null)
            {
                // Destroy old GameObject if it lacks RectTransform
                Object.DestroyImmediate(child.gameObject);
                child = null;
            }

            if (child == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
                go.transform.SetParent(parent, false);
            }
            else
            {
                go = child.gameObject;
            }

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (tmp == null)
            {
                tmp = go.AddComponent<TextMeshProUGUI>();
            }

            tmp.text = initialText;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;

            return tmp;
        }

        private static void DeleteIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null)
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void EnsureDataFolderExists()
        {
            if (!AssetDatabase.IsValidFolder(DataFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Data");
            }
        }

        private static WordBank CreateOrLoadWordBank()
        {
            string path = $"{DataFolder}/MainWordBank.asset";
            var bank = AssetDatabase.LoadAssetAtPath<WordBank>(path);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<WordBank>();
                AssetDatabase.CreateAsset(bank, path);
            }
            return bank;
        }

        private static EnemyData CreateEnemyData(string assetName, string enemyName, GameObject prefab, int baseDamage, int score, float speed, int minLen, int maxLen)
        {
            string path = $"{DataFolder}/{assetName}.asset";
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                AssetDatabase.CreateAsset(data, path);
            }

            var so = new SerializedObject(data);
            so.FindProperty("enemyName").stringValue = enemyName;
            so.FindProperty("prefab").objectReferenceValue = prefab;
            so.FindProperty("baseDamage").intValue = baseDamage;
            so.FindProperty("scoreValue").intValue = score;
            so.FindProperty("moveSpeed").floatValue = speed;
            so.FindProperty("minWordLength").intValue = minLen;
            so.FindProperty("maxWordLength").intValue = maxLen;
            so.ApplyModifiedPropertiesWithoutUndo();

            return data;
        }

        private static WaveData CreateWaveData(string assetName, int waveNumber, List<(EnemyData data, float delay)> spawnsList)
        {
            string path = $"{DataFolder}/{assetName}.asset";
            var wave = AssetDatabase.LoadAssetAtPath<WaveData>(path);
            if (wave == null)
            {
                wave = ScriptableObject.CreateInstance<WaveData>();
                AssetDatabase.CreateAsset(wave, path);
            }

            var so = new SerializedObject(wave);
            so.FindProperty("waveNumber").intValue = waveNumber;

            var spawnsProp = so.FindProperty("spawns");
            spawnsProp.arraySize = spawnsList.Count;

            for (int i = 0; i < spawnsList.Count; i++)
            {
                var elem = spawnsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("enemyData").objectReferenceValue = spawnsList[i].data;
                elem.FindPropertyRelative("delayAfterPrevious").floatValue = spawnsList[i].delay;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return wave;
        }

        /// <summary>
        /// Headless CLI entry point to build Windows Standalone x64 release executable.
        /// Invoked via: Unity.exe -batchmode -quit -projectPath ... -executeMethod TypeStrike.Editor.GameSetupHelper.PerformWindowsBuild
        /// </summary>
        [MenuItem("TypeStrike/3. Build Windows Standalone (x64)")]
        public static void PerformWindowsBuild()
        {
            string buildDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Builds", "TypeStrike-v1.0.0-Windows-x64"));
            if (System.IO.Directory.Exists(buildDir))
            {
                System.IO.Directory.Delete(buildDir, true);
            }
            System.IO.Directory.CreateDirectory(buildDir);

            string exePath = System.IO.Path.Combine(buildDir, "TypeStrike.exe");
            var buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(buildOptions);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError($"[TypeStrike Build] Build FAILED: {report.summary.result} ({report.summary.totalErrors} errors)");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                return;
            }

            Debug.Log($"[TypeStrike Build] Windows x64 build SUCCEEDED at: {exePath}");
        }
    }
}
