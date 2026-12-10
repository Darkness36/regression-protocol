using UnityEngine;

namespace RegressionProtocol.Combat
{
    /// <summary>Simple moving hit sphere with optional homing. Created in code, no prefab needed.</summary>
    public class Projectile : MonoBehaviour
    {
        private DamageInfo damage;
        private Vector3 direction;
        private float speed;
        private float radius;
        private float life = 3f;
        private Transform homingTarget;
        private float homingStrength;

        public static Projectile Spawn(Vector3 position, Vector3 direction, float speed, float radius,
            DamageInfo damage, Color color, Transform homingTarget = null, float homingStrength = 4f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Projectile";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = position;
            go.transform.localScale = Vector3.one * radius * 2f;
            go.GetComponent<Renderer>().material.color = color;

            var p = go.AddComponent<Projectile>();
            p.damage = damage;
            p.direction = direction.normalized;
            p.speed = speed;
            p.radius = radius;
            p.homingTarget = homingTarget;
            p.homingStrength = homingStrength;
            return p;
        }

        private void Update()
        {
            var dt = Time.deltaTime;

            life -= dt;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (homingTarget != null)
            {
                var toTarget = (homingTarget.position + Vector3.up * 0.5f - transform.position).normalized;
                direction = Vector3.RotateTowards(direction, toTarget, homingStrength * dt, 0f);
            }

            transform.position += direction * speed * dt;

            foreach (var col in Physics.OverlapSphere(transform.position, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var health = col.GetComponentInParent<Health>();
                if (health != null)
                {
                    if (health.team == damage.SourceTeam || health.IsDead) continue;
                    var hit = damage;
                    hit.Point = transform.position;
                    hit.Direction = direction;
                    health.TakeDamage(hit);
                }

                // Hit a target or a wall: either way the projectile is done.
                HitDetector.DebugFlash(transform.position, radius * 2f, GetComponent<Renderer>().material.color);
                Destroy(gameObject);
                return;
            }
        }
    }
}
