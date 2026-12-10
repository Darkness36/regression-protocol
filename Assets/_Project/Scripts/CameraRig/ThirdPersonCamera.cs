using UnityEngine;
using RegressionProtocol.Combat;
using RegressionProtocol.DebugTools;
using RegressionProtocol.Player;

namespace RegressionProtocol.CameraRig
{
    /// <summary>
    /// Over-the-shoulder orbit camera with lock-on framing and wall collision.
    /// Kept as plain code for the prototype; it can be swapped for a Cinemachine rig later
    /// without touching gameplay, since movement only reads the camera's forward vector.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private LockOnSystem lockOn;

        [Header("Framing")]
        [SerializeField] private float distance = 5f;
        [SerializeField] private float pivotHeight = 0.9f;
        [SerializeField] private float shoulderOffset = 0.5f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private float followSharpness = 20f;

        [Header("Lock-on")]
        [SerializeField] private float lockYawSharpness = 8f;
        [SerializeField] private float lockPitch = 15f;

        [Header("Collision")]
        [SerializeField] private float collisionRadius = 0.25f;

        private float yaw;
        private float pitch = 15f;
        private Vector3 smoothedPivot;

        public void Setup(Transform followTarget, PlayerInputReader reader, LockOnSystem lockOnSystem)
        {
            target = followTarget;
            input = reader;
            lockOn = lockOnSystem;
        }

        private void Start()
        {
            if (target != null)
            {
                yaw = target.eulerAngles.y;
                smoothedPivot = target.position + Vector3.up * pivotHeight;
            }
        }

        private void Update()
        {
            // Lock the cursor during play, free it while the debug console is open.
            var consoleOpen = DebugConsole.Instance != null && DebugConsole.Instance.IsOpen;
            Cursor.lockState = consoleOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = consoleOpen;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            var dt = Time.unscaledDeltaTime;
            var desiredPivot = target.position + Vector3.up * pivotHeight;
            smoothedPivot = Vector3.Lerp(smoothedPivot, desiredPivot, 1f - Mathf.Exp(-followSharpness * dt));

            var lockTarget = lockOn != null ? lockOn.Current : null;
            if (lockTarget != null && lockTarget.IsValid)
            {
                var to = lockTarget.LockPoint - smoothedPivot;
                var desiredYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                yaw = Mathf.LerpAngle(yaw, desiredYaw, 1f - Mathf.Exp(-lockYawSharpness * dt));
                pitch = Mathf.Lerp(pitch, lockPitch, 1f - Mathf.Exp(-4f * dt));
            }
            else if (input != null)
            {
                yaw += input.Look.x;
                pitch -= input.Look.y;
            }

            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            var pivot = smoothedPivot + rotation * Vector3.right * shoulderOffset;
            var back = rotation * Vector3.back;
            var finalDistance = distance;

            // Pull the camera in when a wall is behind it. Ignore anything with Health (player, enemies).
            var hits = Physics.SphereCastAll(pivot, collisionRadius, back, distance, ~0, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                if (hit.collider.GetComponentInParent<Health>() != null) continue;
                if (hit.distance > 0f && hit.distance < finalDistance) finalDistance = hit.distance;
            }

            transform.position = pivot + back * finalDistance;
            transform.rotation = rotation;
        }
    }
}
