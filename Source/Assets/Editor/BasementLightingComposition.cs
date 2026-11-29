using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath.EditorTools
{
    /// <summary>
    /// Applies the basement lighting composition and material response while preserving the painted atlases.
    /// The recipe is repeatable and retains only lighting associated with authored scene sources.
    /// </summary>
    public static class BasementLightingComposition
    {
        private const string Floors = "Assets/Prefabs/Visual/Sets/Home/Basement/Floors";
        private const string Basement = "Assets/Prefabs/Visual/Sets/Home/Basement";
        private const string Materials = "Assets/Graphics/BasementLighting/Surfaces/Materials";



        #region Public Methods
        [MenuItem("Tools/Path Machines/Basement/Apply Lighting Composition")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Apply the basement composition outside Play Mode.");

            foreach (string path in AssetDatabase.FindAssets("t:Material", new[] { Materials }).Select(AssetDatabase.GUIDToAssetPath))
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material.shader.name != "CrazePath/Basement MatCap")
                    continue;

                BasementSurfaceMaps.Result propMaps;
                if (BasementPropSurfaceMaps.IsMaterialSupported(material) && BasementSurfaceMaps.TryGetMaps(material.mainTexture as Texture2D, out propMaps))
                {
                    BasementPropSurfaceMaps.ApplyToMaterial(material, propMaps);
                    AssetDatabase.SaveAssetIfDirty(material);
                    continue;
                }
                bool isStone = material.name.StartsWith("Stone_");
                bool isFloor = isStone && material.GetFloat("_AtlasSurfaceStrength") > 0.5f && !BasementPropSurfaceMaps.IsSupported(material.mainTexture as Texture2D);
                bool isWood = material.name.StartsWith("Wood_");
                bool isMetal = material.name.StartsWith("Metal_");
                if (isFloor)
                {
                    material.SetColor("_Color", material.name.Contains("oMapBricks") ? new Color(0.24f, 0.15f, 0.13f) : new Color(0.68f, 0.68f, 0.68f));
                    material.SetFloat("_Dampness", 0.55f);
                    material.SetFloat("_Wetness", 1f);
                    material.SetFloat("_WetThreshold", 0.42f);
                    material.SetFloat("_PuddleEdgeSoftness", 0.08f);
                    material.SetFloat("_WetSmoothness", 0.88f);
                    material.SetFloat("_WetDarkening", 0.74f);
                    material.SetFloat("_PuddleDarkening", 0.64f);
                    material.SetFloat("_Smoothness", 0.42f);
                    material.SetFloat("_SmoothnessVariation", 0.25f);
                    material.SetFloat("_AtlasReliefStrength", 1.35f);
                    material.SetFloat("_DetailNormalStrength", 0.32f);
                    material.SetFloat("_WetNormalFlattening", 0.94f);
                    material.SetFloat("_WetHighlightFiltering", 0.25f);
                    material.SetFloat("_PlanarRoughnessBlur", 6f);
                    material.SetFloat("_MetalSmoothness", 0.64f);
                    material.SetColor("_MetalReflectivity", new Color(0.22f, 0.25f, 0.28f));
                    material.SetFloat("_MetalDiffuseStrength", 0.82f);
                    material.SetFloat("_MetalDetailNormalStrength", 0.07f);
                    // The authored packed map distinguishes metal bars from stone by roughness.
                    // Its reflection channel suppresses drain openings, so slots never become a glossy pane.
                    Texture2D packed = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                    try
                    {
                        string packedPath = AssetDatabase.GetAssetPath(material.GetTexture("_AtlasSurfaceMap"));
                        packed.LoadImage(File.ReadAllBytes(packedPath));
                        Color[] pixels = packed.GetPixels();
                        float maximumMask = 0f;
                        for (int i = 0; i < pixels.Length; ++i)
                        {
                            float mask = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.43f, 0.55f, pixels[i].g))) * pixels[i].b;
                            maximumMask = Mathf.Max(maximumMask, mask);
                            pixels[i] = new Color(mask, mask, mask, 1f);
                        }
                        bool hasMetal = maximumMask > 0.05f;
                        material.SetFloat("_MetalMaskStrength", hasMetal ? 1f : 0f);
                        if (hasMetal)
                        {
                            string directory = "Assets/Graphics/BasementLighting/Surfaces/MetalMasks";
                            Directory.CreateDirectory(directory);
                            string maskPath = directory + "/" + material.name + "_Metal.png";
                            packed.SetPixels(pixels);
                            packed.Apply(false, false);
                            byte[] bytes = packed.EncodeToPNG();
                            bool hasChanged = !File.Exists(maskPath) || !File.ReadAllBytes(maskPath).SequenceEqual(bytes);
                            if (hasChanged)
                            {
                                File.WriteAllBytes(maskPath, bytes);
                                AssetDatabase.ImportAsset(maskPath, ImportAssetOptions.ForceSynchronousImport);
                            }
                            var importer = (TextureImporter)AssetImporter.GetAtPath(maskPath);
                            importer.textureType = TextureImporterType.Default;
                            importer.sRGBTexture = false;
                            importer.alphaSource = TextureImporterAlphaSource.None;
                            importer.mipmapEnabled = true;
                            importer.wrapMode = TextureWrapMode.Clamp;
                            importer.filterMode = FilterMode.Trilinear;
                            importer.textureCompression = TextureImporterCompression.Uncompressed;
                            importer.anisoLevel = 4;
                            importer.SaveAndReimport();
                            material.SetTexture("_MetalMask", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
                        }
                    }
                    finally
                    {
                        Object.DestroyImmediate(packed);
                    }

                }
                else if (isStone)
                {
                    material.SetFloat("_Wetness", 0.35f);
                    material.SetFloat("_WetSmoothness", 0.66f);
                    material.SetFloat("_WetDarkening", 0.9f);
                    material.SetFloat("_DetailNormalStrength", 0.32f);
                }
                else if (isWood)
                {
                    bool isBook = material.name.Contains("mixBook0");
                    material.SetFloat("_Smoothness", isBook ? 0.26f : 0.38f);
                    material.SetFloat("_SmoothnessVariation", 0.28f);
                    material.SetFloat("_DetailNormalStrength", 0.18f);
                    material.SetFloat("_Wetness", 0f);
                    material.SetColor("_Reflectivity", new Color(0.045f, 0.045f, 0.045f));
                }
                else if (isMetal)
                {
                    material.SetFloat("_Smoothness", 0.56f);
                    material.SetFloat("_SmoothnessVariation", 0.28f);
                    material.SetFloat("_DetailNormalStrength", 0.1f);
                    material.SetColor("_Reflectivity", new Color(0.24f, 0.27f, 0.3f));
                }
                if (isStone || isWood || isMetal)
                {
                    EditorUtility.SetDirty(material);
                    AssetDatabase.SaveAssetIfDirty(material);
                }
            }

            int floorCount = 0;
            int warmCount = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { Basement }).Select(AssetDatabase.GUIDToAssetPath))
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                bool isFloor = path.StartsWith(Floors + "/");
                bool hasWarmSpill = asset.GetComponentsInChildren<Light>(true).Any(l => l.name == "Accent Light" && l.color.r > 0.9f && l.color.b < 0.4f);
                if (!isFloor && !hasWarmSpill)
                    continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (isFloor)
                    {
                        Transform extraFill = root.transform.Find("Cool Road Fill");
                        if (extraFill != null)
                            Object.DestroyImmediate(extraFill.gameObject);
                        Light window = root.GetComponentsInChildren<Light>(true).First(l => l.name == "Cool Overhead Light");
                        window.spotAngle = 54f;
                        window.innerSpotAngle = 24f;
                        ++floorCount;
                    }
                    foreach (Light light in root.GetComponentsInChildren<Light>(true))
                    {
                        bool isWarmSpill = light.name == "Accent Light" && light.color.r > 0.9f && light.color.b < 0.4f;
                        if (!isWarmSpill)
                            continue;

                        bool isFurnace = path.Contains("/_W_4/") || path.Contains("/_W_100/");
                        light.color = isFurnace ? new Color(1f, 0.56f, 0.21f) : new Color(1f, 0.48f, 0.16f);
                        light.intensity = isFurnace ? 4.5f : 7.5f;
                        light.range = 9.5f;
                        if (isFurnace)
                        {
                            Vector3 position = light.transform.localPosition;
                            position.y = 3.2f;
                            light.transform.localPosition = position;
                        }
                        ++warmCount;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            Debug.Log("Basement composition applied: " + floorCount + " floor prefabs without artificial road fill, " + warmCount + " broad warm sources and updated surface materials; shared rendering comes from the visual environment profile.");
        }
        #endregion
    }
}
