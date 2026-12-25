using SurvivalTerminal.Inventory;
using UnityEngine;

namespace SurvivalTerminal.Combat
{
    public enum WeaponKind
    {
        CyberSpear = 0,
        TranqCrossbow = 1,
        PlasmaScythe = 2
    }

    /// <summary>
    /// Data-driven configuration for melee and ranged combat weapons (Cyber-Spear, Tranq Crossbow, Plasma Scythe).
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon_", menuName = "Survival Terminal/Weapon Data")]
    public class WeaponDataSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string weaponId;
        [SerializeField] private string displayName;
        [SerializeField] private WeaponKind weaponKind = WeaponKind.CyberSpear;
        [SerializeField] private string linkedItemId;
        [SerializeField] private Color accentColor = new Color(0.13f, 0.90f, 1.00f, 1f);

        [Header("Combat Stats")]
        [SerializeField, Min(0f)] private float damage = 24f;
        [SerializeField, Min(0f)] private float torporDamage;
        [SerializeField, Min(0f)] private float empFactor;
        [SerializeField, Min(0.1f)] private float attackCooldown = 0.42f;
        [SerializeField, Min(0.5f)] private float range = 3.2f;
        [SerializeField, Range(20f, 360f)] private float arcDegrees = 110f;
        [SerializeField, Min(0f)] private float staminaCost = 9f;
        [SerializeField] private float[] comboMultipliers = { 1.0f, 1.15f, 1.45f };
        [SerializeField, Min(0f)] private float hitStopSeconds = 0.045f;

        [Header("Ranged")]
        [SerializeField, Min(1f)] private float projectileSpeed = 20f;
        [SerializeField] private ItemDataSO ammoItem;

        public string WeaponId => weaponId;
        public string DisplayName => displayName;
        public WeaponKind Kind => weaponKind;
        public string LinkedItemId => linkedItemId;
        public Color AccentColor => accentColor;
        public float Damage => damage;
        public float TorporDamage => torporDamage;
        public float EmpFactor => empFactor;
        public float AttackCooldown => Mathf.Max(0.1f, attackCooldown);
        public float Range => Mathf.Max(0.5f, range);
        public float ArcDegrees => arcDegrees;
        public float StaminaCost => staminaCost;
        public float[] ComboMultipliers => comboMultipliers != null && comboMultipliers.Length > 0 ? comboMultipliers : new[] { 1f };
        public float HitStopSeconds => hitStopSeconds;
        public float ProjectileSpeed => Mathf.Max(1f, projectileSpeed);
        public ItemDataSO AmmoItem => ammoItem;

#if UNITY_EDITOR
        public void Initialize(
            string id,
            string label,
            WeaponKind kind,
            string itemLinkId,
            Color color,
            float dmg,
            float torpor,
            float emp,
            float cooldown,
            float weaponRange,
            float arc,
            float stamina,
            float[] combos,
            float hitStop,
            float projSpeed = 20f,
            ItemDataSO ammo = null)
        {
            weaponId = id;
            displayName = label;
            weaponKind = kind;
            linkedItemId = itemLinkId;
            accentColor = color;
            damage = dmg;
            torporDamage = torpor;
            empFactor = emp;
            attackCooldown = cooldown;
            range = weaponRange;
            arcDegrees = arc;
            staminaCost = stamina;
            comboMultipliers = combos;
            hitStopSeconds = hitStop;
            projectileSpeed = projSpeed;
            ammoItem = ammo;
        }
#endif
    }
}
