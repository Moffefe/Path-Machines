using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;



namespace CrazePath
{
    /// <summary>
    /// Presents distant cellar galleries on a fixed world grid, checking road clearance before admitting each bay.
    /// Keeps all scenery below the gameplay foreground and retains visible cells in a bounded pool through camera turns.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class BasementDepthBackdrop : VisualEnvironmentModule
    {
        public const float DefaultBaseHeight = -12f;
        public const float MaximumBackgroundHeight = -3.25f;

        private static readonly int CeilingID = Shader.PropertyToID("_CeilingHeight");
        private static readonly int VisibilityID = Shader.PropertyToID("_Visibility");
        private static readonly int TintID = Shader.PropertyToID("_Tint");

        [Header("Shared architecture")]
        [SerializeField] [Tooltip("Authored lower-hall arch mesh. All scenery uses shared meshes and has no colliders.")] private Mesh architectureMesh;
        [SerializeField] [Tooltip("Tall columns with their capitals above the gameplay camera.")] private Mesh pillarMesh;
        [SerializeField] private Mesh propsMesh;
        [SerializeField] private Material architectureMaterial;
        [SerializeField] private Material propsMaterial;
        [SerializeField] [Range(0f, 1f)] [Tooltip("Stable world-cell proportion of arch modules; the rest contain only tall pillars.")] private float archProbability = 0.3f;
        [SerializeField] [Range(0f, 1f)] [Tooltip("Chance of a small, non-emissive prop cluster near the floor.")] private float propsProbability = 0.22f;
        [Header("Lower atmosphere")]
        [SerializeField] private Mesh mistMesh;
        [SerializeField] private Material mistMaterial;
        [Header("Depth and placement")]
        [SerializeField] [Range(3, 9)] [Tooltip("Odd pool width. Twice gridWidth squared bays cover both visible scenery and its preload margin.")] private int gridWidth = 7;
        [SerializeField] [Min(12f)] private float gridSpacing = 22f;
        [SerializeField] [Tooltip("Bays begin below the route, exposing lower galleries rather than extending the playable floor.")] private float baseHeight = DefaultBaseHeight;
        [SerializeField] [Min(0f)] [Tooltip("Additional clearance outside the complete road width and the architecture footprint.")] private float routeClearance = 4.5f;
        [SerializeField] [Min(0f)] [Tooltip("Architecture remains on the far side of the camera target, avoiding foreground scenery across the robot.")] private float farSideDistance = 18f;
        [SerializeField] [Min(20f)] private float maximumDistance = 100f;
        [SerializeField] [Min(0.1f)] [Tooltip("Time to release scenery after it has left the expanded camera view.")] private float fadeDuration = 1.6f;
        [SerializeField] [Min(1f)] [Tooltip("World-space camera margin used to prepare scenery before it enters the frame and retain it after leaving.")] private float visibilityMargin = 30f;
        [SerializeField] [Range(0.05f, 1f)] private float clearanceRefreshInterval = 0.2f;

        private sealed class Bay
        {
            public Transform transform;
            public MeshRenderer architecture;
            public MeshFilter architectureFilter;
            public MeshRenderer props;
            public bool hasArches;
            public bool hasProps;
            public Vector2Int cell = new Vector2Int(int.MinValue, int.MinValue);
            public Bounds bounds;
            public bool canShow;
            public float visibility;
            public Color tint;
        }

        private struct RoadCorridor
        {
            public Vector3 from;
            public Vector3 to;
            public float radius;
            public Vector2 viewportMin;
            public Vector2 viewportMax;
            public float nearestDepth;
            public float farthestDepth;
            public bool protectScreen;
        }

        private DynamicRoad dynamicRoad;
        private Transform helperRoot;
        private Bay[] bays;
        private Transform lowerMist;
        private MaterialPropertyBlock properties;
        private float nextClearanceRefresh;
        private int roadCount = -1;
        private int roadOffset = -1;
        private RoadCorridor[] roadCorridors = new RoadCorridor[64];
        private int corridorCount;
        private readonly Dictionary<Vector2Int, Bay> worldBays = new Dictionary<Vector2Int, Bay>();
        private readonly Plane[] viewPlanes = new Plane[6];
        private readonly Plane[] retentionPlanes = new Plane[6];
        private Vector3 refreshedCameraPosition;
        private Quaternion refreshedCameraRotation;
        private Matrix4x4 refreshedProjection;
        private bool isPrewarming;



        #region MonoBehaviour Methods
        private void Awake()
        {
            dynamicRoad = DynamicRoad.Instance;
            properties = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            VisualEnvironmentContext context = Context;
            bool canPrepare = Application.isPlaying && context != null && !context.IsReleased && context.Target != null;
            if (!canPrepare)
            {
                if (helperRoot != null && helperRoot.gameObject.activeSelf)
                    helperRoot.gameObject.SetActive(false);
                nextClearanceRefresh = 0f;
                return;
            }

            if (bays == null)
                CreateBays();
            isPrewarming = !helperRoot.gameObject.activeSelf;
            if (isPrewarming)
            {
                worldBays.Clear();
                for (int i = 0; i < bays.Length; ++i)
                {
                    bays[i].cell = new Vector2Int(int.MinValue, int.MinValue);
                    bays[i].visibility = 0f;
                    bays[i].canShow = false;
                    bays[i].architecture.enabled = false;
                    bays[i].props.enabled = false;
                }
                helperRoot.gameObject.SetActive(true);
            }

            Vector3 target = context.Target.position;
            Camera camera = context.Camera;
            lowerMist.position = new Vector3(target.x, transform.position.y + baseHeight + 1.7f, target.z);
            GeometryUtility.CalculateFrustumPlanes(camera, viewPlanes);
            for (int i = 0; i < viewPlanes.Length; ++i)
                retentionPlanes[i] = new Plane(viewPlanes[i].normal, viewPlanes[i].distance + visibilityMargin);

            bool hasRoadChanged = roadCount != dynamicRoad.Road.roadPoints.Count || roadOffset != dynamicRoad.Road.roadPoints.offset;
            bool hasCameraChanged = (camera.transform.position - refreshedCameraPosition).sqrMagnitude > 4f || Quaternion.Angle(camera.transform.rotation, refreshedCameraRotation) > 2f || camera.projectionMatrix != refreshedProjection;
            if (isPrewarming || Time.unscaledTime >= nextClearanceRefresh || hasRoadChanged || hasCameraChanged)
            {
                Refresh(target, camera);
                roadCount = dynamicRoad.Road.roadPoints.Count;
                roadOffset = dynamicRoad.Road.roadPoints.offset;
                refreshedCameraPosition = camera.transform.position;
                refreshedCameraRotation = camera.transform.rotation;
                refreshedProjection = camera.projectionMatrix;
                nextClearanceRefresh = Time.unscaledTime + clearanceRefreshInterval;
            }

            for (int i = 0; i < bays.Length; ++i)
            {
                Bay bay = bays[i];
                if (bay.cell.x != int.MinValue && GeometryUtility.TestPlanesAABB(viewPlanes, bay.bounds))
                    bay.canShow = true;
                bay.visibility = bay.canShow ? 1f : Mathf.MoveTowards(bay.visibility, 0f, Mathf.Min(Time.unscaledDeltaTime, 0.1f) / fadeDuration);
                bool isVisible = bay.visibility > 0.001f;
                bay.architecture.enabled = isVisible;
                bay.props.enabled = isVisible && bay.hasProps;
                if (isVisible)
                {
                    properties.Clear();
                    properties.SetFloat(VisibilityID, bay.visibility);
                    properties.SetFloat(CeilingID, transform.position.y + MaximumBackgroundHeight);
                    properties.SetColor(TintID, bay.tint);
                    bay.architecture.SetPropertyBlock(properties);
                    if (bay.hasProps)
                        bay.props.SetPropertyBlock(properties);
                }
            }
            isPrewarming = false;
        }

        protected override void OnDisable()
        {
            if (helperRoot != null)
                helperRoot.gameObject.SetActive(false);
            base.OnDisable();
        }

        protected override void OnEnvironmentReleased()
        {
            if (helperRoot != null) helperRoot.gameObject.SetActive(false);
            nextClearanceRefresh = 0f;
        }

        private void OnDestroy()
        {
            if (helperRoot != null)
                Destroy(helperRoot.gameObject);
        }

        private void OnValidate()
        {
            gridWidth = Mathf.Clamp(gridWidth | 1, 3, 9);
            gridSpacing = Mathf.Max(12f, gridSpacing);
            routeClearance = Mathf.Max(0f, routeClearance);
            farSideDistance = Mathf.Max(0f, farSideDistance);
            maximumDistance = Mathf.Max(20f, maximumDistance);
            fadeDuration = Mathf.Max(0.1f, fadeDuration);
            visibilityMargin = Mathf.Max(1f, visibilityMargin);
            clearanceRefreshInterval = Mathf.Clamp(clearanceRefreshInterval, 0.05f, 1f);
        }
        #endregion

        private void CreateBays()
        {
            var rootObject = new GameObject("Basement Distant Galleries") { hideFlags = HideFlags.DontSave, layer = 2 };
            helperRoot = rootObject.transform;
            helperRoot.SetParent(transform, false);
            var mistObject = new GameObject("Lower hall floor mist") { layer = 2 };
            lowerMist = mistObject.transform;
            lowerMist.SetParent(helperRoot, false);
            lowerMist.localScale = new Vector3(gridSpacing * gridWidth * 1.6f, 3.4f, gridSpacing * gridWidth * 1.6f);
            mistObject.AddComponent<MeshFilter>().sharedMesh = mistMesh;
            var mistRenderer = mistObject.AddComponent<MeshRenderer>();
            mistRenderer.sharedMaterial = mistMaterial;
            mistRenderer.shadowCastingMode = ShadowCastingMode.Off;
            mistRenderer.receiveShadows = false;
            mistRenderer.lightProbeUsage = LightProbeUsage.Off;
            mistRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            bays = new Bay[gridWidth * gridWidth * 2];
            for (int i = 0; i < bays.Length; ++i)
            {
                var bayObject = new GameObject("Distant Gallery") { layer = 2 };
                bayObject.transform.SetParent(helperRoot, false);
                var architecture = bayObject.AddComponent<MeshRenderer>();
                var architectureFilter = bayObject.AddComponent<MeshFilter>();
                architectureFilter.sharedMesh = pillarMesh;
                architecture.sharedMaterial = architectureMaterial;
                architecture.shadowCastingMode = ShadowCastingMode.Off;
                architecture.receiveShadows = false;
                architecture.lightProbeUsage = LightProbeUsage.Off;
                architecture.reflectionProbeUsage = ReflectionProbeUsage.Off;
                architecture.enabled = false;
                var propsObject = new GameObject("Sparse floor props") { layer = 2 };
                propsObject.transform.SetParent(bayObject.transform, false);
                var props = propsObject.AddComponent<MeshRenderer>();
                propsObject.AddComponent<MeshFilter>().sharedMesh = propsMesh;
                props.sharedMaterial = propsMaterial;
                props.shadowCastingMode = ShadowCastingMode.Off;
                props.receiveShadows = false;
                props.lightProbeUsage = LightProbeUsage.Off;
                props.reflectionProbeUsage = ReflectionProbeUsage.Off;
                props.enabled = false;
                bays[i] = new Bay { transform = bayObject.transform, architecture = architecture, architectureFilter = architectureFilter, props = props };
            }
            rootObject.SetActive(false);
        }

        private void Refresh(Vector3 target, Camera camera)
        {
            RefreshRoadCorridors(target, camera);
            GeometryUtility.CalculateFrustumPlanes(camera, viewPlanes);
            for (int i = 0; i < viewPlanes.Length; ++i)
                retentionPlanes[i] = new Plane(viewPlanes[i].normal, viewPlanes[i].distance + visibilityMargin);

            // Keep accepted cells stable until they leave the expanded camera view.
            for (int i = 0; i < bays.Length; ++i)
            {
                Bay bay = bays[i];
                if (bay.cell.x != int.MinValue)
                    bay.canShow = GeometryUtility.TestPlanesAABB(retentionPlanes, bay.bounds);
            }

            Vector3 cameraForward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            int centerX = Mathf.FloorToInt(target.x / gridSpacing);
            int centerZ = Mathf.FloorToInt(target.z / gridSpacing);
            int half = Mathf.CeilToInt((maximumDistance + visibilityMargin + gridSpacing) / gridSpacing);
            float preloadDistance = maximumDistance + visibilityMargin;
            for (int z = centerZ - half; z <= centerZ + half; ++z)
            {
                for (int x = centerX - half; x <= centerX + half; ++x)
                {
                    var cell = new Vector2Int(x, z);
                    if (worldBays.ContainsKey(cell))
                        continue;

                    Vector3 position = new Vector3((x + 0.5f) * gridSpacing, transform.position.y + baseHeight, (z + 0.5f) * gridSpacing);
                    Quaternion rotation = Quaternion.Euler(0f, ((x ^ z) & 1) * 180f, 0f);
                    bool hasArches = CellHash(x, z, 0x31a53u) % 10000u < archProbability * 10000f;
                    bool hasProps = CellHash(x, z, 0x9b72du) % 10000u < propsProbability * 10000f;
                    Mesh mesh = hasArches ? architectureMesh : pillarMesh;
                    Bounds localBounds = mesh.bounds;
                    if (hasProps)
                        localBounds.Encapsulate(propsMesh.bounds);
                    var bounds = new Bounds(position + rotation * localBounds.center, localBounds.size);
                    Vector3 visibleMaximum = bounds.max;
                    visibleMaximum.y = Mathf.Min(visibleMaximum.y, transform.position.y + MaximumBackgroundHeight);
                    bounds.SetMinMax(bounds.min, visibleMaximum);
                    bool isInPreloadView = bounds.SqrDistance(camera.transform.position) < preloadDistance * preloadDistance && GeometryUtility.TestPlanesAABB(retentionPlanes, bounds);
                    bool canEnterFrame = isPrewarming || !GeometryUtility.TestPlanesAABB(viewPlanes, bounds);
                    Vector3 fromTarget = position - target;
                    fromTarget.y = 0f;
                    bool isInBackground = Vector3.Dot(fromTarget, cameraForward) > farSideDistance;
                    if (!isInPreloadView || !canEnterFrame || !isInBackground || !HasRoadClearance(bounds, camera))
                        continue;

                    Bay available = null;
                    for (int i = 0; i < bays.Length && available == null; ++i)
                    {
                        Bay bay = bays[i];
                        bool isUnassigned = bay.cell.x == int.MinValue;
                        bool canRecycle = !bay.canShow && !GeometryUtility.TestPlanesAABB(viewPlanes, bay.bounds);
                        if (isUnassigned || canRecycle)
                            available = bay;
                    }
                    if (available == null)
                        continue;

                    // Recycling is allowed only outside the real camera view, never by a modulo-grid collision.
                    if (available.cell.x != int.MinValue)
                        worldBays.Remove(available.cell);
                    available.cell = cell;
                    available.transform.SetPositionAndRotation(position, rotation);
                    available.hasArches = hasArches;
                    available.hasProps = hasProps;
                    available.architectureFilter.sharedMesh = mesh;
                    available.bounds = bounds;
                    available.canShow = true;
                    available.visibility = 1f;
                    available.tint = Color.Lerp(new Color(0.75f, 0.83f, 0.9f), new Color(0.9f, 0.93f, 0.95f), (CellHash(x, z, 0x781bfu) & 1023u) / 1023f);
                    worldBays.Add(cell, available);
                }
            }
        }

        private void RefreshRoadCorridors(Vector3 target, Camera camera)
        {
            var points = dynamicRoad.Road.roadPoints.list;
            corridorCount = Mathf.Max(0, points.Count - 1);
            if (roadCorridors.Length < corridorCount)
                System.Array.Resize(ref roadCorridors, Mathf.NextPowerOfTwo(corridorCount));

            for (int i = 0; i < corridorCount; ++i)
            {
                Road.RoadPoint fromPoint = points[i];
                Road.RoadPoint toPoint = points[i + 1];
                Vector3 from = fromPoint.position;
                Vector3 to = toPoint.position;
                bool isCorner = toPoint.cornerCenter != Vector3.zero;
                Vector3 cornerCenter = toPoint.cornerCenterAbsolute;
                float cornerPadding = isCorner ? Vector3.Distance(Vector3.Slerp(from - cornerCenter, to - cornerCenter, 0.5f) + cornerCenter, (from + to) * 0.5f) : 0f;
                var corridor = new RoadCorridor
                {
                    from = new Vector3(from.x, 0f, from.z),
                    to = new Vector3(to.x, 0f, to.z),
                    radius = Mathf.Max(fromPoint.pathCount * fromPoint.pathSpace, toPoint.pathCount * toPoint.pathSpace) * 0.5f + routeClearance + cornerPadding,
                    viewportMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity),
                    viewportMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity),
                    nearestDepth = float.PositiveInfinity,
                    farthestDepth = float.NegativeInfinity,
                    protectScreen = DistanceToSegmentSquared(target, from, to) < 4900f
                };

                // Project the outer edges and full gameplay height, including samples along the curved track.
                // The corridor is cached once per refresh and reused by every distant bay.
                if (corridor.protectScreen)
                {
                    for (int sample = 0; sample <= 4; ++sample)
                    {
                        float progress = sample * 0.25f;
                        Vector3 position = isCorner ? Vector3.Slerp(from - cornerCenter, to - cornerCenter, progress) + cornerCenter : Vector3.Lerp(from, to, progress);
                        Vector3 lateral = isCorner ? Vector3.ProjectOnPlane(position - cornerCenter, Vector3.up).normalized : Vector3.Cross(Vector3.up, to - from).normalized;
                        float halfWidth = Mathf.Lerp(fromPoint.pathCount * fromPoint.pathSpace, toPoint.pathCount * toPoint.pathSpace, progress) * 0.5f + 0.7f;
                        for (int corner = 0; corner < 4; ++corner)
                        {
                            Vector3 world = position + lateral * ((corner & 1) == 0 ? -halfWidth : halfWidth) + Vector3.up * ((corner & 2) == 0 ? 0f : 3f);
                            Vector3 viewport = camera.WorldToViewportPoint(world);
                            corridor.viewportMin = Vector2.Min(corridor.viewportMin, viewport);
                            corridor.viewportMax = Vector2.Max(corridor.viewportMax, viewport);
                            corridor.nearestDepth = Mathf.Min(corridor.nearestDepth, viewport.z);
                            corridor.farthestDepth = Mathf.Max(corridor.farthestDepth, viewport.z);
                        }
                    }
                }
                roadCorridors[i] = corridor;
            }
        }

        private bool HasRoadClearance(Bounds bounds, Camera camera)
        {
            float footprint = new Vector2(bounds.extents.x, bounds.extents.z).magnitude;
            Vector3 center = bounds.center;
            center.y = 0f;
            bool isClear = true;
            Vector2 viewportMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 viewportMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            float nearestDepth = float.PositiveInfinity;
            // Geometry above both the camera and the route cannot occlude a camera-to-road sightline.
            // Clipping this test avoids projecting the offscreen tops of tall columns behind the near plane.
            Bounds screenBounds = bounds;
            Vector3 maximum = bounds.max;
            maximum.y = Mathf.Min(maximum.y, Mathf.Max(camera.transform.position.y, transform.position.y + 3f) + 0.5f);
            screenBounds.SetMinMax(bounds.min, maximum);
            for (int corner = 0; corner < 8; ++corner)
            {
                Vector3 world = screenBounds.center + Vector3.Scale(screenBounds.extents, new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f));
                Vector3 viewport = camera.WorldToViewportPoint(world);
                viewportMin = Vector2.Min(viewportMin, viewport);
                viewportMax = Vector2.Max(viewportMax, viewport);
                nearestDepth = Mathf.Min(nearestDepth, viewport.z);
            }

            for (int i = 0; i < corridorCount && isClear; ++i)
            {
                RoadCorridor corridor = roadCorridors[i];
                float clearance = footprint + corridor.radius;
                isClear = DistanceToSegmentSquared(center, corridor.from, corridor.to) > clearance * clearance;

                if (isClear && corridor.protectScreen)
                {
                    bool isRoadBehindBay = corridor.farthestDepth > nearestDepth && corridor.nearestDepth > 0f;
                    bool hasScreenOverlap = corridor.viewportMax.x + 0.015f > viewportMin.x && corridor.viewportMin.x - 0.015f < viewportMax.x && corridor.viewportMax.y + 0.015f > viewportMin.y && corridor.viewportMin.y - 0.015f < viewportMax.y;
                    isClear = !isRoadBehindBay || !hasScreenOverlap;
                }
            }
            return isClear;
        }

        private static uint CellHash(int x, int z, uint salt)
        {
            unchecked
            {
                uint hash = (uint)x * 73856093u ^ (uint)z * 19349663u ^ salt;
                hash ^= hash >> 16;
                hash *= 0x7feb352du;
                hash ^= hash >> 15;
                hash *= 0x846ca68bu;
                return hash ^ (hash >> 16);
            }
        }

        private static float DistanceToSegmentSquared(Vector3 point, Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            float progress = direction.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(point - from, direction) / direction.sqrMagnitude) : 0f;
            return (point - from - direction * progress).sqrMagnitude;
        }
    }
}
