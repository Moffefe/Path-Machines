using Lean.Pool;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;



namespace CrazePath
{
    /// <summary>Loads Addressable prefab groups and owns every lease created by its Lean pools.</summary>
    public class PoolController : Multiton<PoolController>
    {
        public string LoadedSet { get; private set; }
        public string LoadedLevel { get; private set; }
        public string LastError { get; private set; }
        public bool IsLoading => loadCoroutine != null;
        public bool IsClean => pools.Values.All(pool => pool == null || pool.Spawned + pool.Despawned == 0);
        public bool IsDespawned => activeSpawns.Count == 0;

        [SerializeField] [Tooltip("Lightweight group references. Prefabs load only when a group is requested.")] private PoolCatalogSO catalog;

        private readonly Dictionary<string, LeanGameObjectPool> pools = new(StringComparer.Ordinal);
        private readonly Dictionary<GameObject, SpawnLink> activeSpawns = new();
        private readonly List<AsyncOperationHandle<PoolPrefabGroupSO>> loadedGroups = new();
        private readonly List<AsyncOperationHandle<PoolPrefabGroupSO>> pendingGroups = new();
        private Coroutine loadCoroutine;
        private Action<bool> loadCallback;
        private bool isDisposing;
        private bool isShuttingDown;
        private int loadVersion;



        #region MonoBehaviour Methods
        private void OnEnable() => isShuttingDown = false;
        private void OnDisable() => Shutdown();

        protected override void OnDestroy()
        {
            Shutdown();
            base.OnDestroy();
        }
        #endregion

        #region Public Methods
        public void Load(string set, string level, int preload, Action<bool> onResult)
        {
            string error = catalog == null ? "No pool catalog is assigned." : catalog.GetConfigurationError();
            PoolCatalogSO.Group[] groups = error == null ? catalog.Find(set, level) : Array.Empty<PoolCatalogSO.Group>();
            if (error == null && groups.Length == 0) error = $"No prefab group matches set '{set}' and level '{level}'.";
            if (error == null && preload < 0) error = "Preload cannot be negative.";
            if (error == null && (IsLoading || isDisposing)) error = "Another pool operation is still in progress.";
            if (error == null && (!isActiveAndEnabled || isShuttingDown)) error = "The pool owner is not active.";
            if (error != null)
            {
                LastError = error;
                Debug.LogError($"Cannot load pool '{name}': {error}", this);
                onResult?.Invoke(false);
                return;
            }

            LastError = null;
            loadCallback = onResult;
            loadCoroutine = StartCoroutine(LoadCoroutine(groups, set, level, preload, ++loadVersion));
        }

        public void Unload(Action onResult)
        {
            if (isDisposing) throw new InvalidOperationException("The pool is already being disposed.");
            isDisposing = true;
            Action<bool> canceled = CancelLoad();
            DisposePools();
            ReleaseGroups(loadedGroups);
            isDisposing = false;
            canceled?.Invoke(false);
            onResult?.Invoke();
        }

        public void Clean(Action onResult)
        {
            if (IsLoading || isDisposing) throw new InvalidOperationException("Cannot clean a pool while its content is changing.");
            isDisposing = true;
            ReturnAll();
            foreach (LeanGameObjectPool pool in pools.Values)
                if (pool != null) pool.Clean();
            isDisposing = false;
            onResult?.Invoke();
        }

        public void Despawn(Action onResult)
        {
            if (IsLoading || isDisposing) throw new InvalidOperationException("Cannot despawn a pool while its content is changing.");
            isDisposing = true;
            ReturnAll();
            foreach (LeanGameObjectPool pool in pools.Values)
                if (pool != null && IsSingletonPool(pool.Prefab.name)) pool.Clean();
            isDisposing = false;
            onResult?.Invoke();
        }

        public GameObject GetPrefab(string name) => pools[name].Prefab;

