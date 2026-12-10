using System.Collections.Generic;
using UnityEngine;

namespace RegressionProtocol.Combat
{
    /// <summary>
    /// Hit checks without animation events or hitbox colliders. Attacks call Sphere() on their
    /// active frame. Works with the placeholder capsules now and real animations later.
    /// </summary>
    public static class HitDetector
    {
        private static readonly HashSet<Health> HitThisCall = new HashSet<Health>();

        /// <param name="alreadyHit">Optional set shared across calls so a multi-frame attack hits each target once.</param>
        /// <param name="results">Optional list that receives every Health that was hit.</param>
        public static int Sphere(Vector3 center, float radius, DamageInfo info,
            HashSet<Health> alreadyHit = null, List<Health> results = null)
        {
            HitThisCall.Clear();
            var colliders = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore);
            var hits = 0;

            foreach (var col in colliders)
            {
                var health = col.GetComponentInParent<Health>();
                if (health == null || health.IsDead) continue;
                if (health.team == info.SourceTeam) continue;
                if (!HitThisCall.Add(health)) continue;
                if (alreadyHit != null && !alreadyHit.Add(health)) continue;

                var hit = info;
                hit.Point = col.bounds.ClosestPoint(center);
                var dir = health.transform.position - center;
                dir.y = 0f;
                hit.Direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;

                if (health.TakeDamage(hit))
                {
                    hits++;
                    results?.Add(health);
                }
            }

            return hits;
        }

        /// <summary>Spawns a short-lived sphere so you can see where an attack landed.</summary>
        public static void DebugFlash(Vector3 center, float radius, Color color, float duration = 0.12f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "HitFlash";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = center;
            go.transform.localScale = Vector3.one * radius * 2f;
            var rend = go.GetComponent<Renderer>();
            rend.material.color = color;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.Destroy(go, duration);
        }
    }
}
