using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath.EditorTools
{
    /// <summary>
    /// Adds UV-aligned material recipes for the authored basement props to Atlas Surface Maps.
    /// Per-atlas recipes separate color-following relief from optional synthetic detail.
    /// </summary>
    public static class BasementPropSurfaceMaps
    {
        private const string MaterialFolder = "Assets/Graphics/BasementLighting/Surfaces/Materials";
        private const string ModelFolder = "Assets/Prefabs/Visual/Sets/Home/Model/";
        private enum SurfaceKind { CastIron, Metal, MixedMetal, Wood, Barrel, Paper, Stone }
        private static readonly Dictionary<string, SurfaceKind> Recipes = new Dictionary<string, SurfaceKind>
        {
            { "mixFurnance", SurfaceKind.CastIron }, { "mixDestylator", SurfaceKind.Metal }, { "mixCage", SurfaceKind.Metal },
            { "mixLantern", SurfaceKind.MixedMetal }, { "mixMetalbars", SurfaceKind.Metal }, { "mixshovel", SurfaceKind.MixedMetal },
            { "mixTrap01", SurfaceKind.Metal }, { "mixTrap02", SurfaceKind.Metal }, { "mixTrap03", SurfaceKind.Metal },
            { "mixValve02", SurfaceKind.MixedMetal }, { "mixValve03", SurfaceKind.MixedMetal }, { "oMapPipe_1", SurfaceKind.Metal },
            { "oMapPipe_2", SurfaceKind.Metal }, { "mixBarrier_0", SurfaceKind.Metal }, { "mixBarrel", SurfaceKind.Barrel },
            { "mixBookshelf", SurfaceKind.Wood }, { "mixWoodpole", SurfaceKind.Wood }, { "mixLadder", SurfaceKind.Wood },
            { "mixwoodendoor", SurfaceKind.Wood }, { "mixBook01", SurfaceKind.Paper }, { "mixBook02", SurfaceKind.Paper },
            { "mixBook03", SurfaceKind.Paper }, { "mixBuilding_0", SurfaceKind.Stone }, { "mixPillar_0", SurfaceKind.Stone },
            { "mixPillar_1", SurfaceKind.Stone }, { "mixStairs_0", SurfaceKind.Stone }, { "oMapStone_0", SurfaceKind.Stone }
        };
        private static readonly HashSet<string> SegmentAtlases = new HashSet<string>
        {
            "oMapPipe_1", "oMapPipe_2", "mixBarrier_0", "mixBuilding_0", "mixPillar_0", "mixPillar_1", "mixStairs_0", "oMapStone_0"
        };



        #region Public Methods
        public static bool IsSupported(Texture2D source)
        {
            if (source == null || !Recipes.ContainsKey(source.name))
                return false;

            string group = SegmentAtlases.Contains(source.name) ? "_Basement_Segment/" : "_Basement_Ignacy/";
            return AssetDatabase.GetAssetPath(source) == ModelFolder + group + source.name + ".png";
        }

        public static bool IsMaterialSupported(Material material)
        {
            bool hasShader = material != null && material.shader != null && material.shader.name == "CrazePath/Basement MatCap";
            bool hasCategory = hasShader && (material.name.StartsWith("Wood_") || material.name.StartsWith("Metal_") || material.name.StartsWith("Stone_"));
            return hasCategory && AssetDatabase.GetAssetPath(material).StartsWith(MaterialFolder + "/", StringComparison.Ordinal) && IsSupported(material.mainTexture as Texture2D);
        }

        public static string GetRecipeName(Texture2D source)
        {
            SurfaceKind kind = Recipes[source.name];
            return kind + ": " + AtlasReliefProfiles.Get(source).Mode + " relief at the original atlas UVs";
        }

        public static AtlasSurfaceKind GetSurfaceKind(Texture2D source)
        {
            if (!IsSupported(source))
                throw new ArgumentException("Select an authored basement prop atlas.", nameof(source));
            return (AtlasSurfaceKind)Enum.Parse(typeof(AtlasSurfaceKind), Recipes[source.name].ToString());
        }

        public static BasementSurfaceMaps.Result GenerateTexture(Texture2D source, float normalStrength = 1.6f)
        {
            AtlasSurfaceMaps.ValidateGeneration(normalStrength);
            if (!IsSupported(source))
                throw new ArgumentException("Select an original basement prop atlas with an authored recipe.", "source");

            var readable = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            string normalPath = BasementSurfaceMaps.OutputFolder + "/" + source.name + "_AtlasNormal.png";
            string surfacePath = BasementSurfaceMaps.OutputFolder + "/" + source.name + "_AtlasSurface.png";
            string metalPath = BasementSurfaceMaps.OutputFolder + "/" + source.name + "_AtlasMetal.png";
            int maximumSize = 1024;
            try
            {
                if (!readable.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(source))))
                    throw new InvalidDataException("The prop atlas could not be decoded.");

                maximumSize = Mathf.Max(readable.width, readable.height);
                Color32[] normals;
                Color32[] surface;
                Color32[] metal;
                AtlasReliefSynthesis.Build(source, Recipes[source.name].ToString(), AtlasReliefProfiles.Get(source), readable.GetPixels32(), readable.width, readable.height, normalStrength, out normals, out surface, out metal);
                Directory.CreateDirectory(BasementSurfaceMaps.OutputFolder);
                AtlasSurfaceMaps.WriteTexture(normalPath, readable.width, readable.height, normals);
                AtlasSurfaceMaps.WriteTexture(surfacePath, readable.width, readable.height, surface);
                AtlasSurfaceMaps.WriteTexture(metalPath, readable.width, readable.height, metal);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(readable);
            }
            AtlasSurfaceMaps.ConfigureImport(normalPath, true, TextureWrapMode.Clamp, maximumSize, npotScale: null);
            AtlasSurfaceMaps.ConfigureImport(surfacePath, false, TextureWrapMode.Clamp, maximumSize, npotScale: null);
            AtlasSurfaceMaps.ConfigureImport(metalPath, false, TextureWrapMode.Clamp, maximumSize, npotScale: null);
            return new BasementSurfaceMaps.Result(source, normalPath, surfacePath, metalPath);
        }

        public static BasementSurfaceMaps.Result[] GenerateAll(float normalStrength = 1.6f)
        {
            var results = new List<BasementSurfaceMaps.Result>();
            foreach (string name in Recipes.Keys)
            {
                string group = SegmentAtlases.Contains(name) ? "_Basement_Segment/" : "_Basement_Ignacy/";
                results.Add(GenerateTexture(AssetDatabase.LoadAssetAtPath<Texture2D>(ModelFolder + group + name + ".png"), normalStrength));
            }
            return results.ToArray();
        }

        [MenuItem("Tools/Path Machines/Materials/Generate And Apply Basement Prop Maps")]
        public static void GenerateAndApply()
        {
            string[] paths = AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            int changed = GenerateAndApplyMaterials(paths);
            Debug.Log("Atlas Surface Maps: generated and assigned relief, surface and metal maps to " + changed + " prop materials.");
        }

        public static int GenerateAndApplyMaterials(string[] materialPaths)
        {
            AtlasSurfaceMaps.ValidateGeneration(1.6f);
            var generated = new Dictionary<Texture2D, BasementSurfaceMaps.Result>();
            int changed = 0;
            foreach (string path in materialPaths)
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!IsMaterialSupported(material))
                    continue;

                var source = (Texture2D)material.mainTexture;
                BasementSurfaceMaps.Result maps;
                if (!generated.TryGetValue(source, out maps))
                {
                    maps = GenerateTexture(source);
                    generated.Add(source, maps);
                }
                ApplyToMaterial(material, maps);
                AssetDatabase.SaveAssetIfDirty(material);
                ++changed;
            }
            return changed;
        }

        public static void ApplyToMaterial(Material material, BasementSurfaceMaps.Result maps, float reliefStrength = -1f, float surfaceStrength = 1f)
        {
            if (!IsMaterialSupported(material))
                throw new ArgumentException("Only supported basement prop materials can receive this recipe.", "material");

            SurfaceKind kind = Recipes[maps.Source.name];
            bool hasMetal = kind == SurfaceKind.CastIron || kind == SurfaceKind.Metal || kind == SurfaceKind.MixedMetal || kind == SurfaceKind.Barrel;
            float defaultRelief = 3f * (kind == SurfaceKind.Stone ? 1.35f : kind == SurfaceKind.Paper ? 0.65f : kind == SurfaceKind.CastIron ? 0.7f : kind == SurfaceKind.Metal || kind == SurfaceKind.MixedMetal ? 0.9f : 1.15f);
            material.SetTexture("_AtlasNormalMap", maps.Normal);
            material.SetTexture("_AtlasSurfaceMap", maps.Surface);
            material.SetTexture("_MetalMask", maps.Metal);
            material.SetFloat("_AtlasReliefStrength", reliefStrength < 0f ? defaultRelief : reliefStrength);
            material.SetFloat("_AtlasSurfaceStrength", surfaceStrength);
            material.SetFloat("_MetalMaskStrength", hasMetal ? 1f : 0f);
            material.SetFloat("_MetalAtlasSurfaceStrength", 1f);
            material.SetFloat("_MetalSmoothness", 0.6f);
            material.SetFloat("_MetalDiffuseStrength", 0.92f);
            material.SetColor("_MetalReflectivity", kind == SurfaceKind.CastIron ? new Color(0.16f, 0.17f, 0.19f) : new Color(0.22f, 0.24f, 0.27f));
            material.SetColor("_Reflectivity", new Color(0.045f, 0.045f, 0.045f));
            material.SetFloat("_Wetness", 0f);
            material.SetFloat("_Dampness", 0f);
            material.SetFloat("_DetailNormalStrength", 0f);
            material.SetFloat("_MetalDetailNormalStrength", 0f);
            material.SetFloat("_SmoothnessVariation", 0f);
            EditorUtility.SetDirty(material);
        }
        #endregion
    }
}
