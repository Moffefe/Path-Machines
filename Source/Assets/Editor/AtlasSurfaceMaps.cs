using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using IOPath = System.IO.Path;



namespace CrazePath.EditorTools
{
    /// <summary>Generates source-identified atlas maps and assigns them to compatible materials anywhere in the project.</summary>
    public static class AtlasSurfaceMaps
    {
        public const string OutputFolder = "Assets/Graphics/SurfaceMaps/Generated";
        public const string SurfaceShader = "CrazePath/Atlas Surfaces";
        public const string FloorShader = "CrazePath/Atlas Floor Surfaces";
        public const float MaximumReliefStrength = 8f;
        private static readonly string[] RequiredProperties = { "_MainTex", "_AtlasNormalMap", "_AtlasSurfaceMap", "_AtlasReliefStrength", "_AtlasSurfaceStrength" };

        /// <summary>Imported maps retain their identity when a source texture is moved, renamed or regenerated.</summary>
        public sealed class Result
        {
            public readonly Texture2D Source;
            public readonly Texture2D Normal;
            public readonly Texture2D Surface;
            public readonly Texture2D Metal;
            public readonly string NormalPath;
            public readonly string SurfacePath;
            public readonly string MetalPath;

            public Result(Texture2D source, string normalPath, string surfacePath, string metalPath = null)
            {
                Source = source;
                NormalPath = normalPath;
                SurfacePath = surfacePath;
                MetalPath = metalPath;
                Normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                Surface = AssetDatabase.LoadAssetAtPath<Texture2D>(surfacePath);
                Metal = string.IsNullOrEmpty(metalPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(metalPath);
            }
        }



        #region Public Methods
        public static bool IsSupported(Texture2D source)
        {
            return source != null && source.width >= 2 && source.height >= 2 && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long localID) && !string.IsNullOrEmpty(guid);
        }

        public static bool IsCompatible(Material material)
        {
            return material != null && material.shader != null && RequiredProperties.All(material.HasProperty);
        }

        public static bool IsEditable(Material material)
        {
            return IsCompatible(material) && AssetDatabase.GetAssetPath(material).StartsWith("Assets/", StringComparison.Ordinal);
        }

        public static string GetMapsFolder(Texture2D source)
        {
            if (!IsSupported(source) || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long localID))
                throw new ArgumentException("Select a saved Texture2D asset.", nameof(source));

            return OutputFolder + "/" + guid + "_" + localID;
        }

        public static string GetRecipeName(Texture2D source)
        {
            if (!IsSupported(source))
                return "Select a saved color texture";

            AtlasReliefRecipe recipe = AtlasReliefProfiles.Get(source);
            return AtlasSurfaceMapPresets.GetRecipeName(source, recipe);
        }

        public static bool TryGetMaps(Texture2D source, out Result result)
        {
            result = null;
            if (!IsSupported(source))
                return false;

            AtlasReliefRecipe recipe = AtlasReliefProfiles.Get(source);
            if (AtlasSurfaceMapPresets.UsesAuthoredFloor(source, recipe))
                return AtlasSurfaceMapPresets.TryGetExisting(source, out result);

            string folder = GetMapsFolder(source);
            var maps = new Result(source, folder + "/AtlasNormal.png", folder + "/AtlasSurface.png", folder + "/AtlasMetal.png");
            if (maps.Normal != null && maps.Surface != null && maps.Metal != null)
                result = maps;
            else if (recipe.SurfaceKind == AtlasSurfaceKind.Automatic)
                AtlasSurfaceMapPresets.TryGetExisting(source, out result);

            return result != null;
        }

