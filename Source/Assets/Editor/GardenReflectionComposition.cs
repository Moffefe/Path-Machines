using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath.EditorTools
{
    /// <summary>Reuses the basement's filtered planar reflections for the garden's damp ground.</summary>
    public static class GardenReflectionComposition
    {
        #region Public Methods
        [MenuItem("Tools/Path Machines/Garden/Apply Stable Ground Reflections")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Reflection authoring requires Edit Mode.");

            int surfaces = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { GardenLightingComposition.Garden }).Select(AssetDatabase.GUIDToAssetPath))
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset.GetComponentsInChildren<Renderer>(true).Any(IsDampGround))
                    continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    // A common dominant ground plane keeps lanes, banks and relief in one capture group.
                    // The river retains the second group at its authored water height.
                    Vector3 point = root.transform.position;
                    Vector3 normal = root.transform.up;
                    foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true).Where(IsDampGround))
                    {
                        PlanarReflectionSurface surface = renderer.GetComponent<PlanarReflectionSurface>();
                        if (surface == null)
                            surface = renderer.gameObject.AddComponent<PlanarReflectionSurface>();
                        var serialized = new SerializedObject(surface);
                        serialized.FindProperty("localPoint").vector3Value = renderer.transform.InverseTransformPoint(point);
                        serialized.FindProperty("localNormal").vector3Value = renderer.transform.localToWorldMatrix.transpose.MultiplyVector(normal).normalized;
                        serialized.FindProperty("priority").intValue = -1;
                        serialized.FindProperty("roughSurface").boolValue = true;
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                        ++surfaces;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log($"Garden stable reflections: {surfaces} damp ground renderers. Shared planar capture budget and material atlases preserved.");
        }
        #endregion

        private static bool IsDampGround(Renderer renderer)
        {
            return renderer is MeshRenderer && renderer.sharedMaterials.Any(material => material != null
                && AssetDatabase.GetAssetPath(material).StartsWith(GardenLightingComposition.Materials + "/")
                && material.HasProperty("_Dampness")
                && (material.GetFloat("_Dampness") > 0f || material.GetFloat("_Wetness") > 0f));
        }
    }
}
