using System.Collections;
using UnityEngine;
using RegressionProtocol.Combat;
using RegressionProtocol.DebugTools;

namespace RegressionProtocol.Player
{
    /// <summary>
    /// Player movement and melee combat: light combo, charged heavy, dodge with i-frames,
    /// perfect dodge slow-mo, block and parry. One action runs at a time through StartAction,
    /// which skills also use so nothing overlaps.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health), typeof(PlayerInputReader))]
    [RequireComponent(typeof(LockOnSystem))]
    public class PlayerController : MonoBehaviour
    {
        public enum State
        {
            Free,
            Attacking,
            Charging,
            Dodging,
            Blocking,
            Casting,
            HitStun,
            GuardBroken,
            Dead
        }

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float sprintSpeed = 8f;
        [SerializeField] private float turnSpeed = 720f;
        [SerializeField] private float gravity = -25f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaRegen = 30f;
        [SerializeField] private float staminaRegenDelay = 0.8f;
        [SerializeField] private float sprintCostPerSecond = 10f;

        [Header("Mana")]
        [SerializeField] private float maxMana = 100f;
        [SerializeField] private float manaRegen = 4f;

        [Header("Dodge")]
        [SerializeField] private float dodgeCost = 20f;
        [SerializeField] private float dodgeDistance = 6f;
        [SerializeField] private float dodgeDuration = 0.35f;
        [SerializeField] private float iFrameEnd = 0.3f;
        [SerializeField] private float perfectDodgeWindow = 0.15f;
        [SerializeField] private float perfectDodgeSlowScale = 0.3f;
        [SerializeField] private float perfectDodgeSlowRealSeconds = 0.6f;

        [Header("Light combo")]
        [SerializeField] private float[] lightDamage = { 10f, 12f, 18f };
        [SerializeField] private float[] lightStagger = { 8f, 8f, 16f };
        [SerializeField] private float lightWindup = 0.12f;
        [SerializeField] private float lightRecovery = 0.3f;
        [SerializeField] private float lightRange = 1.1f;
        [SerializeField] private float lightRadius = 1.0f;

        [Header("Heavy")]
        [SerializeField] private float heavyCost = 15f;
        [SerializeField] private float heavyMaxCharge = 1f;
        [SerializeField] private float heavyBaseDamage = 25f;
        [SerializeField] private float heavyChargeDamage = 25f;
        [SerializeField] private float heavyBaseStagger = 30f;
        [SerializeField] private float heavyChargeStagger = 40f;
        [SerializeField] private float heavyRadius = 1.5f;

        [Header("Block and parry")]
        [SerializeField] private float blockReduction = 0.8f;
        [SerializeField] private float blockStaminaPerDamage = 0.6f;
        [SerializeField] private float blockMoveMultiplier = 0.4f;
        [SerializeField] private float parryWindow = 0.2f;
        [SerializeField] private float parryStagger = 60f;

        [Header("Combat stance")]
        [Tooltip("How long after attacking the player keeps facing the camera direction (strafing) instead of turning to run.")]
        [SerializeField] private float combatStanceTime = 1.5f;
        [Tooltip("Movement speed multiplier while an attack is playing, so you can kite.")]
        [SerializeField] private float attackMoveMultiplier = 0.6f;

        [Header("Reactions")]
        [SerializeField] private float hitStunTime = 0.3f;
        [SerializeField] private float guardBreakTime = 1.2f;

        public State CurrentState { get; private set; } = State.Free;
        public float Stamina { get; private set; }
        public float Mana { get; private set; }
        public float MaxStamina => maxStamina;
        public float MaxMana => maxMana;
        public float HeavyCharge01 { get; private set; }
        public int ComboStep { get; private set; }
        public float LastPerfectDodgeTime { get; private set; } = -99f;
        public float LastParryTime { get; private set; } = -99f;
        public bool GodMode { get; set; }
        public bool CanAct => CurrentState == State.Free || CurrentState == State.Blocking;

        public CharacterController Controller { get; private set; }
        public Health Health { get; private set; }
        public PlayerInputReader Input { get; private set; }
        public LockOnSystem LockOn { get; private set; }

        private Transform cam;
        private Coroutine action;
        private float verticalVelocity;
        private float staminaDelayTimer;
        private float blockStartTime;
        private float dodgeStartTime;
        private bool sprinting;
        private bool heavyArmor;
        private float combatStanceTimer;

