using System.IO;
using UnityEditor;
using UnityEngine;



namespace CrazePath.EditorTools
{
    /// <summary>Authors the shared water profile and preserves the garden river's nested prefab and atlas references.</summary>
    public static class GardenWaterComposition
    {
        private const string NormalPath = "Assets/Graphics/SurfaceMaps/Textures/Shared/WaterRippleNormal.png";
        private const string WaterPath = "Assets/Resources/Materials/FluidPalette/Water_1.mat";
        private const string RiverPath = "Assets/Prefabs/Visual/Sets/Home/Separated/Garden_2022-06-09/River_0/River_0.prefab";
        private const string FoamPath = "Assets/Prefabs/Visual/Sets/Home/Separated/Garden_2022-06-09/River_0/Material_0.mat";



        #region Public Methods
        [MenuItem("Tools/Path Machines/Garden/Apply Blue Twilight Water")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Water authoring requires Edit Mode.");
            Shader waterShader = Shader.Find("CrazePath/Flowing Water");
            Shader foamShader = Shader.Find("CrazePath/River Foam");
            if (waterShader == null || foamShader == null)
                throw new System.InvalidOperationException("The flowing-water and river-foam shaders must be imported first.");

            // Integer harmonics produce a genuinely periodic ripple field, including its derivatives.
            const int size = 256;
            var pixels = new Color32[size * size];
            Vector2[] harmonics = { new Vector2(1, 2), new Vector2(2, -1), new Vector2(3, 2), new Vector2(4, -3), new Vector2(7, 3), new Vector2(9, -4) };
            for (int y = 0; y < size; ++y)
            {
                for (int x = 0; x < size; ++x)
                {
                    Vector2 slope = Vector2.zero;
                    for (int i = 0; i < harmonics.Length; ++i)
                    {
                        Vector2 wave = harmonics[i];
                        float phase = Mathf.PI * 2f * (wave.x * x + wave.y * y) / size + i * 1.73f;
                        slope += wave.normalized * (Mathf.Cos(phase) * 0.32f / (1f + i * 0.4f));
                    }
                    Vector3 normal = new Vector3(-slope.x, -slope.y, 1f).normalized;
                    pixels[y * size + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply();
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(NormalPath));
                File.WriteAllBytes(NormalPath, texture.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(NormalPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(NormalPath);
            importer.textureType = TextureImporterType.NormalMap;
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.isReadable = false;
            importer.maxTextureSize = size;
            importer.SaveAndReimport();

            Material water = AssetDatabase.LoadAssetAtPath<Material>(WaterPath);
            water.shader = waterShader;
            water.shaderKeywords = System.Array.Empty<string>();
            water.renderQueue = 3000;
            water.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath));
            water.SetColor("_Color", new Color(0.018f, 0.13f, 0.21f, 1f));
            water.SetColor("_ShallowColor", new Color(0.12f, 0.29f, 0.31f, 1f));
            water.SetColor("_FoamColor", new Color(0.48f, 0.65f, 0.7f, 1f));
            water.SetColor("_Reflectivity", new Color(0.04f, 0.04f, 0.04f, 1f));
            water.SetVector("_FlowDirection", new Vector4(0.94f, 0.34f, 0f, 0f));
            water.SetFloat("_NormalStrength", 0.32f);
            water.SetFloat("_WaveScale", 0.22f);
            water.SetFloat("_FlowSpeed", 0.12f);
            water.SetFloat("_Smoothness", 0.88f);
            water.SetFloat("_Opacity", 0.94f);
            water.SetFloat("_DepthDistance", 0.85f);
            water.SetFloat("_ShoreFade", 0.16f);
            water.SetFloat("_FoamWidth", 0.28f);
            water.SetFloat("_FoamStrength", 0.14f);
            water.SetFloat("_PlanarDistortion", 0.22f);
            water.SetFloat("_WaterDepthAvailable", 0f);
            water.SetFloat("_PlanarReflectionEnabled", 0f);
            EditorUtility.SetDirty(water);
            AssetDatabase.SaveAssetIfDirty(water);

            Material foam = AssetDatabase.LoadAssetAtPath<Material>(FoamPath);
            foam.shader = foamShader;
            foam.shaderKeywords = System.Array.Empty<string>();
            foam.renderQueue = 3005;
            foam.SetColor("_Color0", new Color(0.48f, 0.65f, 0.7f, 0.28f));
            foam.SetFloat("_Cutoff", 0.32f);
            foam.SetFloat("_Feather", 0.22f);
            foam.SetFloat("_HorizontalSpeed", 0.1f);
            foam.SetFloat("_BSpeed", 0.04f);
            EditorUtility.SetDirty(foam);
            AssetDatabase.SaveAssetIfDirty(foam);

            foreach (string path in new[] { RiverPath, "Assets/Prefabs/Visual/Sets/Home/Garden/Decorations/_W_6/GardenDecoration_W_6.prefab", "Assets/Prefabs/Visual/Sets/Home/Garden/Obstacles/_VS_O_0/GardenObstacle_VS_O_0.prefab" })
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (System.Array.IndexOf(renderer.sharedMaterials, water) < 0)
                            continue;
                        renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Simple;
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        if (renderer.GetComponent<FlowingWaterSurface>() == null)
                            renderer.gameObject.AddComponent<FlowingWaterSurface>();
                        // Only the flat river qualifies; small water-filled containers retain probe reflections.
                        if (path == RiverPath)
                        {
                            var planar = renderer.GetComponent<PlanarReflectionSurface>();
                            if (planar == null)
                                planar = renderer.gameObject.AddComponent<PlanarReflectionSurface>();
                            var serialized = new SerializedObject(planar);
                            serialized.FindProperty("localPoint").vector3Value = renderer.GetComponent<MeshFilter>().sharedMesh.bounds.center;
                            serialized.FindProperty("localNormal").vector3Value = renderer.transform.localToWorldMatrix.transpose.MultiplyVector(Vector3.up).normalized;
                            serialized.FindProperty("priority").intValue = -2;
                            serialized.FindProperty("roughSurface").boolValue = true;
                            serialized.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log("Shared water and foam updated. River reflections reuse the existing two-capture desktop budget; mobile retains probe reflections. Source atlases and material GUIDs preserved.");
        }
        #endregion
    }
}
