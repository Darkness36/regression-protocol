using System.Linq;
using UnityEngine;
using RegressionProtocol.Combat;

namespace RegressionProtocol.Player
{
    /// <summary>
    /// Picks and holds a lock-on target. Toggle with the lock button, cycle with switch.
    /// When the target dies it jumps to the next valid target nearby.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public class LockOnSystem : MonoBehaviour
    {
        [SerializeField] private float range = 20f;
        [SerializeField] private float breakRange = 25f;

        public Targetable Current { get; private set; }

        private PlayerInputReader input;
        private Transform cam;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
        }

        private void Update()
        {
            if (cam == null && Camera.main != null) cam = Camera.main.transform;

            if (Current != null && !Current.IsValid)
            {
                Current = FindBest(null);
            }

            if (Current != null && Vector3.Distance(transform.position, Current.transform.position) > breakRange)
            {
                Current = null;
            }

            if (input.LockPressed)
            {
                Current = Current != null ? null : FindBest(null);
            }

            if (Current != null && input.SwitchTarget != 0)
            {
                var next = FindBySide(input.SwitchTarget);
                if (next != null) Current = next;
            }
        }

        public void Clear()
        {
            Current = null;
        }

        private Targetable FindBest(Targetable exclude)
        {
            var forward = cam != null ? cam.forward : transform.forward;
            forward.y = 0f;
            forward.Normalize();

            return Targetable.All
                .Where(t => t != exclude && t.IsValid)
                .Select(t => new { t, to = t.transform.position - transform.position })
                .Where(x => x.to.magnitude <= range)
                .Select(x =>
                {
                    var flat = x.to;
                    flat.y = 0f;
                    var angle = Vector3.Angle(forward, flat);
                    return new { x.t, score = angle + x.to.magnitude * 2f, angle };
                })
                .Where(x => x.angle < 100f)
                .OrderBy(x => x.score)
                .Select(x => x.t)
                .FirstOrDefault();
        }

        // side: +1 = to the right of the current target on screen, -1 = to the left.
        private Targetable FindBySide(int side)
        {
            if (cam == null || Current == null) return null;

            var right = cam.right;
            right.y = 0f;
            var currentOffset = Vector3.Dot(Current.transform.position - transform.position, right);

            return Targetable.All
                .Where(t => t != Current && t.IsValid)
                .Where(t => Vector3.Distance(transform.position, t.transform.position) <= range)
                .Select(t => new { t, offset = Vector3.Dot(t.transform.position - transform.position, right) - currentOffset })
                .Where(x => side > 0 ? x.offset > 0f : x.offset < 0f)
                .OrderBy(x => Mathf.Abs(x.offset))
                .Select(x => x.t)
                .FirstOrDefault();
        }
    }
}