        private void Awake()
        {
            Controller = GetComponent<CharacterController>();
            Health = GetComponent<Health>();
            Input = GetComponent<PlayerInputReader>();
            LockOn = GetComponent<LockOnSystem>();

            Health.team = Team.Player;
            Health.DamageFilter = FilterIncomingDamage;
            Health.Damaged += OnDamaged;
            Health.StaggerBroken += OnStaggerBroken;
            Health.Died += OnDied;

            Stamina = maxStamina;
            Mana = maxMana;
        }

        private void Start()
        {
            if (Camera.main != null) cam = Camera.main.transform;
            RegisterDebugCommands();
        }

        private void Update()
        {
            if (CurrentState == State.Dead) return;

            Regenerate();

            switch (CurrentState)
            {
                case State.Free:
                    Locomotion(1f);
                    if (Input.DodgePressed) TryDodge();
                    else if (Input.LightPressed) StartAction(LightAttack(0));
                    else if (Input.HeavyPressed && Stamina >= heavyCost) StartAction(HeavyAttack());
                    else if (Input.BlockHeld)
                    {
                        CurrentState = State.Blocking;
                        blockStartTime = Time.time;
                    }
                    break;

                case State.Blocking:
                    Locomotion(blockMoveMultiplier);
                    if (Input.DodgePressed) TryDodge();
                    else if (!Input.BlockHeld) CurrentState = State.Free;
                    break;

                default:
                    // Actions move the character themselves; we only keep gravity going.
                    ApplyGravity();
                    Controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
                    break;
            }
        }

        // ---------- Actions ----------

        public void StartAction(IEnumerator routine)
        {
            if (action != null) StopCoroutine(action);
            heavyArmor = false;
            Health.Invulnerable = false;
            action = StartCoroutine(routine);
        }

        public void EndAction()
        {
            action = null;
            heavyArmor = false;
            Health.Invulnerable = false;
            HeavyCharge01 = 0f;
            ComboStep = 0;
            CurrentState = State.Free;
        }

        public void SetState(State state)
        {
            CurrentState = state;
        }

        public bool TrySpendMana(float amount)
        {
            if (GodMode) return true;
            if (Mana < amount) return false;
            Mana -= amount;
            return true;
        }

        public void RestoreMana(float amount)
        {
            Mana = Mathf.Min(maxMana, Mana + amount);
        }

        public DamageInfo MakeDamage(float amount, float stagger)
        {
            return DamageInfo.Create(amount, stagger, gameObject, Team.Player);
        }

        /// <summary>
        /// Aims an attack or skill: at the lock-on target if there is one, otherwise where the camera looks.
        /// Also starts the combat stance so the player keeps facing forward while moving (kiting, backstepping).
        /// </summary>
        public void SnapFacing()
        {
            combatStanceTimer = combatStanceTime;

            if (LockOn.Current != null)
            {
                FaceDirection(LockOn.Current.transform.position - transform.position, float.MaxValue);
                return;
            }

            FaceDirection(CameraForward(), float.MaxValue);
        }

        /// <summary>Moves with player input during an attack. With no input, uses the attack's own lunge.</summary>
        private void AttackMove(float lungeSpeed)
        {
            var dir = CameraRelative(Input.Move);
            var velocity = dir.sqrMagnitude > 0.01f
                ? dir * moveSpeed * attackMoveMultiplier
                : transform.forward * lungeSpeed;
            Controller.Move(velocity * Time.deltaTime);
        }

        /// <summary>While attacking, keep the aim on the target or the camera direction.</summary>
        private void TrackAim()
        {
            if (LockOn.Current != null)
                FaceDirection(LockOn.Current.transform.position - transform.position, turnSpeed);
            else
                FaceDirection(CameraForward(), turnSpeed);
        }

        private IEnumerator LightAttack(int step)
        {
            CurrentState = State.Attacking;
            ComboStep = step + 1;
            SnapFacing();

            var queued = false;
            var t = 0f;
            while (t < lightWindup)
            {
                AttackMove(2.5f);
                TrackAim();
                yield return null;
                // Checked after the yield so the click that started this swing is not counted twice.
                t += Time.deltaTime;
                if (Input.LightPressed) queued = true;
            }

            var center = transform.position + transform.forward * lightRange;
            HitDetector.Sphere(center, lightRadius, MakeDamage(lightDamage[step], lightStagger[step]));
            HitDetector.DebugFlash(center, lightRadius, new Color(1f, 1f, 1f, 0.5f));

            t = 0f;
            while (t < lightRecovery)
            {
                t += Time.deltaTime;
                AttackMove(0f);
                TrackAim();
                if (Input.LightPressed) queued = true;
                if (Input.DodgePressed && Stamina >= dodgeCost)
                {
                    TryDodge();
                    yield break;
                }
                yield return null;
            }

            if (queued && step < lightDamage.Length - 1)
            {
                action = StartCoroutine(LightAttack(step + 1));
                yield break;
            }

            EndAction();
        }