        public SpawnLink Spawn(string name, Vector3 position, Quaternion rotation, Transform parent, bool worldPositionStays)
        {
            if (isDisposing || isShuttingDown) throw new InvalidOperationException($"Cannot spawn '{name}' while pool '{this.name}' is closing.");
            LeanGameObjectPool pool = pools[name];
            GameObject clone = pool.Spawn(position, rotation, parent, worldPositionStays);
            if (activeSpawns.TryGetValue(clone, out SpawnLink previous)) previous.Invalidate();
            var link = new SpawnLink(this, pool, clone);
            activeSpawns[clone] = link;
            return link;
        }

        public SpawnLink Spawn(string name) => Spawn(name, Vector3.zero, Quaternion.identity, null, true);
        public SpawnLink Spawn(string name, Vector3 position, Quaternion rotation) => Spawn(name, position, rotation, null, true);
        public SpawnLink Spawn(string name, Vector3 position, Quaternion rotation, Transform parent) => Spawn(name, position, rotation, parent, true);

        /// <summary>Ends all leases before releasing the prefab dependencies used by their clones.</summary>
        public void Shutdown()
        {
            if (isShuttingDown) return;
            isShuttingDown = true;
            Action<bool> canceled = CancelLoad();
            // OnDisable can run while this transform is being deactivated. End every lease
            // before destroying clones; returning them through Lean would reparent into it.
            GameObject[] clones = activeSpawns.Values.Select(link => link.Invalidate()).ToArray();
            activeSpawns.Clear();
            foreach (GameObject clone in clones)
                if (clone != null) DestroyImmediate(clone);
            DisposePools();
            ReleaseGroups(loadedGroups);
            canceled?.Invoke(false);
        }
        #endregion

        internal void Return(SpawnLink link)
        {
            if (link.Owner != this || !link.Active) return;
            GameObject clone = link.Invalidate();
            if (ReferenceEquals(clone, null)) return;
            if (!activeSpawns.TryGetValue(clone, out SpawnLink current) || current != link) return;
            activeSpawns.Remove(clone);
            if (clone == null) return;
            if (link.Pool != null) link.Pool.Despawn(clone);
            else Destroy(clone);
        }

