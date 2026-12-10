using System.Collections.Generic;
using UnityEngine;

namespace RegressionProtocol.Skills
{
    // Tag enums from the design doc. The fusion engine (Milestone 8) builds new skills from these.

    public enum Element
    {
        Physical,
        Fire,
        Frost,
        Lightning,
        Shadow,
        Light,
        Earth,
        Wind,
        Blood,
        Void
    }

    public enum SkillForm
    {
        Strike,
        Projectile,
        Area,
        Beam,
        Aura,
        Summon,
        Dash,
        Trap,
        Shield,
        Buff,
        Debuff
    }

    public enum SkillModifier
    {
        Chain,
        Pierce,
        Explode,
        Linger,
        Leech,
        Multi,
        Charge,
        Echo,
        Mark,
        Bounce
    }

    public enum Rank
    {
        F,
        E,
        D,
        C,
        B,
        A,
        S
    }

    [CreateAssetMenu(menuName = "Regression Protocol/Skill", fileName = "Skill_New")]
    public class SkillData : ScriptableObject
    {
        [Header("Identity")]
        public string id = "new_skill";
        public string displayName = "New Skill";
        [TextArea] public string description;

        [Header("Tags")]
        public Element element = Element.Physical;
        public SkillForm form = SkillForm.Strike;
        public List<SkillModifier> modifiers = new List<SkillModifier>();
        public Rank rank = Rank.F;
        public bool isPlayerOnly;

        [Header("Cost")]
        public float manaCost = 10f;
        public float cooldown = 2f;
        public float castTime = 0.15f;

        [Header("Effect")]
        public float damage = 15f;
        public float staggerDamage = 10f;
        [Tooltip("Hit radius for Area and Dash, projectile size for Projectile.")]
        public float radius = 1f;
        [Tooltip("Projectile speed, or dash distance.")]
        public float range = 10f;
        [Tooltip("Slow multiplier applied to enemies hit (1 = none).")]
        [Range(0.1f, 1f)] public float slowMultiplier = 1f;
        public float slowDuration;

        [Header("Look")]
        public Color color = Color.white;
    }
}
