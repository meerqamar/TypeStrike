using System.IO;
using UnityEngine;
using UnityEditor;

namespace TypeStrike.Editor
{
    /// <summary>
    /// Procedurally synthesizes distinct high-contrast retro arcade spaceship sprites
    /// for PlayerShip, Scout, Raider, Tank, Shielded Cruiser, and Allied Escort Pod.
    /// Saves them as crisp PNG assets in Assets/Sprites/ and assigns them to prefabs.
    /// </summary>
    public static class ShipSpriteGenerator
    {
        private const string SpritesFolder = "Assets/Sprites";
        private const int Size = 64;

        [MenuItem("TypeStrike/4. Generate Custom Spaceship Sprites")]
        public static void GenerateAndApplyAll()
        {
            EnsureSpritesFolder();

            // 1. Generate 6 distinct spaceship PNG files
            GenerateSprite("PlayerShip.png", DrawPlayerShip);
            GenerateSprite("ScoutShip.png", DrawScoutShip);
            GenerateSprite("RaiderShip.png", DrawRaiderShip);
            GenerateSprite("TankShip.png", DrawTankShip);
            GenerateSprite("CruiserShip.png", DrawCruiserShip);
            GenerateSprite("EscortPod.png", DrawEscortPod);

            AssetDatabase.Refresh();

            // 2. Configure TextureImporters as 2D Sprites
            ConfigureImporter("PlayerShip.png", 48);
            ConfigureImporter("ScoutShip.png", 48);
            ConfigureImporter("RaiderShip.png", 48);
            ConfigureImporter("TankShip.png", 48);
            ConfigureImporter("CruiserShip.png", 48);
            ConfigureImporter("EscortPod.png", 48);

            AssetDatabase.Refresh();

            // 3. Assign to Prefabs
            AssignSpriteToPrefab("Assets/Prefabs/ScoutEnemy.prefab", "ScoutShip.png", new Vector3(0.9f, 0.9f, 1f));
            AssignSpriteToPrefab("Assets/Prefabs/RaiderEnemy.prefab", "RaiderShip.png", new Vector3(0.95f, 0.95f, 1f));
            AssignSpriteToPrefab("Assets/Prefabs/TankEnemy.prefab", "TankShip.png", new Vector3(1.25f, 1.25f, 1f));
            AssignSpriteToPrefab("Assets/Prefabs/ShieldedCruiserEnemy.prefab", "CruiserShip.png", new Vector3(1.1f, 1.1f, 1f));
            AssignSpriteToPrefab("Assets/Prefabs/EscortPodAlly.prefab", "EscortPod.png", new Vector3(0.9f, 0.9f, 1f));

            // 4. Assign to Scene PlayerShip
            AssignSpriteToScenePlayer("PlayerShip.png");

            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Spaceship Sprites Generated! 🚀✨",
                "Successfully created 6 distinct retro arcade spaceship sprites in Assets/Sprites/!\n\n" +
                "• Player: Cyan Hero Interceptor\n" +
                "• Scout: Crimson Needle Dart\n" +
                "• Raider: Amber Twin-Wing Fighter\n" +
                "• Tank: Armored Steel Dreadnought\n" +
                "• Cruiser: Shielded Command Ship\n" +
                "• Escort Pod: Emerald Green Allied Capsule\n\n" +
                "All plain squares have been replaced with real spaceships!",
                "Awesome!"
            );

            Debug.Log("[ShipSpriteGenerator] All 6 spaceship sprites generated and applied successfully!");
        }

        private static void EnsureSpritesFolder()
        {
            if (!AssetDatabase.IsValidFolder(SpritesFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Sprites");
            }
        }

        private static void GenerateSprite(string fileName, System.Action<Color32[]> drawAction)
        {
            var colors = new Color32[Size * Size];
            // Clear with full transparency
            var clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < colors.Length; i++) colors[i] = clear;

            drawAction(colors);

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels32(colors);
            tex.Apply();

            byte[] bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string fullPath = Path.Combine(Application.dataPath, "Sprites", fileName);
            File.WriteAllBytes(fullPath, bytes);
        }