        private IEnumerator HeavyAttack()
        {
            CurrentState = State.Charging;
            SpendStamina(heavyCost);
            heavyArmor = true;

            var charge = 0f;
            while (Input.HeavyHeld && charge < heavyMaxCharge)
            {
                charge += Time.deltaTime;
                HeavyCharge01 = charge / heavyMaxCharge;
                combatStanceTimer = combatStanceTime;
                AttackMove(0f);
                TrackAim();
                yield return null;
            }

            CurrentState = State.Attacking;
            SnapFacing();

            var t = 0f;
            while (t < 0.15f)
            {
                t += Time.deltaTime;
                AttackMove(5f);
                yield return null;
            }

            var c01 = HeavyCharge01;
            var center = transform.position + transform.forward * 1.4f;
            var damage = MakeDamage(heavyBaseDamage + heavyChargeDamage * c01, heavyBaseStagger + heavyChargeStagger * c01);
            HitDetector.Sphere(center, heavyRadius, damage);
            HitDetector.DebugFlash(center, heavyRadius, new Color(1f, 0.6f, 0.1f));
            HeavyCharge01 = 0f;
            heavyArmor = false;

            t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                AttackMove(0f);
                if (t > 0.2f && Input.DodgePressed && Stamina >= dodgeCost)
                {
                    TryDodge();
                    yield break;
                }
                yield return null;
            }

            EndAction();
        }

        private void TryDodge()
        {
            if (Stamina < dodgeCost && !GodMode) return;
            SpendStamina(dodgeCost);
            StartAction(Dodge());
        }

        private IEnumerator Dodge()
        {
            CurrentState = State.Dodging;
            dodgeStartTime = Time.time;

            var dir = CameraRelative(Input.Move);
            if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;   // no input = backstep
            dir.Normalize();
            if (LockOn.Current == null) FaceDirection(dir, float.MaxValue);

            var t = 0f;
            while (t < dodgeDuration)
            {
                t += Time.deltaTime;
                // Ease out: fast at the start, slowing at the end.
                var speed = dodgeDistance / dodgeDuration * 2f * (1f - t / dodgeDuration);
                Controller.Move(dir * speed * Time.deltaTime);
                yield return null;
            }

            EndAction();
        }

