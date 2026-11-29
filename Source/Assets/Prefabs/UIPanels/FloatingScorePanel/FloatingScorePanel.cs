using Lean.Pool;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    /// <summary>Animates reward icons to the visible resource counters without owning reward transactions.</summary>
    public class FloatingScorePanel : Singleton<FloatingScorePanel>
    {
        [Serializable]
        public class ScorePreset
        {
            public float                   width;
            public float                   height;
            public Sprite                  sprite;
            public Color                   color;
            public float                   duration;
            public Tuple<Vector3, Vector3> rotationSpeed;
            public EasingFunction.Ease     ease;

            public ScorePreset(float width, float height, Sprite sprite, Color color, float duration, EasingFunction.Ease ease)
            {
                this.width    = width;
                this.height   = height;
                this.sprite   = sprite;
                this.color    = color;
                this.duration = duration;
                this.ease     = ease;
            }
        }



        public bool Interactable
        {
            get { return panelController.Interactable; }
        }
        public Vector2[] UpperPanel_Corners
        {
            get
            {
                Vector3[] fourCornersArray = new Vector3[4];
                Vector3 origin = (UpperPanel.Instance.Interactable ? target_UpperPanel.position : target_UpperPanelMenu.position) * CanvasController.Instance.ScaleFactorInverse;
                fourCornersArray[0] = origin;
                fourCornersArray[1] = origin;
                fourCornersArray[2] = origin;
                fourCornersArray[3] = origin;
                return fourCornersArray.Select(element => new Vector2(element.x, element.y)).ToArray();
            }
        }
        public Vector2[] UpperPanelKey_Corners
        {
            get
            {
                Vector3[] fourCornersArray = new Vector3[4];
                Vector3 origin = target_UpperPanelKey.position * CanvasController.Instance.ScaleFactorInverse;
                fourCornersArray[0] = origin;
                fourCornersArray[1] = origin;
                fourCornersArray[2] = origin;
                fourCornersArray[3] = origin;
                return fourCornersArray.Select(element => new Vector2(element.x, element.y)).ToArray();
            }
        }
        public Vector2[] UpperPanelNanoCrystal_Corners
        {
            get
            {
                Vector3[] fourCornersArray = new Vector3[4];
                Vector3 origin = target_UpperPanelNanoCrystal.position * CanvasController.Instance.ScaleFactorInverse;
                fourCornersArray[0] = origin;
                fourCornersArray[1] = origin;
                fourCornersArray[2] = origin;
                fourCornersArray[3] = origin;
                return fourCornersArray.Select(element => new Vector2(element.x, element.y)).ToArray();
            }
        }



        public void EmitScore(ScorePreset scorePreset, Vector2 start, Vector2 finish, Action onFinish)
        {
            if (!Interactable)
                Show(true, 0f);

            var rotationSpeed = Vector3.Lerp(scorePreset.rotationSpeed.item_0, scorePreset.rotationSpeed.item_1, UnityEngine.Random.value);

            RectTransform spawn    = pool.Spawn(Vector3.zero, Quaternion.identity, transform, false).GetComponent<RectTransform>();
            spawn.anchoredPosition = start;
            spawn.sizeDelta        = new Vector2(scorePreset.width, scorePreset.height);
            spawn.localRotation    = Quaternion.identity;
            spawn.localScale       = Vector3.one;

            Image image  = spawn.GetComponentInChildren<Image>();
            image.sprite = scorePreset.sprite;
            image.color  = scorePreset.color;
            image.preserveAspect = true;

            scores.Add(new Score(scorePreset, start, finish, rotationSpeed, onFinish, spawn));
        }

        public void BurstBolt(Vector2 start, Action onFinish, int count, float duration, EasingFunction.Ease ease)
        {
            if (!Interactable)
                Show(true, 0f);

            bursts.Add(new Burst(scorePresets[0], start, UpperPanel_Corners, onFinish, count, duration, ease));
        }

        public void BurstKey(Vector2 start, Action onFinish, int count, float duration, EasingFunction.Ease ease)
        {
            if (!Interactable)
                Show(true, 0f);

            bursts.Add(new Burst(scorePresets[1], start, UpperPanelKey_Corners, onFinish, count, duration, ease));
        }

        public void BurstNanoCrystal(Vector2 start, Action onFinish, int count, float duration, EasingFunction.Ease ease)
        {
            if (!Interactable)
                Show(true, 0f);

            bursts.Add(new Burst(scorePresets[2], start, UpperPanelNanoCrystal_Corners, onFinish, count, duration, ease));
        }

        public void Show(bool toggle, float fadeTime)
        {
            panelController.Show(toggle, fadeTime);
        }

        public void ReShow(float fadeTime)
        {
            Show(true, fadeTime);
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        private class Score
        {
            public ScorePreset scorePreset;

            public Vector2       start;
            public Vector2       finish;
            public Vector3       rotationSpeed;
            public Action        onFinish;
            public RectTransform spawn;

            public float timeFromStart;

            public Score(ScorePreset scorePreset, Vector2 start, Vector2 finish, Vector3 rotationSpeed, Action onFinish , RectTransform spawn)
            {
                this.scorePreset   = scorePreset;
                this.start         = start;
                this.finish        = finish;
                this.rotationSpeed = rotationSpeed;
                this.onFinish      = onFinish;
                this.spawn         = spawn;
                this.timeFromStart = 0f;
            }
        }

        private class Burst
        {
            public ScorePreset scorePreset;

            public Vector2   start;
            public Vector2[] finish;
            public Action    onFinish;

            public int                 count;
            public float               duration;
            public EasingFunction.Ease ease;

            public float timeFromStart;
            public int   emitedCount;

            public Burst(ScorePreset scorePreset, Vector2 start, Vector2[] finish, Action onFinish, int count, float duration, EasingFunction.Ease ease)
            {
                this.scorePreset   = scorePreset;
                this.start         = start;
                this.finish        = finish;
                this.onFinish      = onFinish;
                this.count         = count;
                this.duration      = duration;
                this.ease          = ease;
                this.timeFromStart = 0f;
                this.emitedCount   = 0;
            }
        }



        [SerializeField] private PanelController    panelController;
        [SerializeField] private LeanGameObjectPool pool;
        [SerializeField] private List<ScorePreset>  scorePresets;

        private RectTransform target_UpperPanel;
        private RectTransform target_UpperPanelMenu;
        private RectTransform target_UpperPanelKey;
        private RectTransform target_UpperPanelNanoCrystal;

        private List<Score> scores = new List<Score>();
        private List<Burst> bursts = new List<Burst>();



        protected override void Awake()
        {
            Action delayedAwake = () =>
            {
                target_UpperPanel            = UpperPanel.Instance.EnergyTarget;
                target_UpperPanelMenu        = UpperPanelMenu.Instance.EnergyTarget;
                target_UpperPanelKey         = UpperPanelMenu.Instance.KeyTarget;
                target_UpperPanelNanoCrystal = UpperPanelMenu.Instance.NanoCrystalTarget;



                base.Awake();
            };
            ToolBox.WaitForSingletons(delayedAwake, new List<Type> { typeof(UpperPanel), typeof(UpperPanelMenu) });
        }

        void Update()
        {
            for (int i = 0; i < scores.Count; ++i)
            {
                Score score = scores[i];
                score.timeFromStart += Time.deltaTime;
                float t = Mathf.Min(1f, score.timeFromStart / score.scorePreset.duration);

                float arcHeight = Mathf.Min(36f, Vector2.Distance(score.start, score.finish) * 0.05f);
                score.spawn.anchoredPosition = Vector2.LerpUnclamped(score.start, score.finish, ToolBox.GetEase(t, score.scorePreset.ease)) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * arcHeight);
                score.spawn.localScale = Vector3.one * Mathf.Lerp(1f, 0.65f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, t)));
                score.spawn.Rotate(score.rotationSpeed * Time.deltaTime, Space.Self);

                if (t >= 1f)
                {
                    scores.RemoveAt(i);
                    --i;
                    pool.Despawn(score.spawn.gameObject);
                    bool hasEnergyTarget = UpperPanel.Instance.Interactable && Vector2.Distance(score.finish, target_UpperPanel.position * CanvasController.Instance.ScaleFactorInverse) < 1f;
                    if (hasEnergyTarget)
                        UpperPanel.Instance.PulseEnergyTarget();
                    score.onFinish?.Invoke();
                }
            }

            for (int i = 0; i < bursts.Count; ++i)
            {
                Burst burst = bursts[i];
                burst.timeFromStart += Time.deltaTime;
                float t = Mathf.Min(1f, burst.timeFromStart / burst.duration);

                int toEmit = Mathf.CeilToInt(ToolBox.GetEase(t, burst.ease) * burst.count) - burst.emitedCount;
                for (int j = 0; j < toEmit; ++j)
                {
                    ++burst.emitedCount;
                    EmitScore(burst.scorePreset, burst.start, ToolBox.GetRandomPosition(burst.finish), burst.onFinish);
                }

                if (t >= 1f)
                {
                    bursts.RemoveAt(i);
                    --i;
                }
            }

            if (scores.Count == 0 && bursts.Count == 0)
                Show(false, 0f);
        }

        void OnDisable()
        {
            cameraSO.screenSizeChanged.OnRaised -= OnViewChanged;
            Revert();
            FinishAll();
        }

        private void Revert()
        {

        }

        private void Refresh()
        {
            Revert();
        }

        private void FinishAll()
        {
            Score[] pendingScores = scores.ToArray();
            Burst[] pendingBursts = bursts.ToArray();
            scores.Clear();
            bursts.Clear();

            foreach (var score in pendingScores)
            {
                pool.Despawn(score.spawn.gameObject);
                score.onFinish?.Invoke();
            }

            foreach (var burst in pendingBursts)
            {
                int pending = burst.count - burst.emitedCount;
                for (int i = 0; i < pending; ++i)
                    burst.onFinish?.Invoke();
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                panelController = GetComponent<PanelController>();
                pool            = GetComponent<LeanGameObjectPool>();
                if (panelController == null                               ||
                    pool == null                                          ||
                    pool.gameObject == null                               ||
                    scorePresets.Count != 3                               ||
                    scorePresets.Distinct().Count() != scorePresets.Count ||
                    scorePresets.Any(element => element == null))
                {
                    throw new Exception();
                }

                foreach (var element in scorePresets)
                {
                    if (element.width <= 0f    ||
                        element.height <= 0f   ||
                        element.sprite == null ||
                        element.duration <= 0f)
                    {
                        throw new Exception();
                    }
                }
            }
            catch
            {
                Debug.LogError($"Incorrect FloatingScorePanel: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
        private void OnViewChanged(CameraStateSO cameraController)
        {
            if (Interactable)
                FinishAll();
        }


        private void OnEnable()
        {
            cameraSO.screenSizeChanged.OnRaised += OnViewChanged;
        }

    }
}
