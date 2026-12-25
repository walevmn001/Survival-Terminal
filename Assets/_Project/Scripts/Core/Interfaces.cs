using System;
using UnityEngine;

namespace SurvivalTerminal.Core
{
    public enum DamageType
    {
        Physical = 0,
        Energy = 1,
        EMP = 2,
        Radiation = 3,
        Thermal = 4
    }

    public enum ToolType
    {
        Hand = 0,
        Pickaxe = 1,
        Hatchet = 2,
        DinoHarvest = 3
    }

    [Serializable]
    public struct DamageInfo
    {
        public float amount;
        public float torporAmount;
        public float empAmount;
        public DamageType damageType;
        public GameObject source;
        public Vector3 hitPoint;
        public Vector3 knockbackDirection;
        public float knockbackForce;

        public DamageInfo(
            float amount,
            DamageType damageType = DamageType.Physical,
            GameObject source = null,
            Vector3 hitPoint = default,
            float torporAmount = 0f,
            float empAmount = 0f,
            Vector3 knockbackDirection = default,
            float knockbackForce = 0f)
        {
            this.amount = amount;
            this.torporAmount = torporAmount;
            this.empAmount = empAmount;
            this.damageType = damageType;
            this.source = source;
            this.hitPoint = hitPoint;
            this.knockbackDirection = knockbackDirection;
            this.knockbackForce = knockbackForce;
        }
    }

    [Serializable]
    public struct HarvestResult
    {
        public string resourceId;
        public int quantity;
        public bool isDepleted;

        public HarvestResult(string resourceId, int quantity, bool isDepleted)
        {
            this.resourceId = resourceId;
            this.quantity = quantity;
            this.isDepleted = isDepleted;
        }
    }

    public interface IDamageable
    {
        float CurrentHP { get; }
        float MaxHP { get; }
        bool IsAlive { get; }
        void TakeDamage(DamageInfo info);
    }

    public interface ITorporable
    {
        float CurrentTorpor { get; }
        float MaxTorpor { get; }
        bool IsUnconscious { get; }
        void ApplyTorpor(float amount);
    }

    public interface IInteractable
    {
        string GetPromptText();
        bool CanInteract(GameObject interactor);
        void Interact(GameObject interactor);
    }

    public interface IHarvestable
    {
        HarvestResult Harvest(ToolType tool, float power);
    }

    public interface IMountable
    {
        bool IsMounted { get; }
        Transform Rider { get; }
        Transform MountSeat { get; }
        bool CanMount(GameObject rider);
        void Mount(Transform rider);
        void Dismount();
    }
}
