using System.Collections.Generic;
using SurvivalTerminal.Core;
using SurvivalTerminal.Inventory;
using UnityEngine;

namespace SurvivalTerminal.World
{
    /// <summary>
    /// Marks a world crafting station (Campfire, Scrap Workbench, etc.) and tracks active stations
    /// in a static list for allocation-free proximity checks.
    /// </summary>
    [DisallowMultipleComponent]
    public class CraftingStation : MonoBehaviour, IInteractable
    {
        public static readonly List<CraftingStation> ActiveStations = new List<CraftingStation>();

        [SerializeField] private CraftingStationType stationType = CraftingStationType.Campfire;
        [SerializeField] private string displayName = "Lửa Trại";
        [SerializeField, Min(1f)] private float interactRadius = 3.2f;
        [SerializeField, Min(0f)] private float radReliefPerSecond;

        public CraftingStationType StationType => stationType;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? CraftingSystem.GetStationDisplayName(stationType) : displayName;
        public float InteractRadius => interactRadius;
        public float RadReliefPerSecond => radReliefPerSecond;

        private void OnEnable()
        {
            if (!ActiveStations.Contains(this))
            {
                ActiveStations.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveStations.Remove(this);
        }

        public void Configure(CraftingStationType type, string label, float radius, float radRelief)
        {
            stationType = type;
            displayName = label;
            interactRadius = Mathf.Max(1f, radius);
            radReliefPerSecond = Mathf.Max(0f, radRelief);
        }

        public string GetPromptText()
        {
            return $"MỞ {DisplayName.ToUpperInvariant()}";
        }

        public bool CanInteract(GameObject interactor)
        {
            return true;
        }

        public void Interact(GameObject interactor)
        {
            // UI opening is handled by PlayerInteractor when interacting with CraftingStation.
        }
    }
}
