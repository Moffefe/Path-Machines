using UnityEditor;
using UnityEngine;



namespace CrazePath.EditorTools
{
    /// <summary>Optional authored presets keep existing basement outputs readable without restricting the general generator.</summary>
    internal static class AtlasSurfaceMapPresets
    {
        public static string GetRecipeName(Texture2D source, AtlasReliefRecipe recipe)
        {
            return UsesAuthoredFloor(source, recipe) ? BasementSurfaceMaps.GetRecipeName(source) : ResolveKind(source, recipe) + ": " + recipe.Mode;
        }

        public static AtlasSurfaceKind ResolveKind(Texture2D source, AtlasReliefRecipe recipe)
        {
            if (recipe.SurfaceKind != AtlasSurfaceKind.Automatic)
                return recipe.SurfaceKind;
            return BasementPropSurfaceMaps.IsSupported(source) ? BasementPropSurfaceMaps.GetSurfaceKind(source) : AtlasSurfaceKind.Generic;
        }

        public static bool UsesAuthoredFloor(Texture2D source, AtlasReliefRecipe recipe)
        {
            return recipe.SurfaceKind == AtlasSurfaceKind.Automatic && BasementSurfaceMaps.IsSupported(source) && !BasementPropSurfaceMaps.IsSupported(source);
        }

        public static bool TryGetExisting(Texture2D source, out AtlasSurfaceMaps.Result result)
        {
            result = null;
            if (BasementSurfaceMaps.TryGetMaps(source, out BasementSurfaceMaps.Result legacy))
            {
                string metalPath = legacy.Metal == null ? null : AssetDatabase.GetAssetPath(legacy.Metal);
                result = new AtlasSurfaceMaps.Result(source, legacy.NormalPath, legacy.SurfacePath, metalPath);
            }
            return result != null;
        }

        public static AtlasSurfaceMaps.Result GenerateAuthoredFloor(Texture2D source, float strength)
        {
            BasementSurfaceMaps.Result legacy = BasementSurfaceMaps.GenerateTexture(source, strength);
            return new AtlasSurfaceMaps.Result(source, legacy.NormalPath, legacy.SurfacePath);
        }
    }
}
