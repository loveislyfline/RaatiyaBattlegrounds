#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Raatiya.CameraSystem;
using Raatiya.Horror;
using Raatiya.Player;
using Raatiya.UI;

namespace Raatiya.Editor
{
    /// <summary>
    /// One-click Editor builder for Raatiya Battlegrounds — Season 1: "Ghanti Wali Haveli".
    /// Menu: Raatiya > Build Season 1 Prototype Scene
    /// Works in both URP and Built-in Render Pipeline projects in Unity 6 LTS.
    /// </summary>
    public static class RaatiyaSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Season1_GhantiWaliHaveli.unity";
        private const string MaterialsFolder = "Assets/Materials";
        private const string ScenesFolder = "Assets/Scenes";

        private static bool _isUrp;
        private static Shader _litShader;
        private static Font _uiFont;

        // Cached materials
        private static Material _matGround;
        private static Material _matRoad;
        private static Material _matHaveliOuter;
        private static Material _matHaveliInner;
        private static Material _matHaveliFloor;
        private static Material _matRoof;
        private static Material _matWood;
        private static Material _matWardDoor;
        private static Material _matIron;
        private static Material _matBell;
        private static Material _matHouseA;
        private static Material _matHouseB;
        private static Material _matTreeBark;
        private static Material _matWellStone;
        private static Material _matWater;
        private static Material _matDiyaClay;
        private static Material _matDiyaFlame;
        private static Material _matPlayerBody;
        private static Material _matPlayerAccent;
        private static Material _matPlayerSkin;
        private static Material _matTorchBody;
        private static Material _matTorchLens;
        private static Material _matGhostBody;
        private static Material _matGhostEyes;
        private static Material _matStar;

        [MenuItem("Raatiya/Build Season 1 Prototype Scene", false, 1)]
        public static void BuildSceneMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolders();
            ConfigureLandscapeAndroidSettings();
            DetectRenderPipeline();
            _uiFont = GetSafeFont();
            CreateOrLoadMaterials();

            Mesh bellConeMesh = CreateOrLoadBellConeMesh();
            Sprite circleSprite = CreateOrLoadCircleSprite();
            Sprite vignetteSprite = CreateOrLoadVignetteSprite();

            // Create clean new scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Root organization folders in Hierarchy
            GameObject envRoot = new GameObject("--- ENVIRONMENT ---");
            GameObject lightsRoot = new GameObject("--- LIGHTING & SKY ---");
            GameObject systemsRoot = new GameObject("--- GAME SYSTEMS ---");

            // 1. Night Atmosphere & Sky
            SetupNightAtmosphere(lightsRoot.transform);

            // 2. Ground, Roads & Boundary Walls
            BuildTerrainAndBoundaries(envRoot.transform);

            // 3. Central Haveli (6 Rooms + Courtyard + Entrance + Locked WARD NO. 9)
            Transform wardGhostAnchor = BuildHaveli(envRoot.transform, out List<Transform> ghostSpawnPoints);

            // 4. Bell Tower with procedural Cone + Sphere Bell
            Transform bellPivot = BuildBellTower(envRoot.transform, bellConeMesh);

            // 5. Village Houses (8), Well, Low Walls, Dead Trees
            BuildVillageHouses(envRoot.transform);
            BuildVillageWell(envRoot.transform);
            BuildLowWalls(envRoot.transform);
            BuildDeadTrees(envRoot.transform);

            // 6. Lit Diyas (Safe Points)
            BuildAllDiyas(envRoot.transform);

            // 7. Player Character (clearly visible warm khaki/grey, NEVER black) + Torch
            GameObject playerGo = BuildPlayer(
                new Vector3(0f, 0f, -21f),
                out MobileInput mobileInput,
                out PlayerMovement playerMovement,
                out PlayerHealth playerHealth,
                out TorchController torchController,
                out Transform torchAimPivot
            );

            // 8. Third-Person Camera (smooth follow + wall collision + shake)
            GameObject camGo = BuildCamera(playerGo.transform, playerMovement, mobileInput, out CameraController camController);
            torchController.ConfigureReferences(
                mobileInput,
                torchAimPivot.GetComponentInChildren<Light>(),
                torchAimPivot,
                camGo.transform,
                torchAimPivot.Find("TorchLens")?.GetComponent<Renderer>()
            );

            // 9. Ghost (semi-transparent dark capsule inside Ward No. 9)
            GhostAI ghostAI = BuildGhost(wardGhostAnchor.position, playerGo.transform, playerHealth, torchController, camController, ghostSpawnPoints.ToArray());

            // 10. Ghanti 60s Event Manager
            GameObject ghantiGo = new GameObject("GhantiEventManager");
            ghantiGo.transform.SetParent(systemsRoot.transform);
            GhantiEventManager ghantiManager = ghantiGo.AddComponent<GhantiEventManager>();
            ghantiManager.ConfigureReferences(bellPivot, ghostAI, camController, mobileInput);

            // 11. EventSystem (works with New Input System, Legacy, or Both)
            BuildEventSystem(systemsRoot.transform);

            // 12. Complete Responsive Landscape UI Canvas (1920x1080)
            BuildHUDCanvas(
                mobileInput,
                playerHealth,
                torchController,
                ghantiManager,
                ghostAI,
                circleSprite,
                whiteSprite,
                vignetteSprite
            );

