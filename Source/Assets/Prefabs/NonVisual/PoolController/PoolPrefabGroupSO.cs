using UnityEngine;



namespace CrazePath
{
    /// <summary>Owns the prefab dependencies loaded together for one pool content group.</summary>
    [CreateAssetMenu(menuName = "Craze Path/Pool Prefab Group")]
    public class PoolPrefabGroupSO : ScriptableObject
    {
        public GameObject[] Prefabs => prefabs;

        [SerializeField] private GameObject[] prefabs;
    }
}
