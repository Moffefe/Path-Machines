using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;



namespace CrazePath.EditorTools
{
    /// <summary>
    /// Builds UV-matched relief for the authored basement atlases without changing their painted color.
    /// The packed surface map contains height, dry roughness, reflection visibility and water eligibility in RGBA.
    /// </summary>
    public static class BasementSurfaceMaps
    {
        public const string OutputFolder = "Assets/Graphics/BasementLighting/Surfaces/AtlasRelief";
        private const string ModelFolder = "Assets/Prefabs/Visual/Sets/Home/Model/";
        private static readonly string[] Sources =
        {
            ModelFolder + "_Basement_Ignacy/mixFloorSeamless.png",
            ModelFolder + "_Basement_Segment/oMapBricks_1.png",
            ModelFolder + "_Basement_Segment/mixBase_0.png",
            ModelFolder + "_Basement_Segment/mixBase_0_1.png",
            ModelFolder + "_Basement_Segment/mixBase_1.png",
            ModelFolder + "_Basement_Segment/mixBase_1_1.png",
            ModelFolder + "_Basement_Segment/mixBase_2.png",
            ModelFolder + "_Basement_Segment/mixBase_2_1.png",
            ModelFolder + "_Basement_Segment/mixBase_3.png",
            ModelFolder + "_Basement_Segment/mixBase_4.png",
            ModelFolder + "_Basement_Segment/mixBase_6.png"
        };

        /// <summary>Imported maps and their original color atlas. Regeneration retains existing asset GUIDs.</summary>
        public sealed class Result
        {
            public readonly Texture2D Source;
            public readonly Texture2D Normal;
            public readonly Texture2D Surface;
            public readonly Texture2D Metal;
            public readonly string SourcePath;
            public readonly string NormalPath;
            public readonly string SurfacePath;

            public Result(Texture2D source, string normalPath, string surfacePath, string metalPath = null)
            {
                Source = source;
                SourcePath = AssetDatabase.GetAssetPath(source);
                NormalPath = normalPath;
                SurfacePath = surfacePath;
                Normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                Surface = AssetDatabase.LoadAssetAtPath<Texture2D>(surfacePath);
                Metal = string.IsNullOrEmpty(metalPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(metalPath);
            }
        }



        #region Public Methods
        public static bool IsSupported(Texture2D source)
        {
            if (BasementPropSurfaceMaps.IsSupported(source))
                return true;

            if (source == null || Array.IndexOf(Sources, AssetDatabase.GetAssetPath(source)) < 0)
                return false;

            int expectedSize = source.name == "mixBase_2_1" ? 128 : source.name == "mixFloorSeamless" || source.name == "oMapBricks_1" || source.name == "mixBase_0" || source.name == "mixBase_1" ? 512 : 256;
            return source.width == expectedSize && source.height == expectedSize;
        }

        public static string GetRecipeName(Texture2D source)
        {
            if (!IsSupported(source))
                return "Unsupported atlas: this tool requires an authored basement recipe.";

            if (BasementPropSurfaceMaps.IsSupported(source))
                return BasementPropSurfaceMaps.GetRecipeName(source);

            if (source.name == "mixFloorSeamless")
                return "Stone floor: six-by-six joints, painted cracks and softened tile edges";
            if (source.name == "oMapBricks_1")
                return "Brick paving: staggered mortar joints and rounded brick faces";
            return GetDrainAreas(source.name).Length > 0 ? "Basement atlas: masonry joints, grate bars and reflection-free drain openings" : "Basement atlas: masonry joints and rounded stone faces";
        }

        public static bool TryGetMaps(Texture2D source, out Result result)
        {
            result = null;
            if (!IsSupported(source))
                return false;

            string normalPath = OutputFolder + "/" + source.name + "_AtlasNormal.png";
            string surfacePath = OutputFolder + "/" + source.name + "_AtlasSurface.png";
            string metalPath = BasementPropSurfaceMaps.IsSupported(source) ? OutputFolder + "/" + source.name + "_AtlasMetal.png" : null;
            Result existing = new Result(source, normalPath, surfacePath, metalPath);
            bool hasMaps = existing.Normal != null && existing.Surface != null && (!BasementPropSurfaceMaps.IsSupported(source) || existing.Metal != null);
            if (hasMaps)
                result = existing;
            return hasMaps;
        }

