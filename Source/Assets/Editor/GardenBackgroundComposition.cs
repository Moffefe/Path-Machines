using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath.EditorTools
{
    /// <summary>Authors shared garden background batches and a reusable ground-mist prefab while retaining complete source atlases.</summary>
    public static class GardenBackgroundComposition
    {
        private const string Root = "Assets/Graphics/GardenAtmosphere";
        private const string PlannerPath = "Assets/Prefabs/Visual/Sets/Home/Garden/GardenPlanner.prefab";
        private const string BackdropPath = "Assets/Prefabs/Visual/Sets/Home/Separated/Garden_2022-06-10/_BGPlanes/GardenBackdrop.mat";

        private sealed class Source
        {
            public Mesh mesh;
            public Matrix4x4 matrix;
            public Bounds bounds;
            public Material material;
        }



        #region Public Methods
        [MenuItem("Tools/Path Machines/Garden/Apply Background And Mist")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Garden background authoring requires Edit Mode.");
            Directory.CreateDirectory(Root + "/Meshes");
            Directory.CreateDirectory(Root + "/Materials");
            Directory.CreateDirectory(Root + "/Prefabs");
            AssetDatabase.Refresh();
            var temporaryMeshes = new List<Mesh>();
            var clusters = new GardenDepthBackdrop.Cluster[3];
            try
            {
                Source tree = ReadSource("_W_10", "Tree_0", temporaryMeshes);
                Source rock = ReadSource("_W_3", "Rock_1", temporaryMeshes);
                for (int variant = 0; variant < clusters.Length; ++variant)
                {
                    var batches = new Dictionary<Material, List<CombineInstance>>();
                    Add(batches, tree, new Vector3(-2.5f, 0f, -2.3f), 4.8f, variant * 67f, 1.25f);
                    Add(batches, tree, new Vector3(2.4f, 0f, -1.9f), 4.3f, 135f + variant * 41f, 1.25f);
                    Add(batches, tree, new Vector3(-2f, 0f, 2.4f), 3.9f, 235f + variant * 27f, 1.25f);
                    Add(batches, tree, new Vector3(2.5f, 0f, 2.3f), 4.5f, 75f + variant * 59f, 1.25f);
                    Add(batches, rock, new Vector3(-0.8f, 0f, 0.2f), 2.1f, 45f + variant * 73f);
                    Add(batches, rock, new Vector3(1f, 0f, 0.4f), 1.5f, 145f + variant * 29f);
                    Add(batches, rock, new Vector3(-0.3f, 0f, -1.7f), 1.2f, 245f + variant * 37f);
                    var meshes = new List<Mesh>();
                    var materials = new List<Material>();
                    Bounds bounds = new Bounds();
                    bool hasBounds = false;
                    int batchIndex = 0;
                    foreach (var batch in batches.OrderBy(pair => AssetDatabase.GetAssetPath(pair.Key)))
                    {
                        var mesh = new Mesh { name = "Garden_Background_" + variant + "_" + batchIndex, indexFormat = IndexFormat.UInt32 };
                        mesh.CombineMeshes(batch.Value.ToArray(), true, true);
                        mesh.RecalculateBounds();
                        string path = Root + "/Meshes/" + mesh.name + ".asset";
                        Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                        if (saved == null)
                        {
                            AssetDatabase.CreateAsset(mesh, path);
                            saved = mesh;
                        }
                        else
                        {
                            // Assign native mesh buffers explicitly so repeated baking also refreshes the editor's GPU data.
                            saved.Clear();
                            saved.indexFormat = mesh.indexFormat;
                            saved.vertices = mesh.vertices;
                            saved.normals = mesh.normals;
                            saved.uv = mesh.uv;
                            saved.triangles = mesh.triangles;
                            saved.RecalculateBounds();
                            EditorUtility.SetDirty(saved);
                            Object.DestroyImmediate(mesh);
                        }
                        meshes.Add(saved);
                        materials.Add(BackdropMaterial(batch.Key));
                        if (hasBounds)
                            bounds.Encapsulate(saved.bounds);
                        else
                        {
                            bounds = saved.bounds;
                            hasBounds = true;
                        }
                        ++batchIndex;
                    }
                    clusters[variant] = new GardenDepthBackdrop.Cluster { meshes = meshes.ToArray(), materials = materials.ToArray(), bounds = bounds };
                    MeasureFootprint(clusters[variant]);
                    float maximumCoverage = clusters[variant].footprintArea / (4f * clusters[variant].footprintRadius * clusters[variant].footprintRadius);
                    if (maximumCoverage < GardenDepthBackdrop.DefaultCoverage)
                        throw new System.InvalidOperationException("The garden cluster cannot reach the requested coverage without overlapping adjacent cells: " + variant);
                }
            }
            finally
            {
                foreach (Mesh mesh in temporaryMeshes)
                    Object.DestroyImmediate(mesh);
            }

            LocalGroundMist mist = AuthorMist();
            GameObject road = PrefabUtility.LoadPrefabContents(PlannerPath);
            try
            {
                GardenDepthBackdrop backdrop = road.GetComponent<GardenDepthBackdrop>();
                if (backdrop == null)
                    backdrop = road.AddComponent<GardenDepthBackdrop>();
                Configure(backdrop, clusters, mist);
                PrefabUtility.SaveAsPrefabAsset(road, PlannerPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(road); }

            Material ground = AssetDatabase.LoadAssetAtPath<Material>(BackdropPath);
            ground.shader = Shader.Find("CrazePath/Atmosphere/Backdrop Surface");
            ground.SetColor("_Color", new Color(0.76f, 0.82f, 0.72f));
            ground.SetFloat("_WorldScale", 0.17f);
            ground.SetFloat("_Variation", 0.28f);
            ground.SetFloat("_Visibility", 1f);
            EditorUtility.SetDirty(ground);

            AssetDatabase.SaveAssetIfDirty(ground);
            foreach (string path in AssetDatabase.FindAssets("", new[] { Root }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p)))
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(path));
            Debug.Log($"Garden background complete: 3 tree-and-rock clusters, {GardenDepthBackdrop.DefaultCoverage * 100f:0} percent projected footprint coverage per eligible cell, shared local ground mist and Kenney wisps.");
        }

        public static void ApplyLighting()
        {
            Material ground = AssetDatabase.LoadAssetAtPath<Material>(BackdropPath);
            ground.SetColor("_Color", new Color(0.76f, 0.82f, 0.72f));
            EditorUtility.SetDirty(ground);
            AssetDatabase.SaveAssetIfDirty(ground);
            Material volume = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Garden_GroundMist.mat");
            volume.SetColor("_FogColor", new Color(0.63f, 0.73f, 0.75f));
            volume.SetFloat("_Density", 0.16f);
            EditorUtility.SetDirty(volume);
            AssetDatabase.SaveAssetIfDirty(volume);
            Material wisps = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Garden_MistWisps.mat");
            wisps.SetColor("_Color", new Color(0.68f, 0.78f, 0.8f, 0.08f));
            EditorUtility.SetDirty(wisps);
            AssetDatabase.SaveAssetIfDirty(wisps);
            foreach (var source in new[] { new { path = "_W_10", name = "Tree_0" }, new { path = "_W_3", name = "Rock_1" } })
            {
                GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Visual/Sets/Home/Garden/Decorations/" + source.path + "/GardenDecoration" + source.path + ".prefab");
                Material material = root.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == source.name).sharedMaterial;
                Material backdrop = BackdropMaterial(material);
                AssetDatabase.SaveAssetIfDirty(backdrop);
            }
        }
        #endregion

        private static void Configure(GardenDepthBackdrop backdrop, GardenDepthBackdrop.Cluster[] clusters, LocalGroundMist mist)
        {
            var serialized = new SerializedObject(backdrop);
            SerializedProperty entries = serialized.FindProperty("clusters");
            entries.arraySize = clusters.Length;
            for (int i = 0; i < clusters.Length; ++i)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                SerializedProperty meshes = entry.FindPropertyRelative("meshes");
                SerializedProperty materials = entry.FindPropertyRelative("materials");
                meshes.arraySize = clusters[i].meshes.Length;
                materials.arraySize = clusters[i].materials.Length;
                for (int j = 0; j < meshes.arraySize; ++j)
                {
                    meshes.GetArrayElementAtIndex(j).objectReferenceValue = clusters[i].meshes[j];
                    materials.GetArrayElementAtIndex(j).objectReferenceValue = clusters[i].materials[j];
                }
                entry.FindPropertyRelative("bounds").boundsValue = clusters[i].bounds;
                entry.FindPropertyRelative("footprintArea").floatValue = clusters[i].footprintArea;
                entry.FindPropertyRelative("footprintRadius").floatValue = clusters[i].footprintRadius;
            }
            serialized.FindProperty("mistPrefab").objectReferenceValue = mist;
            serialized.FindProperty("targetCoverage").floatValue = GardenDepthBackdrop.DefaultCoverage;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void MeasureFootprint(GardenDepthBackdrop.Cluster cluster)
        {
            const int resolution = 384;
            var occupied = new bool[resolution * resolution];
            Bounds bounds = cluster.bounds;
            float pixelX = bounds.size.x / resolution;
            float pixelZ = bounds.size.z / resolution;
            float radiusSquared = 0f;
            foreach (Mesh mesh in cluster.meshes)
            {
                Vector3[] vertices = mesh.vertices;
                foreach (Vector3 vertex in vertices)
                    radiusSquared = Mathf.Max(radiusSquared, vertex.x * vertex.x + vertex.z * vertex.z);
                int[] triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 va = vertices[triangles[i]], vb = vertices[triangles[i + 1]], vc = vertices[triangles[i + 2]];
                    var a = new Vector2((va.x - bounds.min.x) / pixelX, (va.z - bounds.min.z) / pixelZ);
                    var b = new Vector2((vb.x - bounds.min.x) / pixelX, (vb.z - bounds.min.z) / pixelZ);
                    var c = new Vector2((vc.x - bounds.min.x) / pixelX, (vc.z - bounds.min.z) / pixelZ);
                    float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (Mathf.Abs(area) < 0.00001f)
                        continue;
                    int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), 0, resolution - 1);
                    int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))), 0, resolution - 1);
                    int minZ = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))), 0, resolution - 1);
                    int maxZ = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))), 0, resolution - 1);
                    for (int z = minZ; z <= maxZ; ++z)
                    {
                        for (int x = minX; x <= maxX; ++x)
                        {
                            var p = new Vector2(x + 0.5f, z + 0.5f);
                            float ab = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
                            float bc = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x);
                            float ca = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
                            bool hasNegative = ab < 0f || bc < 0f || ca < 0f;
                            bool hasPositive = ab > 0f || bc > 0f || ca > 0f;
                            if (!hasNegative || !hasPositive)
                                occupied[z * resolution + x] = true;
                        }
                    }
                }
            }
            cluster.footprintArea = occupied.Count(value => value) * pixelX * pixelZ;
            cluster.footprintRadius = Mathf.Sqrt(radiusSquared);
        }

        private static LocalGroundMist AuthorMist()
        {
            Material volumeMaterial = GetMaterial("Garden_GroundMist", "CrazePath/Atmosphere/Local Ground Mist");
            volumeMaterial.SetColor("_FogColor", new Color(0.63f, 0.73f, 0.75f));
            volumeMaterial.SetFloat("_Density", 0.16f);
            volumeMaterial.SetFloat("_NoiseAmount", 0.65f);
            Material wispMaterial = GetMaterial("Garden_MistWisps", "CrazePath/Atmosphere/Ground Mist Wisps");
            wispMaterial.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/Particles/Kenney/SmokeParticles/Textures/PNG/White puff/whitePuff15.png");
            if (wispMaterial.mainTexture == null)
                throw new System.InvalidOperationException("The existing CC0 Kenney smoke texture is required.");
            wispMaterial.SetColor("_Color", new Color(0.68f, 0.78f, 0.8f, 0.08f));
            wispMaterial.SetFloat("_Height", 2.2f);

            var root = new GameObject("Garden_GroundMist") { layer = 2 };
            try
            {
                var volume = new GameObject("Soft height volume") { layer = 2 };
                volume.transform.SetParent(root.transform, false);
                volume.transform.localPosition = Vector3.up * 1.1f;
                volume.transform.localScale = new Vector3(230f, 2.2f, 230f);
                // Reuse the already-authored unit box from the basement instead of creating another mesh asset.
                volume.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Graphics/BasementLighting/LowerHall/Meshes/LowerHall_MistVolume.asset");
                var renderer = volume.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = volumeMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

                var particleObject = new GameObject("Sparse drifting ground wisps") { layer = 2 };
                particleObject.transform.SetParent(root.transform, false);
                particleObject.transform.localPosition = Vector3.up * 0.9f;
                ParticleSystem particles = particleObject.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particles.useAutoRandomSeed = false;
                particles.randomSeed = 2741;
                var main = particles.main;
                main.duration = 32f;
                main.loop = true;
                main.prewarm = true;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 24;
                main.startLifetime = new ParticleSystem.MinMaxCurve(22f, 32f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(12f, 22f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var emission = particles.emission;
                emission.rateOverTime = 0.65f;
                var shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(125f, 0.6f, 125f);
                var velocity = particles.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = 0.045f;
                velocity.y = 0f;
                velocity.z = 0.025f;
                var color = particles.colorOverLifetime;
                color.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
                color.color = gradient;
                var particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
                particleRenderer.sharedMaterial = wispMaterial;
                particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
                particleRenderer.receiveShadows = false;
                particleRenderer.lightProbeUsage = LightProbeUsage.Off;
                particleRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                particleRenderer.maxParticleSize = 0.25f;
                var mist = root.AddComponent<LocalGroundMist>();
                var serialized = new SerializedObject(mist);
                serialized.FindProperty("volume").objectReferenceValue = renderer;
                serialized.FindProperty("wisps").objectReferenceValue = particles;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Garden_GroundMist.prefab");
                return saved.GetComponent<LocalGroundMist>();
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Source ReadSource(string decoration, string name, List<Mesh> temporary)
        {
            string path = decoration.StartsWith("Assets/") ? decoration : "Assets/Prefabs/Visual/Sets/Home/Garden/Decorations/" + decoration + "/GardenDecoration" + decoration + ".prefab";
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            MeshFilter filter = root.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == name);
            Mesh original = filter.sharedMesh;
            var mesh = new Mesh { name = original.name + "_BackgroundBake", indexFormat = original.indexFormat };
            using (Mesh.MeshDataArray data = MeshUtility.AcquireReadOnlyMeshData(original))
            {
                Mesh.MeshData input = data[0];
                using (var vertices = new NativeArray<Vector3>(input.vertexCount, Allocator.Temp))
                using (var normals = new NativeArray<Vector3>(input.vertexCount, Allocator.Temp))
                using (var uvs = new NativeArray<Vector2>(input.vertexCount, Allocator.Temp))
                {
                    input.GetVertices(vertices);
                    input.GetNormals(normals);
                    input.GetUVs(0, uvs);
                    mesh.vertices = vertices.ToArray();
                    mesh.normals = normals.ToArray();
                    mesh.uv = uvs.ToArray();
                }
                mesh.subMeshCount = input.subMeshCount;
                for (int i = 0; i < input.subMeshCount; ++i)
                {
                    using (var indices = new NativeArray<int>(input.GetSubMesh(i).indexCount, Allocator.Temp))
                    {
                        input.GetIndices(indices, i, true);
                        mesh.SetTriangles(indices.ToArray(), i);
                    }
                }
            }
            temporary.Add(mesh);
            Matrix4x4 matrix = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            Vector3[] points = mesh.vertices;
            Bounds bounds = new Bounds(matrix.MultiplyPoint3x4(points[0]), Vector3.zero);
            for (int i = 1; i < points.Length; ++i)
                bounds.Encapsulate(matrix.MultiplyPoint3x4(points[i]));
            Material[] materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
            if (mesh.subMeshCount != 1 || materials.Length != 1)
                throw new System.InvalidOperationException("Background source needs one complete atlas slot: " + path + "/" + name);
            return new Source { mesh = mesh, matrix = matrix, bounds = bounds, material = materials[0] };
        }

        private static void Add(Dictionary<Material, List<CombineInstance>> batches, Source source, Vector3 position, float height, float angle, float horizontalStretch = 1f)
        {
            if (!batches.TryGetValue(source.material, out List<CombineInstance> instances))
            {
                instances = new List<CombineInstance>();
                batches.Add(source.material, instances);
            }
            Vector3 bottomCenter = new Vector3(source.bounds.center.x, source.bounds.min.y, source.bounds.center.z);
            float scale = height / Mathf.Max(0.001f, source.bounds.size.y);
            Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.Euler(0f, angle, 0f), new Vector3(scale * horizontalStretch, scale, scale * horizontalStretch)) * Matrix4x4.Translate(-bottomCenter) * source.matrix;
            instances.Add(new CombineInstance { mesh = source.mesh, transform = matrix });
        }

        private static Material BackdropMaterial(Material source)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
            Material material = GetMaterial("Garden_BackgroundAtlas_" + guid.Substring(0, 8), "CrazePath/Atmosphere/Backdrop Surface");
            material.mainTexture = source.mainTexture;
            material.mainTextureScale = source.mainTextureScale;
            material.mainTextureOffset = source.mainTextureOffset;
            Color tint = source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
            material.SetColor("_Color", tint * new Color(0.88f, 0.94f, 0.87f, 1f));
            material.SetFloat("_WorldScale", 0f);
            material.SetFloat("_Variation", 0f);
            material.SetFloat("_Visibility", 1f);
            material.SetFloat("_Cutoff", 0f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material GetMaterial(string name, string shaderName)
        {
            string path = Root + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (shader == null || ShaderUtil.ShaderHasError(shader))
                throw new System.InvalidOperationException("A compiled atmosphere shader is required: " + shaderName);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else
                material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
