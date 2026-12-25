// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Reproducibly creates the game's data assets, materials and main scene.
    /// Existing data assets are kept (so balancing tweaks survive); the scene is rebuilt.
    /// </summary>
    public static class MarsColonySceneBuilder
    {
        const string Root = "Assets/MarsColony";
        const string ConfigDir = Root + "/Config";
        const string MatDir = Root + "/Materials";
        const string ScenePath = Root + "/Scenes/MarsColony.unity";
        const string DonkiPath = Root + "/Resources/Data/donki_sep_2024.json";

        [MenuItem("Mars Colony/Build Main Scene", priority = 0)]
        public static void BuildMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildMainSceneNoPrompt();
        }

        /// <summary>Non-interactive variant (used by automation).</summary>
        public static string BuildMainSceneNoPrompt()
        {
            EnsureFolder(ConfigDir);
            EnsureFolder(MatDir);
            EnsureFolder(Root + "/Scenes");

            // Create the scene first: NewScene(Single) unloads unreferenced assets, which would
            // invalidate asset references loaded before it.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var db = CreateOrLoadDatabase();
            var theme = CreateOrLoadTheme();
            var sky = CreateSkybox();
            AssignSoftParticleTexture(theme);
            ConfigureNasaImages();
            AssignSurfaceTextures(theme);
            var profile = CreateVolumeProfile();
            ConfigureRenderPipeline();
            ConfigurePlayer();

            // Lighting & atmosphere
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.48f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.55f, 0.4f);
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 240f;

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sunGo.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            RenderSettings.sun = sun;

            // Camera rig
            var rigGo = new GameObject("CameraRig");
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rigGo.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 700f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var camCtrl = rigGo.AddComponent<CameraController>();
            SetRef(camCtrl, "cam", cam);

            // World
            var terrainGo = new GameObject("MarsTerrain");
            var terrain = terrainGo.AddComponent<MarsTerrain>();
            var colonyGo = new GameObject("Colony");
            var colony = colonyGo.AddComponent<ColonyView>();
            SetRef(colony, "terrain", terrain);
            var placementGo = new GameObject("BuildingPlacement");
            var placement = placementGo.AddComponent<BuildingPlacementSystem>();
            SetRef(placement, "cameraController", camCtrl);
            SetRef(placement, "terrain", terrain);
            SetRef(placement, "colonyView", colony);
            var envGo = new GameObject("Environment");
            var env = envGo.AddComponent<EnvironmentPresenter>();
            SetRef(env, "sun", sun);

            var volGo = new GameObject("PostProcessVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            // Systems
            var uiGo = new GameObject("UI");
            var ui = uiGo.AddComponent<UIManager>();
            var gmGo = new GameObject("GameManager");
            var clock = gmGo.AddComponent<SimulationClock>();
            var gm = gmGo.AddComponent<GameManager>();
            SetRef(gm, "database", db);
            SetRef(gm, "theme", theme);
            SetRef(gm, "clock", clock);
            SetRef(gm, "cameraController", camCtrl);
            SetRef(gm, "terrain", terrain);
            SetRef(gm, "colonyView", colony);
            SetRef(gm, "placement", placement);
            SetRef(gm, "environment", env);
            SetRef(gm, "ui", ui);
            SetRef(gm, "sun", sun);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var missing = new List<string>();
            var gmSo = new SerializedObject(gm);
            var it = gmSo.GetIterator();
            it.NextVisible(true);
            while (it.NextVisible(false))
                if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null) missing.Add(it.name);
            if (missing.Count > 0) Debug.LogError("[MarsColony] GameManager references missing after build: " + string.Join(", ", missing));
            AddSceneToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            string msg = $"[MarsColony] Built scene {ScenePath} with {db.buildings.Count} buildings, {db.resources.Count} resources.";
            Debug.Log(msg);
            return msg;
        }

        // ------------------------------------------------------------------ data

        static GameDatabase CreateOrLoadDatabase()
        {
            string dbPath = ConfigDir + "/GameDatabase.asset";
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(dbPath);
            var donki = AssetDatabase.LoadAssetAtPath<TextAsset>(DonkiPath);
            if (db != null)
            {
                if (db.solarEventData == null) { db.solarEventData = donki; EditorUtility.SetDirty(db); }
                return db;
            }

            var fresh = DefaultContent.CreateDatabase(donki);
            AssetDatabase.CreateAsset(fresh.mission, ConfigDir + "/MissionConfig.asset");
            var savedResources = new List<ResourceDefinition>();
            foreach (var r in fresh.resources)
            {
                AssetDatabase.CreateAsset(r, $"{ConfigDir}/Resource_{r.type}.asset");
                savedResources.Add(r);
            }
            var savedBuildings = new List<BuildingDefinition>();
            foreach (var b in fresh.buildings)
            {
                AssetDatabase.CreateAsset(b, $"{ConfigDir}/Building_{b.type}.asset");
                savedBuildings.Add(b);
            }
            fresh.resources = savedResources;
            fresh.buildings = savedBuildings;
            AssetDatabase.CreateAsset(fresh, dbPath);
            AssetDatabase.SaveAssets();
            return fresh;
        }

        [MenuItem("Mars Colony/Reset Balancing Data To Defaults", priority = 20)]
        public static void ResetData()
        {
            if (!EditorUtility.DisplayDialog("Reset balancing data", "Delete and recreate all Mars Colony config assets with default values?", "Reset", "Cancel")) return;
            ResetDataNoPrompt();
        }

        public static void ResetDataNoPrompt()
        {
            foreach (var guid in AssetDatabase.FindAssets("", new[] { ConfigDir }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            CreateOrLoadDatabase();
        }

        [MenuItem("Mars Colony/Validate Data", priority = 21)]
        public static void ValidateData()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ConfigDir + "/GameDatabase.asset");
            if (db == null) { Debug.LogError("[MarsColony] No GameDatabase asset. Run Build Main Scene."); return; }
            var problems = db.Validate();
            if (problems.Count == 0) Debug.Log("[MarsColony] Data valid.");
            foreach (var p in problems) Debug.LogWarning("[MarsColony] " + p);
        }

        // ------------------------------------------------------------------ visuals

        static Material SaveMat(Material m, string name)
        {
            string path = $"{MatDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static VisualTheme CreateOrLoadTheme()
        {
            string path = MatDir + "/VisualTheme.asset";
            var theme = AssetDatabase.LoadAssetAtPath<VisualTheme>(path);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<VisualTheme>();
                AssetDatabase.CreateAsset(theme, path);
            }
            var temp = ScriptableObject.CreateInstance<VisualTheme>();
            temp.EnsureMaterials();
            var so = new SerializedObject(theme);
            var it = new SerializedObject(temp).GetIterator();
            it.NextVisible(true);
            while (it.NextVisible(false))
            {
                if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                var target = so.FindProperty(it.name);
                var mat = it.objectReferenceValue as Material;
                if (target == null || mat == null) continue;
                // Materials are generated: refresh existing assets from code so changes apply.
                var saved = target.objectReferenceValue as Material;
                if (saved == null) saved = SaveMat(mat, mat.name);
                else
                {
                    saved.shader = mat.shader;
                    saved.CopyPropertiesFromMaterial(mat);
                    saved.renderQueue = mat.renderQueue;
                    saved.SetOverrideTag("RenderType", mat.GetTag("RenderType", false));
                }
                BaseShaderGUI.SetMaterialKeywords(saved);
                EditorUtility.SetDirty(saved);
                target.objectReferenceValue = saved;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(theme);
            return theme;
        }

        static void AssignSoftParticleTexture(VisualTheme theme)
        {
            string path = MatDir + "/SoftParticle.png";
            if (!File.Exists(path))
            {
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                for (int x = 0; x < s; x++)
                    for (int y = 0; y < s; y++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                        float a = Mathf.Clamp01(1f - d);
                        tex.SetPixel(x, y, new Color(1, 1, 1, a * a * (3f - 2f * a)));
                    }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
            var soft = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (theme.particle != null && soft != null)
            {
                theme.particle.SetTexture("_BaseMap", soft);
                EditorUtility.SetDirty(theme.particle);
            }
        }

        /// <summary>Import settings for the real NASA images in Resources/NASA.</summary>
        static void ConfigureNasaImages()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Resources/NASA" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                bool ground = path.Contains("Ground");
                bool dirty = false;
                if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                if (imp.isReadable != ground) { imp.isReadable = ground; dirty = true; }
                var comp = ground ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
                if (imp.textureCompression != comp) { imp.textureCompression = comp; dirty = true; }
                if (imp.mipmapEnabled == !ground) { imp.mipmapEnabled = false; dirty = true; }
                int max = ground ? 1024 : 2048;
                if (imp.maxTextureSize != max) { imp.maxTextureSize = max; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
        }

        delegate Color PixelFn(int x, int y, int size);

        static Texture2D MakeTexture(string name, int size, PixelFn fn)
        {
            string dir = MatDir + "/Textures";
            EnsureFolder(dir);
            string path = $"{dir}/{name}.png";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) tex.SetPixel(x, y, fn(x, y, size));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static float Noise(int x, int y, float f, int seed) => Mathf.PerlinNoise(seed * 13.1f + x * f, seed * 7.7f + y * f);

        /// <summary>Subtle near-white detail textures (multiplied with each material's colour).</summary>
        static void AssignSurfaceTextures(VisualTheme theme)
        {
            var hull = MakeTexture("HullPanels", 256, (x, y, n) =>
            {
                float v = 0.95f + (Noise(x, y, 0.08f, 1) - 0.5f) * 0.06f;
                int px = x % 64, py = y % 96;
                if (px < 2 || py < 2) v *= 0.9f;                          // panel seams
                if ((px == 8 || px == 56) && py % 12 == 6) v *= 0.88f;     // rivets
                return new Color(v, v, v, 1);
            });
            var metal = MakeTexture("BrushedMetal", 256, (x, y, n) =>
            {
                float v = 0.88f + (Noise(x, y, 0.01f, 2) - 0.5f) * 0.1f + (Noise(x * 8, y, 0.3f, 3) - 0.5f) * 0.12f;
                return new Color(v, v, v, 1);
            });
            var solar = MakeTexture("SolarCells", 256, (x, y, n) =>
            {
                int cx = x % 32, cy = y % 32;
                bool grid = cx < 2 || cy < 2;
                bool bus = cx == 11 || cx == 22;
                float v = grid ? 2.2f : bus ? 1.6f : 0.85f + (Noise(x, y, 0.2f, 4) - 0.5f) * 0.1f;
                v = Mathf.Min(v, 1f) * (grid ? 1f : 1f);
                return grid ? new Color(0.85f, 0.88f, 0.92f, 1) : bus ? new Color(0.7f, 0.75f, 0.85f, 1) : new Color(v * 0.8f, v * 0.9f, v, 1);
            });
            var rock = MakeTexture("RockGrain", 256, (x, y, n) =>
            {
                float v = 0.7f + Noise(x, y, 0.05f, 5) * 0.25f + (Noise(x, y, 0.4f, 6) - 0.5f) * 0.15f;
                return new Color(v, v * 0.97f, v * 0.94f, 1);
            });
            void Set(Material m, Texture2D t, float tiling)
            {
                if (m == null || t == null) return;
                m.SetTexture("_BaseMap", t);
                m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
                EditorUtility.SetDirty(m);
            }
            Set(theme.hullWhite, hull, 0.35f);
            Set(theme.accentOrange, hull, 0.35f);
            Set(theme.metalDark, metal, 1f);
            Set(theme.metalLight, metal, 1f);
            Set(theme.tankBlue, metal, 1f);
            Set(theme.batteryYellow, hull, 0.5f);
            Set(theme.solarCell, solar, 1f);
            Set(theme.rock, rock, 1f);
            Set(theme.regolith, rock, 2f);
        }

        static Material CreateSkybox()
        {
            string path = MatDir + "/MarsSky.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Skybox/Procedural")) { name = "MarsSky" };
            m.SetColor("_SkyTint", new Color(0.86f, 0.58f, 0.42f));
            m.SetColor("_GroundColor", new Color(0.36f, 0.2f, 0.14f));
            m.SetFloat("_AtmosphereThickness", 1.7f);
            m.SetFloat("_Exposure", 1.1f);
            m.SetFloat("_SunSize", 0.025f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static VolumeProfile CreateVolumeProfile()
        {
            // The profile is generated by this builder: its contents are rebuilt every time.
            string path = MatDir + "/MarsPostProcess.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, path);
            }
            foreach (var old in p.components.ToArray())
            {
                p.components.Remove(old);
                AssetDatabase.RemoveObjectFromAsset(old);
                Object.DestroyImmediate(old, true);
            }
            var bloom = p.Add<Bloom>(false);
            bloom.intensity.Override(0.7f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.6f);
            var tone = p.Add<Tonemapping>(false);
            tone.mode.Override(TonemappingMode.ACES);
            var color = p.Add<ColorAdjustments>(false);
            color.postExposure.Override(0.05f);
            color.contrast.Override(14f);
            color.saturation.Override(-4f);
            var vignette = p.Add<Vignette>(false);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.5f);
            foreach (var c in p.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(p);
            return p;
        }

        static void ConfigureRenderPipeline()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null) continue;
                if (asset.shadowDistance < 160f) { asset.shadowDistance = 160f; EditorUtility.SetDirty(asset); }
            }
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Mars Colony - Mission Survival";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = true;
        }

        // ------------------------------------------------------------------ helpers

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[MarsColony] Field '{field}' not found on {target.GetType().Name}"); return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void AddSceneToBuild(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            foreach (var s in scenes) if (s.path != path) s.enabled = false;
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