            // 13. Save Scene & add to Build Settings
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeGameObject = playerGo;
            Debug.Log(
                "<color=#FF9944><b>[RAATIYA]</b></color> Season 1 Prototype scene ready ho gaya! " +
                "Saved at: <b>" + ScenePath + "</b>. Ab seedha <b>PLAY</b> button dabao! (Landscape mode set hai.)"
            );
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scripts")) AssetDatabase.CreateFolder("Assets", "Scripts");
            if (!AssetDatabase.IsValidFolder(MaterialsFolder)) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(ScenesFolder)) AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        private static void ConfigureLandscapeAndroidSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.productName = "Raatiya Battlegrounds";
            PlayerSettings.companyName = "Raatiya Studio";
            PlayerSettings.bundleVersion = "0.1";
        }

        private static void DetectRenderPipeline()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null && GraphicsSettings.currentRenderPipeline != null)
            {
                _isUrp = true;
                _litShader = urpLit;
            }
            else
            {
                _isUrp = false;
                Shader std = Shader.Find("Standard");
                _litShader = std != null ? std : urpLit;
            }
        }

        private static Font GetSafeFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 24);
            return f;
        }

        private static void CreateOrLoadMaterials()
        {
            _matGround = GetOrCreateMat("Mat_Ground", new Color(0.11f, 0.13f, 0.12f), 0.08f);
            _matRoad = GetOrCreateMat("Mat_Road", new Color(0.18f, 0.17f, 0.16f), 0.06f);
            _matHaveliOuter = GetOrCreateMat("Mat_HaveliOuter", new Color(0.24f, 0.21f, 0.20f), 0.08f);
            _matHaveliInner = GetOrCreateMat("Mat_HaveliInner", new Color(0.29f, 0.25f, 0.23f), 0.07f);
            _matHaveliFloor = GetOrCreateMat("Mat_HaveliFloor", new Color(0.21f, 0.20f, 0.19f), 0.1f);
            _matRoof = GetOrCreateMat("Mat_Roof", new Color(0.14f, 0.13f, 0.14f), 0.06f);
            _matWood = GetOrCreateMat("Mat_Wood", new Color(0.26f, 0.16f, 0.10f), 0.12f);
            _matWardDoor = GetOrCreateMat("Mat_WardDoor", new Color(0.28f, 0.10f, 0.09f), 0.15f);
            _matIron = GetOrCreateMat("Mat_Iron", new Color(0.16f, 0.17f, 0.19f), 0.45f, 0.7f);
            _matBell = GetOrCreateMat("Mat_BellBronze", new Color(0.56f, 0.42f, 0.20f), 0.52f, 0.85f);
            _matHouseA = GetOrCreateMat("Mat_HouseA", new Color(0.26f, 0.24f, 0.22f), 0.06f);
            _matHouseB = GetOrCreateMat("Mat_HouseB", new Color(0.22f, 0.22f, 0.25f), 0.06f);
            _matTreeBark = GetOrCreateMat("Mat_TreeBark", new Color(0.17f, 0.13f, 0.10f), 0.04f);
            _matWellStone = GetOrCreateMat("Mat_WellStone", new Color(0.27f, 0.27f, 0.28f), 0.1f);
            _matWater = GetOrCreateMat("Mat_Water", new Color(0.05f, 0.12f, 0.22f), 0.85f, 0.1f);
            _matDiyaClay = GetOrCreateMat("Mat_DiyaClay", new Color(0.48f, 0.25f, 0.14f), 0.12f);
            _matDiyaFlame = GetOrCreateEmissiveMat("Mat_DiyaFlame", new Color(1f, 0.72f, 0.22f), new Color(1f, 0.62f, 0.12f) * 3.0f);

            // Clearly visible warm survivor palette so Player is NEVER black against dark night
            _matPlayerBody = GetOrCreateMat("Mat_PlayerBody", new Color(0.68f, 0.58f, 0.42f), 0.15f);
            _matPlayerAccent = GetOrCreateMat("Mat_PlayerAccent", new Color(0.32f, 0.40f, 0.34f), 0.18f);
            _matPlayerSkin = GetOrCreateMat("Mat_PlayerSkin", new Color(0.84f, 0.68f, 0.54f), 0.18f);
            _matTorchBody = GetOrCreateMat("Mat_TorchBody", new Color(0.24f, 0.26f, 0.29f), 0.45f, 0.6f);
            _matTorchLens = GetOrCreateEmissiveMat("Mat_TorchLens", new Color(1f, 0.95f, 0.78f), new Color(1f, 0.95f, 0.78f) * 2.2f);

            // Semi-transparent black shadow ghost + eerie pale glowing eyes
            _matGhostBody = GetOrCreateTransparentMat("Mat_GhostBody", new Color(0.04f, 0.04f, 0.06f, 0.72f));
            _matGhostEyes = GetOrCreateEmissiveMat("Mat_GhostEyes", new Color(0.95f, 0.28f, 0.22f), new Color(1f, 0.24f, 0.18f) * 2.8f);
            _matStar = GetOrCreateEmissiveMat("Mat_Star", new Color(0.85f, 0.92f, 1f), new Color(0.85f, 0.92f, 1f) * 2.0f);
        }

        private static Material GetOrCreateMat(string name, Color color, float smoothness, float metallic = 0f)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(_litShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = _litShader;
            }

            SetBaseColor(mat, color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateEmissiveMat(string name, Color color, Color emissionColor)
        {
            Material mat = GetOrCreateMat(name, color, 0.2f);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", emissionColor);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateTransparentMat(string name, Color color)
        {
            Material mat = GetOrCreateMat(name, color, 0.15f);
            if (_isUrp)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.SetOverrideTag("RenderType", "Transparent");
            }
            else
            {
                if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.SetOverrideTag("RenderType", "Transparent");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetBaseColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        private static Mesh CreateOrLoadBellConeMesh()
        {
            string path = $"{MaterialsFolder}/BellConeMesh.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            int segments = 24;
            float topRadius = 0.24f;
            float bottomRadius = 0.88f;
            float height = 1.65f;

            // Flared cone vertices (pivot at top = y: 0, rim at y: -height)
            Vector3[] verts = new Vector3[(segments + 1) * 2 + 2];
            Vector2[] uvs = new Vector2[verts.Length];
            List<int> tris = new List<int>();

            int topCenterIdx = verts.Length - 2;
            int bottomCenterIdx = verts.Length - 1;
            verts[topCenterIdx] = new Vector3(0f, 0f, 0f);
            verts[bottomCenterIdx] = new Vector3(0f, -height, 0f);

            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float ang = u * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);

                verts[i] = new Vector3(c * topRadius, 0f, s * topRadius);
                verts[i + segments + 1] = new Vector3(c * bottomRadius, -height, s * bottomRadius);
                uvs[i] = new Vector2(u, 1f);
                uvs[i + segments + 1] = new Vector2(u, 0f);
            }

            for (int i = 0; i < segments; i++)
            {
                int t0 = i;
                int t1 = i + 1;
                int b0 = i + segments + 1;
                int b1 = i + segments + 2;

                // Outer face
                tris.Add(t0); tris.Add(t1); tris.Add(b0);
                tris.Add(t1); tris.Add(b1); tris.Add(b0);

                // Top cap
                tris.Add(topCenterIdx); tris.Add(t1); tris.Add(t0);

                // Inner face so looking up under bell shows solid geometry
                tris.Add(b0); tris.Add(t1); tris.Add(t0);
                tris.Add(b0); tris.Add(b1); tris.Add(t1);
            }

            Mesh mesh = new Mesh();
            mesh.name = "BellConeMesh";
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Sprite CreateOrLoadCircleSprite()
        {
            string pngPath = $"{MaterialsFolder}/UI_Circle.png";
            if (!File.Exists(pngPath))
            {
                int size = 128;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float center = (size - 1) * 0.5f;
                float radius = size * 0.48f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                        float alpha = Mathf.Clamp01((radius - d) / 2.2f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        }

        private static Sprite CreateOrLoadWhiteSprite()
        {
            string pngPath = $"{MaterialsFolder}/UI_White.png";
            if (!File.Exists(pngPath))
            {
                Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        }

        private static Sprite CreateOrLoadVignetteSprite()
        {
            string pngPath = $"{MaterialsFolder}/UI_RedVignette.png";
            if (!File.Exists(pngPath))
            {
                int w = 256;
                int h = 144;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float nx = (x / (float)(w - 1)) * 2f - 1f;
                        float ny = (y / (float)(h - 1)) * 2f - 1f;
                        float dist = Mathf.Sqrt(nx * nx * 0.8f + ny * ny * 1.1f);
                        float edge = Mathf.Clamp01((dist - 0.35f) / 0.85f);
                        float alpha = Mathf.Lerp(0.18f, 0.92f, edge * edge);
                        tex.SetPixel(x, y, new Color(0.85f, 0.08f, 0.08f, alpha));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        }

        private static void SetupNightAtmosphere(Transform parent)
        {
            // Dark blue night fog & readable ambient lighting
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.045f, 0.082f, 0.165f);
            RenderSettings.fogDensity = 0.0155f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.27f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.17f, 0.26f);
            RenderSettings.ambientGroundColor = new Color(0.09f, 0.10f, 0.14f);
            RenderSettings.skybox = null;

            // Dim cool-blue moonlight directional light
            GameObject moonGo = new GameObject("Moon_DirectionalLight");
            moonGo.transform.SetParent(parent);
            moonGo.transform.rotation = Quaternion.Euler(38f, -34f, 0f);
            Light moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.62f, 0.76f, 0.98f);
            moon.intensity = 0.68f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.62f;
            RenderSettings.sun = moon;

            // Visual moon disc & simple procedural stars in the sky dome
            GameObject skyRoot = new GameObject("StarsAndMoon");
            skyRoot.transform.SetParent(parent);

            GameObject moonOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moonOrb.name = "MoonOrb";
            moonOrb.transform.SetParent(skyRoot.transform);
            moonOrb.transform.position = new Vector3(48f, 64f, 82f);
            moonOrb.transform.localScale = Vector3.one * 8f;
            moonOrb.GetComponent<Renderer>().sharedMaterial = _matStar;
            Object.DestroyImmediate(moonOrb.GetComponent<Collider>());

            System.Random rng = new System.Random(3141);
            for (int i = 0; i < 48; i++)
            {
                float az = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float elev = Mathf.Lerp(0.28f, 1.32f, (float)rng.NextDouble());
                float dist = 95f;
                Vector3 pos = new Vector3(
                    Mathf.Cos(az) * Mathf.Cos(elev) * dist,
                    Mathf.Sin(elev) * dist,
                    Mathf.Sin(az) * Mathf.Cos(elev) * dist
                );
                GameObject star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                star.name = $"Star_{i}";
                star.transform.SetParent(skyRoot.transform);
                star.transform.position = pos;
                star.transform.localScale = Vector3.one * Mathf.Lerp(0.28f, 0.65f, (float)rng.NextDouble());
                star.GetComponent<Renderer>().sharedMaterial = _matStar;
                Object.DestroyImmediate(star.GetComponent<Collider>());
            }
        }

        private static void BuildTerrainAndBoundaries(Transform parent)
        {
            GameObject groundRoot = new GameObject("GroundAndRoads");
            groundRoot.transform.SetParent(parent);

            // Ground slab whose TOP surface sits exactly at y = 0.0
            CreateBox("Ground", groundRoot.transform, new Vector3(0f, -0.5f, 0f), new Vector3(124f, 1f, 124f), _matGround);

            // Roads (raised slightly to y = 0.015 so zero z-fighting)
            CreateBox("Road_MainSouth", groundRoot.transform, new Vector3(0f, 0.015f, -26f), new Vector3(6.2f, 0.03f, 44f), _matRoad, false);
            CreateBox("Road_CrossEW", groundRoot.transform, new Vector3(0f, 0.015f, -18f), new Vector3(88f, 0.03f, 4.6f), _matRoad, false);
            CreateBox("Road_ToBellTower", groundRoot.transform, new Vector3(-19f, 0.015f, -3f), new Vector3(4.0f, 0.03f, 30f), _matRoad, false);
            CreateBox("Road_EastLane", groundRoot.transform, new Vector3(19f, 0.015f, -3f), new Vector3(3.8f, 0.03f, 30f), _matRoad, false);
            CreateBox("Road_NorthPath", groundRoot.transform, new Vector3(0f, 0.015f, 28f), new Vector3(4.4f, 0.03f, 16f), _matRoad, false);

            // Boundary Walls so player cannot fall off the map (112m x 112m playable area)
            GameObject bounds = new GameObject("BoundaryWalls");
            bounds.transform.SetParent(parent);
            float bDist = 56f;
            float bLen = 113.5f;
            float bHeight = 4.5f;
            CreateBox("Boundary_North", bounds.transform, new Vector3(0f, bHeight * 0.5f, bDist), new Vector3(bLen, bHeight, 1.4f), _matRoof);
            CreateBox("Boundary_South", bounds.transform, new Vector3(0f, bHeight * 0.5f, -bDist), new Vector3(bLen, bHeight, 1.4f), _matRoof);
            CreateBox("Boundary_East", bounds.transform, new Vector3(bDist, bHeight * 0.5f, 0f), new Vector3(1.4f, bHeight, bLen), _matRoof);
            CreateBox("Boundary_West", bounds.transform, new Vector3(-bDist, bHeight * 0.5f, 0f), new Vector3(1.4f, bHeight, bLen), _matRoof);
        }

        private static Transform BuildHaveli(Transform parent, out List<Transform> ghostSpawns)
        {
            ghostSpawns = new List<Transform>();
            GameObject haveli = new GameObject("GhantiWaliHaveli");
            haveli.transform.SetParent(parent);

            // Haveli footprint: X = -15..+15 (30m wide), Z = -5..+21 (26m deep)
            float wallT = 0.8f;
            float outerH = 5.6f;
            float innerH = 4.6f;

            // Floor slab (top at y = 0.04)
            CreateBox("Haveli_Floor", haveli.transform, new Vector3(0f, 0.02f, 8f), new Vector3(30.4f, 0.04f, 26.4f), _matHaveliFloor, false);

            // Central Courtyard raised platform/altar
            CreateBox("Courtyard_AltarBase", haveli.transform, new Vector3(0f, 0.16f, 7.5f), new Vector3(2.8f, 0.32f, 2.8f), _matWellStone);
            CreateBox("Courtyard_AltarTop", haveli.transform, new Vector3(0f, 0.44f, 7.5f), new Vector3(1.5f, 0.24f, 1.5f), _matHaveliOuter);

            // 4 Courtyard colonnade pillars
            Vector3[] pillarCoords =
            {
                new Vector3(-7.6f, 0f, 2.0f),
                new Vector3(7.6f, 0f, 2.0f),
                new Vector3(-7.6f, 0f, 12.6f),
                new Vector3(7.6f, 0f, 12.6f)
            };
            for (int i = 0; i < pillarCoords.Length; i++)
            {
                CreateBox($"Courtyard_Pillar_{i}", haveli.transform, pillarCoords[i] + Vector3.up * 2.3f, new Vector3(0.85f, 4.6f, 0.85f), _matHaveliOuter);
            }

            // Outer North, West, East solid walls
            CreateBox("OuterWall_North", haveli.transform, new Vector3(0f, outerH * 0.5f, 21f), new Vector3(30.8f, outerH, wallT), _matHaveliOuter);
            CreateBox("OuterWall_West", haveli.transform, new Vector3(-15f, outerH * 0.5f, 8f), new Vector3(wallT, outerH, 26.8f), _matHaveliOuter);
            CreateBox("OuterWall_East", haveli.transform, new Vector3(15f, outerH * 0.5f, 8f), new Vector3(wallT, outerH, 26.8f), _matHaveliOuter);

            // Outer South wall with wide Entrance Gate gap (x: -2.6..+2.6 -> 5.2m wide)
            CreateBox("OuterWall_South_Left", haveli.transform, new Vector3(-9.0f, outerH * 0.5f, -5f), new Vector3(12.8f, outerH, wallT), _matHaveliOuter);
            CreateBox("OuterWall_South_Right", haveli.transform, new Vector3(9.0f, outerH * 0.5f, -5f), new Vector3(12.8f, outerH, wallT), _matHaveliOuter);
            CreateBox("Gate_Lintel", haveli.transform, new Vector3(0f, 5.1f, -5f), new Vector3(6.8f, 1.4f, 1.15f), _matHaveliOuter);
            CreateBox("Gate_Pillar_L", haveli.transform, new Vector3(-2.95f, 3.2f, -5.2f), new Vector3(1.1f, 6.4f, 1.2f), _matWellStone);
            CreateBox("Gate_Pillar_R", haveli.transform, new Vector3(2.95f, 3.2f, -5.2f), new Vector3(1.1f, 6.4f, 1.2f), _matWellStone);

            // Haveli Entrance Title Sign (TextMesh placed cleanly in front of gate pillars)
            CreateWorldSign("Haveli_NameSign", haveli.transform, new Vector3(0f, 5.12f, -5.88f), Quaternion.Euler(0f, 0f, 0f), "GHANTI WALI HAVELI", 0.085f, new Color(0.95f, 0.78f, 0.48f));

            // --- INNER WING WALLS & 6 ROOMS ---

            // West Wing divider (separates West rooms 1 & 2 from courtyard along x = -8)
            // West Room 1: Z = -4.6..+4.2, doorway centered at Z = -0.2 (gap 2.8m)
            CreateWallWithDoorZ("WestWing_Wall_R1_A", haveli.transform, -8f, -4.6f, -1.6f, innerH, 0.5f, _matHaveliInner);
            CreateWallWithDoorZ("WestWing_Wall_R1_B", haveli.transform, -8f, 1.2f, 4.2f, innerH, 0.5f, _matHaveliInner);
            // West Room 2: Z = +4.2..+13.0, doorway centered at Z = 8.6 (gap 2.8m)
            CreateWallWithDoorZ("WestWing_Wall_R2_A", haveli.transform, -8f, 4.2f, 7.2f, innerH, 0.5f, _matHaveliInner);
            CreateWallWithDoorZ("WestWing_Wall_R2_B", haveli.transform, -8f, 10.0f, 13.0f, innerH, 0.5f, _matHaveliInner);
            // Partition between West Room 1 & 2
            CreateBox("WestWing_Divider", haveli.transform, new Vector3(-11.5f, innerH * 0.5f, 4.2f), new Vector3(6.8f, innerH, 0.5f), _matHaveliInner);

            // East Wing divider (along x = +8)
            // East Room 1: Z = -4.6..+4.2, doorway at Z = -0.2
            CreateWallWithDoorZ("EastWing_Wall_R1_A", haveli.transform, 8f, -4.6f, -1.6f, innerH, 0.5f, _matHaveliInner);
            CreateWallWithDoorZ("EastWing_Wall_R1_B", haveli.transform, 8f, 1.2f, 4.2f, innerH, 0.5f, _matHaveliInner);
            // East Room 2: Z = +4.2..+13.0, doorway at Z = 8.6
            CreateWallWithDoorZ("EastWing_Wall_R2_A", haveli.transform, 8f, 4.2f, 7.2f, innerH, 0.5f, _matHaveliInner);
            CreateWallWithDoorZ("EastWing_Wall_R2_B", haveli.transform, 8f, 10.0f, 13.0f, innerH, 0.5f, _matHaveliInner);
            // Partition between East Room 1 & 2
            CreateBox("EastWing_Divider", haveli.transform, new Vector3(11.5f, innerH * 0.5f, 4.2f), new Vector3(6.8f, innerH, 0.5f), _matHaveliInner);

            // North Wing front wall (along Z = +13.0)
            // Divider between North Room 1 (West) and Ward No. 9 (East) at X = 0
            CreateBox("NorthWing_CenterDivider", haveli.transform, new Vector3(0f, innerH * 0.5f, 17.0f), new Vector3(0.6f, innerH, 8.0f), _matHaveliInner);

            // North Room 1: X = -14.6..0, open doorway at X = -7.5..-4.5 (3m wide)
            CreateWallWithDoorX("NorthRoom1_Wall_L", haveli.transform, 13.0f, -14.6f, -7.5f, innerH, 0.55f, _matHaveliInner);
            CreateWallWithDoorX("NorthRoom1_Wall_R", haveli.transform, 13.0f, -4.5f, 0f, innerH, 0.55f, _matHaveliInner);

            // --- WARD NO. 9 (Locked North-East Room, X = 0..+14.6, Z = 13.0..20.6) ---
            CreateWallWithDoorX("Ward9_Wall_L", haveli.transform, 13.0f, 0f, 3.2f, innerH, 0.55f, _matHaveliInner);
            CreateWallWithDoorX("Ward9_Wall_R", haveli.transform, 13.0f, 6.8f, 14.6f, innerH, 0.55f, _matHaveliInner);
            // Top transom frame above Ward No. 9 doorway
            CreateBox("Ward9_Lintel", haveli.transform, new Vector3(5.0f, 3.95f, 13.0f), new Vector3(4.0f, 1.3f, 0.65f), _matHaveliOuter);

            // Locked door (lower wooden panel) + tall iron bars so you can SEE the ghost & eyes inside!
            GameObject wardDoor = new GameObject("Ward9_LockedDoor");
            wardDoor.transform.SetParent(haveli.transform);
            CreateBox("LockedDoor_WoodLower", wardDoor.transform, new Vector3(5.0f, 0.56f, 13.0f), new Vector3(3.6f, 1.12f, 0.24f), _matWardDoor);
            CreateBox("LockedDoor_Crossbar", wardDoor.transform, new Vector3(5.0f, 0.92f, 12.82f), new Vector3(3.5f, 0.14f, 0.12f), _matIron);
            CreateBox("LockedDoor_Crossbar2", wardDoor.transform, new Vector3(5.0f, 0.36f, 12.82f), new Vector3(3.5f, 0.12f, 0.12f), _matIron);
            CreateBox("LockedDoor_Lock", wardDoor.transform, new Vector3(5.0f, 0.92f, 12.74f), new Vector3(0.32f, 0.36f, 0.16f), _matBell);
            // Invisible full blocker collider across doorway upper bars so player cannot enter Ward No. 9
            GameObject barBlocker = new GameObject("Ward9_IronBarsCollider");
            barBlocker.transform.SetParent(wardDoor.transform);
            barBlocker.transform.position = new Vector3(5.0f, 2.22f, 13.0f);
            BoxCollider bc = barBlocker.AddComponent<BoxCollider>();
            bc.size = new Vector3(3.6f, 2.22f, 0.3f);
            for (int b = 0; b < 6; b++)
            {
                float bx = 3.50f + b * 0.60f;
                CreateBox($"Ward9_Bar_{b}", wardDoor.transform, new Vector3(bx, 2.22f, 13.0f), new Vector3(0.08f, 2.22f, 0.08f), _matIron, false);
            }

            // "WARD NO. 9" 3D TextMesh sign facing South toward the Courtyard
            CreateWorldSign("Ward9_Sign", haveli.transform, new Vector3(5.0f, 3.92f, 12.60f), Quaternion.Euler(0f, 0f, 0f), "WARD NO. 9", 0.095f, new Color(0.96f, 0.22f, 0.18f));

            // Faint red-amber backlight inside Ward No. 9 so the locked ghost silhouette is spooky & readable
            GameObject wardLightGo = new GameObject("Ward9_EerieLight");
            wardLightGo.transform.SetParent(haveli.transform);
            wardLightGo.transform.position = new Vector3(5.0f, 2.8f, 17.6f);
            Light wardLight = wardLightGo.AddComponent<Light>();
            wardLight.type = LightType.Point;
            wardLight.color = new Color(0.85f, 0.28f, 0.24f);
            wardLight.intensity = 2.0f;
            wardLight.range = 8.5f;
            wardLight.shadows = LightShadows.None;

            // Partial roof slabs over wings (leaves central courtyard open to moonlight & stars!)
            CreateBox("Roof_WestWing", haveli.transform, new Vector3(-11.5f, 4.8f, 4.2f), new Vector3(7.4f, 0.4f, 18.2f), _matRoof);
            CreateBox("Roof_EastWing", haveli.transform, new Vector3(11.5f, 4.8f, 4.2f), new Vector3(7.4f, 0.4f, 18.2f), _matRoof);
            CreateBox("Roof_NorthWing", haveli.transform, new Vector3(0f, 4.8f, 17.0f), new Vector3(30.8f, 0.4f, 8.6f), _matRoof);

            // Ghost initial resting anchor inside Ward No. 9 (right behind iron bars!)
            GameObject wardAnchor = new GameObject("Ghost_Ward9Anchor");
            wardAnchor.transform.SetParent(haveli.transform);
            wardAnchor.transform.position = new Vector3(5.0f, 0f, 15.6f);
            wardAnchor.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // 8 Dark corner spawn points around/inside the haveli for the Ghanti event
            Vector3[] spawnCoords =
            {
                new Vector3(-13.0f, 0f, -2.6f),
                new Vector3(-13.0f, 0f, 11.0f),
                new Vector3(13.0f, 0f, -2.6f),
                new Vector3(13.0f, 0f, 11.0f),
                new Vector3(-12.2f, 0f, 18.5f),
                new Vector3(-19.0f, 0f, 16.8f),
                new Vector3(18.5f, 0f, 6.0f),
                new Vector3(-13.5f, 0f, -10.5f)
            };
            GameObject spawnFolder = new GameObject("GhostDarkSpawnPoints");
            spawnFolder.transform.SetParent(haveli.transform);
            for (int i = 0; i < spawnCoords.Length; i++)
            {
                GameObject sp = new GameObject($"GhostSpawn_{i}");
                sp.transform.SetParent(spawnFolder.transform);
                sp.transform.position = spawnCoords[i];
                ghostSpawns.Add(sp.transform);
            }

            return wardAnchor.transform;
        }

        private static Transform BuildBellTower(Transform parent, Mesh bellConeMesh)
        {
            GameObject tower = new GameObject("Ghanti_BellTower");
            tower.transform.SetParent(parent);
            tower.transform.position = new Vector3(-19f, 0f, 12f);

            // Stone plinth base
            CreateBox("Tower_Base", tower.transform, new Vector3(0f, 0.35f, 0f), new Vector3(5.2f, 0.7f, 5.2f), _matWellStone);

            // 4 tall corner stone pillars
            float pOff = 1.9f;
            Vector3[] corners =
            {
                new Vector3(-pOff, 5.1f, -pOff),
                new Vector3(pOff, 5.1f, -pOff),
                new Vector3(-pOff, 5.1f, pOff),
                new Vector3(pOff, 5.1f, pOff)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                CreateBox($"Tower_Pillar_{i}", tower.transform, corners[i], new Vector3(0.75f, 9.8f, 0.75f), _matHaveliOuter);
            }

            // Mid deck & low parapet railing
            CreateBox("Tower_Deck", tower.transform, new Vector3(0f, 6.8f, 0f), new Vector3(5.0f, 0.45f, 5.0f), _matWellStone);
            CreateBox("Tower_Rail_N", tower.transform, new Vector3(0f, 7.45f, 2.15f), new Vector3(4.6f, 0.85f, 0.3f), _matHaveliOuter);
            CreateBox("Tower_Rail_S", tower.transform, new Vector3(0f, 7.45f, -2.15f), new Vector3(4.6f, 0.85f, 0.3f), _matHaveliOuter);

            // Stepped dark roof cap
            CreateBox("Tower_Roof1", tower.transform, new Vector3(0f, 10.2f, 0f), new Vector3(5.8f, 0.55f, 5.8f), _matRoof);
            CreateBox("Tower_Roof2", tower.transform, new Vector3(0f, 10.95f, 0f), new Vector3(3.8f, 0.95f, 3.8f), _matRoof);
            CreateBox("Tower_Spire", tower.transform, new Vector3(0f, 11.95f, 0f), new Vector3(1.2f, 1.3f, 1.2f), _matRoof);

            // Wooden crossbeam supporting the bell
            CreateBox("Tower_Crossbeam", tower.transform, new Vector3(0f, 9.45f, 0f), new Vector3(4.2f, 0.42f, 0.42f), _matWood);

            // Bell Pivot (swings when GhantiEventManager rings the bell!)
            GameObject bellPivot = new GameObject("BellPivot");
            bellPivot.transform.SetParent(tower.transform);
            bellPivot.transform.localPosition = new Vector3(0f, 9.25f, 0f);

            // Bell Cone shape
            GameObject bellCone = new GameObject("Bell_Cone");
            bellCone.transform.SetParent(bellPivot.transform);
            bellCone.transform.localPosition = Vector3.zero;
            bellCone.transform.localScale = Vector3.one;
            MeshFilter mf = bellCone.AddComponent<MeshFilter>();
            mf.sharedMesh = bellConeMesh;
            MeshRenderer mr = bellCone.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _matBell;

            // Bell Clapper (Sphere hanging at bottom of cone)
            GameObject clapper = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            clapper.name = "Bell_ClapperSphere";
            clapper.transform.SetParent(bellPivot.transform);
            clapper.transform.localPosition = new Vector3(0f, -1.62f, 0f);
            clapper.transform.localScale = Vector3.one * 0.42f;
            clapper.GetComponent<Renderer>().sharedMaterial = _matIron;
            Object.DestroyImmediate(clapper.GetComponent<Collider>());

            // Subtle faint warm light highlighting the bell tower silhouette
            GameObject towerLightGo = new GameObject("Tower_BellLight");
            towerLightGo.transform.SetParent(tower.transform);
            towerLightGo.transform.localPosition = new Vector3(0f, 7.8f, -1.8f);
            Light tLight = towerLightGo.AddComponent<Light>();
            tLight.type = LightType.Point;
            tLight.color = new Color(0.95f, 0.72f, 0.36f);
            tLight.intensity = 2.6f;
            tLight.range = 10f;
            tLight.shadows = LightShadows.None;

            return bellPivot.transform;
        }

        private static void BuildVillageHouses(Transform parent)
        {
            GameObject housesRoot = new GameObject("VillageHouses_8");
            housesRoot.transform.SetParent(parent);

            Vector3[] positions =
            {
                new Vector3(-25f, 0f, -10f),
                new Vector3(-32f, 0f, 2f),
                new Vector3(-27f, 0f, 25f),
                new Vector3(-11f, 0f, 35f),
                new Vector3(13f, 0f, 34f),
                new Vector3(28f, 0f, 23f),
                new Vector3(29f, 0f, 0f),
                new Vector3(24f, 0f, -11f)
            };

            float[] rotations = { 90f, 90f, 145f, 180f, 180f, -135f, -90f, -90f };

            for (int i = 0; i < positions.Length; i++)
            {
                Material wallMat = (i % 2 == 0) ? _matHouseA : _matHouseB;
                CreateSmallHouse($"House_{i + 1}", housesRoot.transform, positions[i], rotations[i], wallMat);
            }
        }

        private static void CreateSmallHouse(string name, Transform parent, Vector3 pos, float rotY, Material wallMat)
        {
            GameObject h = new GameObject(name);
            h.transform.SetParent(parent);
            h.transform.position = pos;
            h.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            float w = 6.2f;
            float d = 5.2f;
            float ht = 3.2f;
            float t = 0.42f;

            CreateBox("Floor", h.transform, new Vector3(0f, 0.04f, 0f), new Vector3(w, 0.08f, d), _matHaveliFloor, false);
            CreateBox("BackWall", h.transform, new Vector3(0f, ht * 0.5f, -d * 0.5f), new Vector3(w, ht, t), wallMat);
            CreateBox("LeftWall", h.transform, new Vector3(-w * 0.5f, ht * 0.5f, 0f), new Vector3(t, ht, d), wallMat);
            CreateBox("RightWall", h.transform, new Vector3(w * 0.5f, ht * 0.5f, 0f), new Vector3(t, ht, d), wallMat);
            // Front wall with doorway gap
            CreateBox("Front_L", h.transform, new Vector3(-2.05f, ht * 0.5f, d * 0.5f), new Vector3(2.1f, ht, t), wallMat);
            CreateBox("Front_R", h.transform, new Vector3(2.05f, ht * 0.5f, d * 0.5f), new Vector3(2.1f, ht, t), wallMat);
            CreateBox("Roof", h.transform, new Vector3(0f, ht + 0.18f, 0f), new Vector3(w + 0.7f, 0.36f, d + 0.7f), _matRoof);
        }

        private static void BuildVillageWell(Transform parent)
        {
            GameObject well = new GameObject("VillageWell");
            well.transform.SetParent(parent);
            well.transform.position = new Vector3(12f, 0f, -13f);

            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "Well_Rim";
            rim.transform.SetParent(well.transform);
            rim.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            rim.transform.localScale = new Vector3(3.1f, 0.5f, 3.1f);
            rim.GetComponent<Renderer>().sharedMaterial = _matWellStone;

            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            water.name = "Well_Water";
            water.transform.SetParent(well.transform);
            water.transform.localPosition = new Vector3(0f, 1.01f, 0f);
            water.transform.localScale = new Vector3(2.35f, 0.02f, 2.35f);
            water.GetComponent<Renderer>().sharedMaterial = _matWater;
            Object.DestroyImmediate(water.GetComponent<Collider>());

            // Wooden pulley frame
            CreateBox("Well_PostL", well.transform, new Vector3(-1.35f, 1.65f, 0f), new Vector3(0.22f, 2.3f, 0.22f), _matWood);
            CreateBox("Well_PostR", well.transform, new Vector3(1.35f, 1.65f, 0f), new Vector3(0.22f, 2.3f, 0.22f), _matWood);
            CreateBox("Well_Beam", well.transform, new Vector3(0f, 2.75f, 0f), new Vector3(3.1f, 0.22f, 0.22f), _matWood);
        }

        private static void BuildLowWalls(Transform parent)
        {
            GameObject walls = new GameObject("CompoundLowWalls");
            walls.transform.SetParent(parent);

            CreateBox("LowWall_SW1", walls.transform, new Vector3(-11f, 0.65f, -13f), new Vector3(9.5f, 1.3f, 0.55f), _matWellStone);
            CreateBox("LowWall_SW2", walls.transform, new Vector3(-15.5f, 0.65f, -8.5f), new Vector3(0.55f, 1.3f, 8.5f), _matWellStone);
            CreateBox("LowWall_SE1", walls.transform, new Vector3(11.5f, 0.65f, -22.5f), new Vector3(10.5f, 1.3f, 0.55f), _matWellStone);
            CreateBox("LowWall_RoadW", walls.transform, new Vector3(-8.5f, 0.6f, -29f), new Vector3(0.55f, 1.2f, 12f), _matWellStone);
            CreateBox("LowWall_RoadE", walls.transform, new Vector3(8.5f, 0.6f, -29f), new Vector3(0.55f, 1.2f, 12f), _matWellStone);
        }

        private static void BuildDeadTrees(Transform parent)
        {
            GameObject treesRoot = new GameObject("DeadTrees");
            treesRoot.transform.SetParent(parent);

            Vector3[] positions =
            {
                new Vector3(-12f, 0f, -25f),
                new Vector3(12f, 0f, -26f),
                new Vector3(-24f, 0f, -26f),
                new Vector3(24f, 0f, -26f),
                new Vector3(-39f, 0f, -15f),
                new Vector3(39f, 0f, -15f),
                new Vector3(-40f, 0f, 14f),
                new Vector3(39f, 0f, 12f),
                new Vector3(-22f, 0f, 34f),
                new Vector3(24f, 0f, 36f),
                new Vector3(0f, 0f, 40f),
                new Vector3(-17f, 0f, -4f),
                new Vector3(21f, 0f, 10f),
                new Vector3(-36f, 0f, 30f),
                new Vector3(37f, 0f, 31f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                float scale = 0.85f + (i % 3) * 0.2f;
                CreateDeadTree($"DeadTree_{i + 1}", treesRoot.transform, positions[i], i * 47f, scale);
            }
        }

        private static void CreateDeadTree(string name, Transform parent, Vector3 pos, float rotY, float scale)
        {
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent);
            tree.transform.position = pos;
            tree.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            tree.transform.localScale = Vector3.one * scale;

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform);
            trunk.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            trunk.transform.localScale = new Vector3(0.55f, 2.3f, 0.55f);
            trunk.GetComponent<Renderer>().sharedMaterial = _matTreeBark;

            CreateBranch(tree.transform, new Vector3(0.45f, 3.3f, 0f), new Vector3(0f, 0f, -42f), 1.45f, 0.16f);
            CreateBranch(tree.transform, new Vector3(-0.42f, 3.8f, 0.1f), new Vector3(12f, 15f, 48f), 1.35f, 0.15f);
            CreateBranch(tree.transform, new Vector3(0.1f, 4.4f, 0.35f), new Vector3(38f, 0f, -15f), 1.1f, 0.12f);
            CreateBranch(tree.transform, new Vector3(-0.15f, 2.8f, -0.35f), new Vector3(-42f, 20f, 10f), 1.15f, 0.13f);
        }

        private static void CreateBranch(Transform parent, Vector3 localPos, Vector3 localEuler, float halfLen, float thickness)
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            b.name = "Branch";
            b.transform.SetParent(parent);
            b.transform.localPosition = localPos;
            b.transform.localRotation = Quaternion.Euler(localEuler);
            b.transform.localScale = new Vector3(thickness, halfLen, thickness);
            b.GetComponent<Renderer>().sharedMaterial = _matTreeBark;
            Object.DestroyImmediate(b.GetComponent<Collider>());
        }

        private static void BuildAllDiyas(Transform parent)
        {
            GameObject diyasRoot = new GameObject("Diyas_SafePoints");
            diyasRoot.transform.SetParent(parent);

            Vector3[] diyaPositions =
            {
                // Haveli Entrance Gate (on stone pedestals)
                new Vector3(-3.6f, 0.52f, -6.1f),
                new Vector3(3.6f, 0.52f, -6.1f),
                // Haveli Inner Courtyard corners + center altar
                new Vector3(-6.2f, 0.08f, 2.2f),
                new Vector3(6.2f, 0.08f, 2.2f),
                new Vector3(-6.2f, 0.08f, 11.4f),
                new Vector3(6.2f, 0.08f, 11.4f),
                new Vector3(0f, 0.58f, 7.5f),
                // Village Well rim & Bell Tower base
                new Vector3(12f, 1.05f, -14.3f),
                new Vector3(-16.1f, 0.08f, 12.0f)
            };

            // Pedestals for the two entrance diyas so they frame the gate beautifully
            CreateBox("GateDiya_Pedestal_L", diyasRoot.transform, new Vector3(-3.6f, 0.26f, -6.1f), new Vector3(0.55f, 0.52f, 0.55f), _matWellStone);
            CreateBox("GateDiya_Pedestal_R", diyasRoot.transform, new Vector3(3.6f, 0.26f, -6.1f), new Vector3(0.55f, 0.52f, 0.55f), _matWellStone);

            for (int i = 0; i < diyaPositions.Length; i++)
            {
                CreateDiya($"Diya_{i + 1}", diyasRoot.transform, diyaPositions[i]);
            }
        }

        private static void CreateDiya(string name, Transform parent, Vector3 pos)
        {
            GameObject diya = new GameObject(name);
            diya.transform.SetParent(parent);
            diya.transform.position = pos;

            // Earthen clay bowl
            GameObject bowl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bowl.name = "ClayBowl";
            bowl.transform.SetParent(diya.transform);
            bowl.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            bowl.transform.localScale = new Vector3(0.42f, 0.06f, 0.42f);
            bowl.GetComponent<Renderer>().sharedMaterial = _matDiyaClay;
            Object.DestroyImmediate(bowl.GetComponent<Collider>());

            // Glowing warm flame
            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            flame.transform.SetParent(diya.transform);
            flame.transform.localPosition = new Vector3(0f, 0.20f, 0f);
            flame.transform.localScale = new Vector3(0.14f, 0.24f, 0.14f);
            flame.GetComponent<Renderer>().sharedMaterial = _matDiyaFlame;
            Object.DestroyImmediate(flame.GetComponent<Collider>());

            // Warm point light (no shadows for solid 60 FPS on mid-range Android)
            GameObject lightGo = new GameObject("DiyaLight");
            lightGo.transform.SetParent(diya.transform);
            lightGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.65f, 0.24f);
            light.intensity = 4.0f;
            light.range = 11.5f;
            light.shadows = LightShadows.None;

            DiyaSafePoint safePoint = diya.AddComponent<DiyaSafePoint>();
            safePoint.ConfigureReferences(light, flame.transform, 4.0f, 11.5f);
        }

        private static GameObject BuildPlayer(
            Vector3 spawnPos,
            out MobileInput mobileInput,
            out PlayerMovement movement,
            out PlayerHealth health,
            out TorchController torch,
            out Transform torchPivot)
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = spawnPos;
            player.transform.rotation = Quaternion.identity; // Faces North toward Haveli Gate

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.radius = 0.4f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;

            // Visual hierarchy scaled from feet (y = 0) during crouch
            GameObject visuals = new GameObject("Visuals");
            visuals.transform.SetParent(player.transform);
            visuals.transform.localPosition = Vector3.zero;

            // Main torso capsule (warm khaki/olive-tan so clearly visible at night)
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "BodyCapsule";
            body.transform.SetParent(visuals.transform);
            body.transform.localPosition = new Vector3(0f, 0.88f, 0f);
            body.transform.localScale = new Vector3(0.68f, 0.68f, 0.68f);
            body.GetComponent<Renderer>().sharedMaterial = _matPlayerBody;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            // Backpack accent for PUBG-style TPP silhouette readability from behind
            GameObject pack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pack.name = "Backpack";
            pack.transform.SetParent(visuals.transform);
            pack.transform.localPosition = new Vector3(0f, 1.04f, -0.34f);
            pack.transform.localScale = new Vector3(0.42f, 0.48f, 0.2f);
            pack.GetComponent<Renderer>().sharedMaterial = _matPlayerAccent;
            Object.DestroyImmediate(pack.GetComponent<Collider>());

            // Head sphere
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(visuals.transform);
            head.transform.localPosition = new Vector3(0f, 1.54f, 0f);
            head.transform.localScale = new Vector3(0.38f, 0.38f, 0.38f);
            head.GetComponent<Renderer>().sharedMaterial = _matPlayerSkin;
            Object.DestroyImmediate(head.GetComponent<Collider>());

            // Simple hair/cap crown
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "Cap";
            cap.transform.SetParent(visuals.transform);
            cap.transform.localPosition = new Vector3(0f, 1.66f, 0.02f);
            cap.transform.localScale = new Vector3(0.40f, 0.08f, 0.42f);
            cap.GetComponent<Renderer>().sharedMaterial = _matPlayerAccent;
            Object.DestroyImmediate(cap.GetComponent<Collider>());

            // Handheld Torch aim pivot mounted at right shoulder
            GameObject pivotGo = new GameObject("TorchAimPivot");
            pivotGo.transform.SetParent(player.transform);
            pivotGo.transform.localPosition = new Vector3(0.42f, 1.24f, 0.32f);
            torchPivot = pivotGo.transform;

            GameObject torchBody = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            torchBody.name = "TorchBody";
            torchBody.transform.SetParent(torchPivot);
            torchBody.transform.localPosition = new Vector3(0f, 0f, 0.14f);
            torchBody.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            torchBody.transform.localScale = new Vector3(0.11f, 0.18f, 0.11f);
            torchBody.GetComponent<Renderer>().sharedMaterial = _matTorchBody;
            Object.DestroyImmediate(torchBody.GetComponent<Collider>());

            GameObject torchLens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            torchLens.name = "TorchLens";
            torchLens.transform.SetParent(torchPivot);
            torchLens.transform.localPosition = new Vector3(0f, 0f, 0.31f);
            torchLens.transform.localScale = new Vector3(0.10f, 0.10f, 0.06f);
            torchLens.GetComponent<Renderer>().sharedMaterial = _matTorchLens;
            Object.DestroyImmediate(torchLens.GetComponent<Collider>());

            GameObject lightGo = new GameObject("TorchSpotLight");
            lightGo.transform.SetParent(torchPivot);
            lightGo.transform.localPosition = new Vector3(0f, 0f, 0.34f);
            lightGo.transform.localRotation = Quaternion.identity;
            Light spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.94f, 0.80f);
            spot.range = 22f;
            spot.spotAngle = 52f;
            spot.intensity = 7.5f;
            spot.shadows = LightShadows.Soft;

            // Core Player scripts
            mobileInput = player.AddComponent<MobileInput>();
            health = player.AddComponent<PlayerHealth>();
            movement = player.AddComponent<PlayerMovement>();
            torch = player.AddComponent<TorchController>();

            return player;
        }

        private static GameObject BuildCamera(Transform playerTr, PlayerMovement movement, MobileInput mobileInput, out CameraController camCtrl)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = playerTr.position + new Vector3(0.65f, 2.5f, -4.6f);
            camGo.transform.rotation = Quaternion.Euler(14f, 0f, 0f);

            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.032f, 0.062f, 0.135f);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 140f;

            camGo.AddComponent<AudioListener>();

            camCtrl = camGo.AddComponent<CameraController>();
            camCtrl.ConfigureReferences(playerTr, movement, mobileInput);
            camCtrl.SetInitialYaw(0f);

            movement.ConfigureReferences(mobileInput, camGo.transform, playerTr.Find("Visuals"));
            return camGo;
        }

        private static GhostAI BuildGhost(
            Vector3 wardPos,
            Transform playerTr,
            PlayerHealth health,
            TorchController torch,
            CameraController camCtrl,
            Transform[] spawnPoints)
        {
            GameObject ghost = new GameObject("Ghost_Ward9");
            ghost.transform.position = wardPos;
            ghost.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Trigger capsule so Physics wall/camera casts ignore it naturally
            CapsuleCollider trig = ghost.AddComponent<CapsuleCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 1.0f, 0f);
            trig.radius = 0.45f;
            trig.height = 2.0f;

            // Semi-transparent dark shadow capsule figure
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "GhostShadowBody";
            body.transform.SetParent(ghost.transform);
            body.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            body.transform.localScale = new Vector3(0.76f, 1.02f, 0.62f);
            body.GetComponent<Renderer>().sharedMaterial = _matGhostBody;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            // Floating eerie eyes facing forward
            GameObject eyeL = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeL.name = "GhostEye_L";
            eyeL.transform.SetParent(ghost.transform);
            eyeL.transform.localPosition = new Vector3(-0.12f, 1.62f, 0.28f);
            eyeL.transform.localScale = Vector3.one * 0.09f;
            eyeL.GetComponent<Renderer>().sharedMaterial = _matGhostEyes;
            Object.DestroyImmediate(eyeL.GetComponent<Collider>());

            GameObject eyeR = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeR.name = "GhostEye_R";
            eyeR.transform.SetParent(ghost.transform);
            eyeR.transform.localPosition = new Vector3(0.12f, 1.62f, 0.28f);
            eyeR.transform.localScale = Vector3.one * 0.09f;
            eyeR.GetComponent<Renderer>().sharedMaterial = _matGhostEyes;
            Object.DestroyImmediate(eyeR.GetComponent<Collider>());

            GhostAI ai = ghost.AddComponent<GhostAI>();
            ai.ConfigureReferences(playerTr, health, torch, camCtrl, spawnPoints);
            return ai;
        }

        private static void BuildEventSystem(Transform parent)
        {
            GameObject es = new GameObject("EventSystem");
            es.transform.SetParent(parent);
            es.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private static void BuildHUDCanvas(
            MobileInput mobileInput,
            PlayerHealth playerHealth,
            TorchController torchController,
            GhantiEventManager ghantiManager,
            GhostAI ghostAI,
            Sprite circleSprite,
            Sprite whiteSprite,
            Sprite vignetteSprite)
        {
            GameObject canvasGo = new GameObject("HUD_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            GameHUD hud = canvasGo.AddComponent<GameHUD>();

            // 1. TouchLookPad (right 55% of landscape screen, behind action buttons!)
            GameObject lookPadGo = CreateUIObject("TouchLookPad", canvasGo.transform);
            RectTransform lookRect = lookPadGo.GetComponent<RectTransform>();
            lookRect.anchorMin = new Vector2(0.45f, 0f);
            lookRect.anchorMax = new Vector2(1f, 1f);
            lookRect.offsetMin = Vector2.zero;
            lookRect.offsetMax = Vector2.zero;
            Image lookImg = lookPadGo.AddComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0f); // invisible raycast receiver
            lookImg.raycastTarget = true;
            TouchLookPad lookPad = lookPadGo.AddComponent<TouchLookPad>();
            lookPad.ConfigureReferences(mobileInput);

            // 2. Fullscreen Red Damage Flash (non-blocking)
            GameObject flashGo = CreateUIObject("DamageFlashOverlay", canvasGo.transform);
            StretchFull(flashGo.GetComponent<RectTransform>());
            Image flashImg = flashGo.AddComponent<Image>();
            flashImg.sprite = vignetteSprite;
            flashImg.color = new Color(0.9f, 0.1f, 0.1f, 0f);
            flashImg.raycastTarget = false;

            // 3. Top-Left Bars: Health & Torch Battery
            GameObject statusPanel = CreateUIObject("TopLeft_StatusPanel", canvasGo.transform);
            RectTransform statusRect = statusPanel.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0f, 1f);
            statusRect.anchorMax = new Vector2(0f, 1f);
            statusRect.pivot = new Vector2(0f, 1f);
            statusRect.anchoredPosition = new Vector2(40f, -34f);
            statusRect.sizeDelta = new Vector2(420f, 175f);

            // Health bar
            Image hpFill = CreateBar(statusPanel.transform, "HealthBar", new Vector2(0f, 0f), new Color(0.84f, 0.18f, 0.18f, 1f), whiteSprite, out Text hpText, "HP  100");
            // Battery bar
            Image batFill = CreateBar(statusPanel.transform, "BatteryBar", new Vector2(0f, -58f), new Color(0.95f, 0.76f, 0.22f, 1f), whiteSprite, out Text batText, "TORCH  100%");

            // Diya Safe indicator
            Text diyaText = CreateText("DiyaSafeHint", statusPanel.transform, new Vector2(0f, -112f), new Vector2(420f, 36f), "DIYA KE PAAS — SURAKSHIT (+HP / +BATTERY)", 19, new Color(1f, 0.80f, 0.36f, 1f), TextAnchor.MiddleLeft);
            diyaText.enabled = false;

            // 4. Top-Right: Ghanti Countdown Badge
            GameObject timerBadge = CreateUIObject("GhantiTimerBadge", canvasGo.transform);
            RectTransform tRect = timerBadge.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(1f, 1f);
            tRect.anchorMax = new Vector2(1f, 1f);
            tRect.pivot = new Vector2(1f, 1f);
            tRect.anchoredPosition = new Vector2(-40f, -34f);
            tRect.sizeDelta = new Vector2(360f, 64f);
            Image tBg = timerBadge.AddComponent<Image>();
            tBg.color = new Color(0.06f, 0.06f, 0.09f, 0.76f);
            tBg.raycastTarget = false;
            Text timerText = CreateText("GhantiTimerText", timerBadge.transform, Vector2.zero, new Vector2(340f, 60f), "AGLI GHANTI  01:00", 26, new Color(0.95f, 0.88f, 0.72f, 1f), TextAnchor.MiddleCenter);
            CenterRect(timerText.rectTransform);

            // 5. Ghost Frozen subtle badge (top-center below intro zone)
            Text frozenText = CreateText("GhostFrozenText", canvasGo.transform, new Vector2(0f, -110f), new Vector2(420f, 44f), "TORCH SE BHOOT RUK GAYA!", 26, new Color(0.95f, 0.96f, 0.65f, 1f), TextAnchor.MiddleCenter);
            frozenText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            frozenText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            frozenText.rectTransform.pivot = new Vector2(0.5f, 1f);
            frozenText.enabled = false;

            // 6. Intro Banner (4 seconds at start)
            GameObject introGo = CreateUIObject("IntroBanner", canvasGo.transform);
            RectTransform iRect = introGo.GetComponent<RectTransform>();
            iRect.anchorMin = new Vector2(0.5f, 1f);
            iRect.anchorMax = new Vector2(0.5f, 1f);
            iRect.pivot = new Vector2(0.5f, 1f);
            iRect.anchoredPosition = new Vector2(0f, -130f);
            iRect.sizeDelta = new Vector2(980f, 148f);
            Image iBg = introGo.AddComponent<Image>();
            iBg.color = new Color(0.04f, 0.04f, 0.07f, 0.82f);
            iBg.raycastTarget = false;
            CanvasGroup introGroup = introGo.AddComponent<CanvasGroup>();
            introGroup.blocksRaycasts = false;

            Text introTitle = CreateText("IntroTitle", introGo.transform, new Vector2(0f, 24f), new Vector2(940f, 62f), "Season 1 — Ghanti Wali Haveli", 40, new Color(0.96f, 0.34f, 0.24f, 1f), TextAnchor.MiddleCenter);
            CenterRect(introTitle.rectTransform);
            introTitle.rectTransform.anchoredPosition = new Vector2(0f, 24f);

            Text introRule = CreateText("IntroRule", introGo.transform, new Vector2(0f, -32f), new Vector2(940f, 52f), "Ek niyam yaad rakhna... ghanti baje to jawab mat dena.", 26, new Color(0.94f, 0.90f, 0.82f, 1f), TextAnchor.MiddleCenter);
            CenterRect(introRule.rectTransform);
            introRule.rectTransform.anchoredPosition = new Vector2(0f, -32f);

            // 7. Big Ghanti Alert Banner (5 seconds on bell ring)
            GameObject alertGo = CreateUIObject("GhantiAlertBanner", canvasGo.transform);
            RectTransform aRect = alertGo.GetComponent<RectTransform>();
            aRect.anchorMin = new Vector2(0.5f, 0.5f);
            aRect.anchorMax = new Vector2(0.5f, 0.5f);
            aRect.anchoredPosition = new Vector2(0f, 120f);
            aRect.sizeDelta = new Vector2(1180f, 130f);
            Image aBg = alertGo.AddComponent<Image>();
            aBg.color = new Color(0.18f, 0.02f, 0.02f, 0.78f);
            aBg.raycastTarget = false;
            CanvasGroup alertGroup = alertGo.AddComponent<CanvasGroup>();
            alertGroup.blocksRaycasts = false;
            Text alertText = CreateText("GhantiAlertText", alertGo.transform, Vector2.zero, new Vector2(1140f, 110f), "GHANTI BAJI... JAWAB MAT DENA", 52, new Color(1f, 0.28f, 0.22f, 1f), TextAnchor.MiddleCenter);
            CenterRect(alertText.rectTransform);

            // 8. Left Virtual Joystick (Bottom-Left)
            GameObject joyBgGo = CreateUIObject("VirtualJoystick", canvasGo.transform);
            RectTransform joyBgRect = joyBgGo.GetComponent<RectTransform>();
            joyBgRect.anchorMin = new Vector2(0f, 0f);
            joyBgRect.anchorMax = new Vector2(0f, 0f);
            joyBgRect.pivot = new Vector2(0.5f, 0.5f);
            joyBgRect.anchoredPosition = new Vector2(210f, 200f);
            joyBgRect.sizeDelta = new Vector2(260f, 260f);
            Image joyBgImg = joyBgGo.AddComponent<Image>();
            joyBgImg.sprite = circleSprite;
            joyBgImg.color = new Color(0.95f, 0.95f, 0.95f, 0.16f);

            GameObject joyKnobGo = CreateUIObject("JoystickHandle", joyBgGo.transform);
            RectTransform joyKnobRect = joyKnobGo.GetComponent<RectTransform>();
            joyKnobRect.anchorMin = new Vector2(0.5f, 0.5f);
            joyKnobRect.anchorMax = new Vector2(0.5f, 0.5f);
            joyKnobRect.anchoredPosition = Vector2.zero;
            joyKnobRect.sizeDelta = new Vector2(106f, 106f);
            Image joyKnobImg = joyKnobGo.AddComponent<Image>();
            joyKnobImg.sprite = circleSprite;
            joyKnobImg.color = new Color(0.95f, 0.88f, 0.72f, 0.52f);
            joyKnobImg.raycastTarget = false;

            VirtualJoystick joystick = joyBgGo.AddComponent<VirtualJoystick>();
            joystick.ConfigureReferences(joyBgRect, joyKnobRect);
            mobileInput.SetJoystick(joystick);

            // 9. Right Action Buttons (Bottom-Right ergonomic PUBG-style layout)
            Button jumpBtn = CreateCircleButton("Btn_Jump", canvasGo.transform, circleSprite, new Vector2(-145f, 155f), 148f, "JUMP", out _, out _);
            Button runBtn = CreateCircleButton("Btn_Run", canvasGo.transform, circleSprite, new Vector2(-325f, 145f), 132f, "RUN", out Image runImg, out _);
            Button crouchBtn = CreateCircleButton("Btn_Crouch", canvasGo.transform, circleSprite, new Vector2(-145f, 330f), 132f, "CROUCH", out Image crouchImg, out _);
            Button torchBtn = CreateCircleButton("Btn_Torch", canvasGo.transform, circleSprite, new Vector2(-325f, 315f), 142f, "TORCH\nON", out Image torchImg, out Text torchLabel);

            UnityEventTools.AddVoidPersistentListener(jumpBtn.onClick, mobileInput.OnJumpButtonPressed);
            UnityEventTools.AddVoidPersistentListener(runBtn.onClick, mobileInput.OnRunButtonToggled);
            UnityEventTools.AddVoidPersistentListener(crouchBtn.onClick, mobileInput.OnCrouchButtonToggled);
            UnityEventTools.AddVoidPersistentListener(torchBtn.onClick, mobileInput.OnTorchButtonPressed);

            // 10. Death / Retry Panel (hidden until HP == 0)
            GameObject deathGo = CreateUIObject("DeathPanel", canvasGo.transform);
            StretchFull(deathGo.GetComponent<RectTransform>());
            Image dBg = deathGo.AddComponent<Image>();
            dBg.color = new Color(0.06f, 0.01f, 0.01f, 0.86f);
            Text dTitle = CreateText("DeathTitle", deathGo.transform, new Vector2(0f, 65f), new Vector2(1000f, 110f), "ANDHERE NE PAKAD LIYA", 62, new Color(0.95f, 0.22f, 0.20f, 1f), TextAnchor.MiddleCenter);
            CenterRect(dTitle.rectTransform);
            dTitle.rectTransform.anchoredPosition = new Vector2(0f, 65f);

            GameObject retryGo = CreateUIObject("Btn_Retry", deathGo.transform);
            RectTransform rRect = retryGo.GetComponent<RectTransform>();
            rRect.anchorMin = new Vector2(0.5f, 0.5f);
            rRect.anchorMax = new Vector2(0.5f, 0.5f);
            rRect.anchoredPosition = new Vector2(0f, -65f);
            rRect.sizeDelta = new Vector2(360f, 92f);
            Image rImg = retryGo.AddComponent<Image>();
            rImg.color = new Color(0.68f, 0.16f, 0.14f, 0.95f);
            Button retryBtn = retryGo.AddComponent<Button>();
            retryBtn.targetGraphic = rImg;
            Text rText = CreateText("RetryLabel", retryGo.transform, Vector2.zero, new Vector2(340f, 80f), "PHIR KHELO (R)", 32, Color.white, TextAnchor.MiddleCenter);
            CenterRect(rText.rectTransform);
            UnityEventTools.AddVoidPersistentListener(retryBtn.onClick, hud.OnRetryButtonClicked);

            deathGo.SetActive(false);

            // Wire all HUD references
            hud.ConfigureReferences(playerHealth, torchController, mobileInput, ghantiManager, ghostAI);
            hud.ConfigureWidgets(
                hpFill,
                hpText,
                batFill,
                batText,
                timerText,
                diyaText,
                frozenText,
                introGroup,
                alertGroup,
                alertText,
                flashImg,
                deathGo,
                torchImg,
                runImg,
                crouchImg,
                torchLabel
            );
        }

        private static Image CreateBar(Transform parent, string name, Vector2 anchoredPos, Color fillColor, Sprite fillSprite, out Text labelText, string initialLabel)
        {
            GameObject bgGo = CreateUIObject(name, parent);
            RectTransform bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 1f);
            bgRect.anchorMax = new Vector2(0f, 1f);
            bgRect.pivot = new Vector2(0f, 1f);
            bgRect.anchoredPosition = anchoredPos;
            bgRect.sizeDelta = new Vector2(380f, 44f);
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.06f, 0.06f, 0.09f, 0.80f);
            bgImg.raycastTarget = false;

            GameObject fillGo = CreateUIObject("Fill", bgGo.transform);
            RectTransform fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(4f, 4f);
            fillRect.offsetMax = new Vector2(-4f, -4f);
            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = fillSprite;
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            fillImg.raycastTarget = false;

            labelText = CreateText("Label", bgGo.transform, Vector2.zero, new Vector2(356f, 40f), initialLabel, 21, Color.white, TextAnchor.MiddleLeft);
            CenterRect(labelText.rectTransform);
            labelText.rectTransform.anchoredPosition = new Vector2(6f, 0f);
            return fillImg;
        }

        private static Button CreateCircleButton(
            string name,
            Transform parent,
            Sprite circleSprite,
            Vector2 anchoredPos,
            float size,
            string text,
            out Image bgImg,
            out Text labelText)
        {
            GameObject btnGo = CreateUIObject(name, parent);
            RectTransform rect = btnGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(size, size);

            bgImg = btnGo.AddComponent<Image>();
            bgImg.sprite = circleSprite;
            bgImg.color = new Color(0.10f, 0.11f, 0.15f, 0.78f);

            Button btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = bgImg;

            labelText = CreateText("Label", btnGo.transform, Vector2.zero, new Vector2(size - 16f, size - 16f), text, 22, new Color(0.96f, 0.94f, 0.88f, 1f), TextAnchor.MiddleCenter);
            CenterRect(labelText.rectTransform);
            return btn;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            Vector2 pos,
            Vector2 size,
            string content,
            int fontSize,
            Color color,
            TextAnchor align)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Text txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void CenterRect(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void CreateWorldSign(string name, Transform parent, Vector3 pos, Quaternion rot, string text, float charSize, Color color)
        {
            GameObject signGo = new GameObject(name);
            signGo.transform.SetParent(parent);
            signGo.transform.position = pos;
            signGo.transform.rotation = rot;

            TextMesh tm = signGo.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = charSize;
            tm.fontSize = 64;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            if (_uiFont != null)
            {
                tm.font = _uiFont;
                MeshRenderer mr = signGo.GetComponent<MeshRenderer>();
                if (mr != null && _uiFont.material != null)
                {
                    mr.sharedMaterial = _uiFont.material;
                }
            }
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool withCollider = true)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.position = pos;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = mat;
            if (!withCollider)
            {
                Object.DestroyImmediate(box.GetComponent<Collider>());
            }
            return box;
        }

        private static void CreateWallWithDoorX(string name, Transform parent, float z, float xMin, float xMax, float height, float thickness, Material mat)
        {
            float length = xMax - xMin;
            float centerX = (xMin + xMax) * 0.5f;
            CreateBox(name, parent, new Vector3(centerX, height * 0.5f, z), new Vector3(length, height, thickness), mat);
        }

        private static void CreateWallWithDoorZ(string name, Transform parent, float x, float zMin, float zMax, float height, float thickness, Material mat)
        {
            float length = zMax - zMin;
            float centerZ = (zMin + zMax) * 0.5f;
            CreateBox(name, parent, new Vector3(x, height * 0.5f, centerZ), new Vector3(thickness, height, length), mat);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool exists = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    scenes[i].enabled = true;
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
