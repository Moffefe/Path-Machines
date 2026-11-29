#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Refreshes persistent pool catalogs and local Addressables as an explicit authoring operation.</summary>
    public static class PoolContentAuthoring
    {
        public const string CatalogPath = "Assets/Prefabs/NonVisual/PoolController/PoolCatalog.asset";
        public const string StartupPath = "Assets/Prefabs/NonVisual/GameController/Startup/StartupContent.asset";
        private const string GroupsPath = "Assets/Prefabs/NonVisual/PoolController/Groups";

        [MenuItem("Tools/Path Machines/Content/Refresh Pool Groups")]
        public static void RefreshPoolGroups()
        {
            PoolCatalogSO catalog = AssetDatabase.LoadAssetAtPath<PoolCatalogSO>(CatalogPath);
            if (catalog == null) throw new InvalidOperationException("Create and assign the pool catalog before refreshing content.");
            Refresh(catalog);
        }

        public static void Refresh(PoolCatalogSO catalog)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Refresh pool content outside Play Mode.");
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null) throw new InvalidOperationException("Addressables settings are missing.");
            if (!AssetDatabase.IsValidFolder(GroupsPath)) AssetDatabase.CreateFolder("Assets/Prefabs/NonVisual/PoolController", "Groups");

            string[] previousGroupGuids = catalog.Groups.Where(group => group?.content != null).Select(group => group.content.AssetGUID).Where(guid => !string.IsNullOrEmpty(guid)).Distinct(StringComparer.Ordinal).ToArray();
            string[] previousGroupNames = previousGroupGuids.Select(guid => settings.FindAssetEntry(guid)).Where(entry => entry != null && IsManagedPoolEntry(entry)).Select(entry => entry.parentGroup.Name).Distinct(StringComparer.Ordinal).ToArray();
            var content = new List<(string set, string level, string path)>();
            foreach (string setPath in AssetDatabase.GetSubFolders("Assets/Prefabs/Visual/Sets").OrderBy(path => path, StringComparer.Ordinal))
            {
                string set = System.IO.Path.GetFileName(setPath);
                if (set == "Common") continue;
                string[] folders = set == "Menu" ? new[] { setPath } : AssetDatabase.GetSubFolders(setPath);
                foreach (string folder in folders.Where(path => !path.Contains("Model") && !path.Contains("Separated")).OrderBy(path => path, StringComparer.Ordinal))
                {
                    GameObject[] prefabs = AssetDatabase.FindAssets("t:prefab", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Where(path => !path.Contains("Model") && !path.Contains("Separated")).OrderBy(path => path, StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
                    if (prefabs.Length == 0) continue;
                    string level = set == "Menu" ? string.Empty : System.IO.Path.GetFileName(folder);
                    string path = $"{GroupsPath}/{set}{(level.Length == 0 ? string.Empty : "_" + level)}.asset";
                    PoolPrefabGroupSO group = AssetDatabase.LoadAssetAtPath<PoolPrefabGroupSO>(path);
                    if (group == null)
                    {
                        group = ScriptableObject.CreateInstance<PoolPrefabGroupSO>();
                        AssetDatabase.CreateAsset(group, path);
                    }
                    if (group.Prefabs == null || !group.Prefabs.SequenceEqual(prefabs))
                    {
                        Undo.RecordObject(group, "Refresh Pool Content");
                        var serialized = new SerializedObject(group);
                        SerializedProperty items = serialized.FindProperty("prefabs");
                        items.arraySize = prefabs.Length;
                        for (int i = 0; i < prefabs.Length; i++) items.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
                        serialized.ApplyModifiedProperties();
                    }
                    AddressableAssetGroup addressableGroup = GetLocalGroup(settings, $"Pool {set}{(level.Length == 0 ? string.Empty : " " + level)}");
                    SetEntry(settings, path, addressableGroup, $"pool/{set}/{level}".TrimEnd('/'));
                    content.Add((set, level, path));
                }
            }

            Undo.RecordObject(catalog, "Refresh Pool Catalog");
            var serializedCatalog = new SerializedObject(catalog);
            SerializedProperty groups = serializedCatalog.FindProperty("groups");
            groups.arraySize = content.Count;
            for (int i = 0; i < content.Count; i++)
            {
                SerializedProperty item = groups.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("set").stringValue = content[i].set;
                item.FindPropertyRelative("level").stringValue = content[i].level;
                item.FindPropertyRelative("content").FindPropertyRelative("m_AssetGUID").stringValue = AssetDatabase.AssetPathToGUID(content[i].path);
            }
            serializedCatalog.ApplyModifiedProperties();

            var currentGroupGuids = new HashSet<string>(content.Select(item => AssetDatabase.AssetPathToGUID(item.path)), StringComparer.Ordinal);
            foreach (string guid in previousGroupGuids.Where(guid => !currentGroupGuids.Contains(guid)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.StartsWith(GroupsPath + "/", StringComparison.Ordinal) || AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(PoolPrefabGroupSO)) continue;
                AddressableAssetEntry entry = settings.FindAssetEntry(guid);
                AddressableAssetGroup previousGroup = entry?.parentGroup;
                if (entry != null && !IsManagedPoolEntry(entry)) continue;
                if (entry != null) settings.RemoveAssetEntry(guid);
                if (!AssetDatabase.DeleteAsset(path)) throw new InvalidOperationException($"Cannot remove obsolete generated pool content '{path}'.");
                if (previousGroup != null && previousGroup.entries.Count == 0) settings.RemoveGroup(previousGroup);
            }
            var currentGroupNames = new HashSet<string>(content.Select(item => $"Pool {item.set}{(item.level.Length == 0 ? string.Empty : " " + item.level)}"), StringComparer.Ordinal);
            foreach (string name in previousGroupNames.Where(name => !currentGroupNames.Contains(name)))
            {
                AddressableAssetGroup group = settings.FindGroup(name);
                if (group != null && group.entries.Count == 0) settings.RemoveGroup(group);
            }

            if (File.Exists(StartupPath)) SetEntry(settings, StartupPath, GetLocalGroup(settings, "Game Startup"), "startup/content");
            SetEntry(settings, "Assets/Scenes/Game.unity", GetLocalGroup(settings, "Game Scene"), "scene/Game");
            RefreshSharedDependencies(settings, content.Select(item => item.path).Concat(new[] { StartupPath, "Assets/Scenes/Game.unity" }).Where(File.Exists).ToArray());
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Validate(catalog);
        }

        [MenuItem("Tools/Path Machines/Content/Validate Pool Groups")]
        public static void ValidatePoolGroups() => Validate(AssetDatabase.LoadAssetAtPath<PoolCatalogSO>(CatalogPath));

        public static void Validate(PoolCatalogSO catalog)
        {
            string error = catalog == null ? "No pool catalog is assigned." : catalog.GetConfigurationError();
            if (error != null) throw new InvalidOperationException(error);
            var names = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (PoolCatalogSO.Group entry in catalog.Groups)
            {
                PoolPrefabGroupSO group = AssetDatabase.LoadAssetAtPath<PoolPrefabGroupSO>(AssetDatabase.GUIDToAssetPath(entry.content.AssetGUID));
                if (group == null || group.Prefabs == null || group.Prefabs.Length == 0) throw new InvalidOperationException($"Pool content '{entry.set}/{entry.level}' is missing or empty.");
                if (!names.TryGetValue(entry.set, out HashSet<string> setNames)) names.Add(entry.set, setNames = new HashSet<string>(StringComparer.Ordinal));
                foreach (GameObject prefab in group.Prefabs)
                {
                    if (prefab == null) throw new InvalidOperationException($"Pool content '{entry.set}/{entry.level}' contains a missing prefab.");
                    if (!setNames.Add(prefab.name)) throw new InvalidOperationException($"Duplicate prefab '{prefab.name}' in set '{entry.set}'.");
                }
                if (AddressableAssetSettingsDefaultObject.Settings.FindAssetEntry(entry.content.AssetGUID) == null) throw new InvalidOperationException($"Pool content '{entry.set}/{entry.level}' is not Addressable.");
            }
        }

        private static void RefreshSharedDependencies(AddressableAssetSettings settings, string[] roots)
        {
            var usages = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string root in roots)
                foreach (string path in AssetDatabase.GetDependencies(root, true).Where(path => path.StartsWith("Assets/", StringComparison.Ordinal) && path != root))
                    usages[path] = usages.TryGetValue(path, out int count) ? count + 1 : 1;

            AddressableAssetGroup sharedData = GetLocalGroup(settings, "Game Shared Data");
            AddressableAssetGroup sharedVisuals = GetLocalGroup(settings, "Game Shared Visuals");
            var desiredSharedGuids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pair in usages)
            {
                string path = pair.Key;
                string guid = AssetDatabase.AssetPathToGUID(path);
                Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
                if (type == null || typeof(MonoScript).IsAssignableFrom(type) || typeof(SceneAsset).IsAssignableFrom(type) || typeof(GameObject).IsAssignableFrom(type)) continue;
                bool isContract = typeof(ScriptableObject).IsAssignableFrom(type) && (type.Namespace?.StartsWith("CrazePath", StringComparison.Ordinal) == true || type.Namespace?.StartsWith("Obvious.Soap", StringComparison.Ordinal) == true);
                if (!isContract && pair.Value <= 1) continue;
                AddressableAssetEntry entry = settings.FindAssetEntry(guid);
                if (entry != null && !IsManagedSharedEntry(entry)) continue;
                desiredSharedGuids.Add(guid);
                SetEntry(settings, path, isContract ? sharedData : sharedVisuals, $"shared/{guid}");
            }
            foreach (AddressableAssetGroup group in new[] { sharedData, sharedVisuals })
                foreach (AddressableAssetEntry entry in group.entries.ToArray())
                    if (IsManagedSharedEntry(entry) && !desiredSharedGuids.Contains(entry.guid)) settings.RemoveAssetEntry(entry.guid);
        }

        private static bool IsManagedPoolEntry(AddressableAssetEntry entry) => entry.parentGroup != null && entry.address.StartsWith("pool/", StringComparison.Ordinal) && entry.parentGroup.Name == "Pool " + entry.address.Substring("pool/".Length).Replace('/', ' ');

        private static bool IsManagedSharedEntry(AddressableAssetEntry entry) => entry.parentGroup != null && (entry.parentGroup.Name == "Game Shared Data" || entry.parentGroup.Name == "Game Shared Visuals") && entry.address == $"shared/{entry.guid}";

        private static AddressableAssetGroup GetLocalGroup(AddressableAssetSettings settings, string name)
        {
            AddressableAssetGroup group = settings.FindGroup(name);
            if (group == null) group = settings.CreateGroup(name, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            BundledAssetGroupSchema schema = group.GetSchema<BundledAssetGroupSchema>();
            schema.BuildPath.SetVariableByName(settings, "Local.BuildPath");
            schema.LoadPath.SetVariableByName(settings, "Local.LoadPath");
            schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            schema.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
            schema.IncludeInBuild = true;
            EditorUtility.SetDirty(schema);
            return group;
        }

        private static void SetEntry(AddressableAssetSettings settings, string path, AddressableAssetGroup group, string address)
        {
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), group, false, false);
            entry.address = address;
            EditorUtility.SetDirty(group);
        }
    }
}
#endif
