using System;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Rendering;
using UnityEngine;

namespace SurvivalTerminal.World
{
    /// <summary>
    /// Spawns crafted HD-2D stations (Campfire, Scrap Workbench) onto the ground in front of the player.
    /// </summary>
    [DisallowMultipleComponent]
    public class StationPlacer : MonoBehaviour
    {
        [Header("Assets")]
        [SerializeField] private Material hd2dSpriteMaterial;
        [SerializeField] private Sprite campfireSprite;
        [SerializeField] private Sprite workbenchSprite;

        [Header("Placement")]
        [SerializeField, Min(1f)] private float placementDistance = 2.0f;

        public event Action<string> OnStationPlaced;

        public bool TryPlaceStation(
            CraftingStationType stationType,
            Vector3 playerPos,
            Vector3 facingDir,
            out string feedback)
        {
            Vector3 flatDir = new Vector3(facingDir.x, 0f, facingDir.z);
            if (flatDir.sqrMagnitude < 0.001f)
            {
                flatDir = Vector3.forward;
            }
            flatDir.Normalize();

            Vector3 spawnPos = new Vector3(
                playerPos.x + flatDir.x * placementDistance,
                0f,
                playerPos.z + flatDir.z * placementDistance);

            switch (stationType)
            {
                case CraftingStationType.Campfire:
                    SpawnCampfire(spawnPos);
                    feedback = "Đã đặt Lửa Trại! (Nấu ăn & giảm bức xạ)";
                    OnStationPlaced?.Invoke(feedback);
                    return true;

                case CraftingStationType.Workbench:
                    SpawnWorkbench(spawnPos);
                    feedback = "Đã đặt Bàn Chế Tạo Phế Liệu!";
                    OnStationPlaced?.Invoke(feedback);
                    return true;

                default:
                    feedback = "Chưa hỗ trợ đặt trạm này";
                    return false;
            }
        }

        private void SpawnCampfire(Vector3 position)
        {
            var root = new GameObject("Campfire_Placed");
            root.transform.position = position;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = campfireSprite;
            if (hd2dSpriteMaterial != null) sr.sharedMaterial = hd2dSpriteMaterial;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();

            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.45f;
            col.height = 1.0f;
            col.center = new Vector3(0f, 0.5f, 0f);

            var lightGO = new GameObject("Campfire_WarmLight");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 0.9f, -0.15f);
            var pointLight = lightGO.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.00f, 0.48f, 0.18f);
            pointLight.range = 11f;
            pointLight.intensity = 6f;
            pointLight.shadows = LightShadows.Soft;
            lightGO.AddComponent<LightFlicker>();

            var station = root.AddComponent<CraftingStation>();
            station.Configure(CraftingStationType.Campfire, "Lửa Trại", 3.4f, 6f);
        }

        private void SpawnWorkbench(Vector3 position)
        {
            var root = new GameObject("ScrapWorkbench_Placed");
            root.transform.position = position;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = workbenchSprite;
            if (hd2dSpriteMaterial != null) sr.sharedMaterial = hd2dSpriteMaterial;
            visual.AddComponent<HD2DBillboard>();
            visual.AddComponent<HD2DSpriteShadowSetup>();

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(1.8f, 1.4f, 1.1f);
            col.center = new Vector3(0f, 0.7f, 0f);

            var lightGO = new GameObject("Workbench_CyanLight");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 1.4f, -0.45f);
            var pointLight = lightGO.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(0.18f, 0.90f, 1.00f);
            pointLight.range = 8f;
            pointLight.intensity = 4.2f;
            pointLight.shadows = LightShadows.None;

            var station = root.AddComponent<CraftingStation>();
            station.Configure(CraftingStationType.Workbench, "Bàn Chế Tạo", 3.6f, 0f);
        }
    }
}