        public static Result[] Generate(float normalStrength = 1f)
        {
            AtlasSurfaceMaps.ValidateGeneration(normalStrength);
            var sources = new List<Texture2D>(Sources.Length);
            foreach (string path in Sources)
            {
                Texture2D source = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (source == null)
                    throw new FileNotFoundException("A basement color atlas is missing.", path);
                sources.Add(source);
            }

            // Write the complete batch before importing, so imports cannot interrupt generation between atlases.
            foreach (Texture2D source in sources)
                WriteMaps(source, normalStrength);
            var results = new List<Result>(sources.Count);
            foreach (Texture2D source in sources)
            {
                string normalPath = OutputFolder + "/" + source.name + "_AtlasNormal.png";
                string surfacePath = OutputFolder + "/" + source.name + "_AtlasSurface.png";
                AtlasSurfaceMaps.ConfigureImport(normalPath, true, source.wrapMode, npotScale: null);
                AtlasSurfaceMaps.ConfigureImport(surfacePath, false, source.wrapMode, npotScale: null);
                results.Add(new Result(source, normalPath, surfacePath));
            }
            results.AddRange(BasementPropSurfaceMaps.GenerateAll(normalStrength));
            return results.ToArray();
        }

        public static Result GenerateTexture(Texture2D source, float normalStrength = 1f)
        {
            if (BasementPropSurfaceMaps.IsSupported(source))
                return BasementPropSurfaceMaps.GenerateTexture(source, normalStrength);

            AtlasSurfaceMaps.ValidateGeneration(normalStrength);
            if (!IsSupported(source))
                throw new ArgumentException("Select an original basement ground atlas. Automatic color-to-height conversion is deliberately excluded because painted shadows and moss are not geometry.", "source");

            string normalPath = OutputFolder + "/" + source.name + "_AtlasNormal.png";
            string surfacePath = OutputFolder + "/" + source.name + "_AtlasSurface.png";
            WriteMaps(source, normalStrength);
            AtlasSurfaceMaps.ConfigureImport(normalPath, true, source.wrapMode, npotScale: null);
            AtlasSurfaceMaps.ConfigureImport(surfacePath, false, source.wrapMode, npotScale: null);
            return new Result(source, normalPath, surfacePath);
        }
        #endregion



        private static void WriteMaps(Texture2D source, float normalStrength)
        {
            string sourcePath = AssetDatabase.GetAssetPath(source);
            string normalPath = OutputFolder + "/" + source.name + "_AtlasNormal.png";
            string surfacePath = OutputFolder + "/" + source.name + "_AtlasSurface.png";
            Texture2D readable = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                bool hasImage = ImageConversion.LoadImage(readable, File.ReadAllBytes(sourcePath), false);
                if (!hasImage)
                    throw new InvalidDataException("The color atlas could not be decoded: " + sourcePath);

                int width = readable.width;
                int height = readable.height;
                Color32[] color = readable.GetPixels32();
                float[] heightMap;
                Color32[] surfacePixels;
                BuildSurface(source.name, color, width, height, out heightMap, out surfacePixels);
                Color32[] normalPixels = BuildNormals(heightMap, width, height, source.name == "mixFloorSeamless" || source.name == "oMapBricks_1", normalStrength);
                Directory.CreateDirectory(OutputFolder);
                AtlasSurfaceMaps.WriteTexture(normalPath, width, height, normalPixels);
                AtlasSurfaceMaps.WriteTexture(surfacePath, width, height, surfacePixels);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(readable);
            }
        }

