using System;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath.EditorTools
{
    /// <summary>
    /// Extracts relief at the original atlas coordinates. FollowColor contains no synthetic grain or chart-edge bevels.
    /// Generative detail is deterministic, separately masked, and never changes the painted color atlas.
    /// </summary>
    public static class AtlasReliefSynthesis
    {



        #region Public Methods
        public static void Build(Texture2D source, string kind, AtlasReliefRecipe recipe, Color32[] color, int width, int height, float normalStrength, out Color32[] normals, out Color32[] surface, out Color32[] metal)
        {
            recipe = recipe.Clone();
            recipe.Validate();
            bool[] domain = BuildDomain(color);
            BuildPixels(kind, recipe, color, width, height, domain, normalStrength, out normals, out surface, out metal);
        }

        /// <summary>Pure pixel entry point, also used to validate flat inputs, direction and resolution independence.</summary>
        public static void BuildPixels(string kind, AtlasReliefRecipe recipe, Color32[] color, int width, int height, bool[] domain, float normalStrength, out Color32[] normals, out Color32[] surface, out Color32[] metal)
        {
            recipe = recipe.Clone();
            recipe.Validate();
            if (width < 2 || height < 2 || color.Length != width * height || domain.Length != color.Length || normalStrength < 0f || float.IsNaN(normalStrength) || float.IsInfinity(normalStrength))
                throw new ArgumentException("Invalid relief image dimensions, domain or strength.");

            int[] charts = LabelDomain(domain, width, height);
            float resolution = Mathf.Max(width, height) / 512f;
            var logColor = new float[color.Length];
            for (int i = 0; i < color.Length; ++i)
                if (domain[i])
                    logColor[i] = Mathf.Log(Mathf.Max(0.008f, Luminance(color[i])));

            // Chart-local logarithmic differences suppress broad painted illumination without losing dark wood.
            float[] softened = Blur(logColor, charts, width, height, Mathf.Max(1, Mathf.RoundToInt(resolution * 0.5f)));
            float[] local = Blur(softened, charts, width, height, Mathf.Max(2, Mathf.RoundToInt(recipe.FeatureSize * resolution)));
            float[] broad = Blur(local, charts, width, height, Mathf.Max(4, Mathf.RoundToInt(recipe.FeatureSize * resolution * 3f)));
            var detail = new float[color.Length];
            var energy = new float[color.Length];
            for (int i = 0; i < detail.Length; ++i)
            {
                if (!domain[i])
                    continue;

                float fine = softened[i] - local[i];
                fine = Mathf.Sign(fine) * Mathf.Max(0f, Mathf.Abs(fine) - 0.003f);
                float groove = Mathf.Min(0f, local[i] - broad[i] + 0.006f);
                detail[i] = Mathf.Clamp(fine * 0.07f + groove * 0.045f, -0.18f, 0.12f);
                energy[i] = Mathf.Max(Mathf.Abs(fine), Mathf.Abs(groove));
            }

            float[] confidence = Blur(energy, charts, width, height, Mathf.Max(2, Mathf.RoundToInt(recipe.FeatureSize * resolution * 0.5f)));
            var heightMap = new float[color.Length];
            surface = new Color32[color.Length];
            metal = new Color32[color.Length];
            Texture2D overrideImage = LoadInput(recipe.HeightOverride);
            Texture2D generationMask = null;
            Texture2D metalImage = null;
            Texture2D roughnessImage = null;
            Texture2D waterImage = null;
            try
            {
                generationMask = recipe.Mode != AtlasReliefMode.FollowColor && recipe.GeneratedStrength > 0f ? LoadInput(recipe.GenerationMask) : null;
                metalImage = LoadInput(recipe.MetalMask);
                roughnessImage = LoadInput(recipe.RoughnessOverride);
                waterImage = LoadInput(recipe.WaterMask);
                Color32[] overridePixels = overrideImage == null ? null : overrideImage.GetPixels32();
                Color32[] maskPixels = generationMask == null ? null : generationMask.GetPixels32();
                Color32[] metalPixels = metalImage == null ? null : metalImage.GetPixels32();
                Color32[] roughnessPixels = roughnessImage == null ? null : roughnessImage.GetPixels32();
                Color32[] waterPixels = waterImage == null ? null : waterImage.GetPixels32();
                float angle = recipe.GrainAngle * Mathf.Deg2Rad;
                float cosine = Mathf.Cos(angle);
                float sine = Mathf.Sin(angle);
                float seed = (recipe.Seed & 65535) * 0.01723f;
                bool isWood = kind == "Wood" || kind == "Barrel";
                bool isPaper = kind == "Paper";
                bool isStone = kind == "Stone";
                bool isAllMetal = kind == "Metal" || kind == "CastIron";
                bool canGenerate = recipe.Mode != AtlasReliefMode.FollowColor && recipe.GeneratedStrength > 0f;
                bool canFollow = recipe.Mode != AtlasReliefMode.Generative || overrideImage != null;
                for (int y = 0; y < height; ++y)
                    for (int x = 0; x < width; ++x)
                    {
                        int i = y * width + x;
                        heightMap[i] = 0.5f;
                        surface[i] = new Color(0.5f, 1f, 0f, 0f);
                        metal[i] = new Color32(0, 0, 0, 255);
                        if (!domain[i])
                            continue;

                        Color pixel = color[i];
                        float maximum = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
                        float minimum = Mathf.Min(pixel.r, Mathf.Min(pixel.g, pixel.b));
                        float saturation = (maximum - minimum) / Mathf.Max(maximum, 0.01f);
                        float neutralMetal = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.22f, saturation));
                        bool hasLegacyMetalRecipe = recipe.SurfaceKind == AtlasSurfaceKind.Automatic && (kind == "Barrel" || kind == "MixedMetal");
                        float metalAmount = isAllMetal ? 1f : hasLegacyMetalRecipe ? neutralMetal : 0f;
                        float u = (x + 0.5f) / width;
                        float v = (y + 0.5f) / height;
                        if (metalImage != null)
                            metalAmount = Sample(metalPixels, metalImage.width, metalImage.height, u, v);
                        float colorHeight = overrideImage == null ? detail[i] : Sample(overridePixels, overrideImage.width, overrideImage.height, u, v) - 0.5f;
                        float synthetic = 0f;
                        float generatedWeight = 0f;
                        if (canGenerate)
                        {
                            float px = (u * cosine + v * sine) * recipe.GeneratedScale;
                            float py = (-u * sine + v * cosine) * recipe.GeneratedScale;
                            float warp = Mathf.PerlinNoise(px * 7f + seed + 2.3f, py * 7f + seed + 7.8f) * 3f;
                            float woodNoise = (Mathf.PerlinNoise(px * 180f + warp + seed, py * 5f + seed) - 0.5f) * 0.032f;
                            woodNoise += (Mathf.PerlinNoise(px * 321f + warp + seed + 3f, py * 11f + seed) - 0.5f) * 0.012f;
                            float pits = (Mathf.PerlinNoise(px * 137f + seed + 4.3f, py * 137f + seed + 11.7f) - 0.5f) * 0.04f;
                            pits += (Mathf.PerlinNoise(px * 271f + seed, py * 271f + seed + 6f) - 0.5f) * 0.013f;
                            synthetic = isWood || kind == "MixedMetal" ? Mathf.Lerp(woodNoise, pits, metalAmount) : isPaper ? pits * 0.1f : pits;
                            generatedWeight = recipe.GeneratedStrength;
                            if (recipe.Mode == AtlasReliefMode.Hybrid && recipe.FillFlatAreasOnly)
                                generatedWeight *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.004f, 0.035f, confidence[i]));

                            if (generationMask != null)
                                generatedWeight *= Sample(maskPixels, generationMask.width, generationMask.height, u, v);
                        }

                        float extracted = canFollow ? colorHeight * recipe.ColorStrength : 0f;
                        float added = synthetic * generatedWeight;
                        heightMap[i] = Mathf.Clamp(0.5f + extracted + added, 0.04f, 0.96f);
                        float rust = Mathf.Clamp01((pixel.r - pixel.b * 1.08f) / Mathf.Max(maximum, 0.05f) * 3f);
                        float baseRoughness = isPaper ? 0.8f : isStone ? 0.76f : isWood ? Mathf.Lerp(0.65f, 0.43f, metalAmount) : kind == "Soil" ? 0.88f : kind == "Foliage" ? 0.72f : kind == "Generic" ? 0.75f : kind == "CastIron" ? 0.55f : 0.43f;
                        float roughness = baseRoughness + rust * metalAmount * 0.14f + Mathf.Clamp(-extracted * 0.5f, -0.06f, 0.09f) + added * 2f;
                        if (roughnessImage != null)
                            roughness = Sample(roughnessPixels, roughnessImage.width, roughnessImage.height, u, v);
                        float visibility = 1f - Mathf.Clamp01(-extracted * 2f) * 0.15f;
                        float water = waterImage == null ? 0f : Sample(waterPixels, waterImage.width, waterImage.height, u, v);
                        surface[i] = new Color(heightMap[i], roughnessImage == null ? Mathf.Clamp(roughness, 0.28f, 0.95f) : Mathf.Clamp01(roughness), visibility, water);
                        metal[i] = new Color(metalAmount, metalAmount, metalAmount, 1f);
                    }
            }
            finally
            {
                if (overrideImage != null) UnityEngine.Object.DestroyImmediate(overrideImage);
                if (generationMask != null) UnityEngine.Object.DestroyImmediate(generationMask);
                if (metalImage != null) UnityEngine.Object.DestroyImmediate(metalImage);
                if (roughnessImage != null) UnityEngine.Object.DestroyImmediate(roughnessImage);
                if (waterImage != null) UnityEngine.Object.DestroyImmediate(waterImage);
            }

            normals = new Color32[color.Length];
            for (int y = 0; y < height; ++y)
                for (int x = 0; x < width; ++x)
                {
                    int i = y * width + x;
                    normals[i] = new Color32(128, 128, 255, 255);
                    if (!domain[i])
                        continue;

                    int left = x > 0 && charts[i - 1] == charts[i] ? i - 1 : i;
                    int right = x + 1 < width && charts[i + 1] == charts[i] ? i + 1 : i;
                    int below = y > 0 && charts[i - width] == charts[i] ? i - width : i;
                    int above = y + 1 < height && charts[i + width] == charts[i] ? i + width : i;
                    float dx = heightMap[right] - heightMap[left];
                    float dy = heightMap[above] - heightMap[below];
                    Vector3 normal = new Vector3(-dx * 3.5f * normalStrength * resolution, -dy * 3.5f * normalStrength * resolution, 1f).normalized;
                    normals[i] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
                }

            PadMaps(domain, width, height, Mathf.Clamp(Mathf.RoundToInt(resolution * 8f), 4, 64), normals, surface, metal);
        }
        #endregion



        private static bool[] BuildDomain(Color32[] color)
        {
            // Process the complete painted atlas, including charts not used by current scene/prefab instances.
            // Coverage is only a sampling mask: it never introduces a bevel or changes the height by itself.
            var domain = new bool[color.Length];
            int painted = 0;
            bool hasOpaquePixels = false;
            for (int i = 0; i < color.Length; ++i)
            {
                hasOpaquePixels |= color[i].a > 0;
                domain[i] = color[i].a > 0 && Mathf.Max(color[i].r, Mathf.Max(color[i].g, color[i].b)) > 1;
                if (domain[i]) ++painted;
            }

            // A completely black opaque texture is a valid flat material, rather than an empty atlas.
            if (painted == 0 && hasOpaquePixels)
                for (int i = 0; i < color.Length; ++i)
                    domain[i] = color[i].a > 0;

            return domain;
        }

        private static int[] LabelDomain(bool[] domain, int width, int height)
        {
            var labels = new int[domain.Length];
            var queue = new Queue<int>();
            int nextLabel = 0;
            for (int i = 0; i < domain.Length; ++i)
            {
                if (!domain[i] || labels[i] != 0)
                    continue;

                labels[i] = ++nextLabel;
                queue.Enqueue(i);
                while (queue.Count > 0)
                {
                    int pixel = queue.Dequeue();
                    int x = pixel % width;
                    int y = pixel / width;
                    for (int direction = 0; direction < 4; ++direction)
                    {
                        int neighbour = direction == 0 ? (x > 0 ? pixel - 1 : -1) : direction == 1 ? (x + 1 < width ? pixel + 1 : -1) : direction == 2 ? (y > 0 ? pixel - width : -1) : (y + 1 < height ? pixel + width : -1);
                        if (neighbour < 0 || !domain[neighbour] || labels[neighbour] != 0)
                            continue;

                        labels[neighbour] = nextLabel;
                        queue.Enqueue(neighbour);
                    }
                }
            }
            return labels;
        }

        private static float[] Blur(float[] input, int[] labels, int width, int height, int radius)
        {
            var horizontal = new float[input.Length];
            var result = new float[input.Length];
            var prefix = new double[Mathf.Max(width, height) + 1];
            for (int axis = 0; axis < 2; ++axis)
            {
                int lines = axis == 0 ? height : width;
                int length = axis == 0 ? width : height;
                float[] source = axis == 0 ? input : horizontal;
                float[] target = axis == 0 ? horizontal : result;
                for (int line = 0; line < lines; ++line)
                {
                    int start = 0;
                    while (start < length)
                    {
                        int first = axis == 0 ? line * width + start : start * width + line;
                        if (labels[first] == 0) { ++start; continue; }
                        int label = labels[first];
                        int end = start + 1;
                        while (end < length && labels[axis == 0 ? line * width + end : end * width + line] == label) ++end;
                        prefix[0] = 0;
                        for (int position = start; position < end; ++position)
                            prefix[position - start + 1] = prefix[position - start] + source[axis == 0 ? line * width + position : position * width + line];
                        for (int position = start; position < end; ++position)
                        {
                            int low = Mathf.Max(start, position - radius);
                            int high = Mathf.Min(end, position + radius + 1);
                            target[axis == 0 ? line * width + position : position * width + line] = (float)((prefix[high - start] - prefix[low - start]) / (high - low));
                        }
                        start = end;
                    }
                }
            }
            return result;
        }

        private static void PadMaps(bool[] domain, int width, int height, int padding, Color32[] normals, Color32[] surface, Color32[] metal)
        {
            var distance = new byte[domain.Length];
            var queue = new Queue<int>();
            for (int i = 0; i < domain.Length; ++i)
            {
                distance[i] = domain[i] ? (byte)0 : byte.MaxValue;
                if (!domain[i])
                    continue;
                int x = i % width;
                int y = i / width;
                bool isEdge = x > 0 && !domain[i - 1] || x + 1 < width && !domain[i + 1] || y > 0 && !domain[i - width] || y + 1 < height && !domain[i + width];
                if (isEdge) queue.Enqueue(i);
            }
            while (queue.Count > 0)
            {
                int pixel = queue.Dequeue();
                if (distance[pixel] >= padding)
                    continue;
                int x = pixel % width;
                int y = pixel / width;
                for (int direction = 0; direction < 4; ++direction)
                {
                    int neighbour = direction == 0 ? (x > 0 ? pixel - 1 : -1) : direction == 1 ? (x + 1 < width ? pixel + 1 : -1) : direction == 2 ? (y > 0 ? pixel - width : -1) : (y + 1 < height ? pixel + width : -1);
                    if (neighbour < 0 || distance[neighbour] != byte.MaxValue)
                        continue;
                    distance[neighbour] = (byte)(distance[pixel] + 1);
                    normals[neighbour] = normals[pixel];
                    surface[neighbour] = surface[pixel];
                    metal[neighbour] = metal[pixel];
                    queue.Enqueue(neighbour);
                }
            }
        }

        private static Texture2D LoadInput(Texture2D source)
        {
            return source == null ? null : AtlasSurfaceMaps.ReadTexture(source);
        }

        private static float Sample(Color32[] pixels, int width, int height, float u, float v)
        {
            float px = Mathf.Clamp(u * width - 0.5f, 0, width - 1);
            float py = Mathf.Clamp(v * height - 0.5f, 0, height - 1);
            int x = Mathf.FloorToInt(px);
            int y = Mathf.FloorToInt(py);
            float a = Luminance(pixels[y * width + x]);
            float b = Luminance(pixels[y * width + Mathf.Min(width - 1, x + 1)]);
            float c = Luminance(pixels[Mathf.Min(height - 1, y + 1) * width + x]);
            float d = Luminance(pixels[Mathf.Min(height - 1, y + 1) * width + Mathf.Min(width - 1, x + 1)]);
            return Mathf.Lerp(Mathf.Lerp(a, b, px - x), Mathf.Lerp(c, d, px - x), py - y);
        }

        private static float Luminance(Color32 color) { return (color.r * 0.2126f + color.g * 0.7152f + color.b * 0.0722f) / 255f; }
    }
}
