using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;



namespace CrazePath.EditorTools
{
    public enum AtlasReliefMode { FollowColor, Generative, Hybrid }
    public enum AtlasSurfaceKind { Automatic, Generic, Wood, Stone, Metal, MixedMetal, CastIron, Barrel, Paper, Soil, Foliage }

    /// <summary>Source-aligned relief controls. Synthetic detail is opt-in for painted wood and stone.</summary>
    [Serializable]
    public sealed class AtlasReliefRecipe
    {
        public AtlasSurfaceKind SurfaceKind = AtlasSurfaceKind.Automatic;
        public AtlasReliefMode Mode = AtlasReliefMode.FollowColor;
        [Range(0f, 3f)] public float ColorStrength = 1f;
        [Range(0f, 2f)] public float GeneratedStrength = 0.25f;
        [Range(2f, 32f)] public float FeatureSize = 8f;
        [Range(-180f, 180f)] public float GrainAngle;
        [Range(0.25f, 4f)] public float GeneratedScale = 1f;
        public int Seed = 17;
        public bool FillFlatAreasOnly = true;
        public Texture2D HeightOverride;
        public Texture2D GenerationMask;
        public Texture2D MetalMask;
        public Texture2D RoughnessOverride;
        public Texture2D WaterMask;

        public AtlasReliefRecipe Clone() { return (AtlasReliefRecipe)MemberwiseClone(); }

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(AtlasSurfaceKind), SurfaceKind) || !Enum.IsDefined(typeof(AtlasReliefMode), Mode) || !IsFinite(ColorStrength) || !IsFinite(GeneratedStrength) || !IsFinite(FeatureSize) || !IsFinite(GrainAngle) || !IsFinite(GeneratedScale))
                throw new ArgumentException("Relief recipe values must be finite and use a supported mode.");

            ColorStrength = Mathf.Clamp(ColorStrength, 0f, 3f);
            GeneratedStrength = Mathf.Clamp(GeneratedStrength, 0f, 2f);
            FeatureSize = Mathf.Clamp(FeatureSize, 2f, 32f);
            GrainAngle = Mathf.Repeat(GrainAngle + 180f, 360f) - 180f;
            GeneratedScale = Mathf.Clamp(GeneratedScale, 0.25f, 4f);
        }

        private static bool IsFinite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
    }

    /// <summary>Editor-only project settings. Each entry retains its source atlas reference and independent recipe.</summary>
    public sealed class AtlasReliefProfileStore : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public Texture2D Source;
            public AtlasReliefRecipe Recipe = new AtlasReliefRecipe();
        }

        public List<Entry> Entries = new List<Entry>();
    }



    public static class AtlasReliefProfiles
    {
        public const string AssetPath = "Assets/Editor/AtlasReliefProfiles.asset";

        public static AtlasReliefRecipe Get(Texture2D source)
        {
            AtlasReliefProfileStore store = AssetDatabase.LoadAssetAtPath<AtlasReliefProfileStore>(AssetPath);
            if (store != null)
                foreach (AtlasReliefProfileStore.Entry entry in store.Entries)
                    if (entry.Source == source && source != null && entry.Recipe != null)
                        return entry.Recipe.Clone();

            // Existing painted assets start with no invented detail. Metal may opt in through the window.
            return new AtlasReliefRecipe();
        }

        public static void Save(Texture2D source, AtlasReliefRecipe recipe)
        {
            AtlasSurfaceMaps.ValidateGeneration(1f);
            if (!AtlasSurfaceMaps.IsSupported(source) || recipe == null)
                throw new ArgumentException("A persistent color texture and recipe are required.");

            AtlasReliefRecipe copy = recipe.Clone();
            copy.Validate();
            AtlasReliefProfileStore store = AssetDatabase.LoadAssetAtPath<AtlasReliefProfileStore>(AssetPath);
            if (store == null)
            {
                store = ScriptableObject.CreateInstance<AtlasReliefProfileStore>();
                AssetDatabase.CreateAsset(store, AssetPath);
            }

            Undo.RecordObject(store, "Save atlas relief recipe");
            AtlasReliefProfileStore.Entry match = store.Entries.Find(entry => entry.Source == source);
            if (match == null)
            {
                match = new AtlasReliefProfileStore.Entry { Source = source };
                store.Entries.Add(match);
            }
            match.Recipe = copy;
            EditorUtility.SetDirty(store);
            AssetDatabase.SaveAssetIfDirty(store);
        }

        public static void Reset(Texture2D source)
        {
            AtlasSurfaceMaps.ValidateGeneration(1f);
            AtlasReliefProfileStore store = AssetDatabase.LoadAssetAtPath<AtlasReliefProfileStore>(AssetPath);
            if (store == null)
                return;

            Undo.RecordObject(store, "Reset atlas relief recipe");
            if (store.Entries.RemoveAll(entry => entry.Source == source) > 0)
            {
                EditorUtility.SetDirty(store);
                AssetDatabase.SaveAssetIfDirty(store);
            }
        }
    }
}
