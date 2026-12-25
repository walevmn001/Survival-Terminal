using System.Collections.Generic;
using System.IO;
using SurvivalTerminal.Building;
using SurvivalTerminal.Combat;
using SurvivalTerminal.Core;
using SurvivalTerminal.Dinos;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Player;
using SurvivalTerminal.Rendering;
using SurvivalTerminal.Save;
using SurvivalTerminal.UI;
using SurvivalTerminal.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SurvivalTerminal.Editor
{
    /// <summary>
    /// One-click Milestone M0–M3 scene builder: wires HD-2D sprites & Secondary Textures,
    /// rebuilds all ScriptableObject catalogs, builds 64m x 64m Scraplands with NavMeshSurface,
    /// resource nodes, radiation pocket, Combat Dummy, starter tamed + wild Dinos, and Mobile HUD.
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

            foreach (string guid in texGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("_Normal.png") || path.EndsWith("_Emission.png") || path.Contains("/Icons/"))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }

            int worldSpriteCount = 0;
            int iconCount = 0;
            var expectedSprites = new List<string>();
            foreach (string guid in texGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png") || path.EndsWith("_Normal.png") || path.EndsWith("_Emission.png"))
                {
                    continue;
                }

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                HD2DAssetImportPostprocessor.ConfigureSpriteTexture(importer, path);

                bool isIcon = path.Contains("/Icons/");
                if (!isIcon)
                {
                    string dir = Path.GetDirectoryName(path)?.Replace("\\", "/");
                    string stem = Path.GetFileNameWithoutExtension(path);
                    var secondary = new List<SecondarySpriteTexture>();

                    var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{stem}_Normal.png");
                    if (normalTex != null) secondary.Add(new SecondarySpriteTexture { name = "_NormalMap", texture = normalTex });

                    var emissionTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{stem}_Emission.png");
                    if (emissionTex != null) secondary.Add(new SecondarySpriteTexture { name = "_EmissionMap", texture = emissionTex });

                    importer.secondarySpriteTextures = secondary.ToArray();
                    worldSpriteCount++;
                }
                else
                {
                    iconCount++;
                }

                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
                expectedSprites.Add(path);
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

            var missingSprites = new List<string>();
            foreach (string spritePath in expectedSprites)
            {
                if (AssetDatabase.LoadAssetAtPath<Sprite>(spritePath) == null)
                {
                    missingSprites.Add(spritePath);
                }
            }

            if (missingSprites.Count > 0 || worldSpriteCount == 0 || iconCount == 0)
            {
                string err = $"[M0 Builder] Sprite validation failed (world={worldSpriteCount}, icons={iconCount}, missing={missingSprites.Count}): {string.Join(", ", missingSprites)}";
                Debug.LogError(err);
                throw new System.InvalidOperationException(err);
            }

            Debug.Log($"[M0 Builder] Reimported, wired & verified {worldSpriteCount} world sprite(s) and {iconCount} icon(s).");
        }

        [MenuItem("Survival Terminal/M0-M3: Build Full Sandbox Scene", priority = 20)]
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

            // Create empty scene BEFORE loading/creating content ScriptableObjects so NewScene()'s
            // UnloadUnusedAssets() never evicts catalog SOs prior to SerializedObject wiring.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            M1ContentCatalog catalog = M1ContentAssetBuilder.BuildOrUpdateAllContentAssets();

            Material matSprite = CreateOrUpdateLitSpriteMaterial();
            Material matGround = CreateOrUpdateGroundMaterial();
            Material matRuin = CreateOrUpdateRuinMetalMaterial();
            Material matObelisk = CreateOrUpdateObeliskMaterial();
            Material matScrapWood = CreateOrUpdateScrapWoodMaterial();
            VolumeProfile volumeProfile = CreateOrUpdateVolumeProfile(mobileFriendlyPostProcess);

            var envRoot = new GameObject("Environment");
            var lightingRoot = new GameObject("Lighting & Atmosphere");
            var managersRoot = new GameObject("GameManagers");

            // HitStop singleton host
            managersRoot.AddComponent<HitStopController>();

            // Sun / Moon & Global Volume
            var sunGO = new GameObject("Directional Light (Sun/Moon)");
            sunGO.transform.SetParent(lightingRoot.transform, false);
            var sunLight = sunGO.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.85f;
            var dayNight = sunGO.AddComponent<DayNightCycleController>();

            var volumeGO = new GameObject("Global Volume");
            volumeGO.transform.SetParent(lightingRoot.transform, false);
            var volume = volumeGO.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = volumeProfile;

            // Ground plane (64m x 64m) with NavMeshSurface
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_Scraplands";
            ground.transform.SetParent(envRoot.transform, false);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(6.4f, 1f, 6.4f);
            ground.GetComponent<Renderer>().sharedMaterial = matGround;
            var navSurface = ground.AddComponent<NavMeshSurface>();

            BuildRuinsAndCover(envRoot.transform, matRuin, matScrapWood, matSprite);
            BuildTerminalObelisk(new Vector3(0f, 0f, 10.5f), matObelisk, matRuin);
            BuildCampfire(new Vector3(-2.6f, 0f, -1.0f), matSprite);
            BuildScrapWorkbench(new Vector3(-4.8f, 0f, 0.4f), matSprite);
            BuildCombatDummy(envRoot.transform, new Vector3(3.4f, 0f, 0.4f), matSprite);
            BuildM1ResourceNodes(envRoot.transform, matSprite, catalog);
            BuildRadiationZone(envRoot.transform, new Vector3(5.2f, 0f, 11.2f), 5.5f);

            // Grid Manager (Snap-to-Grid 2m x 2m Base Building)
            var gridManager = managersRoot.AddComponent<GridManager>();
            var gridSO = new SerializedObject(gridManager);
            SerializedProperty buildCat = gridSO.FindProperty("catalog");
            buildCat.arraySize = catalog.Buildables.Length;
            for (int i = 0; i < catalog.Buildables.Length; i++)
            {
                buildCat.GetArrayElementAtIndex(i).objectReferenceValue = catalog.Buildables[i];
            }
            gridSO.FindProperty("scrapWoodMaterial").objectReferenceValue = matScrapWood;
            gridSO.FindProperty("cyanAccentMaterial").objectReferenceValue = matObelisk;
            gridSO.FindProperty("navMeshSurface").objectReferenceValue = navSurface;
            gridSO.ApplyModifiedPropertiesWithoutUndo();

            // Player Survivor (M1 + M2 + M3)
            GameObject player = BuildPlayer(new Vector3(0f, 0f, -2.5f), matSprite, catalog, gridManager);

            // Dinos: 1 starter Tamed Volt-Raptor + 6 Wild Dinos
            var dinosRoot = new GameObject("Dinosaurs");
            GameObject starterRaptor = SpawnDino(dinosRoot.transform, catalog.DinoSpecies[0], "Spark", 5, true, new Vector3(2.2f, 0f, -2.0f), matSprite);

            // 2 Wild Volt-Raptors
            SpawnDino(dinosRoot.transform, catalog.DinoSpecies[0], null, 3, false, new Vector3(-12.5f, 0f, 12.0f), matSprite);
            SpawnDino(dinosRoot.transform, catalog.DinoSpecies[0], null, 6, false, new Vector3(13.5f, 0f, 11.0f), matSprite);
            // 2 Wild Iron-Trikes
            SpawnDino(dinosRoot.transform, catalog.DinoSpecies[1], null, 4, false, new Vector3(-14.0f, 0f, -8.0f), matSprite);
            SpawnDino(dinosRoot.transform, catalog.DinoSpecies[1], null, 5, false, new Vector3(11.5f, 0f, -9.5f), matSprite);
            // 2 Wild Forge-Ankylos
            SpawnDino(dinosRoot.transform, catalog.DinoSpecies[2], null, 5, false, new Vector3(-10.5f, 0f, 18.5f), matSprite);
            SpawnDino(dinosRoot.transform, catalog.DinoSpecies[2], null, 7, false, new Vector3(14.0f, 0f, 18.0f), matSprite);

            // Main Camera
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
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

            // Wire cameraRig into player components
            var interactor = player.GetComponent<PlayerInteractor>();
            var combat = player.GetComponent<PlayerCombatController>();
            var chainMgr = player.GetComponent<ChainSkillManager>();
            var squadMgr = player.GetComponent<DinoSquadManager>();
            var buildPreview = player.GetComponent<BuildPreviewController>();

            var interSO = new SerializedObject(interactor);
            interSO.FindProperty("cameraRig").objectReferenceValue = camRig;
            interSO.ApplyModifiedPropertiesWithoutUndo();

            var combatSO = new SerializedObject(combat);
            combatSO.FindProperty("cameraRig").objectReferenceValue = camRig;
            combatSO.ApplyModifiedPropertiesWithoutUndo();

            var chainSO = new SerializedObject(chainMgr);
            chainSO.FindProperty("cameraRig").objectReferenceValue = camRig;
            chainSO.ApplyModifiedPropertiesWithoutUndo();

            // SaveManager (JSON Save/Load)
            var saveMgr = managersRoot.AddComponent<SaveManager>();
            var saveSO = new SerializedObject(saveMgr);
            saveSO.FindProperty("playerMovement").objectReferenceValue = player.GetComponent<PlayerMovementController>();
            saveSO.FindProperty("playerVitals").objectReferenceValue = player.GetComponent<PlayerVitals>();
            saveSO.FindProperty("inventory").objectReferenceValue = player.GetComponent<InventorySystem>();
            saveSO.FindProperty("gridManager").objectReferenceValue = gridManager;
            saveSO.FindProperty("squadManager").objectReferenceValue = squadMgr;
            saveSO.FindProperty("dayNight").objectReferenceValue = dayNight;
            saveSO.ApplyModifiedPropertiesWithoutUndo();

            // Mobile Survival HUD (M0–M3)
            var hudGO = new GameObject("MobileTouchHUD");
            var hud = hudGO.AddComponent<MobileTouchHUD>();
            var hudSO = new SerializedObject(hud);
            hudSO.FindProperty("playerMovement").objectReferenceValue = player.GetComponent<PlayerMovementController>();
            hudSO.FindProperty("playerVitals").objectReferenceValue = player.GetComponent<PlayerVitals>();
            hudSO.FindProperty("playerInteractor").objectReferenceValue = interactor;
            hudSO.FindProperty("playerCombat").objectReferenceValue = combat;
            hudSO.FindProperty("inventory").objectReferenceValue = player.GetComponent<InventorySystem>();
            hudSO.FindProperty("crafting").objectReferenceValue = player.GetComponent<CraftingSystem>();
            hudSO.FindProperty("gridManager").objectReferenceValue = gridManager;
            hudSO.FindProperty("buildPreview").objectReferenceValue = buildPreview;
            hudSO.FindProperty("squadManager").objectReferenceValue = squadMgr;
            hudSO.FindProperty("chainManager").objectReferenceValue = chainMgr;
            hudSO.FindProperty("saveManager").objectReferenceValue = saveMgr;
            hudSO.FindProperty("dayNight").objectReferenceValue = dayNight;
            hudSO.FindProperty("cameraRig").objectReferenceValue = camRig;
            var flashProp = hudSO.FindProperty("flashTargets");
            flashProp.arraySize = 2;
            flashProp.GetArrayElementAtIndex(0).objectReferenceValue = player.GetComponentInChildren<SpriteHitFlash>();
            flashProp.GetArrayElementAtIndex(1).objectReferenceValue = starterRaptor.GetComponentInChildren<SpriteHitFlash>();
            hudSO.ApplyModifiedPropertiesWithoutUndo();

            // Bake initial NavMesh so wild & tamed dinos path around ruins/walls immediately!
            navSurface.BuildNavMesh();

            ValidateBuiltSceneOrThrow(scene, matSprite, gridManager, player, dinosRoot);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[SceneBuilder] M0–M3 Sandbox scene saved cleanly with baked NavMesh.");
        }

        private static void ValidateBuiltSceneOrThrow(Scene scene, Material matSprite, GridManager gridManager, GameObject player, GameObject dinosRoot)
        {
            if (matSprite == null || matSprite.shader == null || matSprite.shader.name != "SurvivalTerminal/HD2D_LitSprite")
            {
                throw new System.InvalidOperationException($"[SceneBuilder] Invalid sprite material/shader: {(matSprite != null && matSprite.shader != null ? matSprite.shader.name : "null")}");
            }

            int totalSpriteRenderers = 0;
            var nullSpriteNames = new List<string>();
            var offsetVisualNames = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(includeInactive: true))
                {
                    totalSpriteRenderers++;
                    if (sr.sprite == null)
                    {
                        nullSpriteNames.Add(sr.transform.parent != null ? $"{sr.transform.parent.name}/{sr.name}" : sr.name);
                    }
                    if (sr.name == "Visual" && sr.transform.localPosition.sqrMagnitude > 0.001f)
                    {
                        offsetVisualNames.Add($"{(sr.transform.parent != null ? sr.transform.parent.name : sr.name)}={sr.transform.localPosition}");
                    }
                }
            }
            if (nullSpriteNames.Count > 0 || totalSpriteRenderers < 30)
            {
                throw new System.InvalidOperationException(
                    $"[SceneBuilder] SpriteRenderer validation failed (total={totalSpriteRenderers}, null={nullSpriteNames.Count}): {string.Join(", ", nullSpriteNames)}");
            }
            if (offsetVisualNames.Count > 0)
            {
                throw new System.InvalidOperationException(
                    $"[SceneBuilder] Visual offset validation failed (must be localPosition=0): {string.Join(", ", offsetVisualNames)}");
            }

            if (gridManager == null || gridManager.Catalog == null || gridManager.Catalog.Length < 7)
            {
                throw new System.InvalidOperationException($"[SceneBuilder] GridManager catalog invalid (count={(gridManager != null && gridManager.Catalog != null ? gridManager.Catalog.Length : -1)}).");
            }
            for (int i = 0; i < gridManager.Catalog.Length; i++)
            {
                if (gridManager.Catalog[i] == null)
                {
                    throw new System.InvalidOperationException($"[SceneBuilder] GridManager catalog[{i}] is null.");
                }
            }

            var inv = player.GetComponent<InventorySystem>();
            var invSO = new SerializedObject(inv);
            SerializedProperty startProp = invSO.FindProperty("startingItems");
            if (startProp == null || startProp.arraySize < 13)
            {
                throw new System.InvalidOperationException($"[SceneBuilder] Player startingItems invalid (count={(startProp != null ? startProp.arraySize : -1)}).");
            }
            for (int i = 0; i < startProp.arraySize; i++)
            {
                var itemSO = startProp.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue as ItemDataSO;
                if (itemSO == null || itemSO.Icon == null)
                {
                    throw new System.InvalidOperationException($"[SceneBuilder] startingItems[{i}] is null or missing Icon ({(itemSO != null ? itemSO.Id : "null")}).");
                }
            }

            // Validate Survivor 7 animation frame arrays
            var playerAnim = player.GetComponent<PlayerSpriteAnimator>();
            if (playerAnim == null)
            {
                throw new System.InvalidOperationException("[SceneBuilder] Player missing PlayerSpriteAnimator.");
            }
            var animSO = new SerializedObject(playerAnim);
            ValidateFrameArrayProp(animSO, "idleFrames", 4, "Player");
            ValidateFrameArrayProp(animSO, "moveFrames", 6, "Player");
            ValidateFrameArrayProp(animSO, "attackFrames", 4, "Player");
            ValidateFrameArrayProp(animSO, "eatFrames", 4, "Player");
            ValidateFrameArrayProp(animSO, "dodgeFrames", 3, "Player");
            ValidateFrameArrayProp(animSO, "hurtFrames", 2, "Player");
            ValidateFrameArrayProp(animSO, "faintFrames", 3, "Player");

            DinoController[] dinos = dinosRoot.GetComponentsInChildren<DinoController>(includeInactive: true);
            if (dinos.Length == 0)
            {
                throw new System.InvalidOperationException("[SceneBuilder] No DinoController instances found under Dinosaurs.");
            }
            foreach (DinoController d in dinos)
            {
                var dSO = new SerializedObject(d);
                var sp = dSO.FindProperty("species").objectReferenceValue as DinoSpeciesSO;
                var dSr = d.GetComponentInChildren<SpriteRenderer>();
                if (sp == null || dSr == null || dSr.sprite == null)
                {
                    throw new System.InvalidOperationException($"[SceneBuilder] Dino '{d.name}' has null species or null sprite.");
                }
                ValidateSpriteArray(sp.IdleFrames, 4, $"{sp.SpeciesId}.IdleFrames");
                ValidateSpriteArray(sp.MoveFrames, 6, $"{sp.SpeciesId}.MoveFrames");
                ValidateSpriteArray(sp.AttackFrames, 4, $"{sp.SpeciesId}.AttackFrames");
                ValidateSpriteArray(sp.EatFrames, 4, $"{sp.SpeciesId}.EatFrames");
                ValidateSpriteArray(sp.UnconsciousFrames, 3, $"{sp.SpeciesId}.UnconsciousFrames");
                ValidateSpriteArray(sp.DeadFrames, 2, $"{sp.SpeciesId}.DeadFrames");
            }

            Debug.Log($"[SceneBuilder] VALIDATION PASSED: {totalSpriteRenderers} SpriteRenderers (all localPos=0), {gridManager.Catalog.Length} buildables, {startProp.arraySize} starting items, {dinos.Length} dinos, 95 anim frames verified, shader={matSprite.shader.name}.");
        }

        private static void ValidateFrameArrayProp(SerializedObject so, string propName, int expectedLen, string label)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null || prop.arraySize != expectedLen)
            {
                throw new System.InvalidOperationException($"[SceneBuilder] {label}.{propName} count mismatch (got {(prop != null ? prop.arraySize : -1)}, expected {expectedLen}).");
            }
            for (int i = 0; i < prop.arraySize; i++)
            {
                if (prop.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    throw new System.InvalidOperationException($"[SceneBuilder] {label}.{propName}[{i}] is null.");
                }
            }
        }

        private static void ValidateSpriteArray(Sprite[] arr, int expectedLen, string label)
        {
            if (arr == null || arr.Length != expectedLen)
            {
                throw new System.InvalidOperationException($"[SceneBuilder] {label} count mismatch (got {(arr != null ? arr.Length : -1)}, expected {expectedLen}).");
            }
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] == null)
                {
                    throw new System.InvalidOperationException($"[SceneBuilder] {label}[{i}] is null.");
                }
            }
        }

        private static void BuildRuinsAndCover(Transform parent, Material matRuin, Material matScrapWood, Material matSprite)
        {
            var ruinsRoot = new GameObject("Ruins & Props");
            ruinsRoot.transform.SetParent(parent, false);

            CreateBox("RuinWall_Left", ruinsRoot.transform, new Vector3(-9.5f, 1.8f, 3.0f), new Vector3(1.2f, 3.6f, 10.5f), new Vector3(0f, 8f, 0f), matRuin);
            CreateBox("RuinWall_Right", ruinsRoot.transform, new Vector3(9.5f, 2.2f, 3.5f), new Vector3(1.2f, 4.4f, 9.5f), new Vector3(0f, -10f, 0f), matRuin);
            CreateBox("RuinWall_BackLeft", ruinsRoot.transform, new Vector3(-6.2f, 1.4f, 11.4f), new Vector3(5.8f, 2.8f, 1.0f), new Vector3(0f, 4f, 0f), matRuin);
            CreateBox("RuinWall_BackRight", ruinsRoot.transform, new Vector3(6.6f, 1.9f, 11.2f), new Vector3(5.2f, 3.8f, 1.0f), new Vector3(0f, -6f, 0f), matRuin);

            CreateBox("Shelter_Post1", ruinsRoot.transform, new Vector3(-6.2f, 1.2f, -1.6f), new Vector3(0.25f, 2.4f, 0.25f), Vector3.zero, matScrapWood);
            CreateBox("Shelter_Post2", ruinsRoot.transform, new Vector3(-4.0f, 1.2f, -1.6f), new Vector3(0.25f, 2.4f, 0.25f), Vector3.zero, matScrapWood);
            CreateBox("Shelter_Post3", ruinsRoot.transform, new Vector3(-6.2f, 1.0f, 1.0f), new Vector3(0.25f, 2.0f, 0.25f), Vector3.zero, matScrapWood);
            CreateBox("Shelter_Post4", ruinsRoot.transform, new Vector3(-4.0f, 1.0f, 1.0f), new Vector3(0.25f, 2.0f, 0.25f), Vector3.zero, matScrapWood);
            CreateBox("Shelter_Roof", ruinsRoot.transform, new Vector3(-5.1f, 2.35f, -0.3f), new Vector3(3.0f, 0.2f, 3.4f), new Vector3(-8f, 0f, 0f), matScrapWood);

            CreateBox("Pillar_MidLeft", ruinsRoot.transform, new Vector3(-5.8f, 1.5f, 5.2f), new Vector3(1.1f, 3.0f, 1.1f), new Vector3(0f, 18f, 0f), matRuin);
            CreateBox("Pillar_MidRight", ruinsRoot.transform, new Vector3(6.0f, 2.1f, 4.8f), new Vector3(1.1f, 4.2f, 1.1f), new Vector3(0f, -14f, 0f), matRuin);
            CreateBox("Crate_01", ruinsRoot.transform, new Vector3(4.8f, 0.55f, -0.5f), new Vector3(1.1f, 1.1f, 1.1f), new Vector3(0f, 22f, 0f), matScrapWood);
            CreateBox("Crate_02", ruinsRoot.transform, new Vector3(5.8f, 0.45f, -1.4f), new Vector3(0.9f, 0.9f, 0.9f), new Vector3(0f, -12f, 0f), matScrapWood);

            Sprite grassSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/ScrapGrass_Cluster.png");
            if (grassSprite != null)
            {
                Vector3[] grassSpots =
                {
                    new Vector3(-7.5f, 0f, -0.8f), new Vector3(-7.8f, 0f, 2.6f), new Vector3(-4.8f, 0f, 4.2f),
                    new Vector3(-3.2f, 0f, 6.2f), new Vector3(3.4f, 0f, 5.8f), new Vector3(6.8f, 0f, 2.4f),
                    new Vector3(7.4f, 0f, -1.5f), new Vector3(4.2f, 0f, -3.2f), new Vector3(-3.6f, 0f, -4.4f),
                    new Vector3(-1.4f, 0f, 3.8f)
                };
                for (int i = 0; i < grassSpots.Length; i++)
                {
                    var g = new GameObject($"ScrapGrass_{i:00}");
                    g.transform.SetParent(ruinsRoot.transform, false);
                    g.transform.localPosition = grassSpots[i];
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
            crystal.transform.SetParent(root.transform, false);
            crystal.transform.localPosition = new Vector3(0f, 8.2f, 0f);
            crystal.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            crystal.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
            crystal.GetComponent<Renderer>().sharedMaterial = matObelisk;

            var lightGO = new GameObject("Obelisk_CyanLight");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 3.2f, -1.6f);
            var pointLight = lightGO.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(0.13f, 0.90f, 1.00f);
            pointLight.range = 16f;
            pointLight.intensity = 8f;
            pointLight.shadows = LightShadows.None;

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
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/Campfire_Idle.png");
            sr.sharedMaterial = matSprite;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();

            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.45f; col.height = 1.0f; col.center = new Vector3(0f, 0.5f, 0f);

            var lightGO = new GameObject("Campfire_WarmLight");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 0.9f, -0.15f);
            var pointLight = lightGO.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.00f, 0.48f, 0.18f);
            pointLight.range = 11f; pointLight.intensity = 6f; pointLight.shadows = LightShadows.None;
            lightGO.AddComponent<LightFlicker>();

            root.AddComponent<CraftingStation>().Configure(CraftingStationType.Campfire, "Lửa Trại", 3.4f, 6f);
        }

        private static void BuildScrapWorkbench(Vector3 position, Material matSprite)
        {
            var root = new GameObject("ScrapWorkbench_Starter");
            root.transform.position = position;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/ScrapWorkbench_Idle.png");
            sr.sharedMaterial = matSprite;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(1.8f, 1.4f, 1.1f); col.center = new Vector3(0f, 0.7f, 0f);

            var lightGO = new GameObject("Workbench_CyanLight");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 1.4f, -0.45f);
            var pointLight = lightGO.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(0.18f, 0.90f, 1.00f);
            pointLight.range = 8f; pointLight.intensity = 4.2f; pointLight.shadows = LightShadows.None;

            root.AddComponent<CraftingStation>().Configure(CraftingStationType.Workbench, "Bàn Chế Tạo", 3.6f, 0f);
        }

        private static void BuildCombatDummy(Transform parent, Vector3 position, Material matSprite)
        {
            var root = new GameObject("CombatDummy_Training");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.55f; col.height = 1.8f; col.center = new Vector3(0f, 0.9f, 0f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/CombatDummy_Idle.png");
            sr.sharedMaterial = matSprite;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();
            var flash = visual.AddComponent<SpriteHitFlash>();

            var dummy = root.AddComponent<CombatDummy>();
            var so = new SerializedObject(dummy);
            so.FindProperty("visualRoot").objectReferenceValue = visual.transform;
            so.FindProperty("hitFlash").objectReferenceValue = flash;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildM1ResourceNodes(Transform parent, Material matSprite, M1ContentCatalog catalog)
        {
            var nodesRoot = new GameObject("M1_ResourceNodes");
            nodesRoot.transform.SetParent(parent, false);

            Sprite treeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/ScrapTree_Node.png");
            Sprite rockSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/StoneBoulder_Node.png");
            Sprite scrapSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/ScrapPile_Node.png");
            Sprite berrySprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/BerryBush_Node.png");
            Sprite podSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/SupplyPod_Node.png");

            Vector3[] treeSpots =
            {
                new Vector3(-7.4f, 0f, -4.5f), new Vector3(-8.2f, 0f, 4.2f), new Vector3(-3.4f, 0f, 7.6f),
                new Vector3(7.6f, 0f, 6.2f), new Vector3(8.1f, 0f, -3.8f), new Vector3(-13.2f, 0f, -4.0f), new Vector3(13.8f, 0f, 2.5f)
            };
            for (int i = 0; i < treeSpots.Length; i++)
                CreateResourceNode($"ScrapTree_{i:00}", nodesRoot.transform, treeSpots[i], treeSprite, matSprite,
                    new Vector3(1.25f, 1.25f, 1f), 0.55f, 2.2f, "Cây Mục", ResourceNodeKind.Timber,
                    catalog.Wood, 2, catalog.Fiber, 1, ToolType.Hatchet, 3f, 35f);

            Vector3[] rockSpots =
            {
                new Vector3(-5.8f, 0f, -6.2f), new Vector3(2.8f, 0f, -6.0f), new Vector3(-6.8f, 0f, 6.4f),
                new Vector3(7.2f, 0f, 0.8f), new Vector3(-11.8f, 0f, 14.5f)
            };
            for (int i = 0; i < rockSpots.Length; i++)
                CreateResourceNode($"StoneBoulder_{i:00}", nodesRoot.transform, rockSpots[i], rockSprite, matSprite,
                    new Vector3(1.15f, 1.15f, 1f), 0.72f, 1.4f, "Tảng Đá", ResourceNodeKind.Stone,
                    catalog.Stone, 2, catalog.Scrap, 0, ToolType.Pickaxe, 3f, 40f);

            Vector3[] scrapSpots =
            {
                new Vector3(3.8f, 0f, 2.8f), new Vector3(6.2f, 0f, -2.6f), new Vector3(-2.6f, 0f, 4.8f),
                new Vector3(1.8f, 0f, -4.6f), new Vector3(5.2f, 0f, 11.0f), new Vector3(11.8f, 0f, 15.2f)
            };
            for (int i = 0; i < scrapSpots.Length; i++)
            {
                bool highYield = (i == 4);
                CreateResourceNode(highYield ? "ScrapPile_RadHighYield" : $"ScrapPile_{i:00}", nodesRoot.transform, scrapSpots[i], scrapSprite, matSprite,
                    highYield ? new Vector3(1.38f, 1.38f, 1f) : new Vector3(1.15f, 1.15f, 1f), 0.78f, 1.4f,
                    highYield ? "Xác Cơ Giới (Hiếm)" : "Bãi Phế Liệu", ResourceNodeKind.Scrap,
                    catalog.Scrap, highYield ? 4 : 2, highYield ? catalog.RadGel : catalog.Stone, 1,
                    ToolType.Pickaxe, highYield ? 4f : 3f, 45f);
            }

            Vector3[] berrySpots =
            {
                new Vector3(-1.4f, 0f, -5.2f), new Vector3(-4.2f, 0f, 3.0f), new Vector3(2.2f, 0f, 4.4f),
                new Vector3(5.8f, 0f, 3.4f), new Vector3(-0.6f, 0f, 2.2f)
            };
            for (int i = 0; i < berrySpots.Length; i++)
                CreateResourceNode($"BerryBush_{i:00}", nodesRoot.transform, berrySpots[i], berrySprite, matSprite,
                    new Vector3(1.05f, 1.05f, 1f), 0.6f, 1.1f, "Bụi Dâu Rừng", ResourceNodeKind.BerryBush,
                    catalog.Berry, 2, catalog.Fiber, 1, ToolType.Hand, 2f, 25f);

            CreateResourceNode("SupplyPod_Safe", nodesRoot.transform, new Vector3(0.4f, 0f, -5.6f), podSprite, matSprite,
                new Vector3(1.15f, 1.15f, 1f), 0.65f, 1.6f, "Hộp Tiếp Tế", ResourceNodeKind.SupplyPod,
                catalog.Water, 2, catalog.RadGel, 1, ToolType.Hand, 2f, 60f);

            CreateResourceNode("SupplyPod_East", nodesRoot.transform, new Vector3(5.8f, 0f, 8.2f), podSprite, matSprite,
                new Vector3(1.15f, 1.15f, 1f), 0.65f, 1.6f, "Hộp Tiếp Tế Y Tế", ResourceNodeKind.SupplyPod,
                catalog.RadGel, 2, catalog.OverrideCell, 1, ToolType.Hand, 2f, 60f);
        }

        private static void CreateResourceNode(
            string name, Transform parent, Vector3 position, Sprite sprite, Material matSprite,
            Vector3 visualScale, float colliderRadius, float colliderHeight, string displayName,
            ResourceNodeKind kind, ItemDataSO primaryItem, int primaryQty, ItemDataSO bonusItem,
            int bonusQty, ToolType preferredTool, float maxHealth, float respawnSeconds)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var col = go.AddComponent<CapsuleCollider>();
            col.radius = colliderRadius; col.height = colliderHeight; col.center = new Vector3(0f, colliderHeight * 0.5f, 0f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = visualScale;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sharedMaterial = matSprite;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();
            var flash = visual.AddComponent<SpriteHitFlash>();

            var node = go.AddComponent<ResourceNode>();
            var so = new SerializedObject(node);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("nodeKind").enumValueIndex = (int)kind;
            so.FindProperty("primaryItem").objectReferenceValue = primaryItem;
            so.FindProperty("primaryYieldPerHit").intValue = primaryQty;
            so.FindProperty("bonusItem").objectReferenceValue = bonusItem;
            so.FindProperty("bonusYieldPerHit").intValue = bonusQty;
            so.FindProperty("preferredTool").enumValueIndex = (int)preferredTool;
            so.FindProperty("maxHealth").floatValue = maxHealth;
            so.FindProperty("respawnSeconds").floatValue = respawnSeconds;
            so.FindProperty("pickupSpriteMaterial").objectReferenceValue = matSprite;
            so.FindProperty("visualRoot").objectReferenceValue = visual.transform;
            so.FindProperty("hitFlash").objectReferenceValue = flash;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildRadiationZone(Transform parent, Vector3 position, float radius)
        {
            var root = new GameObject("RadiationZone_TerminalLeak");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;

            var disc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            disc.name = "HazardRing";
            disc.transform.SetParent(root.transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            Object.DestroyImmediate(disc.GetComponent<Collider>());

            var ringMat = LoadOrCreateMaterial($"{MaterialsRoot}/Mat_RadZone.mat", Shader.Find("Universal Render Pipeline/Unlit"));
            var ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_RadRing.png");
            if (ringTex != null) ringMat.SetTexture("_BaseMap", ringTex);
            ringMat.SetColor("_BaseColor", new Color(1f, 0.25f, 0.55f, 0.78f));
            ringMat.SetFloat("_Surface", 1f);
            ringMat.SetFloat("_Blend", 0f);
            ringMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            ringMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            ringMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            ringMat.SetInt("_ZWrite", 0);
            ringMat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(ringMat);
            var ringRenderer = disc.GetComponent<Renderer>();
            ringRenderer.sharedMaterial = ringMat;
            ringRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var lightGO = new GameObject("RadHazard_Light");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            var pointLight = lightGO.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.00f, 0.18f, 0.45f);
            pointLight.range = radius * 1.9f; pointLight.intensity = 4.2f; pointLight.shadows = LightShadows.None;

            var zone = root.AddComponent<RadiationZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("radius").floatValue = radius;
            so.FindProperty("radiationPerSecond").floatValue = 7.5f;
            so.FindProperty("hazardLight").objectReferenceValue = pointLight;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject SpawnDino(Transform parent, DinoSpeciesSO species, string nickname, int level, bool tamed, Vector3 pos, Material matSprite)
        {
            var go = new GameObject($"{(tamed ? "Tamed" : "Wild")}_{species.SpeciesId}_{(nickname ?? level.ToString())}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.tag = tamed ? "Player" : "Untagged";

            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.72f; col.height = 1.6f; col.center = new Vector3(0f, 0.8f, 0f);

            var agent = go.AddComponent<NavMeshAgent>();
            agent.speed = species.MoveSpeed;
            agent.angularSpeed = 240f;
            agent.radius = 0.55f;
            agent.stoppingDistance = 1.6f;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = Vector3.one * species.SpriteScale;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = species.Sprite; sr.sharedMaterial = matSprite;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();
            var flash = visual.AddComponent<SpriteHitFlash>();

            var seat = new GameObject("MountSeat");
            seat.transform.SetParent(go.transform, false);
            seat.transform.localPosition = new Vector3(0f, 1.05f, 0f);

            var dino = go.AddComponent<DinoController>();
            var so = new SerializedObject(dino);
            so.FindProperty("species").objectReferenceValue = species;
            so.FindProperty("nickname").stringValue = nickname ?? string.Empty;
            so.FindProperty("level").intValue = level;
            so.FindProperty("startsTamed").boolValue = tamed;
            so.FindProperty("visualRoot").objectReferenceValue = visual.transform;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("hitFlash").objectReferenceValue = flash;
            so.FindProperty("mountSeat").objectReferenceValue = seat.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            return go;
        }

        private static GameObject BuildPlayer(Vector3 position, Material matSprite, M1ContentCatalog catalog, GridManager gridManager)
        {
            var player = new GameObject("Player");
            player.transform.position = position;
            player.tag = "Player";

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.6f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.8f, 0f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = Vector3.zero;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Player/Survivor_Idle.png");
            sr.sharedMaterial = matSprite;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();
            var flash = visual.AddComponent<SpriteHitFlash>();

            var inventory = player.AddComponent<InventorySystem>();
            var invSO = new SerializedObject(inventory);
            SerializedProperty startProp = invSO.FindProperty("startingItems");
            var starters = new (ItemDataSO item, int qty)[]
            {
                (catalog.CyberSpear, 1),
                (catalog.TranqCrossbow, 1),
                (catalog.PlasmaScythe, 1),
                (catalog.OverrideCell, 4),
                (catalog.RawMeat, 3),
                (catalog.Berry, 6),
                (catalog.TranqDart, 15),
                (catalog.Wood, 12),
                (catalog.Stone, 10),
                (catalog.Scrap, 8),
                (catalog.Fiber, 8),
                (catalog.DinoSaddle, 1),
                (catalog.AugmentCoil, 1)
            };
            startProp.arraySize = starters.Length;
            for (int i = 0; i < starters.Length; i++)
            {
                SetStartingItem(startProp.GetArrayElementAtIndex(i), starters[i].item, starters[i].qty);
            }
            invSO.ApplyModifiedPropertiesWithoutUndo();

            var crafting = player.AddComponent<CraftingSystem>();
            var craftSO = new SerializedObject(crafting);
            craftSO.FindProperty("inventory").objectReferenceValue = inventory;
            SerializedProperty recipesProp = craftSO.FindProperty("recipes");
            recipesProp.arraySize = catalog.AllRecipes.Count;
            for (int i = 0; i < catalog.AllRecipes.Count; i++)
                recipesProp.GetArrayElementAtIndex(i).objectReferenceValue = catalog.AllRecipes[i];
            craftSO.ApplyModifiedPropertiesWithoutUndo();

            var movement = player.AddComponent<PlayerMovementController>();
            var vitals = player.AddComponent<PlayerVitals>();

            var vitalsSO = new SerializedObject(vitals);
            vitalsSO.FindProperty("inventory").objectReferenceValue = inventory;
            vitalsSO.FindProperty("movement").objectReferenceValue = movement;
            vitalsSO.FindProperty("hitFlash").objectReferenceValue = flash;
            vitalsSO.ApplyModifiedPropertiesWithoutUndo();

            var moveSO = new SerializedObject(movement);
            moveSO.FindProperty("hitFlash").objectReferenceValue = flash;
            moveSO.FindProperty("vitals").objectReferenceValue = vitals;
            moveSO.ApplyModifiedPropertiesWithoutUndo();

            var afterimage = player.AddComponent<DodgeAfterimage>();
            var aiSO = new SerializedObject(afterimage);
            aiSO.FindProperty("movement").objectReferenceValue = movement;
            aiSO.FindProperty("sourceSprite").objectReferenceValue = sr;
            aiSO.ApplyModifiedPropertiesWithoutUndo();

            var combat = player.AddComponent<PlayerCombatController>();
            var combatSO = new SerializedObject(combat);
            combatSO.FindProperty("inventory").objectReferenceValue = inventory;
            combatSO.FindProperty("vitals").objectReferenceValue = vitals;
            combatSO.FindProperty("movement").objectReferenceValue = movement;
            combatSO.FindProperty("playerFlash").objectReferenceValue = flash;
            SerializedProperty wProp = combatSO.FindProperty("weapons");
            wProp.arraySize = catalog.Weapons.Length;
            for (int i = 0; i < catalog.Weapons.Length; i++)
                wProp.GetArrayElementAtIndex(i).objectReferenceValue = catalog.Weapons[i];
            combatSO.ApplyModifiedPropertiesWithoutUndo();

            var squadMgr = player.AddComponent<DinoSquadManager>();
            var squadSO = new SerializedObject(squadMgr);
            SerializedProperty spProp = squadSO.FindProperty("speciesCatalog");
            spProp.arraySize = catalog.DinoSpecies.Length;
            for (int i = 0; i < catalog.DinoSpecies.Length; i++)
                spProp.GetArrayElementAtIndex(i).objectReferenceValue = catalog.DinoSpecies[i];
            squadSO.FindProperty("hd2dSpriteMaterial").objectReferenceValue = matSprite;
            squadSO.ApplyModifiedPropertiesWithoutUndo();

            var chainMgr = player.AddComponent<ChainSkillManager>();
            var chainSO = new SerializedObject(chainMgr);
            chainSO.FindProperty("squadManager").objectReferenceValue = squadMgr;
            chainSO.FindProperty("playerCombat").objectReferenceValue = combat;
            chainSO.ApplyModifiedPropertiesWithoutUndo();

            var buildPreview = player.AddComponent<BuildPreviewController>();
            var bpSO = new SerializedObject(buildPreview);
            bpSO.FindProperty("gridManager").objectReferenceValue = gridManager;
            bpSO.FindProperty("inventory").objectReferenceValue = inventory;
            bpSO.FindProperty("movement").objectReferenceValue = movement;
            bpSO.ApplyModifiedPropertiesWithoutUndo();

            var placer = player.AddComponent<StationPlacer>();
            var placerSO = new SerializedObject(placer);
            placerSO.FindProperty("hd2dSpriteMaterial").objectReferenceValue = matSprite;
            placerSO.FindProperty("campfireSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/Campfire_Idle.png");
            placerSO.FindProperty("workbenchSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}/Props/ScrapWorkbench_Idle.png");
            placerSO.ApplyModifiedPropertiesWithoutUndo();

            var interactor = player.AddComponent<PlayerInteractor>();
            var interSO = new SerializedObject(interactor);
            interSO.FindProperty("inventory").objectReferenceValue = inventory;
            interSO.FindProperty("vitals").objectReferenceValue = vitals;
            interSO.FindProperty("movement").objectReferenceValue = movement;
            interSO.FindProperty("stationPlacer").objectReferenceValue = placer;
            interSO.FindProperty("squadManager").objectReferenceValue = squadMgr;
            interSO.FindProperty("buildPreview").objectReferenceValue = buildPreview;
            interSO.FindProperty("playerFlash").objectReferenceValue = flash;
            interSO.ApplyModifiedPropertiesWithoutUndo();

            var playerAnim = player.AddComponent<PlayerSpriteAnimator>();
            var animSO = new SerializedObject(playerAnim);
            animSO.FindProperty("movement").objectReferenceValue = movement;
            animSO.FindProperty("combat").objectReferenceValue = combat;
            animSO.FindProperty("interactor").objectReferenceValue = interactor;
            animSO.FindProperty("vitals").objectReferenceValue = vitals;
            animSO.FindProperty("spriteRenderer").objectReferenceValue = sr;
            animSO.FindProperty("hitFlash").objectReferenceValue = flash;

            string playerFramesDir = $"{SpritesRoot}/Player/Frames";
            AssignSpriteArray(animSO, "idleFrames", M1ContentAssetBuilder.LoadFrameSequence(playerFramesDir, "Survivor_Idle", 4));
            AssignSpriteArray(animSO, "moveFrames", M1ContentAssetBuilder.LoadFrameSequence(playerFramesDir, "Survivor_Move", 6));
            AssignSpriteArray(animSO, "attackFrames", M1ContentAssetBuilder.LoadFrameSequence(playerFramesDir, "Survivor_Attack", 4));
            AssignSpriteArray(animSO, "eatFrames", M1ContentAssetBuilder.LoadFrameSequence(playerFramesDir, "Survivor_Eat", 4));
            AssignSpriteArray(animSO, "dodgeFrames", M1ContentAssetBuilder.LoadFrameSequence(playerFramesDir, "Survivor_Dodge", 3));
            AssignSpriteArray(animSO, "hurtFrames", M1ContentAssetBuilder.LoadFrameSequence(playerFramesDir, "Survivor_Hurt", 2));
            AssignSpriteArray(animSO, "faintFrames", M1ContentAssetBuilder.LoadFrameSequence(playerFramesDir, "Survivor_Faint", 3));
            animSO.ApplyModifiedPropertiesWithoutUndo();

            return player;
        }

        private static void AssignSpriteArray(SerializedObject so, string propName, Sprite[] frames)
        {
            SerializedProperty prop = so.FindProperty(propName);
            prop.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            }
        }

        private static void SetStartingItem(SerializedProperty element, ItemDataSO item, int amount)
        {
            element.FindPropertyRelative("item").objectReferenceValue = item;
            element.FindPropertyRelative("amount").intValue = amount;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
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
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = LoadOrCreateMaterial(path, shader);
            mat.SetColor(GameConstants.ColorId, Color.white);
            if (mat.HasProperty(GameConstants.EmissionColorId)) mat.SetColor(GameConstants.EmissionColorId, Color.white);
            if (mat.HasProperty(GameConstants.EmissionIntensityId)) mat.SetFloat(GameConstants.EmissionIntensityId, 2.8f);
            if (mat.HasProperty(GameConstants.AlphaCutoffId)) mat.SetFloat(GameConstants.AlphaCutoffId, 0.5f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateGroundMaterial()
        {
            var mat = LoadOrCreateMaterial($"{MaterialsRoot}/Mat_ScrapGround.mat", Shader.Find("Universal Render Pipeline/Lit"));
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_ScrapGround_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_ScrapGround_Normal.png");
            if (albedo != null) { mat.SetTexture("_BaseMap", albedo); mat.SetTextureScale("_BaseMap", new Vector2(32f, 32f)); }
            if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.SetTextureScale("_BumpMap", new Vector2(32f, 32f)); mat.EnableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateRuinMetalMaterial()
        {
            var mat = LoadOrCreateMaterial($"{MaterialsRoot}/Mat_RuinMetal.mat", Shader.Find("Universal Render Pipeline/Lit"));
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_RuinMetal_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_RuinMetal_Normal.png");
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Metallic", 0.35f); mat.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateScrapWoodMaterial()
        {
            var mat = LoadOrCreateMaterial($"{MaterialsRoot}/Mat_ScrapWood.mat", Shader.Find("Universal Render Pipeline/Lit"));
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_ScrapWood_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures3DRoot}/Tex_ScrapWood_Normal.png");
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Metallic", 0.18f); mat.SetFloat("_Smoothness", 0.18f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateObeliskMaterial()
        {
            var mat = LoadOrCreateMaterial($"{MaterialsRoot}/Mat_Obelisk.mat", Shader.Find("Universal Render Pipeline/Lit"));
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
            mat.SetFloat("_Metallic", 0.55f); mat.SetFloat("_Smoothness", 0.45f);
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
            if (!profile.TryGet<Tonemapping>(out var tonemapping)) tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f); bloom.intensity.Override(0.55f); bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(0.92f, 0.98f, 1.00f));

            if (!profile.TryGet<DepthOfField>(out var dof)) dof = profile.Add<DepthOfField>(true);
            if (mobileFriendlyPostProcess)
            {
                dof.mode.Override(DepthOfFieldMode.Gaussian);
                dof.gaussianStart.Override(24f); dof.gaussianEnd.Override(42f); dof.gaussianMaxRadius.Override(0.8f);
            }
            else
            {
                dof.mode.Override(DepthOfFieldMode.Bokeh);
                dof.focusDistance.Override(18.5f); dof.focalLength.Override(42f); dof.aperture.Override(8f);
            }

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj)) colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.1f); colorAdj.contrast.Override(12f); colorAdj.saturation.Override(8f);

            if (!profile.TryGet<Vignette>(out var vignette)) vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f); vignette.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Material LoadOrCreateMaterial(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else if (mat.shader != shader) mat.shader = shader;
            return mat;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string name = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
