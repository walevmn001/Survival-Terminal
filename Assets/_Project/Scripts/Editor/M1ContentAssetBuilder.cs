using System.Collections.Generic;
using System.IO;
using SurvivalTerminal.Building;
using SurvivalTerminal.Combat;
using SurvivalTerminal.Core;
using SurvivalTerminal.Dinos;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.World;
using UnityEditor;
using UnityEngine;

namespace SurvivalTerminal.Editor
{
    public struct M1ContentCatalog
    {
        // M1 Items
        public ItemDataSO Wood;
        public ItemDataSO Stone;
        public ItemDataSO Scrap;
        public ItemDataSO Berry;
        public ItemDataSO Fiber;
        public ItemDataSO RawMeat;
        public ItemDataSO CookedMeat;
        public ItemDataSO Water;
        public ItemDataSO RadGel;
        public ItemDataSO Hatchet;
        public ItemDataSO Pickaxe;
        public ItemDataSO Spear;
        public ItemDataSO CampfireKit;
        public ItemDataSO WorkbenchKit;

        // M2/M3 Items
        public ItemDataSO CyberSpear;
        public ItemDataSO TranqCrossbow;
        public ItemDataSO PlasmaScythe;
        public ItemDataSO TranqDart;
        public ItemDataSO OverrideCell;
        public ItemDataSO DinoSaddle;
        public ItemDataSO AugmentCoil;

        // Data Lists
        public List<RecipeSO> AllRecipes;
        public WeaponDataSO[] Weapons;
        public BuildableSO[] Buildables;
        public DinoSpeciesSO[] DinoSpecies;
    }

    /// <summary>
    /// Idempotently creates/updates all Milestone M1, M2, and M3 ScriptableObject assets:
    /// 21 ItemDataSOs, 15 RecipeSOs, 3 WeaponDataSOs, 7 BuildableSOs, and 3 DinoSpeciesSOs.
    /// </summary>
    public static class M1ContentAssetBuilder
    {
        private const string IconsRoot = "Assets/_Project/Art/Sprites/Icons";
        private const string DinosRoot = "Assets/_Project/Art/Sprites/Dinos";
        private const string ItemsRoot = "Assets/_Project/Data/ScriptableObjects/Items";
        private const string RecipesRoot = "Assets/_Project/Data/ScriptableObjects/Recipes";
        private const string WeaponsRoot = "Assets/_Project/Data/ScriptableObjects/Weapons";
        private const string BuildablesRoot = "Assets/_Project/Data/ScriptableObjects/Buildables";
        private const string DinoSOsRoot = "Assets/_Project/Data/ScriptableObjects/Dinos";

