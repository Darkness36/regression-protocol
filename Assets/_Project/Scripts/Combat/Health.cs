using System;
using UnityEngine;

namespace RegressionProtocol.Combat
{
    /// <summary>
    /// HP plus a stagger bar. Filling the stagger bar breaks the target for a few seconds,
    /// during which it takes extra damage. Shared by the player and enemies.
    /// </summary>
    public class Health : MonoBehaviour
    {
        public Team team = Team.Enemy;

        [Header("HP")]
        [SerializeField] private float maxHp = 100f;

        [Header("Stagger")]
        [SerializeField] private float maxStagger = 100f;
        [SerializeField] private float staggerDuration = 2.5f;
        [SerializeField] private float staggerDecayDelay = 2f;
        [SerializeField] private float staggerDecayPerSecond = 15f;
        [SerializeField] private float staggeredDamageMultiplier = 1.5f;

        [Header("Feedback")]
        [SerializeField] private float flashDuration = 0.08f;

        public float Current { get; private set; }
        public float Max => maxHp;
        public float Stagger { get; private set; }
        public float MaxStagger => maxStagger;
        public bool IsDead { get; private set; }
        public bool IsStaggered => staggerTimer > 0f;
        public float StaggerTimeRemaining => staggerTimer;
        public bool IsFlashing => flashTimer > 0f;

        /// <summary>When true all damage is ignored. Used by god mode and dash skills.</summary>
        public bool Invulnerable { get; set; }

        /// <summary>Lets the owner change incoming damage before it applies (block, parry, i-frames).</summary>
        public Func<DamageInfo, DamageInfo> DamageFilter;

        public event Action<DamageInfo> Damaged;
        public event Action StaggerBroken;
        public event Action Died;

        private float staggerTimer;
        private float lastStaggerHitTime;
        private float flashTimer;
        private Renderer[] renderers;
        private Color[] preFlashColors;

        private void Awake()
        {
            Current = maxHp;
            renderers = GetComponentsInChildren<Renderer>();
            preFlashColors = new Color[renderers.Length];
        }

        private void Update()
        {
            if (staggerTimer > 0f)
            {
                staggerTimer -= Time.deltaTime;
                if (staggerTimer <= 0f) Stagger = 0f;
            }
            else if (Stagger > 0f && Time.time - lastStaggerHitTime > staggerDecayDelay)
            {
                Stagger = Mathf.Max(0f, Stagger - staggerDecayPerSecond * Time.deltaTime);
            }

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f) RestoreFlash();
            }
        }

        /// <summary>Returns true if the hit connected (even if a filter reduced it to zero).</summary>
        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead || Invulnerable) return false;
            if (info.SourceTeam == team) return false;

            if (DamageFilter != null) info = DamageFilter(info);

            if (IsStaggered) info.Amount *= staggeredDamageMultiplier;

            if (info.Amount > 0f)
            {
                Current = Mathf.Max(0f, Current - info.Amount);
                Flash();
            }

            if (info.StaggerDamage > 0f) AddStagger(info.StaggerDamage);

            Damaged?.Invoke(info);

            if (Current <= 0f && !IsDead)
            {
                IsDead = true;
                Died?.Invoke();
            }

            return true;
        }

        public void AddStagger(float amount)
        {
            if (IsDead || IsStaggered || amount <= 0f) return;

            lastStaggerHitTime = Time.time;
            Stagger = Mathf.Min(maxStagger, Stagger + amount);
            if (Stagger >= maxStagger)
            {
                staggerTimer = staggerDuration;
                StaggerBroken?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            Current = Mathf.Min(maxHp, Current + amount);
        }

        public void Revive()
        {
            IsDead = false;
            Current = maxHp;
            Stagger = 0f;
            staggerTimer = 0f;
        }

        private void Flash()
        {
            if (renderers == null || renderers.Length == 0) return;

            if (flashTimer <= 0f)
            {
                for (var i = 0; i < renderers.Length; i++)
                    if (renderers[i] != null) preFlashColors[i] = renderers[i].material.color;
            }

            for (var i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].material.color = Color.white;

            flashTimer = flashDuration;
        }

        private void RestoreFlash()
        {
            for (var i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].material.color = preFlashColors[i];
        }
    }
}
