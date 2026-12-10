using Unity.AI.Navigation;
using UnityEngine;

namespace RegressionProtocol.World
{
    /// <summary>
    /// Builds the NavMesh when the scene loads, before enemies wake up.
    /// Good for prototypes and generated gate layouts. Hand-built levels can bake in the editor instead.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(NavMeshSurface))]
    public class RuntimeNavMeshBaker : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<NavMeshSurface>().BuildNavMesh();
        }
    }
}