        public static Result GenerateTexture(Texture2D source, float normalStrength = 1.6f)
        {
            ValidateGeneration(normalStrength);
            if (!IsSupported(source))
                throw new ArgumentException("Select a saved color texture.", nameof(source));

            AtlasReliefRecipe recipe = AtlasReliefProfiles.Get(source);
            if (AtlasSurfaceMapPresets.UsesAuthoredFloor(source, recipe))
                return AtlasSurfaceMapPresets.GenerateAuthoredFloor(source, normalStrength);

            string folder = GetMapsFolder(source);
            Texture2D readable = ReadTexture(source);
            int maximumSize = Mathf.Max(readable.width, readable.height);
            try
            {
                AtlasReliefSynthesis.Build(source, AtlasSurfaceMapPresets.ResolveKind(source, recipe).ToString(), recipe, readable.GetPixels32(), readable.width, readable.height, normalStrength, out Color32[] normals, out Color32[] surface, out Color32[] metal);
                Directory.CreateDirectory(folder);
                WriteTexture(folder + "/AtlasNormal.png", readable.width, readable.height, normals);
                WriteTexture(folder + "/AtlasSurface.png", readable.width, readable.height, surface);
                WriteTexture(folder + "/AtlasMetal.png", readable.width, readable.height, metal);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(readable);
            }

            ConfigureImport(folder + "/AtlasNormal.png", true, source.wrapMode, maximumSize);
            ConfigureImport(folder + "/AtlasSurface.png", false, source.wrapMode, maximumSize);
            ConfigureImport(folder + "/AtlasMetal.png", false, source.wrapMode, maximumSize);
            return new Result(source, folder + "/AtlasNormal.png", folder + "/AtlasSurface.png", folder + "/AtlasMetal.png");
        }

        public static bool ApplyToMaterial(Material material, Result maps, float reliefStrength, float surfaceStrength)
        {
            ValidateGeneration(1f);
            if (!IsEditable(material) || maps == null || maps.Normal == null || maps.Surface == null || material.GetTexture("_MainTex") != maps.Source)
                throw new ArgumentException("Use a compatible material saved under Assets with maps generated for its current color texture.");
            if (float.IsNaN(reliefStrength) || float.IsInfinity(reliefStrength) || float.IsNaN(surfaceStrength) || float.IsInfinity(surfaceStrength))
                throw new ArgumentException("Material strengths must be finite.");

            reliefStrength = Mathf.Clamp(reliefStrength, 0f, MaximumReliefStrength);
            surfaceStrength = Mathf.Clamp01(surfaceStrength);
            AtlasReliefRecipe recipe = AtlasReliefProfiles.Get(maps.Source);
            AtlasSurfaceKind kind = AtlasSurfaceMapPresets.ResolveKind(maps.Source, recipe);
            bool hasMetal = recipe.MetalMask != null || kind == AtlasSurfaceKind.Metal || kind == AtlasSurfaceKind.MixedMetal || kind == AtlasSurfaceKind.CastIron || kind == AtlasSurfaceKind.Barrel;
            bool canAssignMetal = maps.Metal != null && material.HasProperty("_MetalMask") && material.HasProperty("_MetalMaskStrength") && material.HasProperty("_MetalAtlasSurfaceStrength");
            bool hasChanges = material.GetTexture("_AtlasNormalMap") != maps.Normal || material.GetTexture("_AtlasSurfaceMap") != maps.Surface || !Mathf.Approximately(material.GetFloat("_AtlasReliefStrength"), reliefStrength) || !Mathf.Approximately(material.GetFloat("_AtlasSurfaceStrength"), surfaceStrength);
            hasChanges |= canAssignMetal && (material.GetTexture("_MetalMask") != maps.Metal || !Mathf.Approximately(material.GetFloat("_MetalMaskStrength"), hasMetal ? 1f : 0f) || !Mathf.Approximately(material.GetFloat("_MetalAtlasSurfaceStrength"), 1f));
            if (hasChanges)
            {
                Undo.RecordObject(material, "Apply atlas surface maps");
                material.SetTexture("_AtlasNormalMap", maps.Normal);
                material.SetTexture("_AtlasSurfaceMap", maps.Surface);
                material.SetFloat("_AtlasReliefStrength", reliefStrength);
                material.SetFloat("_AtlasSurfaceStrength", surfaceStrength);
                if (canAssignMetal)
                {
                    material.SetTexture("_MetalMask", maps.Metal);
                    material.SetFloat("_MetalMaskStrength", hasMetal ? 1f : 0f);
                    material.SetFloat("_MetalAtlasSurfaceStrength", 1f);
                }
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            return hasChanges;
        }

        /// <summary>Creates an independent material. Existing renderers and shared source assets are never reassigned implicitly.</summary>
        public static Material CreateCompatibleVariant(Material source, string destination)
        {
            ValidateGeneration(1f);
            if (source == null || !IsSupported(source.mainTexture as Texture2D))
                throw new ArgumentException("Select a material with a saved color texture.", nameof(source));
            if (string.IsNullOrEmpty(destination) || !destination.StartsWith("Assets/", StringComparison.Ordinal) || !destination.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) || destination.Contains("..") || File.Exists(destination) || !AssetDatabase.IsValidFolder(IOPath.GetDirectoryName(destination).Replace('\\', '/')))
                throw new ArgumentException("Choose an unused .mat path inside an existing Assets folder.", nameof(destination));

            bool isFloor = source.GetTag("RenderType", false) == "CrazePathFloor";
            bool isCompatible = IsCompatible(source);
            string renderType = source.GetTag("RenderType", false);
            if (!isCompatible && (source.renderQueue >= 2450 || (!string.IsNullOrEmpty(renderType) && renderType != "Opaque" && !isFloor)))
                throw new ArgumentException("Automatic variants support opaque materials and stencil floors. Transparent and cutout shaders need their own compatible surface implementation.");

            Shader shader = Shader.Find(isFloor ? FloorShader : SurfaceShader);
            if (shader == null)
                throw new InvalidOperationException("The atlas surface shader has not been imported.");

            var variant = new Material(source) { name = IOPath.GetFileNameWithoutExtension(destination) };
            try
            {
                if (!isCompatible)
                    ConfigureCompatibleShader(variant, source, shader);
                AssetDatabase.CreateAsset(variant, destination);
                Undo.RegisterCreatedObjectUndo(variant, "Create atlas surface material variant");
            }
            catch
            {
                if (!AssetDatabase.Contains(variant)) UnityEngine.Object.DestroyImmediate(variant);
                throw;
            }
            return variant;
        }

