using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;



namespace CrazePath
{
    /// <summary>Locates pool content without loading its prefab dependencies.</summary>
    [CreateAssetMenu(menuName = "Craze Path/Pool Catalog")]
    public class PoolCatalogSO : ScriptableObject
    {
        [Serializable]
        public class Group
        {
            public string set;
            [Tooltip("Empty for set-wide content such as Menu.")] public string level;
            public AssetReferenceT<PoolPrefabGroupSO> content;
        }

        public IReadOnlyList<Group> Groups => groups;

        [SerializeField] private List<Group> groups = new();



        public Group[] Find(string set, string level) => groups.Where(group => group.set == set && (string.IsNullOrEmpty(level) || group.level == level)).ToArray();

        public string GetConfigurationError()
        {
            if (groups == null || groups.Count == 0) return "No pool content groups are configured.";
            var keys = new HashSet<(string, string)>();
            foreach (Group group in groups)
            {
                if (group == null || string.IsNullOrWhiteSpace(group.set)) return "Every pool content group needs a set name.";
                if (!keys.Add((group.set, group.level ?? string.Empty))) return $"Duplicate pool content group '{group.set}/{group.level}'.";
                if (group.content == null || !group.content.RuntimeKeyIsValid()) return $"Pool content group '{group.set}/{group.level}' has no Addressable reference.";
            }
            return null;
        }
    }
}