        private IEnumerator Reaction(State state, float duration)
        {
            CurrentState = state;
            var t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                yield return null;
            }
            EndAction();
        }

        private IEnumerator PerfectDodgeSlowMo()
        {
            Time.timeScale = perfectDodgeSlowScale;
            yield return new WaitForSecondsRealtime(perfectDodgeSlowRealSeconds);
            Time.timeScale = 1f;
        }

        // ---------- Damage handling ----------

        private DamageInfo FilterIncomingDamage(DamageInfo info)
        {
            if (GodMode)
            {
                info.Amount = 0f;
                info.StaggerDamage = 0f;
                return info;
            }

            if (CurrentState == State.Dodging)
            {
                var elapsed = Time.time - dodgeStartTime;
                if (elapsed <= iFrameEnd)
                {
                    if (elapsed <= perfectDodgeWindow && Time.unscaledTime - LastPerfectDodgeTime > 1f)
                    {
                        LastPerfectDodgeTime = Time.unscaledTime;
                        RestoreMana(10f);
                        StartCoroutine(PerfectDodgeSlowMo());
                    }
                    info.Amount = 0f;
                    info.StaggerDamage = 0f;
                    return info;
                }
            }

            var attackerInFront = Vector3.Dot(transform.forward, -info.Direction) > 0.2f;
            if (CurrentState == State.Blocking && !info.Unblockable && attackerInFront)
            {
                if (Time.time - blockStartTime <= parryWindow)
                {
                    LastParryTime = Time.time;
                    if (info.Source != null)
                    {
                        var attacker = info.Source.GetComponentInParent<Health>();
                        if (attacker != null) attacker.AddStagger(parryStagger);
                    }
                    HitDetector.DebugFlash(transform.position + transform.forward * 0.8f, 0.7f, Color.cyan, 0.2f);
                    info.Amount = 0f;
                    info.StaggerDamage = 0f;
                    return info;
                }

                var blocked = info.Amount * blockReduction;
                info.Amount -= blocked;
                info.StaggerDamage = 0f;
                SpendStamina(blocked * blockStaminaPerDamage);
                if (Stamina <= 0f) StartAction(Reaction(State.GuardBroken, guardBreakTime));
                return info;
            }

            return info;
        }

        private void OnDamaged(DamageInfo info)
        {
            if (info.Amount <= 0f || heavyArmor) return;
            if (CurrentState == State.Dead || CurrentState == State.GuardBroken || CurrentState == State.Dodging) return;
            StartAction(Reaction(State.HitStun, hitStunTime));
        }

        private void OnStaggerBroken()
        {
            StartAction(Reaction(State.GuardBroken, guardBreakTime));
        }

        private void OnDied()
        {
            StopAllCoroutines();
            action = null;
            Time.timeScale = 1f;
            CurrentState = State.Dead;
            LockOn.Clear();
            transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
            UnityEngine.Debug.Log("[Player] You died. Type 'revive' in the console.");
        }

        private void Revive()
        {
            Health.Revive();
            Stamina = maxStamina;
            Mana = maxMana;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            EndAction();
        }

        // ---------- Movement helpers ----------

        private void Locomotion(float speedMultiplier)
        {
            var dir = CameraRelative(Input.Move);
            var moving = dir.sqrMagnitude > 0.01f;

            sprinting = Input.SprintHeld && moving && Stamina > 0f && LockOn.Current == null
                        && CurrentState == State.Free;
            var speed = (sprinting ? sprintSpeed : moveSpeed) * speedMultiplier;
            if (sprinting) SpendStamina(sprintCostPerSecond * Time.deltaTime);

            ApplyGravity();
            Controller.Move((dir * speed + Vector3.up * verticalVelocity) * Time.deltaTime);

            if (combatStanceTimer > 0f) combatStanceTimer -= Time.deltaTime;
            if (sprinting) combatStanceTimer = 0f;

            if (LockOn.Current != null)
                FaceDirection(LockOn.Current.transform.position - transform.position, turnSpeed);
            else if (combatStanceTimer > 0f)
                FaceDirection(CameraForward(), turnSpeed);   // strafe: keep facing where you look
            else if (moving)
                FaceDirection(dir, turnSpeed);
        }

        private void ApplyGravity()
        {
            if (Controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
        }

        private Vector3 CameraForward()
        {
            var forward = cam != null ? cam.forward : transform.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 0.0001f ? forward.normalized : transform.forward;
        }

        private Vector3 CameraRelative(Vector2 input)
        {
            var forward = cam != null ? cam.forward : Vector3.forward;
            var right = cam != null ? cam.right : Vector3.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();
            return forward * input.y + right * input.x;
        }

        private void FaceDirection(Vector3 dir, float degreesPerSecond)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            var targetRot = Quaternion.LookRotation(dir);
            transform.rotation = degreesPerSecond >= float.MaxValue
                ? targetRot
                : Quaternion.RotateTowards(transform.rotation, targetRot, degreesPerSecond * Time.deltaTime);
        }

        // ---------- Resources ----------

        private void SpendStamina(float amount)
        {
            if (GodMode) return;
            Stamina = Mathf.Max(0f, Stamina - amount);
            staminaDelayTimer = staminaRegenDelay;
        }

        private void Regenerate()
        {
            Mana = Mathf.Min(maxMana, Mana + manaRegen * Time.deltaTime);

            if (staminaDelayTimer > 0f)
            {
                staminaDelayTimer -= Time.deltaTime;
                return;
            }

            if (!sprinting && CurrentState != State.Blocking)
                Stamina = Mathf.Min(maxStamina, Stamina + staminaRegen * Time.deltaTime);
        }

        // ---------- Debug ----------

        private void RegisterDebugCommands()
        {
            DebugCommands.Register("god", "god : toggle invulnerability and free stamina/mana", _ =>
            {
                GodMode = !GodMode;
                return $"God mode {(GodMode ? "on" : "off")}.";
            });

            DebugCommands.Register("heal", "heal : restore HP, stamina and mana", _ =>
            {
                Health.Heal(Health.Max);
                Stamina = maxStamina;
                Mana = maxMana;
                return "Healed.";
            });

            DebugCommands.Register("revive", "revive : bring the player back to life", _ =>
            {
                Revive();
                return "Revived.";
            });
        }
    }
}