        [MenuItem("Survival Terminal/M1-M3: Rebuild All Content Assets", priority = 25)]
        public static M1ContentCatalog BuildOrUpdateAllContentAssets()
        {
            EnsureFolder(ItemsRoot);
            EnsureFolder(RecipesRoot);
            EnsureFolder(WeaponsRoot);
            EnsureFolder(BuildablesRoot);
            EnsureFolder(DinoSOsRoot);

            var c = new M1ContentCatalog
            {
                Wood = CreateOrUpdateItem("wood", "Gỗ Mục", "Gỗ",
                    "Vật liệu cơ bản chặt từ cây mục, dùng nhóm lửa và xây căn cứ.",
                    "Icon_Wood", new Color(0.68f, 0.48f, 0.30f), ItemCategory.Resource, 80, 0.6f),

                Stone = CreateOrUpdateItem("stone", "Đá Thô", "Đá",
                    "Mảnh đá bê tông nặng, dùng chế công cụ và móng nhà.",
                    "Icon_Stone", new Color(0.64f, 0.69f, 0.74f), ItemCategory.Resource, 80, 0.9f),

                Scrap = CreateOrUpdateItem("scrap", "Phế Liệu", "Scrap",
                    "Kim loại và mạch điện từ xác cơ giới, dùng chế vũ khí & máy móc.",
                    "Icon_Scrap", new Color(0.84f, 0.46f, 0.24f), ItemCategory.Resource, 80, 0.8f),

                Berry = CreateOrUpdateItem("berry", "Dâu Rừng", "Dâu",
                    "Trái mọng sinh học ăn liền, hồi nhẹ đói/khát và dùng thuần hóa thú ăn cỏ.",
                    "Icon_Berry", new Color(0.96f, 0.28f, 0.44f), ItemCategory.Food, 40, 0.2f,
                    hpRestore: 4f, hungerRestore: 12f, hydrationRestore: 8f),

                Fiber = CreateOrUpdateItem("fiber", "Sợi Thực Vật", "Sợi",
                    "Sợi dai thu từ bụi cây, dùng buộc công cụ và yên cưỡi.",
                    "Icon_Fiber", new Color(0.42f, 0.72f, 0.36f), ItemCategory.Resource, 60, 0.2f),

                RawMeat = CreateOrUpdateItem("raw_meat", "Thịt Sống", "Thịt",
                    "Nướng chín trên Lửa Trại! Dùng thuần hóa thú ăn thịt (Volt-Raptor).",
                    "Icon_RawMeat", new Color(0.86f, 0.32f, 0.36f), ItemCategory.Food, 30, 0.4f,
                    hpRestore: -8f, hungerRestore: 14f, radReduction: -6f),

                CookedMeat = CreateOrUpdateItem("cooked_meat", "Thịt Nướng", "T.Nướng",
                    "Thơm nóng từ lửa trại, hồi nhiều đói và máu an toàn.",
                    "Icon_CookedMeat", new Color(0.92f, 0.52f, 0.22f), ItemCategory.Food, 20, 0.4f,
                    hpRestore: 22f, staminaRestore: 12f, hungerRestore: 38f),

                Water = CreateOrUpdateItem("water", "Nước Lọc", "Nước",
                    "Bình nước sạch hồi nhanh độ khát và thể lực.",
                    "Icon_Water", new Color(0.20f, 0.84f, 1.00f), ItemCategory.Consumable, 20, 0.4f,
                    staminaRestore: 15f, hydrationRestore: 45f),

                RadGel = CreateOrUpdateItem("rad_gel", "Rad-Gel", "RadGel",
                    "Gel khử bức xạ khẩn cấp, xóa nhanh độc tính vùng đỏ Terminal.",
                    "Icon_RadGel", new Color(0.24f, 0.96f, 0.64f), ItemCategory.Consumable, 15, 0.3f,
                    hpRestore: 10f, radReduction: 45f),

                Hatchet = CreateOrUpdateItem("scrap_hatchet", "Rìu Phế Liệu", "Rìu",
                    "Chặt cây lấy Gỗ nhanh hơn (×1.8 sản lượng).",
                    "Icon_Hatchet", new Color(0.96f, 0.62f, 0.24f), ItemCategory.Tool, 1, 2.0f,
                    toolType: ToolType.Hatchet, harvestPower: 1.5f, weaponDamage: 14f),

                Pickaxe = CreateOrUpdateItem("scrap_pickaxe", "Cuốc Phế Liệu", "Cuốc",
                    "Đập Đá và Phế Liệu nhanh hơn (×1.8 sản lượng).",
                    "Icon_Pickaxe", new Color(0.18f, 0.88f, 1.00f), ItemCategory.Tool, 1, 2.2f,
                    toolType: ToolType.Pickaxe, harvestPower: 1.5f, weaponDamage: 12f),

                Spear = CreateOrUpdateItem("scrap_spear", "Giáo Phế Liệu", "Giáo",
                    "Giáo sơ cấp tăng tầm đánh.",
                    "Icon_Spear", new Color(0.24f, 0.94f, 1.00f), ItemCategory.Weapon, 1, 2.0f,
                    toolType: ToolType.Hand, harvestPower: 1.25f, weaponDamage: 20f),

                CampfireKit = CreateOrUpdateItem("campfire_kit", "Bộ Lửa Trại", "Lửa",
                    "Bấm ĐẶT TRẠM để dựng lửa trại nướng thịt & giảm bức xạ.",
                    "Icon_CampfireKit", new Color(1.00f, 0.48f, 0.18f), ItemCategory.Station, 5, 3.5f,
                    stationToPlace: CraftingStationType.Campfire),

                WorkbenchKit = CreateOrUpdateItem("workbench_kit", "Bàn Chế Tạo", "Bàn",
                    "Bấm ĐẶT TRẠM để dựng Bàn Chế Tạo Phế Liệu.",
                    "Icon_WorkbenchKit", new Color(0.18f, 0.90f, 1.00f), ItemCategory.Station, 3, 5.0f,
                    stationToPlace: CraftingStationType.Workbench),

                // M2/M3 Items
                CyberSpear = CreateOrUpdateItem("cyber_spear", "Cyber-Spear", "C.Spear",
                    "Giáo năng lượng combo 3 đòn tầm trung, sạc nhanh Chain Gauge.",
                    "Icon_CyberSpear", new Color(0.18f, 0.94f, 1.00f), ItemCategory.Weapon, 1, 2.2f,
                    toolType: ToolType.Hand, harvestPower: 1.25f, weaponDamage: 28f),

                TranqCrossbow = CreateOrUpdateItem("tranq_crossbow", "Tranq Crossbow", "Nỏ Mê",
                    "Bắn phi tiêu gây mê tích Torpor cực nhanh để hạ & thuần hóa khủng long!",
                    "Icon_TranqCrossbow", new Color(0.80f, 0.42f, 1.00f), ItemCategory.Weapon, 1, 2.5f,
                    toolType: ToolType.Hand, harvestPower: 1.0f, weaponDamage: 12f),

                PlasmaScythe = CreateOrUpdateItem("plasma_scythe", "Plasma Scythe", "L.Hái",
                    "Chém vòng cung AoE rộng sát thương nhiệt mạnh, dọn bầy quái nhanh.",
                    "Icon_PlasmaScythe", new Color(1.00f, 0.50f, 0.18f), ItemCategory.Weapon, 1, 2.6f,
                    toolType: ToolType.Hatchet, harvestPower: 1.4f, weaponDamage: 34f),

                TranqDart = CreateOrUpdateItem("tranq_dart", "Phi Tiêu Mê", "Dart",
                    "Đạn dùng cho Tranq Crossbow (+50% hiệu quả gây mê Torpor).",
                    "Icon_TranqDart", new Color(0.86f, 0.44f, 1.00f), ItemCategory.Resource, 99, 0.1f),

                OverrideCell = CreateOrUpdateItem("override_cell", "Override Cell", "Cell",
                    "Pin ghi đè lõi dùng lên thú bất tỉnh (+48% tiến độ thuần hóa ngay lập tức!).",
                    "Icon_OverrideCell", new Color(0.18f, 0.96f, 1.00f), ItemCategory.Consumable, 20, 0.3f),

                DinoSaddle = CreateOrUpdateItem("dino_saddle", "Yên Bọc Thép", "Yên",
                    "Bấm LẮP để gắn cho thú đồng hành (+25% giáp & +18% tốc độ chạy).",
                    "Icon_DinoSaddle", new Color(0.76f, 0.50f, 0.28f), ItemCategory.Augment, 5, 2.5f),

                AugmentCoil = CreateOrUpdateItem("augment_coil", "Arc Coil Module", "Coil",
                    "Module Cyber-Augment lắp cho thú (+45% sát thương Chain Skill).",
                    "Icon_AugmentCoil", new Color(0.18f, 0.94f, 1.00f), ItemCategory.Augment, 5, 1.0f),

                AllRecipes = new List<RecipeSO>()
            };

            // Recipes (Hand 3 + Campfire 2 + Workbench 10 = 15)
            c.AllRecipes.Add(CreateOrUpdateRecipe("campfire_kit", "Bộ Lửa Trại", c.CampfireKit, 1,
                new[] { new RecipeIngredient(c.Wood, 4), new RecipeIngredient(c.Stone, 3) }, CraftingStationType.Hand));
            c.AllRecipes.Add(CreateOrUpdateRecipe("workbench_kit", "Bàn Chế Tạo", c.WorkbenchKit, 1,
                new[] { new RecipeIngredient(c.Wood, 6), new RecipeIngredient(c.Stone, 4), new RecipeIngredient(c.Scrap, 2) }, CraftingStationType.Hand));
            c.AllRecipes.Add(CreateOrUpdateRecipe("berry_ration", "Dâu Ép", c.Berry, 2,
                new[] { new RecipeIngredient(c.Fiber, 2) }, CraftingStationType.Hand));

            c.AllRecipes.Add(CreateOrUpdateRecipe("cooked_meat", "Nướng Thịt", c.CookedMeat, 1,
                new[] { new RecipeIngredient(c.RawMeat, 1), new RecipeIngredient(c.Wood, 1) }, CraftingStationType.Campfire));
            c.AllRecipes.Add(CreateOrUpdateRecipe("clean_water", "Lọc Nước", c.Water, 1,
                new[] { new RecipeIngredient(c.Berry, 2), new RecipeIngredient(c.Wood, 1) }, CraftingStationType.Campfire));

            c.AllRecipes.Add(CreateOrUpdateRecipe("scrap_hatchet", "Rìu Phế Liệu", c.Hatchet, 1,
                new[] { new RecipeIngredient(c.Wood, 3), new RecipeIngredient(c.Stone, 2), new RecipeIngredient(c.Scrap, 2), new RecipeIngredient(c.Fiber, 2) }, CraftingStationType.Workbench));
            c.AllRecipes.Add(CreateOrUpdateRecipe("scrap_pickaxe", "Cuốc Phế Liệu", c.Pickaxe, 1,
                new[] { new RecipeIngredient(c.Wood, 3), new RecipeIngredient(c.Stone, 3), new RecipeIngredient(c.Scrap, 2), new RecipeIngredient(c.Fiber, 2) }, CraftingStationType.Workbench));
            c.AllRecipes.Add(CreateOrUpdateRecipe("scrap_spear", "Giáo Phế Liệu", c.Spear, 1,
                new[] { new RecipeIngredient(c.Wood, 4), new RecipeIngredient(c.Scrap, 4), new RecipeIngredient(c.Fiber, 3) }, CraftingStationType.Workbench));
            c.AllRecipes.Add(CreateOrUpdateRecipe("cyber_spear", "Cyber-Spear", c.CyberSpear, 1,
                new[] { new RecipeIngredient(c.Wood, 4), new RecipeIngredient(c.Scrap, 6), new RecipeIngredient(c.Fiber, 3) }, CraftingStationType.Workbench));
            c.AllRecipes.Add(CreateOrUpdateRecipe("tranq_crossbow", "Tranq Crossbow", c.TranqCrossbow, 1,
                new[] { new RecipeIngredient(c.Wood, 5), new RecipeIngredient(c.Scrap, 5), new RecipeIngredient(c.Fiber, 4) }, CraftingStationType.Workbench));
            c.AllRecipes.Add(CreateOrUpdateRecipe("plasma_scythe", "Plasma Scythe", c.PlasmaScythe, 1,
                new[] { new RecipeIngredient(c.Scrap, 8), new RecipeIngredient(c.Stone, 4), new RecipeIngredient(c.Fiber, 3) }, CraftingStationType.Workbench));
            c.AllRecipes.Add(CreateOrUpdateRecipe("tranq_dart", "Phi Tiêu Mê ×5", c.TranqDart, 5,
                new[] { new RecipeIngredient(c.Berry, 2), new RecipeIngredient(c.Scrap, 1) }, CraftingStationType.Workbench));
            c.AllRecipes.Add(CreateOrUpdateRecipe("override_cell", "Override Cell", c.OverrideCell, 1,
                new[] { new RecipeIngredient(c.Scrap, 4), new RecipeIngredient(c.Fiber, 2) }, CraftingStationType.Workbench));
            c.AllRecipes.Add(CreateOrUpdateRecipe("dino_saddle", "Yên Bọc Thép", c.DinoSaddle, 1,
                new[] { new RecipeIngredient(c.Fiber, 6), new RecipeIngredient(c.Scrap, 4) }, CraftingStationType.Workbench));
            c.AllRecipes.Add(CreateOrUpdateRecipe("augment_coil", "Arc Coil Module", c.AugmentCoil, 1,
                new[] { new RecipeIngredient(c.Scrap, 6), new RecipeIngredient(c.Stone, 2) }, CraftingStationType.Workbench));

            // 3 WeaponDataSOs
            c.Weapons = new[]
            {
                CreateOrUpdateWeapon("cyber_spear", "Cyber-Spear", WeaponKind.CyberSpear, "cyber_spear",
                    new Color(0.18f, 0.94f, 1.00f), 28f, 0f, 8f, 0.36f, 3.6f, 115f, 8f, new[] { 1.0f, 1.18f, 1.50f }, 0.045f),
                CreateOrUpdateWeapon("tranq_crossbow", "Tranq Crossbow", WeaponKind.TranqCrossbow, "tranq_crossbow",
                    new Color(0.84f, 0.42f, 1.00f), 10f, 36f, 18f, 0.48f, 12f, 360f, 5f, new[] { 1.0f }, 0.02f, 24f, c.TranqDart),
                CreateOrUpdateWeapon("plasma_scythe", "Plasma Scythe", WeaponKind.PlasmaScythe, "plasma_scythe",
                    new Color(1.00f, 0.48f, 0.18f), 34f, 0f, 0f, 0.56f, 4.3f, 190f, 11f, new[] { 1.0f, 1.32f }, 0.055f)
            };

            // 7 BuildableSOs (Scrap Wood Tier 1)
            c.Buildables = new[]
            {
                CreateOrUpdateBuildable("foundation_scrap", "Móng Gỗ", "MÓNG", BuildPieceType.Foundation, GridSlotType.Foundation, 320f,
                    new[] { new RecipeIngredient(c.Wood, 2), new RecipeIngredient(c.Stone, 1) }, new Color(0.68f, 0.48f, 0.30f), "Sàn móng căn cứ 2×2m."),
                CreateOrUpdateBuildable("wall_scrap", "Tường Gỗ", "TƯỜNG", BuildPieceType.Wall, GridSlotType.WallNorth, 240f,
                    new[] { new RecipeIngredient(c.Wood, 2) }, new Color(0.68f, 0.48f, 0.30f), "Tường bảo vệ gắn cạnh móng."),
                CreateOrUpdateBuildable("doorway_scrap", "Cửa Ra Vào", "CỬA", BuildPieceType.Doorway, GridSlotType.WallNorth, 220f,
                    new[] { new RecipeIngredient(c.Wood, 2), new RecipeIngredient(c.Fiber, 1) }, new Color(0.18f, 0.90f, 1.00f), "Cửa xoay mở/đóng được."),
                CreateOrUpdateBuildable("roof_scrap", "Mái Nhà", "MÁI", BuildPieceType.Roof, GridSlotType.Roof, 200f,
                    new[] { new RecipeIngredient(c.Wood, 2) }, new Color(0.58f, 0.42f, 0.28f), "Mái che/sàn tầng 2."),
                CreateOrUpdateBuildable("ramp_scrap", "Cầu Dốc", "DỐC", BuildPieceType.Ramp, GridSlotType.Prop, 220f,
                    new[] { new RecipeIngredient(c.Wood, 2), new RecipeIngredient(c.Stone, 1) }, new Color(0.68f, 0.48f, 0.30f), "Dốc lên móng & tầng trên."),
                CreateOrUpdateBuildable("storage_box", "Rương Đồ", "RƯƠNG", BuildPieceType.StorageBox, GridSlotType.Prop, 180f,
                    new[] { new RecipeIngredient(c.Wood, 3), new RecipeIngredient(c.Scrap, 1) }, new Color(1.00f, 0.72f, 0.24f), "Cất/lấy nhanh Gỗ, Đá, Scrap."),
                CreateOrUpdateBuildable("respawn_pod", "Respawn Pod", "POD", BuildPieceType.RespawnPod, GridSlotType.Prop, 260f,
                    new[] { new RecipeIngredient(c.Scrap, 3), new RecipeIngredient(c.Wood, 2) }, new Color(0.18f, 0.96f, 1.00f), "Đặt điểm hồi sinh & hồi 30 HP.")
            };

            // 3 DinoSpeciesSOs with full multi-frame animation clips
            c.DinoSpecies = new[]
            {
                CreateOrUpdateDino("volt_raptor", "Volt-Raptor", DinoSpeciesKind.VoltRaptor, DinoTemperament.Aggressive,
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{DinosRoot}/VoltRaptor_Idle.png"), 1.15f,
                    new Color(0.18f, 0.94f, 1.00f), 150f, 90f, 22f, 5.4f, 8.6f, 120f,
                    c.RawMeat, 12f, true, ResourceNodeKind.BerryBush, 2.2f,
                    DinoChainSkillKind.ChainDash, "Chain Dash", 6f, 54f,
                    $"{DinosRoot}/VoltRaptor", "VoltRaptor"),

                CreateOrUpdateDino("iron_trike", "Iron-Trike", DinoSpeciesKind.IronTrike, DinoTemperament.Defensive,
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{DinosRoot}/IronTrike_Idle.png"), 1.48f,
                    new Color(0.24f, 0.92f, 0.68f), 260f, 120f, 26f, 4.2f, 6.8f, 260f,
                    c.Berry, 14f, true, ResourceNodeKind.Timber, 3.0f,
                    DinoChainSkillKind.BastionRam, "Bastion Ram", 7f, 60f,
                    $"{DinosRoot}/IronTrike", "IronTrike"),

                CreateOrUpdateDino("forge_ankylo", "Forge-Ankylo", DinoSpeciesKind.ForgeAnkylo, DinoTemperament.Defensive,
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{DinosRoot}/ForgeAnkylo_Idle.png"), 1.42f,
                    new Color(1.00f, 0.50f, 0.18f), 290f, 130f, 30f, 3.8f, 6.0f, 320f,
                    c.Berry, 16f, true, ResourceNodeKind.Scrap, 3.5f,
                    DinoChainSkillKind.QuakeSlam, "Quake Slam", 8f, 68f,
                    $"{DinosRoot}/ForgeAnkylo", "ForgeAnkylo")
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Content] Built 21 items, {c.AllRecipes.Count} recipes, {c.Weapons.Length} weapons, {c.Buildables.Length} buildables, {c.DinoSpecies.Length} dino species (with full animation frames).");
            return c;
        }

