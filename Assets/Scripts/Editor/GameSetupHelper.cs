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
            var hullText = GetOrCreateTMPText(canvas.transform, "HullText", "HULL: 8/8", 32,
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

            var wavesList = new List<WaveData> { wave1, wave2, wave3, wave4 };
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

            // Mark active scene dirty so changes are saved
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
            );

            EditorUtility.DisplayDialog(
                "Scene Setup Successful! 🎉",
                "HUD Canvas, TextMeshPro elements, and all Game Managers have been completely wired up!\n\n" +
                "• HUDController linked to all 6 text displays\n" +
                "• GameManager linked with Waves 1-4, WordBank & PoolManager\n" +
                "• Test ships removed for clean wave spawning\n\n" +
                "Press Play (▶️) to play the game!",
                "Let's Play!"
            );

            Debug.Log("[GameSetupHelper] Scene Auto-Setup completed successfully!");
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
    }
}
