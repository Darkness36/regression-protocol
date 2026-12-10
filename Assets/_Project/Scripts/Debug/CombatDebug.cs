using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using RegressionProtocol.Combat;

namespace RegressionProtocol.DebugTools
{
    /// <summary>Combat test commands: spawn and clear enemies.</summary>
    public class CombatDebug : MonoBehaviour
    {
        public GameObject enemyPrefab;

        private void Start()
        {
            DebugCommands.Register("spawn", "spawn [count] : spawn enemies in front of the player", args =>
            {
                if (enemyPrefab == null) return "No enemy prefab assigned on CombatDebug.";

                var count = 1;
                if (args.Length > 0) int.TryParse(args[0], out count);
                count = Mathf.Clamp(count, 1, 30);

                for (var i = 0; i < count; i++)
                {
                    var angle = (i - (count - 1) / 2f) * 25f;
                    var dir = Quaternion.Euler(0f, angle, 0f) * transform.forward;
                    var pos = transform.position + dir * 8f;
                    if (NavMesh.SamplePosition(pos, out var hit, 4f, NavMesh.AllAreas)) pos = hit.position + Vector3.up;
                    var enemy = Instantiate(enemyPrefab, pos, Quaternion.LookRotation(-dir));
                    enemy.name = $"{enemyPrefab.name} {i + 1}";
                }

                return $"Spawned {count}.";
            });

            DebugCommands.Register("killall", "killall : kill every enemy", _ =>
            {
                var enemies = Targetable.All
                    .Where(t => t != null && t.Health != null && t.Health.team == Team.Enemy && !t.Health.IsDead)
                    .Select(t => t.Health)
                    .ToList();

                foreach (var h in enemies)
                    h.TakeDamage(DamageInfo.Create(99999f, 0f, gameObject, Team.Player));

                return $"Killed {enemies.Count}.";
            });
        }
    }
}
