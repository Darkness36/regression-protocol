using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RegressionProtocol.Combat;
using RegressionProtocol.DebugTools;
using RegressionProtocol.Enemies;
using RegressionProtocol.Player;

namespace RegressionProtocol.Skills
{
    /// <summary>
    /// Three active skill slots. Runs each skill by its Form tag, so any SkillData
    /// (including fused ones later) works without new code as long as its form is supported.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class SkillCaster : MonoBehaviour
    {
        public const int SlotCount = 3;

        [SerializeField] private SkillData[] slots = new SkillData[SlotCount];

        private readonly float[] cooldowns = new float[SlotCount];
        private PlayerController player;

        public float LastFailTime { get; private set; } = -99f;
        public string LastFailReason { get; private set; }

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            if (slots == null || slots.Length != SlotCount) System.Array.Resize(ref slots, SlotCount);
        }

        private void Start()
        {
            DebugCommands.Register("skills", "skills : list equipped skills", _ =>
            {
                var lines = new List<string>();
                for (var i = 0; i < SlotCount; i++)
                    lines.Add($"  [{i + 1}] {(slots[i] != null ? $"{slots[i].displayName} ({slots[i].element} {slots[i].form})" : "empty")}");
                return string.Join("\n", lines);
            });

            DebugCommands.Register("cooldowns", "cooldowns : reset all skill cooldowns", _ =>
            {
                for (var i = 0; i < SlotCount; i++) cooldowns[i] = 0f;
                return "Cooldowns reset.";
            });
        }

        public SkillData GetSlot(int i) => i >= 0 && i < SlotCount ? slots[i] : null;

        public void SetSlot(int i, SkillData skill)
        {
            if (slots == null || slots.Length != SlotCount) System.Array.Resize(ref slots, SlotCount);
            if (i >= 0 && i < SlotCount) slots[i] = skill;
        }

        public float CooldownRemaining(int i) => i >= 0 && i < SlotCount ? cooldowns[i] : 0f;

        public float CooldownFraction(int i)
        {
            var s = GetSlot(i);
            return s == null || s.cooldown <= 0f ? 0f : Mathf.Clamp01(cooldowns[i] / s.cooldown);
        }

        private void Update()
        {
            for (var i = 0; i < SlotCount; i++)
                if (cooldowns[i] > 0f) cooldowns[i] -= Time.deltaTime;

            for (var i = 0; i < SlotCount; i++)
                if (player.Input.SkillPressed(i)) TryCast(i);
        }

        public bool TryCast(int i)
        {
            var skill = GetSlot(i);
            if (skill == null) return Fail("Empty slot");
            if (cooldowns[i] > 0f) return Fail("On cooldown");
            if (!player.CanAct) return false;
            if (!player.TrySpendMana(skill.manaCost)) return Fail("Not enough mana");

            cooldowns[i] = skill.cooldown;
            player.StartAction(Cast(skill));
            return true;
        }

        private bool Fail(string reason)
        {
            LastFailTime = Time.time;
            LastFailReason = reason;
            return false;
        }

        private IEnumerator Cast(SkillData skill)
        {
            player.SetState(PlayerController.State.Casting);
            player.SnapFacing();

            var damage = player.MakeDamage(skill.damage, skill.staggerDamage);

            switch (skill.form)
            {
                case SkillForm.Projectile:
                    yield return new WaitForSeconds(skill.castTime);
                    var origin = transform.position + transform.forward * 0.8f + Vector3.up * 0.3f;
                    var target = player.LockOn.Current != null ? player.LockOn.Current.transform : null;
                    Projectile.Spawn(origin, transform.forward, skill.range, skill.radius, damage, skill.color, target);
                    yield return new WaitForSeconds(0.2f);
                    break;

                case SkillForm.Area:
                    yield return new WaitForSeconds(skill.castTime);
                    var hitList = new List<Health>();
                    HitDetector.Sphere(transform.position, skill.radius, damage, null, hitList);
                    HitDetector.DebugFlash(transform.position, skill.radius, skill.color, 0.25f);
                    ApplySlow(skill, hitList);
                    yield return new WaitForSeconds(0.3f);
                    break;

                case SkillForm.Dash:
                    yield return new WaitForSeconds(skill.castTime);
                    player.Health.Invulnerable = true;
                    var alreadyHit = new HashSet<Health>();
                    var dashTime = 0.2f;
                    var speed = skill.range / dashTime;
                    var t = 0f;
                    while (t < dashTime)
                    {
                        t += Time.deltaTime;
                        player.Controller.Move(transform.forward * speed * Time.deltaTime);
                        HitDetector.Sphere(transform.position, skill.radius, damage, alreadyHit);
                        yield return null;
                    }
                    player.Health.Invulnerable = false;
                    HitDetector.DebugFlash(transform.position, skill.radius, skill.color, 0.2f);
                    yield return new WaitForSeconds(0.15f);
                    break;

                default:
                    UnityEngine.Debug.LogWarning($"[SkillCaster] Form {skill.form} is not implemented yet.");
                    break;
            }

            player.EndAction();
        }

        private static void ApplySlow(SkillData skill, List<Health> targets)
        {
            if (skill.slowMultiplier >= 1f || skill.slowDuration <= 0f) return;
            foreach (var h in targets)
            {
                var enemy = h != null ? h.GetComponent<EnemyAI>() : null;
                if (enemy != null) enemy.ApplySlow(skill.slowMultiplier, skill.slowDuration);
            }
        }
    }
}
