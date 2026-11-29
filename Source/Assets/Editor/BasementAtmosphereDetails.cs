using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath.EditorTools
{
    /// <summary>
    /// Applies the spatial shaft pattern and restrained emissive shelf details to basement gameplay prefabs.
    /// </summary>
    public static class BasementAtmosphereDetails
    {
        private const string Root = "Assets/Graphics/BasementLighting/Shelves";
        private const string Floors = "Assets/Prefabs/Visual/Sets/Home/Basement/Floors";
        private const string WallShelf = "Assets/Prefabs/Visual/Sets/Home/Basement/Decorations/_W_1/BasementDecoration_W_1.prefab";
        private const string ObstacleShelf = "Assets/Prefabs/Visual/Sets/Home/Basement/Obstacles/_Stationary_2/BasementObstacle_Stationary_2.prefab";



        #region Public Methods
        [MenuItem("Tools/Path Machines/Basement/Apply Shafts And Shelf Details")]
        public static void Apply()
        {
            Directory.CreateDirectory(Root + "/Textures");
            Directory.CreateDirectory(Root + "/Materials");
            AssetDatabase.Refresh();
            Material cyan = BottleMaterial("Glass_mixbottle01_33e47760", "Shelf_Bottle_Teal", new Color(0.08f, 1.6f, 1.25f));
            Material jade = BottleMaterial("Glass_mixbottle02_f35624a4", "Shelf_Bottle_Cyan", new Color(0.08f, 1.5f, 2f));
            Material lime = BottleMaterial("Glass_mixbottle04_12a5bc9d", "Shelf_Bottle_Green", new Color(0.12f, 1.6f, 0.42f));

            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { Floors }).Select(AssetDatabase.GUIDToAssetPath))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var serialized = new SerializedObject(root.GetComponent<BasementLightingAccent>());
                    serialized.FindProperty("patternedWindowShaft").boolValue = true;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ObstacleShelf);
            Transform sourceShelf = source.GetComponentsInChildren<Transform>(true).First(t => t.name == "bookshelf");
            foreach (string path in new[] { WallShelf, ObstacleShelf })
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Transform shelf = root.GetComponentsInChildren<Transform>(true).First(t => t.name == "bookshelf");
                    if (path == WallShelf)
                    {
                        foreach (string name in new[] { "bottle02", "bottle04 (1)" })
                        {
                            string accentName = "Shelf Accent " + name;
                            Transform original = source.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
                            Transform existingBottle = shelf.Find(accentName);
                            GameObject bottle = existingBottle != null ? existingBottle.gameObject : Object.Instantiate(original.gameObject, shelf, false);
                            bottle.name = accentName;
                            Matrix4x4 relative = sourceShelf.worldToLocalMatrix * original.localToWorldMatrix;
                            bottle.transform.localPosition = relative.GetColumn(3);
                            bottle.transform.localRotation = relative.rotation;
                            bottle.transform.localScale = relative.lossyScale;
                        }
                    }

                    foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        string texture = renderer.sharedMaterial.HasProperty("_MainTex") ? AssetDatabase.GetAssetPath(renderer.sharedMaterial.GetTexture("_MainTex")) : "";
                        if (texture.EndsWith("/mixbottle01.png"))
                            renderer.sharedMaterial = cyan;
                        else if (texture.EndsWith("/mixbottle02.png"))
                            renderer.sharedMaterial = jade;
                        else if (texture.EndsWith("/mixbottle04.png"))
                            renderer.sharedMaterial = lime;
                    }

                    Transform existing = root.transform.Find("Shelf Bottle Spill");
                    GameObject spillObject = existing != null ? existing.gameObject : new GameObject("Shelf Bottle Spill");
                    spillObject.transform.SetParent(root.transform, false);
                    Renderer upperBottle = root.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterial == lime).OrderByDescending(r => r.bounds.center.y).First();
                    spillObject.transform.position = upperBottle.bounds.center + (shelf.position - upperBottle.bounds.center).normalized * 0.12f + Vector3.up * 0.08f;
                    Light spill = spillObject.GetComponent<Light>();
                    if (spill == null)
                        spill = spillObject.AddComponent<Light>();
                    spill.type = LightType.Point;
                    spill.color = new Color(0.22f, 1f, 0.58f);
                    spill.intensity = 0.55f;
                    spill.range = 2.1f;
                    spill.shadows = LightShadows.None;
                    spill.bounceIntensity = 0f;
                    spill.cullingMask = 769;
                    BasementLightingAccent accent = root.GetComponent<BasementLightingAccent>();
                    if (accent == null)
                        accent = root.AddComponent<BasementLightingAccent>();
                    var accentSerialized = new SerializedObject(accent);
                    var lights = accentSerialized.FindProperty("accentLights");
                    lights.arraySize = 1;
                    lights.GetArrayElementAtIndex(0).objectReferenceValue = spill;
                    accentSerialized.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Basement shaft pattern and both shelf variants updated.");
        }
        #endregion

        private static Material BottleMaterial(string sourceName, string name, Color emission)
        {
            Material source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Graphics/BasementLighting/Surfaces/Materials/" + sourceName + ".mat");
            string materialPath = Root + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(source) { name = name };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else
                EditorUtility.CopySerialized(source, material);
            material.name = name;

            string atlasPath = AssetDatabase.GetAssetPath(source.GetTexture("_MainTex"));
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            atlas.LoadImage(File.ReadAllBytes(atlasPath));
            Color[] pixels = atlas.GetPixels();
            for (int i = 0; i < pixels.Length; ++i)
            {
                Color color = pixels[i];
                // Green glass has more green than red; neutral labels, cork and black atlas gutters stay dark.
                float glass = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((color.g - color.r * 1.2f) * 18f));
                glass *= Mathf.SmoothStep(0f, 1f, color.g / 0.06f);
                pixels[i] = new Color(glass, glass, glass, 1f);
            }
            var mask = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, false, true);
            mask.SetPixels(pixels);
            mask.Apply();
            string maskPath = Root + "/Textures/" + name + "_Emission.png";
            File.WriteAllBytes(maskPath, mask.EncodeToPNG());
            Object.DestroyImmediate(atlas);
            Object.DestroyImmediate(mask);
            AssetDatabase.ImportAsset(maskPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(maskPath);
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            material.SetTexture("_EmissionMask", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
            material.SetColor("_EmissionColor", emission);
            material.SetFloat("_EmissionThreshold", 0f);
            material.SetFloat("_EmissionFeather", 0.01f);
            material.SetFloat("_EmissionAlbedoWeight", 0.25f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