        /// <summary>Upgrades a shared opaque material in place, retaining its GUID, atlas, UV transform and all renderer references.</summary>
        public static bool UpgradeMaterial(Material material, Texture2D fallbackTexture = null)
        {
            ValidateGeneration(1f);
            if (IsCompatible(material))
                return false;
            if (material == null || !AssetDatabase.GetAssetPath(material).StartsWith("Assets/", StringComparison.Ordinal))
                throw new ArgumentException("Select an editable material asset.", nameof(material));

            bool hasTexture = material.HasProperty("_MainTex") && material.GetTexture("_MainTex") is Texture2D;
            Texture2D texture = hasTexture ? (Texture2D)material.GetTexture("_MainTex") : fallbackTexture;
            bool isFloor = material.GetTag("RenderType", false) == "CrazePathFloor";
            string renderType = material.GetTag("RenderType", false);
            if (!IsSupported(texture) || material.renderQueue >= 2450 || (!string.IsNullOrEmpty(renderType) && renderType != "Opaque" && !isFloor))
                throw new ArgumentException("Use an opaque material with a saved atlas or fallback texture. Transparent materials require their own shader.");

            Shader shader = Shader.Find(isFloor ? FloorShader : SurfaceShader);
            if (shader == null)
                throw new InvalidOperationException("The atlas surface shader has not been imported.");
            var snapshot = new Material(material);
            try
            {
                Undo.RecordObject(material, "Upgrade shared surface material");
                ConfigureCompatibleShader(material, snapshot, shader);
                material.mainTexture = texture;
                material.mainTextureScale = hasTexture ? snapshot.mainTextureScale : Vector2.one;
                material.mainTextureOffset = hasTexture ? snapshot.mainTextureOffset : Vector2.zero;
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            finally { UnityEngine.Object.DestroyImmediate(snapshot); }
            return true;
        }

        /// <summary>Writes a source-aligned linear input map without changing its color atlas.</summary>
        internal static Texture2D WriteInputMap(string path, int width, int height, Color32[] pixels, TextureWrapMode wrapMode = TextureWrapMode.Clamp, int maximumSize = 1024)
        {
            ValidateGeneration(1f);
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || pixels == null || width < 1 || height < 1 || pixels.Length != width * height)
                throw new ArgumentException("Use an Assets path and a complete pixel buffer.");
            Directory.CreateDirectory(IOPath.GetDirectoryName(path));
            WriteTexture(path, width, height, pixels);
            ConfigureImport(path, false, wrapMode, maximumSize);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Reads imported textures without changing source import settings; PNG/JPEG keep their original pixel dimensions.</summary>
        public static Texture2D ReadTexture(Texture2D source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var readable = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.HideAndDontSave };
            string path = AssetDatabase.GetAssetPath(source);
            string extension = IOPath.GetExtension(path).ToLowerInvariant();
            RenderTexture target = null;
            RenderTexture previous = RenderTexture.active;
            bool previousSRGB = GL.sRGBWrite;
            try
            {
                if (File.Exists(path) && (extension == ".png" || extension == ".jpg" || extension == ".jpeg") && readable.LoadImage(File.ReadAllBytes(path)))
                    return readable;

                target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, source.isDataSRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
                GL.sRGBWrite = source.isDataSRGB && QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                readable.Reinitialize(source.width, source.height);
                readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                readable.Apply(false, false);
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(readable);
                throw;
            }
            finally
            {
                GL.sRGBWrite = previousSRGB;
                RenderTexture.active = previous;
                if (target != null) RenderTexture.ReleaseTemporary(target);
            }
            return readable;
        }

