using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath.EditorTools
{
    /// <summary>Authors the garden early-morning lighting and surface recipes through the shared atlas tool without editing shared source materials.</summary>
    public static class GardenLightingComposition
    {
        public const string Garden = "Assets/Prefabs/Visual/Sets/Home/Garden";
        public const string Materials = "Assets/Graphics/SurfaceMaps/Materials/Garden";
        private const string Textures = "Assets/Graphics/SurfaceMaps/Textures/Garden";
        private const float ReliefMultiplier = 3f;
        private const float GroundReliefMultiplier = 4f;
        private const string Masks = "Assets/Graphics/SurfaceMaps/Masks";
        private const float LampIntensity = 1.82f;
        private static readonly Color LampEmissionColor = new Color(1.47f, 0.7f, 0.21f);
        private static readonly string[] GroundAtlases = { "mixRoad_0", "mixRoad_1", "mixTrawa_2", "mixBaseDetails_1", "mixZiemia_1", "mixZiemia_2" };
        private static readonly string[] WoodAtlases = { "mixSkrzynia", "mixPlot", "mixMost", "mixLawka", "mixLuk", "mixPieniek", "mixBeeHive_0", "mixGate_0" };
        private static readonly string[] StoneAtlases = { "mixRoad_0", "mixRock_2", "mixRock_3", "mixFontanna_2", "mixScianka" };
        private static readonly string[] FoliageAtlases = { "mixRoad_1", "mixTrawa_2", "mixTrawa_3", "mixTrawa_5", "mixRoslina_1", "mixRoslina_2", "mixRoslina_3", "mixRoslina_4", "mixBaseDetails_1" };
        private static readonly Dictionary<string, string> PilotNames = new Dictionary<string, string> { { "mixSkrzynia", "Crate" }, { "mixPlot", "Fence" }, { "mixMost", "Bridge" }, { "mixLamp", "Lamp" }, { "mixRoad_0", "Route" } };



        #region Public Methods
        [MenuItem("Tools/Path Machines/Garden/Apply Early Morning Lighting And Materials")]
        public static void Apply()
        {
            AtlasSurfaceMaps.ValidateGeneration(1f);
            foreach (string name in GroundAtlases)
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/" + name + ".png") == null)
                    throw new System.InvalidOperationException("The upgraded garden ground atlas is required: " + name);
            string[] paths = AssetDatabase.FindAssets("t:Prefab", new[] { Garden }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
            Material[] sources = paths.SelectMany(p => AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentsInChildren<Renderer>(true)).SelectMany(r => r.sharedMaterials).Where(IsTarget).Distinct().ToArray();
            var generated = new Dictionary<Texture2D, AtlasSurfaceMaps.Result>();
            var replacements = new Dictionary<Material, Material>();
            foreach (Material source in sources)
            {
                Texture2D texture = ResolveTexture((Texture2D)source.mainTexture);
                if (!generated.ContainsKey(texture))
                {
                    ConfigureRecipe(texture);
                    AtlasSurfaceMaps.Result maps = AtlasSurfaceMaps.GenerateTexture(texture);
                    if (AssetDatabase.GetAssetPath(texture).StartsWith(Textures + "/"))
                    {
                        foreach (string path in new[] { maps.NormalPath, maps.SurfacePath, maps.MetalPath })
                        {
                            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                            if (importer.maxTextureSize <= 1024)
                                continue;
                            importer.maxTextureSize = 1024;
                            importer.SaveAndReimport();
                        }
                    }
                    generated.Add(texture, maps);
                }
                Material variant = GetVariant(source);
                variant.mainTexture = texture;
                ConfigureMaterial(variant, generated[texture]);
                replacements.Add(source, variant);
            }

            int changedPrefabs = 0;
            foreach (string path in paths)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset.GetComponentsInChildren<Renderer>(true).Any(r => r.sharedMaterials.Any(m => m != null && replacements.ContainsKey(m))))
                    continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] assigned = renderer.sharedMaterials;
                        bool changed = false;
                        for (int i = 0; i < assigned.Length; ++i)
                        {
                            if (assigned[i] != null && replacements.TryGetValue(assigned[i], out Material replacement))
                            {
                                changed |= assigned[i] != replacement;
                                assigned[i] = replacement;
                            }
                        }
                        if (changed)
                            renderer.sharedMaterials = assigned;
                        if (assigned.Any(m => m != null && AssetDatabase.GetAssetPath(m).StartsWith(Materials + "/")))
                        {
                            renderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
                            renderer.receiveShadows = true;
                            if (renderer.name.StartsWith("Lamp"))
                                AuthorLamp(root, renderer);
                            if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                        }
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    ++changedPrefabs;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            ApplyLighting();
            GardenReflectionComposition.Apply();
            Debug.Log($"Garden early morning: {generated.Count} atlas recipes, {replacements.Values.Distinct().Count()} material variants, {changedPrefabs} garden prefabs.");
        }


        [MenuItem("Tools/Path Machines/Garden/Apply Early Morning Lighting")]
        public static void ApplyLighting()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Garden lighting authoring requires Edit Mode.");
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { Garden }).Select(AssetDatabase.GUIDToAssetPath))
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset.GetComponentsInChildren<GardenLampLight>(true).Length == 0) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (GardenLampLight lamp in root.GetComponentsInChildren<GardenLampLight>(true))
                    {
                        var serialized = new SerializedObject(lamp);
                        serialized.FindProperty("intensity").floatValue = LampIntensity;
                        serialized.FindProperty("fadeDuration").floatValue = 0.6f;
                        serialized.FindProperty("preparationDistance").floatValue = 85f;
                        serialized.FindProperty("preparationMargin").floatValue = 12f;
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                        Light light = lamp.GetComponent<Light>();
                        light.color = new Color(1f, 0.72f, 0.36f);
                        light.intensity = LampIntensity;
                        light.shadowStrength = 0.55f;
                        light.shadowBias = 0.025f;
                        light.shadowNormalBias = 0.12f;
                        light.enabled = false;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            foreach (string path in AssetDatabase.FindAssets("t:Material", new[] { Materials }).Select(AssetDatabase.GUIDToAssetPath))
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material.mainTexture == null || material.mainTexture.name != "mixLamp") continue;
                material.SetColor("_EmissionColor", LampEmissionColor);
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            GardenBackgroundComposition.ApplyLighting();
            Debug.Log("Garden morning lighting updated without regenerating surface maps.");
        }

        #endregion

        private static bool IsTarget(Material material)
        {
            if (material == null || !(material.mainTexture is Texture2D texture))
                return false;
            string path = AssetDatabase.GetAssetPath(material);
            if (path.Contains("/_BGPlanes/"))
                return false;
            bool isGardenSource = path.StartsWith(Materials + "/") || path.Contains("/Separated/Garden_");
            string name = texture.name;
            return isGardenSource && (WoodAtlases.Contains(name) || StoneAtlases.Contains(name) || FoliageAtlases.Contains(name) || name == "mixLamp" || name == "mixTree_0" || name == "mixZiemia_1" || name == "mixZiemia_2");
        }

        private static AtlasSurfaceKind GetKind(Texture2D source)
        {
            string name = source.name;
            return WoodAtlases.Contains(name) ? AtlasSurfaceKind.Wood : StoneAtlases.Contains(name) ? AtlasSurfaceKind.Stone : FoliageAtlases.Contains(name) ? AtlasSurfaceKind.Foliage : name.StartsWith("mixZiemia") ? AtlasSurfaceKind.Soil : name == "mixLamp" ? AtlasSurfaceKind.MixedMetal : AtlasSurfaceKind.Generic;
        }

        private static Texture2D ResolveTexture(Texture2D source)
        {
            Texture2D upgraded = GroundAtlases.Contains(source.name) ? AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/" + source.name + ".png") : null;
            return upgraded != null ? upgraded : source;
        }

        private static void ConfigureRecipe(Texture2D source)
        {
            AtlasSurfaceKind kind = GetKind(source);
            AtlasReliefRecipe recipe = AtlasReliefProfiles.Get(source);
            recipe.SurfaceKind = kind;
            recipe.Mode = kind == AtlasSurfaceKind.Stone || kind == AtlasSurfaceKind.Soil ? AtlasReliefMode.Hybrid : AtlasReliefMode.FollowColor;
            bool isGroundSoil = GroundAtlases.Contains(source.name) && kind == AtlasSurfaceKind.Soil;
            recipe.ColorStrength = kind == AtlasSurfaceKind.Foliage ? 0.3f : isGroundSoil ? 0.2f : kind == AtlasSurfaceKind.Soil ? 0.65f : source.name == "mixTree_0" ? 0.45f : 1f;
            recipe.GeneratedStrength = kind == AtlasSurfaceKind.Stone ? 0.12f : kind == AtlasSurfaceKind.Soil ? 0.18f : 0f;
            recipe.FeatureSize = kind == AtlasSurfaceKind.Wood ? 8f : 6f;
            recipe.FillFlatAreasOnly = true;
            recipe.Seed = 1729;
            recipe.HeightOverride = null;
            recipe.GenerationMask = null;
            recipe.WaterMask = null;
            recipe.RoughnessOverride = null;
            recipe.MetalMask = null;
            if (source.name == "mixLamp")
            {
                recipe.MetalMask = AssetDatabase.LoadAssetAtPath<Texture2D>(Masks + "/GardenLamp_Metal.png");
                recipe.RoughnessOverride = AssetDatabase.LoadAssetAtPath<Texture2D>(Masks + "/GardenLamp_Roughness.png");
                if (recipe.MetalMask == null || recipe.RoughnessOverride == null)
                    throw new System.InvalidOperationException("The authored garden lamp masks are required.");
            }
            else if (source.name == "mixRoad_0" || source.name == "mixTree_0" || source.name == "mixMost" || kind == AtlasSurfaceKind.Soil || kind == AtlasSurfaceKind.Foliage)
                AuthorSurfaceMasks(source, recipe);
            AtlasReliefProfiles.Save(source, recipe);
        }

        private static void AuthorSurfaceMasks(Texture2D source, AtlasReliefRecipe recipe)
        {
            Texture2D image = AtlasSurfaceMaps.ReadTexture(source);
            try
            {
                Color[] colors = image.GetPixels();
                var roughness = new Color32[colors.Length];
                var water = new Color32[colors.Length];
                var generation = new Color32[colors.Length];
                bool needsGroundHeight = GroundAtlases.Contains(source.name) && source.name != "mixRoad_0";
                Color32[] groundHeight = needsGroundHeight ? new Color32[colors.Length] : null;
                float heightLow = 0f;
                float heightHigh = 1f;
                if (needsGroundHeight)
                {
                    // Ground needs the painted blade and soil-plate shapes, which the fine-detail extractor suppresses.
                    float[] luminance = colors.Select(pixel => pixel.grayscale).OrderBy(value => value).ToArray();
                    heightLow = luminance[Mathf.FloorToInt((luminance.Length - 1) * 0.05f)];
                    heightHigh = luminance[Mathf.CeilToInt((luminance.Length - 1) * 0.95f)];
                }
                for (int i = 0; i < colors.Length; ++i)
                {
                    Color pixel = colors[i];
                    if (needsGroundHeight)
                    {
                        float height = Mathf.Lerp(0.3f, 0.7f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(heightLow, heightHigh, pixel.grayscale)));
                        groundHeight[i] = new Color(height, height, height, 1f);
                    }
                    float green = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.01f, 0.09f, pixel.g - Mathf.Max(pixel.r, pixel.b)));
                    float dark = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 0.42f, pixel.grayscale));
                    bool isSoil = recipe.SurfaceKind == AtlasSurfaceKind.Soil;
                    float matte = recipe.SurfaceKind == AtlasSurfaceKind.Foliage ? 0.86f : isSoil ? Mathf.Lerp(0.88f, 0.75f, dark * (1f - green)) : source.name == "mixTree_0" ? Mathf.Lerp(0.71f, 0.85f, green) : Mathf.Lerp(0.75f, 0.88f, green);
                    float damp = source.name == "mixRoad_0" || isSoil ? dark * (1f - green) : source.name == "mixMost" ? dark * 0.55f : 0f;
                    roughness[i] = new Color(matte, matte, matte, 1f);
                    water[i] = new Color(damp, damp, damp, 1f);
                    generation[i] = new Color(1f - green, 1f - green, 1f - green, 1f);
                }
                string prefix = Masks + "/Garden_" + source.name;
                if (needsGroundHeight)
                    recipe.HeightOverride = AtlasSurfaceMaps.WriteInputMap(AtlasSurfaceMaps.GetMapsFolder(source) + "/GroundHeight.png", image.width, image.height, groundHeight, TextureWrapMode.Clamp, Mathf.Max(image.width, image.height));
                recipe.RoughnessOverride = AtlasSurfaceMaps.WriteInputMap(prefix + "_Roughness.png", image.width, image.height, roughness, TextureWrapMode.Clamp, Mathf.Max(image.width, image.height));
                if (source.name == "mixRoad_0" || recipe.SurfaceKind == AtlasSurfaceKind.Soil || source.name == "mixMost")
                    recipe.WaterMask = AtlasSurfaceMaps.WriteInputMap(prefix + "_Water.png", image.width, image.height, water, TextureWrapMode.Clamp, Mathf.Max(image.width, image.height));
                if (recipe.Mode == AtlasReliefMode.Hybrid)
                    recipe.GenerationMask = AtlasSurfaceMaps.WriteInputMap(prefix + "_Generation.png", image.width, image.height, generation, TextureWrapMode.Clamp, Mathf.Max(image.width, image.height));
            }
            finally { Object.DestroyImmediate(image); }
        }

        private static Material GetVariant(Material source)
        {
            if (AssetDatabase.GetAssetPath(source).StartsWith(Materials + "/"))
                return source;
            string sourceID = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source)).Substring(0, 8);
            string path = Materials + "/Garden_" + source.mainTexture.name + "_" + sourceID + ".mat";
            if (PilotNames.TryGetValue(source.mainTexture.name, out string pilot))
            {
                string pilotPath = Materials + "/Garden_" + pilot + "_Surface.mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(pilotPath);
                Color expected = source.GetColor("_Color") * 0.628f;
                expected.a = source.GetColor("_Color").a;
                if (existing != null && existing.mainTexture == ResolveTexture((Texture2D)source.mainTexture) && existing.GetColor("_Color") == expected && existing.mainTextureScale == source.mainTextureScale && existing.mainTextureOffset == source.mainTextureOffset)
                    path = pilotPath;
            }
            Material variant = AssetDatabase.LoadAssetAtPath<Material>(path);
            return variant != null ? variant : AtlasSurfaceMaps.CreateCompatibleVariant(source, path);
        }

        private static void ConfigureMaterial(Material material, AtlasSurfaceMaps.Result maps)
        {
            AtlasSurfaceKind kind = GetKind(maps.Source);
            // Ground includes the driving lanes, decoration terrain and bridge. +300% means four times the original baseline.
            float relief = kind == AtlasSurfaceKind.Wood ? 2f : kind == AtlasSurfaceKind.Foliage ? 0.3f : kind == AtlasSurfaceKind.Soil ? 0.9f : maps.Source.name == "mixTree_0" ? 0.65f : 1.25f;
            bool isGround = GroundAtlases.Contains(maps.Source.name) || maps.Source.name == "mixMost";
            AtlasSurfaceMaps.ApplyToMaterial(material, maps, relief * (isGround ? GroundReliefMultiplier : ReliefMultiplier), 1f);
            material.SetFloat("_MatCapStrength", 0f);
            material.SetFloat("_SmoothnessVariation", 0f);
            material.SetFloat("_Dampness", kind == AtlasSurfaceKind.Soil ? 0.38f : maps.Source.name == "mixRoad_0" ? 0.3f : maps.Source.name == "mixMost" ? 0.14f : 0f);
            material.SetFloat("_Wetness", 0f);
            material.SetFloat("_WetSmoothness", 0.62f);
            material.SetFloat("_WetDarkening", 0.85f);
            material.SetFloat("_WetHighlightFiltering", 0.4f);
            material.SetFloat("_DetailNormalStrength", 0f);
            material.SetColor("_Reflectivity", kind == AtlasSurfaceKind.Foliage ? new Color(0.025f, 0.025f, 0.025f) : new Color(0.04f, 0.04f, 0.04f));
            if (maps.Source.name == "mixLamp")
            {
                material.SetTexture("_EmissionMask", AssetDatabase.LoadAssetAtPath<Texture2D>(Masks + "/GardenLamp_Emission.png"));
                material.SetColor("_EmissionColor", LampEmissionColor);
                material.SetFloat("_EmissionThreshold", 0f);
                material.SetFloat("_MetalAtlasSurfaceStrength", 1f);
                material.SetColor("_MetalReflectivity", new Color(0.36f, 0.4f, 0.44f));
            }
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
        }

        private static void AuthorLamp(GameObject root, Renderer renderer)
        {
            Material material = renderer.sharedMaterials.FirstOrDefault(m => m != null && m.mainTexture != null && m.mainTexture.name == "mixLamp");
            if (material == null)
                return;
            Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Texture2D mask = AtlasSurfaceMaps.ReadTexture((Texture2D)material.GetTexture("_EmissionMask"));
            Vector3 center = Vector3.zero;
            float bottom = float.MaxValue;
            int count = 0;
            try
            {
                using (Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(mesh))
                using (var vertices = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp))
                using (var uvs = new NativeArray<Vector2>(data[0].vertexCount, Allocator.Temp))
                {
                    data[0].GetVertices(vertices);
                    data[0].GetUVs(0, uvs);
                    for (int i = 0; i < vertices.Length; ++i)
                    {
                        if (mask.GetPixelBilinear(uvs[i].x, uvs[i].y).r < 0.5f)
                            continue;
                        Vector3 world = renderer.transform.TransformPoint(vertices[i]);
                        center += world;
                        bottom = Mathf.Min(bottom, world.y);
                        ++count;
                    }
                }
            }
            finally { Object.DestroyImmediate(mask); }
            if (count == 0)
                throw new System.InvalidOperationException("The lamp emission mask does not overlap its glass UVs.");

            center /= count;
            center.y = bottom - 0.08f;
            string name = "Warm Spill - " + renderer.name;
            Transform existing = root.transform.Find(name);
            GameObject child = existing != null ? existing.gameObject : new GameObject(name);
            child.transform.SetParent(root.transform, true);
            child.transform.position = center;
            Light light = child.GetComponent<Light>();
            if (light == null) light = child.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.36f);
            light.intensity = LampIntensity;
            light.range = 8.5f;
            light.renderMode = LightRenderMode.ForcePixel;
            light.cullingMask = 773;
            light.shadows = LightShadows.None;
            light.shadowStrength = 0.55f;
            light.shadowBias = 0.025f;
            light.shadowNormalBias = 0.12f;
            light.shadowNearPlane = 0.12f;
            light.shadowResolution = LightShadowResolution.Medium;
            GardenLampLight budget = child.GetComponent<GardenLampLight>();
            if (budget == null) budget = child.AddComponent<GardenLampLight>();
            var serialized = new SerializedObject(budget);
            serialized.FindProperty("intensity").floatValue = LampIntensity;
            serialized.FindProperty("fadeDuration").floatValue = 0.6f;
            serialized.FindProperty("preparationDistance").floatValue = 85f;
            serialized.FindProperty("preparationMargin").floatValue = 12f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            light.enabled = false;
        }

    }
}
