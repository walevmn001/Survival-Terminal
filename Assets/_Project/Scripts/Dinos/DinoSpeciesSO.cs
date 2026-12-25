using SurvivalTerminal.Inventory;
using SurvivalTerminal.World;
using UnityEngine;

namespace SurvivalTerminal.Dinos
{
    public enum DinoSpeciesKind
    {
        VoltRaptor = 0,
        IronTrike = 1,
        ForgeAnkylo = 2
    }

    public enum DinoTemperament
    {
        Aggressive = 0,
        Defensive = 1,
        Passive = 2
    }

    public enum DinoChainSkillKind
    {
        ChainDash = 0,
        BastionRam = 1,
        QuakeSlam = 2
    }

    /// <summary>
    /// Data-driven species configuration for M3 bio-mechanical dinosaurs.
    /// </summary>
    [CreateAssetMenu(fileName = "Dino_", menuName = "Survival Terminal/Dino Species")]
    public class DinoSpeciesSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string speciesId;
        [SerializeField] private string displayName;
        [SerializeField] private DinoSpeciesKind speciesKind;
        [SerializeField] private DinoTemperament temperament = DinoTemperament.Defensive;
        [SerializeField] private Sprite sprite;
        [SerializeField] private float spriteScale = 1.2f;
        [SerializeField] private Color accentColor = new Color(0.13f, 0.90f, 1.00f, 1f);

        [Header("Animation Frames")]
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] moveFrames;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField] private Sprite[] eatFrames;
        [SerializeField] private Sprite[] unconsciousFrames;
        [SerializeField] private Sprite[] deadFrames;

        [Header("Stats")]
        [SerializeField, Min(10f)] private float baseMaxHP = 160f;
        [SerializeField, Min(10f)] private float baseTorpor = 100f;
        [SerializeField, Min(1f)] private float baseDamage = 18f;
        [SerializeField, Min(1f)] private float moveSpeed = 4.5f;
        [SerializeField, Min(1f)] private float sprintSpeed = 7.5f;
        [SerializeField, Min(10f)] private float carryWeight = 150f;

        [Header("Taming & Gathering")]
        [SerializeField] private ItemDataSO favoriteFood;
        [SerializeField, Min(1f)] private float tamingDurationBase = 16f;
        [SerializeField] private bool isMountable = true;
        [SerializeField] private ResourceNodeKind preferredHarvestKind = ResourceNodeKind.Timber;
        [SerializeField, Min(1f)] private float harvestMultiplier = 2.5f;

        [Header("Chain Skill")]
        [SerializeField] private DinoChainSkillKind chainSkillKind = DinoChainSkillKind.ChainDash;
        [SerializeField] private string chainSkillName = "Chain Dash";
        [SerializeField, Min(1f)] private float chainSkillCooldown = 7f;
        [SerializeField, Min(1f)] private float chainSkillDamage = 48f;

        public string SpeciesId => speciesId;
        public string DisplayName => displayName;
        public DinoSpeciesKind Kind => speciesKind;
        public DinoTemperament Temperament => temperament;
        public Sprite Sprite => sprite != null ? sprite : (idleFrames != null && idleFrames.Length > 0 ? idleFrames[0] : null);
        public float SpriteScale => spriteScale;
        public Color AccentColor => accentColor;

        public Sprite[] IdleFrames => idleFrames;
        public Sprite[] MoveFrames => moveFrames;
        public Sprite[] AttackFrames => attackFrames;
        public Sprite[] EatFrames => eatFrames;
        public Sprite[] UnconsciousFrames => unconsciousFrames;
        public Sprite[] DeadFrames => deadFrames;

        public float BaseMaxHP => baseMaxHP;
        public float BaseTorpor => baseTorpor;
        public float BaseDamage => baseDamage;
        public float MoveSpeed => moveSpeed;
        public float SprintSpeed => sprintSpeed;
        public float CarryWeight => carryWeight;

        public ItemDataSO FavoriteFood => favoriteFood;
        public float TamingDurationBase => tamingDurationBase;
        public bool IsMountable => isMountable;
        public ResourceNodeKind PreferredHarvestKind => preferredHarvestKind;
        public float HarvestMultiplier => harvestMultiplier;

        public DinoChainSkillKind ChainSkillKind => chainSkillKind;
        public string ChainSkillName => chainSkillName;
        public float ChainSkillCooldown => chainSkillCooldown;
        public float ChainSkillDamage => chainSkillDamage;

#if UNITY_EDITOR
        public void Initialize(
            string id,
            string label,
            DinoSpeciesKind kind,
            DinoTemperament temp,
            Sprite spr,
            float scale,
            Color color,
            float hp,
            float torpor,
            float dmg,
            float speed,
            float sprint,
            float weight,
            ItemDataSO favFood,
            float tameDuration,
            bool mountable,
            ResourceNodeKind harvestKind,
            float harvestMult,
            DinoChainSkillKind skillKind,
            string skillName,
            float skillCooldown,
            float skillDmg)
        {
            speciesId = id;
            displayName = label;
            speciesKind = kind;
            temperament = temp;
            sprite = spr;
            spriteScale = scale;
            accentColor = color;
            baseMaxHP = hp;
            baseTorpor = torpor;
            baseDamage = dmg;
            moveSpeed = speed;
            sprintSpeed = sprint;
            carryWeight = weight;
            favoriteFood = favFood;
            tamingDurationBase = tameDuration;
            isMountable = mountable;
            preferredHarvestKind = harvestKind;
            harvestMultiplier = harvestMult;
            chainSkillKind = skillKind;
            chainSkillName = skillName;
            chainSkillCooldown = skillCooldown;
            chainSkillDamage = skillDmg;
        }

        public void SetAnimationFrames(
            Sprite[] idle,
            Sprite[] move,
            Sprite[] attack,
            Sprite[] eat,
            Sprite[] unconscious,
            Sprite[] dead)
        {
            idleFrames = idle;
            moveFrames = move;
            attackFrames = attack;
            eatFrames = eat;
            unconsciousFrames = unconscious;
            deadFrames = dead;
            if (idle != null && idle.Length > 0 && idle[0] != null)
            {
                sprite = idle[0];
            }
        }
#endif
    }
}
