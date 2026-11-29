using Lean.Pool;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class ConveyorObstacle : MonoBehaviour
    {
        [Serializable]
        private class Enemy
        {
            public string name;
            public float  front;
            public float  rear;
        }

        private class SpawnedEnemy
        {
            public Enemy     enemy;
            public SpawnLink spawnLink;

            public SpawnedEnemy(Enemy enemy, SpawnLink spawnLink)
            {
                this.enemy     = enemy;
                this.spawnLink = spawnLink;
            }
        }



        [SerializeField] private float            playerDistance;
        [SerializeField] private List<Transform>  points;
        [SerializeField] private float            duration;
        [SerializeField] private float            gap;
        [SerializeField] private Transform        spawnsParent;
        [SerializeField] private List<Enemy>      enemies;
        [SerializeField] private ConveyorAnimator conveyorAnimator;
        [SerializeField] private Vector2          conveyorAnimatorAxis;

        private Transform          player;
        private float              distance;
        private List<SpawnedEnemy> spawns;
        private int                index;
        private int                nextIndex;
        private Vector3            direction;



        void Awake()
        {
            player   = GameObject.Find("Player").transform;
            distance = Vector3.Distance(points[0].localPosition, points[1].localPosition);
            spawns   = new List<SpawnedEnemy>();
        }

        void OnEnable()
        {
            index     = UnityEngine.Random.Range(0, 2);
            nextIndex = index == 0 ? 1 : 0;
            direction = (points[nextIndex].localPosition - points[index].localPosition).normalized;

            if (conveyorAnimator != null)
                conveyorAnimator.axis = index == 0 ? conveyorAnimatorAxis : -conveyorAnimatorAxis;

            StartCoroutine(WaitForPlayer());
        }

        void OnDisable()
        {
            spawns.ForEach(element => element.spawnLink.Despawn());
            spawns.Clear();
        }

        private IEnumerator WaitForPlayer()
        {
            yield return new WaitUntil(() => Vector3.Distance(transform.position, player.position) <= playerDistance);
            StartCoroutine(EmitCoroutine());
        }

        private IEnumerator EmitCoroutine()
        {
            // Prewarm
            while (true)
            {
                SpawnedEnemy lastEnemy = spawns.Count > 0 ? spawns[spawns.Count - 1] : null;
                Enemy enemy            = enemies[UnityEngine.Random.Range(0, enemies.Count)];

                float spaceNeeded = gap + enemy.front;
                if (lastEnemy != null)
                    spaceNeeded += lastEnemy.enemy.rear;

                Vector3 localPosition = lastEnemy != null ? lastEnemy.spawnLink.S.transform.localPosition : points[nextIndex].localPosition;
                if (Vector3.Distance(points[index].localPosition, localPosition) < spaceNeeded)
                    break;
                localPosition += (-direction) * spaceNeeded;

                StartCoroutine(SinkCoroutine(enemy, localPosition));
                yield return null;
            }

            while (true)
            {
                SpawnedEnemy lastEnemy = spawns[spawns.Count - 1];
                Enemy enemy            = enemies[UnityEngine.Random.Range(0, enemies.Count)];

                float spaceNeeded = lastEnemy.enemy.rear + gap + enemy.front;

                yield return new WaitUntil(() => lastEnemy.spawnLink.S == null || Vector3.Distance(lastEnemy.spawnLink.S.transform.position, points[index].position) >= spaceNeeded);
                StartCoroutine(SinkCoroutine(enemy, points[index].localPosition));
            }
        }

        private IEnumerator SinkCoroutine(Enemy enemy, Vector3 localPosition)
        {
            SpawnLink spawn = PoolController.Instances["LevelPool"].Spawn(enemy.name, localPosition, Quaternion.identity, spawnsParent, false);
            var enemyAvatarController = spawn.S.GetComponentInChildren<EnemyAvatarController>();
            enemyAvatarController.Pivot.LookAt(points[nextIndex]);
            enemyAvatarController.Walk();

            var spawnedEnemy = new SpawnedEnemy(enemy, spawn);
            spawns.Add(spawnedEnemy);

            yield return Lerp.Transform_localPosition(spawn.S.transform,
                                                      localPosition,
                                                      points[nextIndex].localPosition,
                                                      Vector3.Distance(points[nextIndex].localPosition, localPosition) / distance * duration);

            spawn.Despawn();
            spawns.Remove(spawnedEnemy);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate, string path, List<string> paths)
        {
            try
            {
                if (playerDistance             <= 0f           ||
                    points.Count               != 2            ||
                    points.Distinct().Count()  != points.Count ||
                    points.Any(element => element == null)     ||
                    duration                   <= 0f           ||
                    gap                        <= 0f           ||
                    spawnsParent               == null         ||
                    enemies.Count              == 0            ||
                    enemies.Distinct().Count() != enemies.Count)
                {
                    throw new Exception();
                }

                if (conveyorAnimator != null && conveyorAnimatorAxis.magnitude < 1f)
                    throw new Exception();

                if (ToolBox.CloseEnough(points[0].localPosition, points[1].localPosition))
                    throw new Exception();

                void ResetTransform(Transform transform)
                {
                    transform.localPosition = Vector3.zero;
                    transform.localRotation = Quaternion.identity;
                    transform.localScale    = Vector3.one;
                }
                ResetTransform(spawnsParent);

                foreach (var enemy in enemies)
                {
                    var splits    = path.Split('/');
                    var assetPath = paths.Find(element => element.StartsWith($"Assets/Prefabs/Visual/Sets/{splits[4]}/{splits[5]}/Obstacles") && element.EndsWith($"{enemy.name}.prefab"));
                    var asset = AssetDatabase.LoadAssetAtPath<Transform>(assetPath);
                    if (asset == null || asset.GetComponentInChildren<EnemyAvatarController>() == null)
                        throw new Exception();

                    if (enemy.front <= 0f || enemy.rear <= 0f)
                        throw new Exception();
                }
            }
            catch (Exception e)
            {
                var st    = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line  = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect ConveyorObstacle: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}
