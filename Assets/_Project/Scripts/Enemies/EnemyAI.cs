using UnityEngine;
using UnityEngine.AI;
using RegressionProtocol.Combat;

namespace RegressionProtocol.Enemies
{
    /// <summary>
    /// Basic melee enemy: chase, telegraphed swing (turns red while winding up), recover.
    /// Breaking its stagger bar stuns it (purple) and it takes bonus damage.
    /// Every attack is telegraphed so damage taken always feels fair.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(Targetable))]
    public class EnemyAI : MonoBehaviour
    {
        private enum State
        {
            Idle,
            Chase,
            Windup,
            Recover,
            Staggered,
            Dead
        }

        [Header("Senses")]
        [SerializeField] private float detectionRange = 15f;
        [SerializeField] private float attackRange = 2.2f;

        [Header("Attack")]
        [SerializeField] private float windupTime = 0.7f;
        [SerializeField] private float recoverTime = 0.9f;
        [SerializeField] private float attackDamage = 15f;
        [SerializeField] private float attackStagger = 25f;
        [SerializeField] private float attackReach = 1.2f;
        [SerializeField] private float attackRadius = 1.2f;
        [SerializeField] private float turnSpeed = 360f;

        [Header("Colors")]
        [SerializeField] private Color telegraphColor = new Color(1f, 0.15f, 0.1f);
        [SerializeField] private Color staggerColor = new Color(0.6f, 0.3f, 1f);
        [SerializeField] private Color deadColor = new Color(0.25f, 0.25f, 0.25f);

        private NavMeshAgent agent;
        private Health health;
        private Targetable targetable;
        private Renderer rend;
        private Color baseColor;
        private Transform player;
        private Health playerHealth;
        private State state = State.Idle;
        private float timer;
        private float baseSpeed;
        private float slowMultiplier = 1f;
        private float slowTimer;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            targetable = GetComponent<Targetable>();
            rend = GetComponentInChildren<Renderer>();
            if (rend != null) baseColor = rend.material.color;
            baseSpeed = agent.speed;

            health.team = Team.Enemy;
            health.Died += OnDied;
        }

        private void Start()
        {
            // Snap onto the NavMesh if we were placed slightly off it.
            if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas))
                agent.Warp(hit.position);
        }

        private void Update()
        {
            if (state == State.Dead) return;

            if (slowTimer > 0f)
            {
                slowTimer -= Time.deltaTime;
                if (slowTimer <= 0f) slowMultiplier = 1f;
            }
            agent.speed = baseSpeed * slowMultiplier;

            if (player == null) FindPlayer();

            if (health.IsStaggered && state != State.Staggered)
            {
                state = State.Staggered;
                Stop();
            }

            var hasTarget = player != null && playerHealth != null && !playerHealth.IsDead;
            var dist = hasTarget ? FlatDistance(player.position) : float.MaxValue;

            switch (state)
            {
                case State.Idle:
                    Stop();
                    if (hasTarget && dist <= detectionRange) state = State.Chase;
                    break;

                case State.Chase:
                    if (!hasTarget || dist > detectionRange * 1.5f)
                    {
                        state = State.Idle;
                        break;
                    }
                    if (dist <= attackRange)
                    {
                        Stop();
                        state = State.Windup;
                        timer = windupTime;
                        break;
                    }
                    if (agent.isOnNavMesh)
                    {
                        agent.isStopped = false;
                        agent.SetDestination(player.position);
                    }
                    break;

                case State.Windup:
                    if (hasTarget) FaceTowards(player.position);
                    timer -= Time.deltaTime * slowMultiplier;
                    if (timer <= 0f)
                    {
                        Strike();
                        state = State.Recover;
                        timer = recoverTime;
                    }
                    break;

                case State.Recover:
                    timer -= Time.deltaTime * slowMultiplier;
                    if (timer <= 0f) state = State.Chase;
                    break;

                case State.Staggered:
                    if (!health.IsStaggered) state = State.Chase;
                    break;
            }

            UpdateColor();
        }

        public void ApplySlow(float multiplier, float duration)
        {
            slowMultiplier = Mathf.Min(slowMultiplier, multiplier);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        private void Strike()
        {
            var center = transform.position + transform.forward * attackReach;
            var dmg = DamageInfo.Create(attackDamage, attackStagger, gameObject, Team.Enemy);
            HitDetector.Sphere(center, attackRadius, dmg);
            HitDetector.DebugFlash(center, attackRadius, telegraphColor, 0.1f);
        }

        private void UpdateColor()
        {
            if (rend == null || health.IsFlashing) return;

            switch (state)
            {
                case State.Windup:
                    rend.material.color = Color.Lerp(baseColor, telegraphColor, 1f - timer / windupTime);
                    break;
                case State.Staggered:
                    rend.material.color = staggerColor;
                    break;
                default:
                    rend.material.color = baseColor;
                    break;
            }
        }

        private void OnDied()
        {
            state = State.Dead;
            Stop();
            agent.enabled = false;
            targetable.enabled = false;
            if (rend != null) rend.material.color = deadColor;
            transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
            transform.position += Vector3.down * 0.5f;
            Destroy(gameObject, 3f);
        }

        private void Stop()
        {
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }

        private void FaceTowards(Vector3 position)
        {
            var dir = position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir),
                turnSpeed * Time.deltaTime);
        }

        private float FlatDistance(Vector3 position)
        {
            var d = position - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        private void FindPlayer()
        {
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go == null) return;
            player = go.transform;
            playerHealth = go.GetComponent<Health>();
        }
    }
}