        private static ItemDataSO CreateOrUpdateItem(
            string id, string displayName, string shortCode, string description, string iconName,
            Color accentColor, ItemCategory category, int maxStack, float weight,
            float hpRestore = 0f, float staminaRestore = 0f, float hungerRestore = 0f,
            float hydrationRestore = 0f, float radReduction = 0f,
            ToolType toolType = ToolType.Hand, float harvestPower = 1f, float weaponDamage = 0f,
            CraftingStationType stationToPlace = CraftingStationType.Hand)
        {
            string path = $"{ItemsRoot}/Item_{id}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ItemDataSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsRoot}/{iconName}.png");
            if (icon == null)
            {
                string msg = $"[Content] Missing icon Sprite at {IconsRoot}/{iconName}.png";
                Debug.LogError(msg);
                throw new System.InvalidOperationException(msg);
            }
            asset.Initialize(id, displayName, shortCode, description, icon, accentColor, category, maxStack, weight,
                hpRestore, staminaRestore, hungerRestore, hydrationRestore, radReduction,
                toolType, harvestPower, weaponDamage, stationToPlace);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static RecipeSO CreateOrUpdateRecipe(
            string id, string label, ItemDataSO resultItem, int resultCount,
            RecipeIngredient[] ingredients, CraftingStationType stationType)
        {
            string path = $"{RecipesRoot}/Recipe_{id}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<RecipeSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<RecipeSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.Initialize(id, label, resultItem, resultCount, ingredients, stationType);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static WeaponDataSO CreateOrUpdateWeapon(
            string id, string label, WeaponKind kind, string linkId, Color color,
            float dmg, float torpor, float emp, float cd, float range, float arc, float stamina,
            float[] combos, float hitStop, float projSpeed = 20f, ItemDataSO ammo = null)
        {
            string path = $"{WeaponsRoot}/Weapon_{id}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponDataSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.Initialize(id, label, kind, linkId, color, dmg, torpor, emp, cd, range, arc, stamina, combos, hitStop, projSpeed, ammo);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static BuildableSO CreateOrUpdateBuildable(
            string id, string label, string shortLbl, BuildPieceType type, GridSlotType slot,
            float hp, RecipeIngredient[] cost, Color color, string desc)
        {
            string path = $"{BuildablesRoot}/Build_{id}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<BuildableSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<BuildableSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.Initialize(id, label, shortLbl, type, slot, hp, cost, color, desc);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static DinoSpeciesSO CreateOrUpdateDino(
            string id, string label, DinoSpeciesKind kind, DinoTemperament temp,
            Sprite spr, float scale, Color color, float hp, float torpor, float dmg,
            float speed, float sprint, float weight, ItemDataSO favFood, float tameDuration,
            bool mountable, ResourceNodeKind harvestKind, float harvestMult,
            DinoChainSkillKind skillKind, string skillName, float skillCd, float skillDmg,
            string animFolder, string animPrefix)
        {
            string path = $"{DinoSOsRoot}/Dino_{id}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<DinoSpeciesSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DinoSpeciesSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            if (spr == null)
            {
                string msg = $"[Content] Missing dino Sprite for {id}";
                Debug.LogError(msg);
                throw new System.InvalidOperationException(msg);
            }
            asset.Initialize(id, label, kind, temp, spr, scale, color, hp, torpor, dmg, speed, sprint, weight,
                favFood, tameDuration, mountable, harvestKind, harvestMult, skillKind, skillName, skillCd, skillDmg);

            Sprite[] idle = LoadFrameSequence(animFolder, $"{animPrefix}_Idle", 4);
            Sprite[] move = LoadFrameSequence(animFolder, $"{animPrefix}_Move", 6);
            Sprite[] attack = LoadFrameSequence(animFolder, $"{animPrefix}_Attack", 4);
            Sprite[] eat = LoadFrameSequence(animFolder, $"{animPrefix}_Eat", 4);
            Sprite[] unconscious = LoadFrameSequence(animFolder, $"{animPrefix}_Unconscious", 3);
            Sprite[] dead = LoadFrameSequence(animFolder, $"{animPrefix}_Dead", 2);
            asset.SetAnimationFrames(idle, move, attack, eat, unconscious, dead);

            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static Sprite[] LoadFrameSequence(string folder, string prefix, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                string p = $"{folder}/{prefix}_{i}.png";
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (s == null)
                {
                    string msg = $"[Content] Missing animation frame Sprite at {p}";
                    Debug.LogError(msg);
                    throw new System.InvalidOperationException(msg);
                }
                frames[i] = s;
            }
            return frames;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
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
