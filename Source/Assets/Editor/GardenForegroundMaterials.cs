using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath.EditorTools
{
    /// <summary>Completes the garden foreground by upgrading shared materials and complete source atlases in place.</summary>
    public static class GardenForegroundMaterials
    {
        private const string SharedTextures = "Assets/Graphics/SurfaceMaps/Textures/Shared";
        private const string PolygonMetal = "Assets/ThirdParty/PolygonFarm/Textures/PolygonFarm_Texture_Metallic.tga";
        private const string DetailTextures = "Assets/Graphics/BasementLighting/Surfaces/Textures/";
        private static readonly string[] Atlases = { "mixMushroom01", "mixMushroom02", "mixMushroom03", "mixAnanas", "mixDynia", "mixPomidor", "mixWinogrona", "mixWozek", "mixPole_0", "mixAxle_0", "mixButton_0", "mixBarrier_0", "mixItem_0", "mixItem_2", "mixItem_5", "mixGrill", "mixCCTV_0", "mixKonewka", "PolygonFarm_Texture_01_A", "PolygonFarm_Texture_02_A", "PolygonFarm_Texture_03_A", "PolygonFarm_Texture_04_A" };
        private static readonly string[] PaletteMaterials = { "Assets/Resources/Materials/MetalPalette/MetalWhite.mat", "Assets/Resources/Materials/MetalPalette/MetalWhite_1.mat", "Assets/Resources/Materials/MetalPalette/MetalYellow.mat", "Assets/Resources/Materials/MetalPalette/MetalYellow_1.mat", "Assets/Resources/Materials/StandardPalette/Black_2.mat", "Assets/Resources/Materials/StandardPalette/Black_3.mat" };



        #region Public Methods
        [MenuItem("Tools/Path Machines/Garden/Complete Shared Foreground Materials")]
        public static void Apply()
        {
            AtlasSurfaceMaps.ValidateGeneration(1f);
            Material[] materials = AssetDatabase.FindAssets("t:Prefab", new[] { GardenLightingComposition.Garden }).Select(AssetDatabase.GUIDToAssetPath).SelectMany(path => AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Renderer>(true)).SelectMany(renderer => renderer.sharedMaterials).Where(material => material != null && material.HasProperty("_MainTex") && material.GetTexture("_MainTex") is Texture2D texture && Atlases.Contains(texture.name)).Distinct().ToArray();
            var generated = new Dictionary<Texture2D, AtlasSurfaceMaps.Result>();
            foreach (Material material in materials)
            {
                var source = (Texture2D)material.GetTexture("_MainTex");
                if (!generated.ContainsKey(source))
                {
                    AuthorRecipe(source);
                    AtlasSurfaceMaps.Result maps = AtlasSurfaceMaps.GenerateTexture(source);
                    foreach (string path in new[] { maps.NormalPath, maps.SurfacePath, maps.MetalPath })
                    {
                        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                        int maximum = Mathf.Min(1024, Mathf.NextPowerOfTwo(Mathf.Max(source.width, source.height)));
                        if (importer.maxTextureSize == maximum)
                            continue;
                        importer.maxTextureSize = maximum;
                        importer.SaveAndReimport();
                    }
                    generated.Add(source, maps);
                    Debug.Log("Foreground atlas complete: " + source.name);
                }
                bool wasUnlit = material.shader.name == "Custom/Unlit/Color-Base";
                AtlasSurfaceMaps.UpgradeMaterial(material);
                ApplySurface(material, generated[source], wasUnlit);
            }

            Texture2D white = AssetDatabase.LoadAssetAtPath<Texture2D>(SharedTextures + "/White.png");
            if (white == null)
                white = AtlasSurfaceMaps.WriteInputMap(SharedTextures + "/White.png", 4, 4, Enumerable.Repeat(new Color32(255, 255, 255, 255), 16).ToArray(), TextureWrapMode.Repeat, 32);
            foreach (string path in PaletteMaterials)
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                AtlasSurfaceMaps.UpgradeMaterial(material, white);
                bool isMetal = path.Contains("/MetalPalette/");
                material.SetFloat("_AtlasSurfaceStrength", 0f);
                // These color-only palettes encode their authored body color in the MatCap as well as the tint.
                material.SetFloat("_MatCapStrength", 1f);
                material.SetFloat("_Smoothness", isMetal ? 0.48f : 0.28f);
                material.SetColor("_Reflectivity", isMetal ? new Color(0.38f, 0.4f, 0.43f) : new Color(0.04f, 0.04f, 0.04f));
                material.SetTexture("_DetailNormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(DetailTextures + "StoneDetailNormal.png"));
                material.SetFloat("_DetailNormalStrength", isMetal ? 0.055f : 0.025f);
                material.SetFloat("_DetailScale", 2f);
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            ApplyWater();
            Debug.Log($"Foreground complete: {generated.Count} complete atlases, {materials.Length} shared atlas materials, {PaletteMaterials.Length} palette materials and water/foam. No prefab references replaced.");
        }
        #endregion

        private static void AuthorRecipe(Texture2D source)
        {
            bool isPolygon = source.name.StartsWith("PolygonFarm_");
            bool isOrganic = source.name.StartsWith("mixMushroom") || source.name == "mixAnanas" || source.name == "mixDynia" || source.name == "mixPomidor" || source.name == "mixWinogrona";
            var recipe = new AtlasReliefRecipe
            {
                SurfaceKind = isPolygon ? AtlasSurfaceKind.MixedMetal : isOrganic ? AtlasSurfaceKind.Foliage : source.name == "mixWozek" || source.name == "mixPole_0" ? AtlasSurfaceKind.Wood : AtlasSurfaceKind.Generic,
                Mode = AtlasReliefMode.Hybrid,
                ColorStrength = isPolygon ? 0.55f : isOrganic ? 0.65f : 1f,
                GeneratedStrength = isPolygon ? 0.08f : isOrganic ? 0.06f : 0.12f,
                FeatureSize = 6f,
                Seed = 2741,
                FillFlatAreasOnly = true
            };
            Texture2D image = AtlasSurfaceMaps.ReadTexture(source);
            Texture2D metallicImage = isPolygon ? AtlasSurfaceMaps.ReadTexture(AssetDatabase.LoadAssetAtPath<Texture2D>(PolygonMetal)) : null;
            try
            {
                Color[] colors = image.GetPixels();
                Color32[] metallicPixels = metallicImage == null ? null : metallicImage.GetPixels32();
                var roughness = new Color32[colors.Length];
                var metal = new Color32[colors.Length];
                for (int y = 0; y < image.height; ++y)
                    for (int x = 0; x < image.width; ++x)
                    {
                        int i = y * image.width + x;
                        Color color = colors[i];
                        float green = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.015f, 0.1f, color.g - Mathf.Max(color.r, color.b)));
                        float metallic = metallicImage == null ? 0f : metallicPixels[(y * metallicImage.height / image.height) * metallicImage.width + x * metallicImage.width / image.width].r / 255f;
                        float dry = isOrganic ? source.name.StartsWith("mixMushroom") ? 0.64f : 0.52f : source.name == "mixWozek" || source.name == "mixPole_0" ? 0.72f : 0.62f;
                        float value = Mathf.Lerp(Mathf.Lerp(dry, 0.84f, green), 0.38f, metallic);
                        roughness[i] = new Color(value, value, value, 1f);
                        metal[i] = new Color(metallic, metallic, metallic, 1f);
                    }
                string folder = AtlasSurfaceMaps.GetMapsFolder(source);
                recipe.RoughnessOverride = AtlasSurfaceMaps.WriteInputMap(folder + "/ForegroundRoughness.png", image.width, image.height, roughness, source.wrapMode, Mathf.Min(1024, source.width));
                recipe.MetalMask = isPolygon ? AtlasSurfaceMaps.WriteInputMap(folder + "/ForegroundMetal.png", image.width, image.height, metal, source.wrapMode, Mathf.Min(1024, source.width)) : null;
            }
            finally
            {
                Object.DestroyImmediate(image);
                if (metallicImage != null) Object.DestroyImmediate(metallicImage);
            }
            AtlasReliefProfiles.Save(source, recipe);
        }

        private static void ApplySurface(Material material, AtlasSurfaceMaps.Result maps, bool wasUnlit)
        {
            bool isPolygon = maps.Source.name.StartsWith("PolygonFarm_");
            bool isMetal = material.name.EndsWith("Metal");
            bool isPlastic = material.name.EndsWith("Plastic");
            bool isOrganic = AtlasReliefProfiles.Get(maps.Source).SurfaceKind == AtlasSurfaceKind.Foliage;
            bool isButtonGlow = wasUnlit || material.GetFloat("_EmissionAlbedoWeight") > 0.5f;
            AtlasSurfaceMaps.ApplyToMaterial(material, maps, isPolygon ? 1.4f : isOrganic ? 2.2f : 3f, 1f);
            material.SetFloat("_MatCapStrength", 0f);
            material.SetFloat("_Dampness", 0f);
            material.SetFloat("_Wetness", 0f);
            material.SetFloat("_MetalMaskStrength", isPolygon ? 1f : 0f);
            material.SetColor("_Reflectivity", isMetal ? new Color(0.28f, 0.29f, 0.3f) : new Color(0.04f, 0.04f, 0.04f));
            material.SetColor("_MetalReflectivity", new Color(0.36f, 0.39f, 0.42f));
            material.SetFloat("_MetalDiffuseStrength", 0.68f);
            material.SetTexture("_DetailNormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(DetailTextures + "StoneDetailNormal.png"));
            material.SetFloat("_DetailNormalStrength", isPolygon ? 0.05f : isMetal ? 0.09f : 0.025f);
            material.SetFloat("_DetailScale", 2f);
            if (isPlastic)
            {
                material.SetFloat("_AtlasSurfaceStrength", 0f);
                material.SetFloat("_Smoothness", 0.34f);
            }
            if (isButtonGlow)
            {
                material.SetColor("_EmissionColor", Color.white);
                material.SetFloat("_EmissionAlbedoWeight", 1f);
                material.SetFloat("_EmissionTintWeight", 1f);
                material.SetFloat("_EmissionThreshold", 0f);
                material.SetFloat("_DiffuseStrength", 0f);
                material.SetFloat("_MatteDiffuseStrength", 0f);
            }
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
        }

        private static void ApplyWater()
        {
            GardenWaterComposition.Apply();
        }
    }
}
