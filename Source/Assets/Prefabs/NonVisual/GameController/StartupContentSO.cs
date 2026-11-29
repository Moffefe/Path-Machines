using UnityEngine;



namespace CrazePath
{
    /// <summary>Contains the inactive runtime hierarchy loaded after the built-in splash has appeared.</summary>
    [CreateAssetMenu(fileName = "StartupContent", menuName = "Path Machines/Startup Content")]
    public sealed class StartupContentSO : ScriptableObject
    {
        public GameObject RuntimeRoot => runtimeRoot;

        [Tooltip("Inactive prefab preserving the startup roots and their serialized scene references.")][SerializeField] private GameObject runtimeRoot;
    }
}
