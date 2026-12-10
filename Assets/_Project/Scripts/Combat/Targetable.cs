using System.Collections.Generic;
using UnityEngine;

namespace RegressionProtocol.Combat
{
    /// <summary>Marks something the player can lock on to.</summary>
    [RequireComponent(typeof(Health))]
    public class Targetable : MonoBehaviour
    {
        public static readonly List<Targetable> All = new List<Targetable>();

        [SerializeField] private string displayName = "Enemy";
        [SerializeField] private float lockPointHeight = 0.5f;

        public string DisplayName => displayName;
        public Health Health { get; private set; }
        public Vector3 LockPoint => transform.position + Vector3.up * lockPointHeight;
        public bool IsValid => this != null && isActiveAndEnabled && Health != null && !Health.IsDead;

        private void Awake()
        {
            Health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        public void SetDisplayName(string newName)
        {
            displayName = newName;
        }
    }
}
