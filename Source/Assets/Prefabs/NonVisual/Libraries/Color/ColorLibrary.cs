using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class ColorLibrary : SingletonPersistent<ColorLibrary>
    {
        public Color GetColor(string color)
        {
            return materials.Find(element => element.name == color).color;
        }

        public Material GetMaterial(string color)
        {
            Material result = Instantiate(materials.Find(element => element.name == color));
            result.name = color;
            return result;
        }

        public List<string> GetBodyColors()
        {
            return materials.Select(element => element.name)
                   .Where(element => !element.Contains("Black") && !element.Contains("White") &&
                   (element.EndsWith("_1") || element.EndsWith("_2") || element.EndsWith("_3")))
                   .ToList();

            //return materials.Select(element => element.name)
            //       .Where(element => element != "Black_0" && element != "Black_1").ToList();
        }

        public string GetRandomBodyColor()
        {
            List<string> colors = GetBodyColors();
            colors.RemoveAll(element => !element.EndsWith("_3")           ||
                                        element.Contains("Bougainvillea") ||
                                        element.Contains("Pink")          ||
                                        element.Contains("Black")         ||
                                        element.Contains("White"));
            return colors[Random.Range(0, colors.Count)];
        }

        public List<string> GetEyeColors()
        {
            return materials.Select(element => element.name)
                   .Where(element => element.EndsWith("_3") && !element.Contains("Black") && !element.Contains("White")).ToList();
        }

        public string GetRandomEyeColor()
        {
            List<string> colors = GetEyeColors();
            colors.Remove("Bougainvillea_3");
            colors.Remove("Pink_3");
            return colors[Random.Range(0, colors.Count)];
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private List<Material> materials;



#if UNITY_EDITOR
        public void Sort()
        {
            int CompareName(Material x, Material y)
            {
                var names = new Dictionary<string, int>
                {
                    { "Red",           0},
                    { "Orange",        1},
                    { "Turmeric",      2},
                    { "YellowCheese",  3},
                    { "Yellow",        4},
                    { "GreenGrape",    5},
                    { "Chartreuse",    6},
                    { "GreenPea",      7},
                    { "Green",         8},
                    { "Clover",        9},
                    { "Emerald",       10},
                    { "Malachite",     11},
                    { "Cyan",          12},
                    { "Turquoise",     13},
                    { "Azure",         14},
                    { "RoyalBlue",     15},
                    { "Blue",          16},
                    { "Dioxazine",     17},
                    { "Violet",        18},
                    { "Aniline",       19},
                    { "Magenta",       20},
                    { "Bougainvillea", 21},
                    { "Pink",          22},
                    { "RedPlum",       23},
                    { "White",         24},
                    { "Black",         25}
                };

                return names[x.name.Split(new char[] { '_' }, 2)[0]] - names[y.name.Split(new char[] { '_' }, 2)[0]];
            }

            int CompareTint(Material x, Material y)
            {
                return int.Parse(x.name.Split(new char[] { '_' }, 2)[1]) - int.Parse(y.name.Split(new char[] { '_' }, 2)[1]);
            }



            materials.Sort((x, y) =>
            {
                int result = CompareName(x, y);
                if (result == 0)
                    result = CompareTint(x, y);
                return result;
            });
        }

        public void Validate(Transform root, Transform toValidate)
        {
            List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Resources/Materials/StandardPalette" })
                                 .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                 .ToList();

            materials = new List<Material>();
            foreach (string path in paths)
                materials.Add(AssetDatabase.LoadAssetAtPath<Material>(path));
            Sort();
        }
#endif
    }
}