        private static void BuildSurface(string recipe, Color32[] color, int width, int height, out float[] heightMap, out Color32[] surfacePixels)
        {
            bool isFloor = recipe == "mixFloorSeamless";
            bool isBrick = recipe == "oMapBricks_1";
            bool isSeamless = isFloor || isBrick;
            Rect[] drainAreas = GetDrainAreas(recipe);
            var jointDistance = new float[color.Length];
            var holes = new float[color.Length];
            var metal = new bool[color.Length];
            float jointThreshold = isFloor ? 0.145f : isBrick ? 0.26f : 0.16f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    float value = Brightness(color[index]);
                    Vector2 topLeftPoint = new Vector2(x + 0.5f, height - y - 0.5f);
                    foreach (Rect area in drainAreas)
                    {
                        if (area.Contains(topLeftPoint))
                        {
                            metal[index] = true;
                            holes[index] = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.035f, 0.145f, value));
                            break;
                        }
                    }

                    // Deep, mostly neutral lines identify grout; green moss and broad face shading remain painted color.
                    float chroma = value - Mathf.Min(color[index].r, Mathf.Min(color[index].g, color[index].b)) / 255f;
                    bool isJoint = value < jointThreshold && (chroma < 0.055f || value < 0.045f) && !metal[index];
                    if (isFloor)
                    {
                        float gridX = Mathf.Abs(Mathf.Repeat((x + 0.5f) * 6f / width + 0.5f, 1f) - 0.5f) * width / 6f;
                        float gridY = Mathf.Abs(Mathf.Repeat((y + 0.5f) * 6f / height + 0.5f, 1f) - 0.5f) * height / 6f;
                        isJoint |= Mathf.Min(gridX, gridY) < 1f;
                    }
                    jointDistance[index] = isJoint ? 0f : 64f;
                }
            }

            BuildJointDistance(jointDistance, width, height, isSeamless);
            heightMap = new float[color.Length];
            surfacePixels = new Color32[color.Length];
            float bevelWidth = Mathf.Max(1.1f, width / 128f);
            float crownWidth = Mathf.Max(5f, width / 24f);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(jointDistance[index] / bevelWidth));
                    float crown = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((jointDistance[index] - bevelWidth) / crownWidth));
                    float relief = 0.33f + edge * 0.39f + crown * 0.055f;
                    float roughness = Mathf.Lerp(0.89f, 0.58f, edge);
                    float reflection = Mathf.Lerp(0.24f, 1f, edge);
                    float water = Mathf.Lerp(0.6f, 1f, edge);
                    if (isFloor && jointDistance[index] > bevelWidth)
                    {
                        int radius = Mathf.Max(2, width / 128);
                        float value = Brightness(color[index]);
                        float neighborhood = (Brightness(color[PixelIndex(x - radius, y, width, height, true)]) + Brightness(color[PixelIndex(x + radius, y, width, height, true)]) + Brightness(color[PixelIndex(x, y - radius, width, height, true)]) + Brightness(color[PixelIndex(x, y + radius, width, height, true)])) * 0.25f;
                        float crack = Mathf.Clamp01((neighborhood - value - 0.06f) * 5f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.4f, value)));
                        relief -= crack * 0.15f;
                        roughness = Mathf.Lerp(roughness, 0.8f, crack);
                        reflection = Mathf.Lerp(reflection, 0.6f, crack);
                    }
                    if (metal[index])
                    {
                        float opening = holes[index];
                        relief = Mathf.Lerp(0.76f, 0.1f, opening);
                        roughness = Mathf.Lerp(0.42f, 0.99f, opening);
                        reflection = Mathf.Lerp(0.95f, 0.015f, opening);
                        water = Mathf.Lerp(0.85f, 0f, opening);
                    }
                    heightMap[index] = relief;
                    surfacePixels[index] = new Color(relief, roughness, reflection, water);
                }
            }

            // One short filter rounds painted pixel edges, keeping drain slots open instead of reflecting like a pane.
            var filteredHeight = new float[heightMap.Length];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    filteredHeight[index] = heightMap[index] * 0.5f;
                    filteredHeight[index] += (heightMap[PixelIndex(x - 1, y, width, height, isSeamless)] + heightMap[PixelIndex(x + 1, y, width, height, isSeamless)] + heightMap[PixelIndex(x, y - 1, width, height, isSeamless)] + heightMap[PixelIndex(x, y + 1, width, height, isSeamless)]) * 0.125f;
                    Color32 packed = surfacePixels[index];
                    packed.r = (byte)Mathf.RoundToInt(filteredHeight[index] * 255f);
                    surfacePixels[index] = packed;
                }
            }
            heightMap = filteredHeight;
        }

        private static void BuildJointDistance(float[] distance, int width, int height, bool repeat)
        {
            // Two chamfer sweeps give a stable bevel following the actual painted grout rather than a luminance emboss.
            for (int pass = 0; pass < (repeat ? 2 : 1); pass++)
            {
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int index = y * width + x;
                        distance[index] = Mathf.Min(distance[index], distance[PixelIndex(x - 1, y, width, height, repeat)] + 1f);
                        distance[index] = Mathf.Min(distance[index], distance[PixelIndex(x, y - 1, width, height, repeat)] + 1f);
                        distance[index] = Mathf.Min(distance[index], distance[PixelIndex(x - 1, y - 1, width, height, repeat)] + 1.414214f);
                    }
                }
                for (int y = height - 1; y >= 0; y--)
                {
                    for (int x = width - 1; x >= 0; x--)
                    {
                        int index = y * width + x;
                        distance[index] = Mathf.Min(distance[index], distance[PixelIndex(x + 1, y, width, height, repeat)] + 1f);
                        distance[index] = Mathf.Min(distance[index], distance[PixelIndex(x, y + 1, width, height, repeat)] + 1f);
                        distance[index] = Mathf.Min(distance[index], distance[PixelIndex(x + 1, y + 1, width, height, repeat)] + 1.414214f);
                    }
                }
            }
        }

        internal static Color32[] BuildNormals(float[] heightMap, int width, int height, bool repeat, float normalStrength)
        {
            var pixels = new Color32[heightMap.Length];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = heightMap[PixelIndex(x + 1, y, width, height, repeat)] - heightMap[PixelIndex(x - 1, y, width, height, repeat)];
                    float dy = heightMap[PixelIndex(x, y + 1, width, height, repeat)] - heightMap[PixelIndex(x, y - 1, width, height, repeat)];
                    Vector3 normal = new Vector3(-dx * 3.5f * normalStrength, -dy * 3.5f * normalStrength, 1f).normalized;
                    pixels[y * width + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
                }
            }
            return pixels;
        }

        private static Rect[] GetDrainAreas(string recipe)
        {
            // Bounds use original image pixels measured from the top-left, so atlas UVs and slot directions stay exact.
            switch (recipe)
            {
                case "mixBase_0_1": return new[] { new Rect(0, 52, 256, 73) };
                case "mixBase_1_1": return new[] { new Rect(0, 0, 202, 55), new Rect(0, 91, 191, 57) };
                case "mixBase_2_1": return new[] { new Rect(49, 25, 77, 102) };
                case "mixBase_3": return new[] { new Rect(3, 66, 243, 82), new Rect(3, 176, 48, 70) };
                case "mixBase_4": return new[] { new Rect(26, 50, 88, 69), new Rect(0, 171, 253, 83) };
                case "mixBase_6": return new[] { new Rect(88, 39, 165, 67), new Rect(88, 103, 89, 74) };
                default: return new Rect[0];
            }
        }

        private static int PixelIndex(int x, int y, int width, int height, bool repeat)
        {
            if (repeat)
            {
                x = (x + width) % width;
                y = (y + height) % height;
            }
            else
            {
                x = Mathf.Clamp(x, 0, width - 1);
                y = Mathf.Clamp(y, 0, height - 1);
            }
            return y * width + x;
        }

        private static float Brightness(Color32 color)
        {
            return Mathf.Max(color.r, Mathf.Max(color.g, color.b)) / 255f;
        }
    }
}