        private IEnumerator LoadCoroutine(PoolCatalogSO.Group[] groups, string set, string level, int preload, int version)
        {
            IEnumerator operation = LoadContentCoroutine(groups, set, level, preload, version);
            while (true)
            {
                bool hasNext = false;
                object current = null;
                Exception failure = null;
                try
                {
                    hasNext = operation.MoveNext();
                    if (hasNext) current = operation.Current;
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
                if (failure != null)
                {
                    LastError = failure.Message;
                    DisposePools();
                    ReleaseGroups(loadedGroups);
                    ReleaseGroups(pendingGroups);
                    Action<bool> callback = loadCallback;
                    loadCallback = null;
                    loadCoroutine = null;
                    Debug.LogError($"Cannot load pool '{name}': {failure}", this);
                    callback?.Invoke(false);
                    yield break;
                }
                if (!hasNext) yield break;
                yield return current;
            }
        }

        private IEnumerator LoadContentCoroutine(PoolCatalogSO.Group[] groups, string set, string level, int preload, int version)
        {
            // Return the coroutine before a completion callback can start another operation.
            yield return null;
            var prefabs = new List<GameObject>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            string error = null;
            foreach (PoolCatalogSO.Group group in groups)
            {
                var handle = Addressables.LoadAssetAsync<PoolPrefabGroupSO>(group.content.RuntimeKey);
                pendingGroups.Add(handle);
                yield return handle;
                if (version != loadVersion) yield break;
                if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
                {
                    error = $"Cannot load content '{group.set}/{group.level}': {handle.OperationException?.Message}";
                    break;
                }
                GameObject[] groupPrefabs = handle.Result.Prefabs;
                if (groupPrefabs == null || groupPrefabs.Length == 0)
                {
                    error = $"Pool content '{group.set}/{group.level}' is empty.";
                    break;
                }
                foreach (GameObject prefab in groupPrefabs)
                {
                    if (prefab == null) error = $"Pool content '{group.set}/{group.level}' contains a missing prefab.";
                    else if (!names.Add(prefab.name)) error = $"Duplicate prefab name '{prefab.name}' in set '{set}'.";
                    else prefabs.Add(prefab);
                    if (error != null) break;
                }
                if (error != null) break;
            }

            if (error == null)
            {
                DisposePools();
                yield return null;
                if (version != loadVersion) yield break;
                ReleaseGroups(loadedGroups);
                loadedGroups.AddRange(pendingGroups);
                pendingGroups.Clear();
                foreach (GameObject prefab in prefabs)
                {
                    LeanGameObjectPool pool = gameObject.AddComponent<LeanGameObjectPool>();
                    pool.Prefab = prefab;
                    pool.Notification = LeanGameObjectPool.NotificationType.None;
                    pool.Warnings = true;
                    pools.Add(prefab.name, pool);
                }

                int yieldCounter = 0;
                foreach (LeanGameObjectPool pool in pools.Values)
                {
                    if (preload == 0 || IsSingletonPool(pool.Prefab.name)) continue;
                    pool.Preload = preload;
                    pool.PreloadAll();
                    if (++yieldCounter >= 20)
                    {
                        yieldCounter = 0;
                        yield return null;
                        if (version != loadVersion) yield break;
                    }
                }
                LoadedSet = set;
                LoadedLevel = level;
            }
            else
            {
                LastError = error;
                ReleaseGroups(pendingGroups);
                Debug.LogError($"Cannot load pool '{name}': {error}", this);
            }

            Action<bool> callback = loadCallback;
            loadCallback = null;
            loadCoroutine = null;
            callback?.Invoke(error == null);
        }

        private Action<bool> CancelLoad()
        {
            ++loadVersion;
            if (loadCoroutine != null) StopCoroutine(loadCoroutine);
            loadCoroutine = null;
            ReleaseGroups(pendingGroups);
            Action<bool> callback = loadCallback;
            loadCallback = null;
            return callback;
        }

        private void ReturnAll()
        {
            foreach (SpawnLink link in activeSpawns.Values.ToArray()) Return(link);
            foreach (LeanGameObjectPool pool in pools.Values)
                if (pool != null) pool.DespawnAll();
            activeSpawns.Clear();
        }

        private void DisposePools()
        {
            bool wasDisposing = isDisposing;
            isDisposing = true;
            ReturnAll();
            foreach (LeanGameObjectPool pool in pools.Values)
            {
                if (pool == null) continue;
                pool.Clean();
                pool.Prefab = null;
                pool.enabled = false;
                if (Application.isPlaying) Destroy(pool);
                else DestroyImmediate(pool);
            }
            pools.Clear();
            LoadedSet = null;
            LoadedLevel = null;
            isDisposing = wasDisposing;
        }

        private static void ReleaseGroups(List<AsyncOperationHandle<PoolPrefabGroupSO>> groups)
        {
            foreach (var handle in groups)
                if (handle.IsValid()) Addressables.Release(handle);
            groups.Clear();
        }

        private static bool IsSingletonPool(string name) => name.Contains("Ambient") || name.Contains("Planner") || name.Contains("Floor_Start");

#if UNITY_EDITOR
        [ContextMenu("Refresh Prefab Groups")]
        private void RefreshPrefabGroups()
        {
            if (catalog == null) throw new InvalidOperationException("Assign a pool catalog before refreshing content.");
            PoolContentAuthoring.Refresh(catalog);
        }

        [ContextMenu("Validate Prefab Groups")]
        private void ValidatePrefabGroups()
        {
            string error = catalog == null ? "No pool catalog is assigned." : catalog.GetConfigurationError();
            if (error != null) Debug.LogError($"Incorrect pool catalog in '{name}': {error}", this);
        }

#endif
    }
}
