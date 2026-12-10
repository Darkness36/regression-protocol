using UnityEngine;

namespace RegressionProtocol.Combat
{
    public enum Team
    {
        Player,
        Enemy,
        Neutral
    }

    /// <summary>One hit of damage. Built by attackers, filtered by the defender (block, parry, dodge).</summary>
    public struct DamageInfo
    {
        public float Amount;
        public float StaggerDamage;
        public Vector3 Point;
        public Vector3 Direction;   // attacker toward defender, flattened
        public GameObject Source;
        public Team SourceTeam;
        public bool Unblockable;

        public static DamageInfo Create(float amount, float stagger, GameObject source, Team team)
        {
            return new DamageInfo
            {
                Amount = amount,
                StaggerDamage = stagger,
                Source = source,
                SourceTeam = team
            };
        }
    }
}
