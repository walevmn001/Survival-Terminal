using System.Collections.Generic;
using System.IO;
using SurvivalTerminal.Core;
using SurvivalTerminal.Inventory;
using UnityEditor;
using UnityEngine;

namespace SurvivalTerminal.Editor
{
    public struct M1ContentCatalog
    {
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
        public List<RecipeSO> AllRecipes;
    }

    /// <summary>
    /// Idempotently creates/updates all 14 Milestone M1 ItemDataSO assets and 8 RecipeSO assets.
    /// </summary>
    public static class M1ContentAssetBuilder
    {
        private const string IconsRoot = "Assets/_Project/Art/Sprites/Icons";
        private const string ItemsRoot = "Assets/_Project/Data/ScriptableObjects/Items";
        private const string RecipesRoot = "Assets/_Project/Data/ScriptableObjects/Recipes";

        [MenuItem("Survival Terminal/M1: Rebuild Items & Recipes", priority = 25)]
        public static M1ContentCatalog BuildOrUpdateAllContentAssets()
        {
            EnsureFolder(ItemsRoot);
            EnsureFolder(RecipesRoot);

            var catalog = new M1ContentCatalog
            {
                Wood = CreateOrUpdateItem(
                    "wood", "Gỗ Mục", "Gỗ",
                    "Vật liệu cơ bản chặt từ cây mục, dùng nhóm lửa và chế công cụ.",
                    "Icon_Wood", new Color(0.68f, 0.48f, 0.30f), ItemCategory.Resource, 50, 0.8f),

                Stone = CreateOrUpdateItem(
                    "stone", "Đá Thô", "Đá",
                    "Mảnh đá bê tông nặng, dùng chế rìu, cuốc và bếp lửa trại.",
                    "Icon_Stone", new Color(0.64f, 0.69f, 0.74f), ItemCategory.Resource, 50, 1.2f),

                Scrap = CreateOrUpdateItem(
                    "scrap", "Phế Liệu", "Scrap",
                    "Kim loại và mạch điện còn sót lại từ xác cơ giới, rất giá trị.",
                    "Icon_Scrap", new Color(0.84f, 0.46f, 0.24f), ItemCategory.Resource, 50, 1.0f),

                Berry = CreateOrUpdateItem(
                    "berry", "Dâu Rừng", "Dâu",
                    "Trái mọng sinh học ăn liền, hồi nhẹ độ đói và cơn khát.",
                    "Icon_Berry", new Color(0.96f, 0.28f, 0.44f), ItemCategory.Food, 40, 0.2f,
                    hpRestore: 4f, hungerRestore: 12f, hydrationRestore: 8f),

                Fiber = CreateOrUpdateItem(
                    "fiber", "Sợi Thực Vật", "Sợi",
                    "Sợi dai thu được từ bụi cây, dùng buộc công cụ và chế tạo.",
                    "Icon_Fiber", new Color(0.42f, 0.72f, 0.36f), ItemCategory.Resource, 50, 0.2f),

                RawMeat = CreateOrUpdateItem(
                    "raw_meat", "Thịt Sống", "Thịt",
                    "Nên nướng chín trên Lửa Trại! Ăn sống dễ ngộ độc và nhiễm bức xạ nhẹ.",
                    "Icon_RawMeat", new Color(0.86f, 0.32f, 0.36f), ItemCategory.Food, 20, 0.5f,
                    hpRestore: -8f, hungerRestore: 14f, radReduction: -6f),

                CookedMeat = CreateOrUpdateItem(
                    "cooked_meat", "Thịt Nướng", "T.Nướng",
                    "Thơm nóng từ lửa trại, hồi nhiều đói và máu an toàn.",
                    "Icon_CookedMeat", new Color(0.92f, 0.52f, 0.22f), ItemCategory.Food, 20, 0.4f,
                    hpRestore: 22f, staminaRestore: 12f, hungerRestore: 38f),

                Water = CreateOrUpdateItem(
                    "water", "Nước Lọc", "Nước",
                    "Bình nước sạch lấy từ kho tiếp tế hoặc đun sôi.",
                    "Icon_Water", new Color(0.20f, 0.84f, 1.00f), ItemCategory.Consumable, 20, 0.5f,
                    staminaRestore: 15f, hydrationRestore: 45f),

                RadGel = CreateOrUpdateItem(
                    "rad_gel", "Rad-Gel", "RadGel",
                    "Gel khử bức xạ khẩn cấp, xóa nhanh độc tính vùng đỏ Terminal.",
                    "Icon_RadGel", new Color(0.24f, 0.96f, 0.64f), ItemCategory.Consumable, 15, 0.3f,
                    hpRestore: 10f, radReduction: 45f),

                Hatchet = CreateOrUpdateItem(
                    "scrap_hatchet", "Rìu Phế Liệu", "Rìu",
                    "Chặt cây lấy Gỗ nhanh hơn (×1.8 sản lượng).",
                    "Icon_Hatchet", new Color(0.96f, 0.62f, 0.24f), ItemCategory.Tool, 1, 2.5f,
                    toolType: ToolType.Hatchet, harvestPower: 1.5f, weaponDamage: 14f),

                Pickaxe = CreateOrUpdateItem(
                    "scrap_pickaxe", "Cuốc Phế Liệu", "Cuốc",
                    "Đập Đá và Phế Liệu nhanh hơn (×1.8 sản lượng).",
                    "Icon_Pickaxe", new Color(0.18f, 0.88f, 1.00f), ItemCategory.Tool, 1, 2.8f,
                    toolType: ToolType.Pickaxe, harvestPower: 1.5f, weaponDamage: 12f),

                Spear = CreateOrUpdateItem(
                    "scrap_spear", "Giáo Phế Liệu", "Giáo",
                    "Vũ khí cận chiến sơ cấp gắn mũi plasma tái chế (sẵn sàng cho M2).",
                    "Icon_Spear", new Color(0.24f, 0.94f, 1.00f), ItemCategory.Weapon, 1, 2.2f,
                    toolType: ToolType.Hand, harvestPower: 1.25f, weaponDamage: 24f),

                CampfireKit = CreateOrUpdateItem(
                    "campfire_kit", "Bộ Lửa Trại", "Lửa",
                    "Bấm ĐẶT TRẠM để dựng lửa trại nướng thịt, sưởi sáng và giảm bức xạ.",
                    "Icon_CampfireKit", new Color(1.00f, 0.48f, 0.18f), ItemCategory.Station, 5, 4.0f,
                    stationToPlace: CraftingStationType.Campfire),

                WorkbenchKit = CreateOrUpdateItem(
                    "workbench_kit", "Bàn Chế Tạo", "Bàn",
                    "Bấm ĐẶT TRẠM để dựng Bàn Chế Tạo Phế Liệu mở khóa công cụ Scrap.",
                    "Icon_WorkbenchKit", new Color(0.18f, 0.90f, 1.00f), ItemCategory.Station, 3, 6.0f,
                    stationToPlace: CraftingStationType.Workbench),

                AllRecipes = new List<RecipeSO>()
            };

            // Hand-crafting recipes (3)
            catalog.AllRecipes.Add(CreateOrUpdateRecipe(
                "campfire_kit", "Bộ Lửa Trại", catalog.CampfireKit, 1,
                new[] { new RecipeIngredient(catalog.Wood, 4), new RecipeIngredient(catalog.Stone, 3) },
                CraftingStationType.Hand));

            catalog.AllRecipes.Add(CreateOrUpdateRecipe(
                "workbench_kit", "Bàn Chế Tạo", catalog.WorkbenchKit, 1,
                new[]
                {
                    new RecipeIngredient(catalog.Wood, 6),
                    new RecipeIngredient(catalog.Stone, 4),
                    new RecipeIngredient(catalog.Scrap, 2)
                },
                CraftingStationType.Hand));

            catalog.AllRecipes.Add(CreateOrUpdateRecipe(
                "berry_ration", "Dâu Ép", catalog.Berry, 2,
                new[] { new RecipeIngredient(catalog.Fiber, 2) },
                CraftingStationType.Hand));

            // Campfire recipes (2)
            catalog.AllRecipes.Add(CreateOrUpdateRecipe(
                "cooked_meat", "Nướng Thịt", catalog.CookedMeat, 1,
                new[] { new RecipeIngredient(catalog.RawMeat, 1), new RecipeIngredient(catalog.Wood, 1) },
                CraftingStationType.Campfire));

            catalog.AllRecipes.Add(CreateOrUpdateRecipe(
                "clean_water", "Lọc Nước", catalog.Water, 1,
                new[] { new RecipeIngredient(catalog.Berry, 2), new RecipeIngredient(catalog.Wood, 1) },
                CraftingStationType.Campfire));

            // Workbench recipes (3)
            catalog.AllRecipes.Add(CreateOrUpdateRecipe(
                "scrap_hatchet", "Rìu Phế Liệu", catalog.Hatchet, 1,
                new[]
                {
                    new RecipeIngredient(catalog.Wood, 3),
                    new RecipeIngredient(catalog.Stone, 2),
                    new RecipeIngredient(catalog.Scrap, 2),
                    new RecipeIngredient(catalog.Fiber, 2)
                },
                CraftingStationType.Workbench));

            catalog.AllRecipes.Add(CreateOrUpdateRecipe(
                "scrap_pickaxe", "Cuốc Phế Liệu", catalog.Pickaxe, 1,
                new[]
                {
                    new RecipeIngredient(catalog.Wood, 3),
                    new RecipeIngredient(catalog.Stone, 3),
                    new RecipeIngredient(catalog.Scrap, 2),
                    new RecipeIngredient(catalog.Fiber, 2)
                },
                CraftingStationType.Workbench));

            catalog.AllRecipes.Add(CreateOrUpdateRecipe(
                "scrap_spear", "Giáo Phế Liệu", catalog.Spear, 1,
                new[]
                {
                    new RecipeIngredient(catalog.Wood, 4),
                    new RecipeIngredient(catalog.Scrap, 4),
                    new RecipeIngredient(catalog.Fiber, 3)
                },
                CraftingStationType.Workbench));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[M1 Content] Built 14 ItemDataSO and {catalog.AllRecipes.Count} RecipeSO assets.");
            return catalog;
        }

        private static ItemDataSO CreateOrUpdateItem(
            string id,
            string displayName,
            string shortCode,
            string description,
            string iconName,
            Color accentColor,
            ItemCategory category,
            int maxStack,
            float weight,
            float hpRestore = 0f,
            float staminaRestore = 0f,
            float hungerRestore = 0f,
            float hydrationRestore = 0f,
            float radReduction = 0f,
            ToolType toolType = ToolType.Hand,
            float harvestPower = 1f,
            float weaponDamage = 0f,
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
            asset.Initialize(
                id, displayName, shortCode, description, icon, accentColor, category, maxStack, weight,
                hpRestore, staminaRestore, hungerRestore, hydrationRestore, radReduction,
                toolType, harvestPower, weaponDamage, stationToPlace);

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static RecipeSO CreateOrUpdateRecipe(
            string id,
            string label,
            ItemDataSO resultItem,
            int resultCount,
            RecipeIngredient[] ingredients,
            CraftingStationType stationType)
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
