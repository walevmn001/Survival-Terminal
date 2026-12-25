using System.Collections.Generic;
using System.IO;
using SurvivalTerminal.Core;
using SurvivalTerminal.Player;
using SurvivalTerminal.Rendering;
using SurvivalTerminal.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SurvivalTerminal.Editor
{
    /// <summary>
    /// One-click Milestone M0 tooling: wires sprite Secondary Textures (_NormalMap, _EmissionMap),
    /// creates URP materials & Global Volume profile, and generates Dev_HD2D_Sandbox.unity.
    /// </summary>
    public static class M0SandboxSceneBuilder
    {
        private const string SpritesRoot = "Assets/_Project/Art/Sprites";
        private const string Textures3DRoot = "Assets/_Project/Art/Textures3D";
        private const string MaterialsRoot = "Assets/_Project/Art/Materials";
        private const string SettingsRoot = "Assets/_Project/Settings";
        private const string ScenesRoot = "Assets/_Project/Scenes";
        private const string SandboxScenePath = ScenesRoot + "/Dev_HD2D_Sandbox.unity";
        private const string VolumeProfilePath = SettingsRoot + "/Volume_HD2D_Global.asset";

        [MenuItem("Survival Terminal/M0: Reimport & Wire HD-2D Sprites", priority = 10)]
        public static void ReimportAndWireAllSprites()
        {
            if (!AssetDatabase.IsValidFolder(SpritesRoot))
            {
                Debug.LogWarning($"[M0 Builder] Folder not found: {SpritesRoot}");
                return;
            }

            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { SpritesRoot });

            // Pass 1: Ensure companion Normal & Emission maps are imported first with proper flags.
            foreach (string guid in texGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("_Normal.png") || path.EndsWith("_Emission.png"))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }

            // Pass 2: Wire SecondarySpriteTexture slots onto every base sprite sheet.
            int wiredCount = 0;
            foreach (string guid in texGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png") || path.EndsWith("_Normal.png") || path.EndsWith("_Emission.png"))
                {
                    continue;
                }

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                string dir = Path.GetDirectoryName(path)?.Replace("\\", "/");
                string stem = Path.GetFileNameWithoutExtension(path);
                string normalPath = $"{dir}/{stem}_Normal.png";
                string emissionPath = $"{dir}/{stem}_Emission.png";

                var secondary = new List<SecondarySpriteTexture>();
                var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                if (normalTex != null)
                {
                    secondary.Add(new SecondarySpriteTexture { name = "_NormalMap", texture = normalTex });
                }

                var emissionTex = AssetDatabase.LoadAssetAtPath<Texture2D>(emissionPath);
                if (emissionTex != null)
                {
                    secondary.Add(new SecondarySpriteTexture { name = "_EmissionMap", texture = emissionTex });
                }

                importer.secondarySpriteTextures = secondary.ToArray();
                importer.SaveAndReimport();
                wiredCount++;
            }

            if (AssetDatabase.IsValidFolder(Textures3DRoot))
            {
                string[] tex3DGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { Textures3DRoot });
                foreach (string guid in tex3DGuids)
                {
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[M0 Builder] Reimported & wired {wiredCount} HD-2D sprite(s).");
        }

        [MenuItem("Survival Terminal/M0: Build HD-2D Sandbox Scene", priority = 20)]
        public static void BuildSandboxScene()
        {
            BuildSandboxScene(mobileFriendlyPostProcess: false);
        }

        public static void BuildSandboxScene(bool mobileFriendlyPostProcess)
        {
            EnsureFolder(MaterialsRoot);
            EnsureFolder(SettingsRoot);
            EnsureFolder(ScenesRoot);

            ReimportAndWireAllSprites();

            Material matSprite = CreateOrUpdateLitSpriteMaterial();
            Material matGround = CreateOrUpdateGroundMaterial();
            Material matRuin = CreateOrUpdateRuinMetalMaterial();
            Material matObelisk = CreateOrUpdateObeliskMaterial();
            VolumeProfile volumeProfile = CreateOrUpdateVolumeProfile(mobileFriendlyPostProcess);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & Atmosphere
            var envRoot = new GameObject("Environment");
            var lightingRoot = new GameObject("Lighting & Atmosphere");

            var sunGO = new GameObject("Directional Light (Sun/Moon)");
            sunGO.transform.SetParent(lightingRoot.transform);
            var sunLight = sunGO.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.85f;
            var dayNight = sunGO.AddComponent<DayNightCycleController>();

            var volumeGO = new GameObject("Global Volume");
            volumeGO.transform.SetParent(lightingRoot.transform);
            var volume = volumeGO.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = volumeProfile;

            // Ground plane (40m x 40m)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_Scraplands";
            ground.transform.SetParent(envRoot.transform);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.GetComponent<Renderer>().sharedMaterial = matGround;

            BuildRuinsAndCover(envRoot.transform, matRuin, matSprite);

            // Terminal Obelisk (cold cyan focal landmark)
            BuildTerminalObelisk(new Vector3(0f, 0f, 8.5f), matObelisk, matRuin);

            // Campfire (warm orange contrast light)
            BuildCampfire(new Vector3(-2.6f, 0f, -1.0f), matSprite);

            // Player Survivor
            GameObject player = BuildPlayer(new Vector3(0f, 0f, -2.5f), matSprite);

            // Tamed Companion Volt-Raptor
            GameObject raptor = BuildCompanionRaptor(new Vector3(2.4f, 0f, -1.8f), matSprite);

            // Main Camera
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 180f;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.10f, 0.15f);
            camGO.AddComponent<AudioListener>();

            var urpCamData = camGO.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;
            urpCamData.antialiasing = AntialiasingMode.None;

            var camRig = camGO.AddComponent<HD2DCameraRig>();
            camRig.Target = player.transform;
            camGO.transform.position = player.transform.position + new Vector3(0f, 11.5f, -14.5f);
            camGO.transform.rotation = Quaternion.Euler(38f, 0f, 0f);

            // Mobile Touch HUD (runtime uGUI for WebGL / Android / PC mouse testing)
            var hudGO = new GameObject("MobileTouchHUD");
            var hud = hudGO.AddComponent<MobileTouchHUD>();
            var hudSO = new SerializedObject(hud);
            hudSO.FindProperty("playerMovement").objectReferenceValue = player.GetComponent<PlayerMovementController>();
            hudSO.FindProperty("dayNight").objectReferenceValue = dayNight;
            hudSO.FindProperty("cameraRig").objectReferenceValue = camRig;
            var flashProp = hudSO.FindProperty("flashTargets");
            var playerFlash = player.GetComponentInChildren<SpriteHitFlash>();
            var raptorFlash = raptor.GetComponentInChildren<SpriteHitFlash>();
            flashProp.arraySize = 2;
            flashProp.GetArrayElementAtIndex(0).objectReferenceValue = playerFlash;
            flashProp.GetArrayElementAtIndex(1).objectReferenceValue = raptorFlash;
            hudSO.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log(
                $"[M0 Builder] Sandbox scene saved to {SandboxScenePath}. " +
                "Press Play — WASD to move, Shift to sprint, Space to dodge, Scroll to zoom, H to test Hit Flash.");
        }

        private static void BuildRuinsAndCover(Transform parent, Material matRuin, Material matSprite)
        {
            var ruinsRoot = new GameObject("Ruins & Props");
            ruinsRoot.transform.SetParent(parent);

            // Perimeter industrial ruin walls framing the clearing
            CreateBox("RuinWall_Left", ruinsRoot.transform, new Vector3(-9.5f, 1.8f, 2.5f), new Vector3(1.2f, 3.6f, 10.5f), new Vector3(0f, 8f, 0f), matRuin);
            CreateBox("RuinWall_Right", ruinsRoot.transform, new Vector3(9.5f, 2.2f, 3.0f), new Vector3(1.2f, 4.4f, 9.5f), new Vector3(0f, -10f, 0f), matRuin);
            CreateBox("RuinWall_BackLeft", ruinsRoot.transform, new Vector3(-5.8f, 1.4f, 9.8f), new Vector3(5.8f, 2.8f, 1.0f), new Vector3(0f, 4f, 0f), matRuin);
            CreateBox("RuinWall_BackRight", ruinsRoot.transform, new Vector3(6.2f, 1.9f, 9.6f), new Vector3(5.2f, 3.8f, 1.0f), new Vector3(0f, -6f, 0f), matRuin);

            // Scrap-metal shelter overhang near campfire
            CreateBox("Shelter_Post1", ruinsRoot.transform, new Vector3(-6.2f, 1.2f, -1.6f), new Vector3(0.25f, 2.4f, 0.25f), Vector3.zero, matRuin);
            CreateBox("Shelter_Post2", ruinsRoot.transform, new Vector3(-4.0f, 1.2f, -1.6f), new Vector3(0.25f, 2.4f, 0.25f), Vector3.zero, matRuin);
            CreateBox("Shelter_Post3", ruinsRoot.transform, new Vector3(-6.2f, 1.0f, 1.0f), new Vector3(0.25f, 2.0f, 0.25f), Vector3.zero, matRuin);
            CreateBox("Shelter_Post4", ruinsRoot.transform, new Vector3(-4.0f, 1.0f, 1.0f), new Vector3(0.25f, 2.0f, 0.25f), Vector3.zero, matRuin);
            CreateBox("Shelter_Roof", ruinsRoot.transform, new Vector3(-5.1f, 2.35f, -0.3f), new Vector3(3.0f, 0.2f, 3.4f), new Vector3(-8f, 0f, 0f), matRuin);

            // Scattered rusted crates & pillars for shadow depth
            CreateBox("Pillar_MidLeft", ruinsRoot.transform, new Vector3(-5.8f, 1.5f, 5.2f), new Vector3(1.1f, 3.0f, 1.1f), new Vector3(0f, 18f, 0f), matRuin);
            CreateBox("Pillar_MidRight", ruinsRoot.transform, new Vector3(6.0f, 2.1f, 4.8f), new Vector3(1.1f, 4.2f, 1.1f), new Vector3(0f, -14f, 0f), matRuin);
            CreateBox("Crate_01", ruinsRoot.transform, new Vector3(4.8f, 0.55f, -0.5f), new Vector3(1.1f, 1.1f, 1.1f), new Vector3(0f, 22f, 0f), matRuin);
            CreateBox("Crate_02", ruinsRoot.transform, new Vector3(5.8f, 0.45f, -1.4f), new Vector3(0.9f, 0.9f, 0.9f), new Vector3(0f, -12f, 0f), matRuin);

            // Overgrown pixel-art grass clusters around ruin edges
            Sprite grassSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/ScrapGrass_Cluster.png");
            if (grassSprite != null)
            {
                Vector3[] grassSpots =
                {
                    new Vector3(-7.5f, 0f, -0.8f),
                    new Vector3(-7.8f, 0f, 2.6f),
                    new Vector3(-4.8f, 0f, 4.2f),
                    new Vector3(-3.2f, 0f, 6.2f),
                    new Vector3(3.4f, 0f, 5.8f),
                    new Vector3(6.8f, 0f, 2.4f),
                    new Vector3(7.4f, 0f, -1.5f),
                    new Vector3(4.2f, 0f, -3.2f),
                    new Vector3(-3.6f, 0f, -4.4f),
                    new Vector3(-1.4f, 0f, 3.8f)
                };

                for (int i = 0; i < grassSpots.Length; i++)
                {
                    var g = new GameObject($"ScrapGrass_{i:00}");
                    g.transform.SetParent(ruinsRoot.transform);
                    g.transform.position = grassSpots[i];
                    var sr = g.AddComponent<SpriteRenderer>();
                    sr.sprite = grassSprite;
                    sr.sharedMaterial = matSprite;
                    sr.flipX = (i % 2 == 1);
                    g.AddComponent<HD2DBillboard>();
                    g.AddComponent<HD2DSpriteShadowSetup>();
                }
            }
        }

        private static void BuildTerminalObelisk(Vector3 position, Material matObelisk, Material matRuin)
        {
            var root = new GameObject("TerminalObelisk");
            root.transform.position = position;

            CreateBox("Base_Step1", root.transform, new Vector3(0f, 0.25f, 0f), new Vector3(4.8f, 0.5f, 4.8f), Vector3.zero, matRuin);
            CreateBox("Base_Step2", root.transform, new Vector3(0f, 0.65f, 0f), new Vector3(3.2f, 0.4f, 3.2f), Vector3.zero, matRuin);

            var monolith = CreateBox("Monolith", root.transform, new Vector3(0f, 4.0f, 0f), new Vector3(1.5f, 6.8f, 1.5f), Vector3.zero, matObelisk);

            var crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "FloatingBeaconCrystal";
            crystal.transform.SetParent(root.transform);
            crystal.transform.localPosition = new Vector3(0f, 8.2f, 0f);
            crystal.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            crystal.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
            crystal.GetComponent<Renderer>().sharedMaterial = matObelisk;

            var lightGO = new GameObject("Obelisk_CyanLight");
            lightGO.transform.SetParent(root.transform);
            lightGO.transform.localPosition = new Vector3(0f, 3.2f, -1.6f);
            var pointLight = lightGO.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(0.13f, 0.90f, 1.00f);
            pointLight.range = 16f;
            pointLight.intensity = 8f;
            pointLight.shadows = LightShadows.Soft;

            var pulse = root.AddComponent<TerminalObeliskPulse>();
            var so = new SerializedObject(pulse);
            so.FindProperty("targetLight").objectReferenceValue = pointLight;
            so.FindProperty("targetRenderer").objectReferenceValue = monolith.GetComponent<Renderer>();
            so.FindProperty("floatingCrystal").objectReferenceValue = crystal.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildCampfire(Vector3 position, Material matSprite)
        {
            var root = new GameObject("Campfire");
            root.transform.position = position;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/Campfire_Idle.png");
            sr.sharedMaterial = matSprite;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();

            var lightGO = new GameObject("Campfire_WarmLight");
            lightGO.transform.SetParent(root.transform);
            lightGO.transform.localPosition = new Vector3(0f, 0.9f, -0.15f);
            var pointLight = lightGO.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.00f, 0.48f, 0.18f);
            pointLight.range = 11f;
            pointLight.intensity = 6f;
            pointLight.shadows = LightShadows.Soft;
            lightGO.AddComponent<LightFlicker>();
        }

        private static GameObject BuildPlayer(Vector3 position, Material matSprite)
        {
            var player = new GameObject("Player");
            player.transform.position = position;

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.8f, 0f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform);
            visual.transform.localPosition = Vector3.zero;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Player/Survivor_Idle.png");
            sr.sharedMaterial = matSprite;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();
            var flash = visual.AddComponent<SpriteHitFlash>();

            var movement = player.AddComponent<PlayerMovementController>();
            var moveSO = new SerializedObject(movement);
            moveSO.FindProperty("hitFlash").objectReferenceValue = flash;
            moveSO.ApplyModifiedPropertiesWithoutUndo();

            player.AddComponent<PlayerSpriteAnimator>();
            return player;
        }

        private static GameObject BuildCompanionRaptor(Vector3 position, Material matSprite)
        {
            var raptor = new GameObject("Companion_VoltRaptor");
            raptor.transform.position = position;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(raptor.transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Dinos/VoltRaptor_Idle.png");
            sr.sharedMaterial = matSprite;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();
            visual.AddComponent<SpriteHitFlash>();
            return raptor;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Material CreateOrUpdateLitSpriteMaterial()
        {
            string path = $"{MaterialsRoot}/Mat_HD2D_LitSprite.mat";
            Shader shader = Shader.Find("SurvivalTerminal/HD2D_LitSprite");
            if (shader == null)
            {
                Debug.LogError("[M0 Builder] Shader 'SurvivalTerminal/HD2D_LitSprite' not found! Fallback to URP/Lit.");
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            var mat = LoadOrCreateMaterial(path, shader);
            mat.SetColor(GameConstants.ColorId, Color.white);
            if (mat.HasProperty(GameConstants.EmissionColorId))
            {
                mat.SetColor(GameConstants.EmissionColorId, Color.white);
            }
            if (mat.HasProperty(GameConstants.EmissionIntensityId))
            {
                mat.SetFloat(GameConstants.EmissionIntensityId, 2.8f);
            }
            if (mat.HasProperty(GameConstants.AlphaCutoffId))
            {
                mat.SetFloat(GameConstants.AlphaCutoffId, 0.5f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateGroundMaterial()
        {
            string path = $"{MaterialsRoot}/Mat_ScrapGround.mat";
            var mat = LoadOrCreateMaterial(path, Shader.Find("Universal Render Pipeline/Lit"));
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_ScrapGround_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_ScrapGround_Normal.png");

            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", new Vector2(20f, 20f));
            }
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", new Vector2(20f, 20f));
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateRuinMetalMaterial()
        {
            string path = $"{MaterialsRoot}/Mat_RuinMetal.mat";
            var mat = LoadOrCreateMaterial(path, Shader.Find("Universal Render Pipeline/Lit"));
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_RuinMetal_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_RuinMetal_Normal.png");

            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateObeliskMaterial()
        {
            string path = $"{MaterialsRoot}/Mat_Obelisk.mat";
            var mat = LoadOrCreateMaterial(path, Shader.Find("Universal Render Pipeline/Lit"));
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_Obelisk_Albedo.png");
            var emission = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_Obelisk_Emission.png");

            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (emission != null)
            {
                mat.SetTexture("_EmissionMap", emission);
                mat.SetColor(GameConstants.EmissionColorId, new Color(0.13f, 0.90f, 1.00f) * 3.5f);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            mat.SetFloat("_Metallic", 0.55f);
            mat.SetFloat("_Smoothness", 0.45f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile(bool mobileFriendlyPostProcess)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tonemapping))
            {
                tonemapping = profile.Add<Tonemapping>(true);
            }
            tonemapping.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(0.92f, 0.98f, 1.00f));

            if (!profile.TryGet<DepthOfField>(out var dof))
            {
                dof = profile.Add<DepthOfField>(true);
            }
            if (mobileFriendlyPostProcess)
            {
                dof.mode.Override(DepthOfFieldMode.Gaussian);
                dof.gaussianStart.Override(24f);
                dof.gaussianEnd.Override(42f);
                dof.gaussianMaxRadius.Override(0.8f);
            }
            else
            {
                dof.mode.Override(DepthOfFieldMode.Bokeh);
                dof.focusDistance.Override(18.5f);
                dof.focalLength.Override(42f);
                dof.aperture.Override(8f);
            }

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
            {
                colorAdj = profile.Add<ColorAdjustments>(true);
            }
            colorAdj.postExposure.Override(0.1f);
            colorAdj.contrast.Override(12f);
            colorAdj.saturation.Override(8f);

            if (!profile.TryGet<Vignette>(out var vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Material LoadOrCreateMaterial(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string name = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
