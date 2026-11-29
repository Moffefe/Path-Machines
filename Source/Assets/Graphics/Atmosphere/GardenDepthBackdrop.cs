using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath
{
    /// <summary>Retains bounded, world-anchored garden scenery and ground mist below the procedurally generated route.</summary>
    [DefaultExecutionOrder(110)]
    [DisallowMultipleComponent]
    public sealed class GardenDepthBackdrop : VisualEnvironmentModule
    {
        private static readonly int VisibilityID = Shader.PropertyToID("_Visibility");
        private const int MaximumSlots = 96;
        public const float DefaultCoverage = 0.15f;

        [System.Serializable]
        public sealed class Cluster
        {
            public Mesh[] meshes;
            public Material[] materials;
            public Bounds bounds;
            public float footprintArea;
            public float footprintRadius;
        }

        [Header("Shared scenery")]
        [SerializeField] private Cluster[] clusters = new Cluster[0];
        [SerializeField] private LocalGroundMist mistPrefab;
        private DynamicRoad dynamicRoad;
        [Header("Placement")]
        [SerializeField] private float groundHeight = -5.15f;
        [SerializeField] [Min(8f)] private float spacing = 14f;
        [SerializeField] [Range(0.05f, 0.5f)] [Tooltip("Desired projected tree-canopy and rock area per eligible background cell, excluding road clearance. Capped to prevent neighbouring footprints overlapping.")] private float targetCoverage = DefaultCoverage;
        [SerializeField] [Min(20f)] private float maximumDistance = 80f;
        [SerializeField] [Min(5f)] private float preloadMargin = 24f;
        [SerializeField] [Min(0f)] private float routeClearance = 5f;
        [SerializeField] [Min(0.1f)] private float fadeDuration = 1.8f;

        private sealed class Slot
        {
            public Transform transform;
            public MeshFilter[] filters;
            public MeshRenderer[] renderers;
            public Vector2Int cell = new Vector2Int(int.MinValue, int.MinValue);
            public Bounds bounds;
            public float visibility;
            public bool hasClearance;
        }

        private Transform presentation;
        private LocalGroundMist mist;
        private Slot[] slots;
        private MaterialPropertyBlock properties;
        private readonly Dictionary<Vector2Int, Slot> cells = new Dictionary<Vector2Int, Slot>(MaximumSlots);
        private readonly Plane[] viewPlanes = new Plane[6];
        private readonly Plane[] retentionPlanes = new Plane[6];
        private float nextRefresh;
        private int roadCount = -1;
        private int roadOffset = -1;
        private Vector3 lastCameraPosition;
        private Quaternion lastCameraRotation;



        #region MonoBehaviour Methods
        private void LateUpdate()
        {
            VisualEnvironmentContext context = Context;
            if (dynamicRoad == null) dynamicRoad = DynamicRoad.Instance;
            if (context != null && !context.IsReleased && context.Target != null)
                RefreshPresentation(context.Camera, context.Target.position, Time.unscaledDeltaTime);
            else if (presentation != null && presentation.gameObject.activeSelf)
            {
                presentation.gameObject.SetActive(false);
                cells.Clear();
                for (int i = 0; i < slots.Length; ++i)
                {
                    slots[i].cell = new Vector2Int(int.MinValue, int.MinValue);
                    slots[i].visibility = 0f;
                    slots[i].transform.gameObject.SetActive(false);
                }
            }
        }

        protected override void OnDisable()
        {
            ClearPresentation();
            base.OnDisable();
        }

        protected override void OnEnvironmentReleased()
        {
            ClearPresentation();
        }

        private void OnDestroy()
        {
            ClearPresentation();
        }

        private void OnValidate()
        {
            spacing = Mathf.Max(8f, spacing);
            targetCoverage = Mathf.Clamp(targetCoverage, 0.05f, 0.5f);
            maximumDistance = Mathf.Max(20f, maximumDistance);
            preloadMargin = Mathf.Max(5f, preloadMargin);
            fadeDuration = Mathf.Max(0.1f, fadeDuration);
        }
        #endregion

        #region Public Methods
        public void RefreshPresentation(Camera camera, Vector3 focus, float deltaTime)
        {
            if (clusters.Length == 0 || mistPrefab == null || camera == null)
                return;
            bool isPrewarming = presentation == null || !presentation.gameObject.activeSelf;
            if (presentation == null)
                CreatePresentation();
            presentation.gameObject.SetActive(true);
            GeometryUtility.CalculateFrustumPlanes(camera, viewPlanes);
            for (int i = 0; i < viewPlanes.Length; ++i)
                retentionPlanes[i] = new Plane(viewPlanes[i].normal, viewPlanes[i].distance + preloadMargin);

            mist.transform.position = new Vector3(focus.x, transform.position.y + groundHeight, focus.z);
            mist.Refresh();
            var road = dynamicRoad != null ? dynamicRoad.Road : null;
            int count = road != null ? road.roadPoints.Count : 0;
            int offset = road != null ? road.roadPoints.offset : 0;
            bool hasChanged = count != roadCount || offset != roadOffset || (camera.transform.position - lastCameraPosition).sqrMagnitude > 4f || Quaternion.Angle(camera.transform.rotation, lastCameraRotation) > 2f;
            if (isPrewarming || hasChanged || Time.realtimeSinceStartup >= nextRefresh)
            {
                RefreshCells(camera, focus, isPrewarming, road);
                roadCount = count;
                roadOffset = offset;
                lastCameraPosition = camera.transform.position;
                lastCameraRotation = camera.transform.rotation;
                nextRefresh = Time.realtimeSinceStartup + 0.25f;
            }

            for (int i = 0; i < slots.Length; ++i)
            {
                Slot slot = slots[i];
                if (slot.cell.x == int.MinValue)
                    continue;
                bool isRetained = GeometryUtility.TestPlanesAABB(retentionPlanes, slot.bounds);
                slot.visibility = isRetained && slot.hasClearance ? Mathf.MoveTowards(slot.visibility, 1f, Mathf.Min(deltaTime, 0.1f) / fadeDuration) : Mathf.MoveTowards(slot.visibility, 0f, Mathf.Min(deltaTime, 0.1f) / fadeDuration);
                slot.transform.gameObject.SetActive(slot.visibility > 0f);
                properties.Clear();
                properties.SetFloat(VisibilityID, slot.visibility);
                for (int j = 0; j < slot.renderers.Length; ++j)
                    slot.renderers[j].SetPropertyBlock(properties);
            }
        }

        public void ClearPresentation()
        {
            if (presentation != null)
            {
                if (Application.isPlaying)
                    Destroy(presentation.gameObject);
                else
                    DestroyImmediate(presentation.gameObject);
            }
            presentation = null;
            mist = null;
            slots = null;
            cells.Clear();
            nextRefresh = 0f;
        }
        #endregion

        private void CreatePresentation()
        {
            var root = new GameObject("Garden background presentation") { hideFlags = HideFlags.DontSave, layer = 2 };
            presentation = root.transform;
            presentation.SetParent(transform, false);
            mist = Instantiate(mistPrefab, presentation);
            mist.name = "Garden ground mist";
            properties = new MaterialPropertyBlock();
            int rendererCount = 0;
            for (int i = 0; i < clusters.Length; ++i)
                rendererCount = Mathf.Max(rendererCount, clusters[i].meshes.Length);
            slots = new Slot[MaximumSlots];
            for (int i = 0; i < slots.Length; ++i)
            {
                var go = new GameObject("Garden scenery cell") { layer = 2 };
                go.transform.SetParent(presentation, false);
                var slot = new Slot { transform = go.transform, filters = new MeshFilter[rendererCount], renderers = new MeshRenderer[rendererCount] };
                for (int j = 0; j < rendererCount; ++j)
                {
                    var part = new GameObject("Shared atlas batch") { layer = 2 };
                    part.transform.SetParent(go.transform, false);
                    slot.filters[j] = part.AddComponent<MeshFilter>();
                    var renderer = part.AddComponent<MeshRenderer>();
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    slot.renderers[j] = renderer;
                }
                go.SetActive(false);
                slots[i] = slot;
            }
        }

        private void RefreshCells(Camera camera, Vector3 focus, bool isPrewarming, Road road)
        {
            // A newly generated bend may approach a retained cell; fade that cell instead of keeping scenery beside the new road.
            for (int i = 0; i < slots.Length; ++i)
                if (slots[i].cell.x != int.MinValue)
                    slots[i].hasClearance = HasRoadClearance(slots[i].transform.position, slots[i].bounds.extents.x, focus, road);
            int centerX = Mathf.FloorToInt(focus.x / spacing);
            int centerZ = Mathf.FloorToInt(focus.z / spacing);
            float distance = Application.isMobilePlatform ? maximumDistance * 0.75f : maximumDistance;
            int half = Mathf.CeilToInt((distance + preloadMargin) / spacing);
            for (int z = centerZ - half; z <= centerZ + half; ++z)
            {
                for (int x = centerX - half; x <= centerX + half; ++x)
                {
                    var cell = new Vector2Int(x, z);
                    if (cells.ContainsKey(cell))
                        continue;
                    uint hash = CellHash(x, z);
                    Cluster cluster = clusters[hash % (uint)clusters.Length];
                    Vector3 position = new Vector3((x + 0.5f) * spacing, transform.position.y + groundHeight, (z + 0.5f) * spacing);
                    float horizontalScale = Mathf.Sqrt(targetCoverage * spacing * spacing / Mathf.Max(0.01f, cluster.footprintArea));
                    // The measured footprint stays inside its cell, including rotation, so neighbouring clusters cannot overlap.
                    horizontalScale = Mathf.Min(horizontalScale, spacing * 0.5f / Mathf.Max(0.01f, cluster.footprintRadius));
                    float heightScale = Mathf.Lerp(0.85f, 1f, (hash & 255u) / 255f);
                    Quaternion rotation = Quaternion.Euler(0f, (hash >> 24) / 255f * 360f, 0f);
                    float radius = cluster.footprintRadius * horizontalScale;
                    var bounds = new Bounds(position + Vector3.up * cluster.bounds.center.y * heightScale, new Vector3(radius * 2f, cluster.bounds.size.y * heightScale, radius * 2f));
                    bool isInRange = (position - focus).sqrMagnitude < (distance + preloadMargin) * (distance + preloadMargin);
                    bool canEnter = isPrewarming || !GeometryUtility.TestPlanesAABB(viewPlanes, bounds);
                    if (!isInRange || !canEnter || !GeometryUtility.TestPlanesAABB(retentionPlanes, bounds) || !HasRoadClearance(position, radius, focus, road))
                        continue;
                    Slot available = null;
                    for (int i = 0; i < slots.Length && available == null; ++i)
                        if (slots[i].cell.x == int.MinValue || !GeometryUtility.TestPlanesAABB(retentionPlanes, slots[i].bounds))
                            available = slots[i];
                    if (available == null)
                        continue;
                    if (available.cell.x != int.MinValue)
                        cells.Remove(available.cell);
                    available.cell = cell;
                    available.bounds = bounds;
                    available.visibility = 1f;
                    available.hasClearance = true;
                    available.transform.SetPositionAndRotation(position, rotation);
                    available.transform.localScale = new Vector3(horizontalScale, heightScale, horizontalScale);
                    for (int i = 0; i < available.filters.Length; ++i)
                    {
                        bool hasBatch = i < cluster.meshes.Length;
                        available.renderers[i].enabled = hasBatch;
                        available.filters[i].sharedMesh = hasBatch ? cluster.meshes[i] : null;
                        available.renderers[i].sharedMaterial = hasBatch ? cluster.materials[i] : null;
                    }
                    cells.Add(cell, available);
                }
            }
        }

        private bool HasRoadClearance(Vector3 position, float radius, Vector3 focus, Road road)
        {
            var points = road != null ? road.roadPoints.list : null;
            bool isClear = true;
            if (points == null || points.Count < 2)
            {
                // Keep the initial straight approach clear while route points are being prepared.
                isClear = Mathf.Abs(position.x - focus.x) > radius + routeClearance + 5f;
            }
            else
            {
                for (int i = 1; i < points.Count && isClear; ++i)
                {
                    Road.RoadPoint from = points[i - 1];
                    Road.RoadPoint to = points[i];
                    Vector3 center = to.cornerCenterAbsolute;
                    bool isCorner = to.cornerCenter != Vector3.zero;
                    int samples = isCorner ? 4 : 1;
                    Vector3 a = from.position;
                    float width = Mathf.Max(from.pathCount * from.pathSpace, to.pathCount * to.pathSpace) * 0.5f + routeClearance + radius;
                    for (int sample = 1; sample <= samples && isClear; ++sample)
                    {
                        float t = sample / (float)samples;
                        Vector3 b = isCorner ? Vector3.Slerp(from.position - center, to.position - center, t) + center : to.position;
                        Vector3 p = new Vector3(position.x, 0f, position.z);
                        a.y = 0f;
                        b.y = 0f;
                        Vector3 direction = b - a;
                        float progress = direction.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(p - a, direction) / direction.sqrMagnitude) : 0f;
                        isClear = (p - a - direction * progress).sqrMagnitude > width * width;
                        a = b;
                    }
                }
            }
            return isClear;
        }

        private static uint CellHash(int x, int z)
        {
            unchecked
            {
                uint hash = (uint)x * 73856093u ^ (uint)z * 19349663u ^ 0x4b63d1u;
                hash ^= hash >> 16;
                hash *= 0x7feb352du;
                hash ^= hash >> 15;
                hash *= 0x846ca68bu;
                return hash ^ (hash >> 16);
            }
        }
    }
}