        internal static void ValidateGeneration(float normalStrength)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("Edit atlas surface maps outside Play Mode, after compilation and imports finish.");
            if (float.IsNaN(normalStrength) || float.IsInfinity(normalStrength) || normalStrength < 0f || normalStrength > 4f)
                throw new ArgumentOutOfRangeException(nameof(normalStrength), "Normal strength must be between 0 and 4.");
        }

        internal static void ConfigureImport(string path, bool isNormal, TextureWrapMode wrapMode, int maximumSize = 1024, TextureImporterNPOTScale? npotScale = TextureImporterNPOTScale.None)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.convertToNormalmap = false;
            importer.flipGreenChannel = false;
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = false;
            importer.alphaSource = isNormal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = Mathf.Clamp(Mathf.NextPowerOfTwo(maximumSize), 32, 8192);
            // Authored legacy maps retain their importer scaling, including non-power-of-two atlases.
            if (npotScale.HasValue)
                importer.npotScale = npotScale.Value;
            importer.anisoLevel = 4;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = wrapMode;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        /// <summary>Writes a linear RGBA PNG only when its bytes change, leaving import timing to the caller.</summary>
        internal static void WriteTexture(string path, int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                byte[] bytes = texture.EncodeToPNG();
                if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes)) File.WriteAllBytes(path, bytes);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
        #endregion



        private static void ConfigureCompatibleShader(Material material, Material source, Shader shader)
        {
            material.shader = shader;
            material.shaderKeywords = Array.Empty<string>();
            material.renderQueue = -1;
            material.SetFloat("_MatCapStrength", 0f);
            material.SetFloat("_AtlasReliefStrength", 0f);
            material.SetFloat("_AtlasSurfaceStrength", 0f);
            material.SetFloat("_MetalMaskStrength", 0f);
            material.SetFloat("_Dampness", 0f);
            material.SetFloat("_Wetness", 0f);
            bool hasLegacyDiffuse = source.shader.name == "Custom/Floor" || source.shader.name == "Custom/SimplifiedMatcap/MatCap_CB";
            if (hasLegacyDiffuse && source.HasProperty("_Color"))
            {
                Color tint = source.GetColor("_Color");
                material.SetColor("_Color", new Color(tint.r * 0.628f, tint.g * 0.628f, tint.b * 0.628f, tint.a));
            }
        }
    }
}