        private static void ConfigureImporter(string fileName, float pixelsPerUnit)
        {
            string assetPath = $"{SpritesFolder}/{fileName}";
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.filterMode = FilterMode.Point; // Crisp retro pixel sharpness
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        private static void AssignSpriteToPrefab(string prefabPath, string spriteFileName, Vector3 scale)
        {
            var go = PrefabUtility.LoadPrefabContents(prefabPath);
            if (go == null) return;

            var visual = go.transform.Find("Visual");
            if (visual != null)
            {
                var sr = visual.GetComponent<SpriteRenderer>();
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/{spriteFileName}");
                if (sr != null && sprite != null)
                {
                    sr.sprite = sprite;
                    sr.color = Color.white; // Full original sprite colors
                    visual.localScale = scale;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            PrefabUtility.UnloadPrefabContents(go);
        }

        private static void AssignSpriteToScenePlayer(string spriteFileName)
        {
            var player = GameObject.Find("PlayerShip");
            if (player == null) return;

            var sr = player.GetComponentInChildren<SpriteRenderer>();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/{spriteFileName}");
            if (sr != null && sprite != null)
            {
                sr.sprite = sprite;
                sr.color = Color.white;
                sr.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
                EditorUtility.SetDirty(player);
            }
        }

        // =====================================================================
        // Drawing Helpers & Pixel Art Synthesizers
        // =====================================================================

        private static void SetPixel(Color32[] buf, int x, int y, Color32 color)
        {
            if (x < 0 || x >= Size || y < 0 || y >= Size) return;
            buf[y * Size + x] = color;
        }

        private static void SetSymmetric(Color32[] buf, int x, int y, Color32 color)
        {
            SetPixel(buf, x, y, color);
            SetPixel(buf, Size - 1 - x, y, color);
        }

        /// <summary>
        /// 1. Player Ship: Sleek Cyan Interceptor pointing UP (Nose at y=58).
        /// </summary>
        private static void DrawPlayerShip(Color32[] buf)
        {
            var hullDark = new Color32(10, 25, 45, 255);
            var hullMid = new Color32(0, 140, 200, 255);
            var neonCyan = new Color32(0, 255, 255, 255);
            var cockpit = new Color32(230, 255, 255, 255);
            var thruster = new Color32(255, 120, 20, 255);

            for (int y = 8; y <= 58; y++)
            {
                float t = (y - 8f) / 50f; // 0 at rear, 1 at nose
                int halfWidth = (int)Mathf.Lerp(22f, 1f, Mathf.Pow(t, 0.7f));

                if (y < 22) halfWidth = (int)Mathf.Lerp(6f, 22f, (y - 8f) / 14f); // Wing taper

                for (int x = 32 - halfWidth; x <= 32; x++)
                {
                    bool isBorder = (x == 32 - halfWidth);
                    Color32 c = isBorder ? neonCyan : (x > 29 ? hullDark : hullMid);

                    // Cockpit glow
                    if (y >= 32 && y <= 46 && (32 - x) <= 3)
                    {
                        c = (32 - x) <= 1 ? cockpit : neonCyan;
                    }

                    SetSymmetric(buf, x, y, c);
                }
            }

            // Twin Engines glow
            for (int y = 4; y <= 8; y++)
            {
                SetSymmetric(buf, 25, y, thruster);
                SetSymmetric(buf, 26, y, thruster);
            }
        }

        /// <summary>
        /// 2. Scout Ship: Crimson Arrowhead Dart pointing DOWN (Nose at y=6).
        /// </summary>
        private static void DrawScoutShip(Color32[] buf)
        {
            var crimson = new Color32(255, 30, 60, 255);
            var darkHull = new Color32(50, 10, 20, 255);
            var midRed = new Color32(180, 20, 45, 255);
            var cockpit = new Color32(255, 160, 40, 255);

            for (int y = 6; y <= 54; y++)
            {
                float t = (y - 6f) / 48f; // 0 at nose, 1 at rear
                int halfWidth = (int)Mathf.Lerp(1f, 24f, Mathf.Pow(t, 1.2f));

                for (int x = 32 - halfWidth; x <= 32; x++)
                {
                    bool isEdge = (x == 32 - halfWidth);
                    Color32 c = isEdge ? crimson : (x > 29 ? darkHull : midRed);

                    // Aggressive glowing central core
                    if (y >= 20 && y <= 34 && (32 - x) <= 3)
                    {
                        c = (32 - x) <= 1 ? cockpit : crimson;
                    }

                    SetSymmetric(buf, x, y, c);
                }
            }
        }

        /// <summary>
        /// 3. Raider Ship: Fast Amber Twin-Fuselage Fighter pointing DOWN.
        /// </summary>
        private static void DrawRaiderShip(Color32[] buf)
        {
            var amber = new Color32(255, 170, 0, 255);
            var darkBronze = new Color32(55, 35, 10, 255);
            var orange = new Color32(230, 90, 0, 255);
            var yellowGlow = new Color32(255, 240, 120, 255);

            for (int y = 8; y <= 56; y++)
            {
                for (int x = 6; x <= 32; x++)
                {
                    int dx = 32 - x;
                    // Twin prow silhouette: prongs at dx = 12
                    bool inFuselage = (dx >= 8 && dx <= 16 && y >= 10 && y <= 50);
                    bool inCrossWing = (dx <= 24 && y >= 32 && y <= 44);
                    bool inCenterNose = (dx <= 4 && y >= 20 && y <= 48);

                    if (inFuselage || inCrossWing || inCenterNose)
                    {
                        bool isEdge = (dx == 16 && y <= 40) || (dx == 8 && y <= 25) || (dx == 24 && y >= 32);
                        Color32 c = isEdge ? amber : (dx == 12 ? orange : darkBronze);

                        if (inCenterNose && dx <= 2 && y >= 26 && y <= 36) c = yellowGlow;

                        SetSymmetric(buf, x, y, c);
                    }
                }
            }
        }

        /// <summary>
        /// 4. Tank Ship: Heavy Hexagonal Armored Dreadnought pointing DOWN.
        /// </summary>
        private static void DrawTankShip(Color32[] buf)
        {
            var steelBorder = new Color32(140, 180, 210, 255);
            var darkArmor = new Color32(30, 45, 60, 255);
            var midPlates = new Color32(70, 95, 120, 255);
            var reactorCyan = new Color32(0, 230, 255, 255);

            for (int y = 10; y <= 54; y++)
            {
                float t = (y - 10f) / 44f;
                int halfWidth;
                if (t < 0.35f) halfWidth = (int)Mathf.Lerp(14f, 26f, t / 0.35f);
                else if (t < 0.75f) halfWidth = 26;
                else halfWidth = (int)Mathf.Lerp(26f, 18f, (t - 0.75f) / 0.25f);

                for (int x = 32 - halfWidth; x <= 32; x++)
                {
                    bool isBorder = (x == 32 - halfWidth) || y == 10 || y == 54;
                    Color32 c = isBorder ? steelBorder : (((x + y) % 6 == 0) ? darkArmor : midPlates);

                    // Central heavy power core
                    if (y >= 26 && y <= 38 && (32 - x) <= 5)
                    {
                        c = (32 - x) <= 2 ? Color.white : reactorCyan;
                    }

                    SetSymmetric(buf, x, y, c);
                }
            }
        }

        /// <summary>
        /// 5. Shielded Cruiser: Diamond Hull surrounded by a glowing Energy Shield Bubble.
        /// </summary>
        private static void DrawCruiserShip(Color32[] buf)
        {
            var shieldGlow = new Color32(0, 180, 255, 200);
            var cruiserBlue = new Color32(0, 100, 230, 255);
            var darkNavy = new Color32(15, 25, 60, 255);
            var coreGlow = new Color32(160, 220, 255, 255);

            // 1. Draw glowing circular Energy Shield Bubble Ring
            for (int y = 2; y < Size - 2; y++)
            {
                for (int x = 2; x < Size - 2; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                    if (dist >= 26f && dist <= 29f)
                    {
                        buf[y * Size + x] = shieldGlow;
                    }
                }
            }

            // 2. Draw central Diamond Cruiser Hull
            for (int y = 12; y <= 52; y++)
            {
                float t = Mathf.Abs(y - 32f) / 20f; // 0 at center, 1 at ends
                int halfWidth = (int)Mathf.Lerp(18f, 2f, t);

                for (int x = 32 - halfWidth; x <= 32; x++)
                {
                    bool isEdge = (x == 32 - halfWidth);
                    Color32 c = isEdge ? cruiserBlue : darkNavy;

                    if (y >= 28 && y <= 36 && (32 - x) <= 4)
                    {
                        c = coreGlow;
                    }

                    SetSymmetric(buf, x, y, c);
                }
            }
        }

        /// <summary>
        /// 6. Escort Pod: Rounded Allied Support Capsule with Emerald Cross (Friendly craft).
        /// </summary>
        private static void DrawEscortPod(Color32[] buf)
        {
            var emeraldBorder = new Color32(0, 255, 136, 255);
            var podBody = new Color32(20, 50, 35, 255);
            var podLight = new Color32(40, 100, 70, 255);
            var crossWhite = new Color32(240, 255, 245, 255);

            for (int y = 12; y <= 52; y++)
            {
                for (int x = 14; x <= 32; x++)
                {
                    // Capsule distance from center
                    float dx = (31.5f - x) / 16f;
                    float dy = (31.5f - y) / 19f;
                    float d = dx * dx + dy * dy;

                    if (d <= 1.0f)
                    {
                        bool isBorder = (d >= 0.82f);
                        Color32 c = isBorder ? emeraldBorder : podBody;

                        // Allied Emerald Cross
                        int rx = Mathf.Abs(32 - x);
                        int ry = Mathf.Abs(32 - y);
                        bool isCross = (rx <= 2 && ry <= 9) || (ry <= 2 && rx <= 9);

                        if (isCross)
                        {
                            c = crossWhite;
                        }

                        SetSymmetric(buf, x, y, c);
                    }
                }
            }
        }
    }
}

