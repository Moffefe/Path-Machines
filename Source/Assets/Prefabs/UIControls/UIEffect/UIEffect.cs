using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;



namespace CrazePath
{
    public class UIEffect : Singleton<UIEffect>
    {
        #region
        public void OnScreenSizeChanged(CameraStateSO cameraController)
        {
            Camera camera = cameraController.Camera;
            Vector3 lowerLeft = camera.ViewportToWorldPoint(new Vector3(0f, 0f, 10f));
            Vector3 upperLeft = camera.ViewportToWorldPoint(new Vector3(0f, 1f, 10f));
            transform.SetPositionAndRotation(lowerLeft, camera.transform.rotation);
            transform.localScale = Vector3.one * (Vector3.Distance(lowerLeft, upperLeft) / referenceWorldHeight);
            Vector3 upperRight = transform.InverseTransformPoint(camera.ViewportToWorldPoint(new Vector3(1f, 1f, 10f)));
            screenSize = new Vector2(upperRight.x, upperRight.y);
        }
        #endregion

        public void StopAll()
        {
            effectCoroutine_0?.StopAllCoroutines();
            effectCoroutine_1?.StopAllCoroutines();
            effectCoroutine_2?.StopAllCoroutines();
            effectCoroutine_3?.StopAllCoroutines();
            particles.ForEach(element => element.gameObject.SetActive(false));
        }

        public void ItemSparkleSoft(Vector2 position)
        {
            ToolBox.StartCoroutineHolder(gameObject, ref effectCoroutine_0, ItemSparkleSoftCoroutine(position));
        }

        public void ItemSparkleDustSoft(Vector2 position)
        {
            ToolBox.StartCoroutineHolder(gameObject, ref effectCoroutine_1, ItemSparkleDustSoftCoroutine(position));
        }

        public void ConfettiBlast(string color)
        {
            ToolBox.StartCoroutineHolder(gameObject, ref effectCoroutine_2, ConfettiBlastCoroutine(color));
        }

        public void CoinFountain(Vector2 position, float startRate, float duration)
        {
            ToolBox.StartCoroutineHolder(gameObject, ref effectCoroutine_3, CoinFountainCoroutine(position, startRate, duration));
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("Shared Presentation contract.")][SerializeField] private PresentationSO presentationSO;
        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        [SerializeField] [Min(0.01f)] [Tooltip("Viewport height used when authoring UI particles, keeping their screen size independent of camera projection.")] private float referenceWorldHeight = 10.8f;
        [SerializeField] private ParticleSystem itemSparkleSoft;
        [SerializeField] private ParticleSystem itemSparkleDustSoft;

        [SerializeField] private ParticleSystem[] confettiBlastBlue;
        [SerializeField] private ParticleSystem[] confettiBlastGreenYellow;
        [SerializeField] private ParticleSystem[] confettiBlastOrangeGreen;
        [SerializeField] private ParticleSystem[] confettiBlastOrangePurple;
        [SerializeField] private ParticleSystem[] confettiBlastRainbow;
        [SerializeField] private ParticleSystem[] confettiBlastRed;

        [SerializeField] private ParticleSystem coinFountain;

        [SerializeField] [HideInInspector] private List<ParticleSystem> particles;

        private Vector2         screenSize;
        private CoroutineHolder effectCoroutine_0;
        private CoroutineHolder effectCoroutine_1;
        private CoroutineHolder effectCoroutine_2;
        private CoroutineHolder effectCoroutine_3;



        void Start()
        {
            OnScreenSizeChanged(cameraSO);
        }

        void OnEnable()
        {
            cameraSO.screenSizeChanged.OnRaised += OnScreenSizeChanged;
            cameraSO.projectionChanged.OnRaised += OnScreenSizeChanged;
        }

        void OnDisable()
        {
            cameraSO.screenSizeChanged.OnRaised -= OnScreenSizeChanged;
            cameraSO.projectionChanged.OnRaised -= OnScreenSizeChanged;
        }

        private Vector3 PositionUIto3D(Vector2 position)
        {
            return new Vector3(ToolBox.Map(0, Screen.width,  0, screenSize.x, position.x),
                               ToolBox.Map(0, Screen.height, 0, screenSize.y, position.y),
                               0f);
        }

        private IEnumerator ItemSparkleSoftCoroutine(Vector2 position)
        {
            itemSparkleSoft.gameObject.SetActive(false);
            itemSparkleSoft.transform.localPosition = PositionUIto3D(position);
            itemSparkleSoft.gameObject.SetActive(true);
            yield break;
        }

        private IEnumerator ItemSparkleDustSoftCoroutine(Vector2 position)
        {
            itemSparkleDustSoft.gameObject.SetActive(false);
            itemSparkleDustSoft.transform.localPosition = PositionUIto3D(position);
            itemSparkleDustSoft.gameObject.SetActive(true);
            yield break;
        }

        private IEnumerator ConfettiBlastCoroutine(string color)
        {
            ParticleSystem[] confettiBlast = confettiBlastBlue;
            switch (color)
            {
                case "GreenYellow":
                    confettiBlast = confettiBlastGreenYellow;
                    break;
                case "OrangeGreen":
                    confettiBlast = confettiBlastOrangeGreen;
                    break;
                case "OrangePurple":
                    confettiBlast = confettiBlastOrangePurple;
                    break;
                case "Rainbow":
                    confettiBlast = confettiBlastRainbow;
                    break;
                case "BlastRed":
                    confettiBlast = confettiBlastRed;
                    break;
            }
            foreach (var element in confettiBlast)
                element.gameObject.SetActive(false);

            int blastIndex = 0;
            float angle    = 0f;
            for (int i = 0; i < 4; ++i)
            {
                Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                float r        = (Screen.width > Screen.height ? Screen.height : Screen.width) * 0.5f * UnityEngine.Random.Range(0.6f, 0.9f);
                float angle_1  = UnityEngine.Random.Range(angle, angle + 120f);
                Vector2 blastPosition = new Vector2(center.x + (r * Mathf.Cos(angle_1 * Mathf.Deg2Rad)),
                                                    center.y + (r * Mathf.Sin(angle_1 * Mathf.Deg2Rad)));

                confettiBlast[blastIndex].gameObject.SetActive(false);
                confettiBlast[blastIndex].transform.localPosition = PositionUIto3D(blastPosition);
                confettiBlast[blastIndex].gameObject.SetActive(true);

                presentationSO.PlaySound(SoundCue.ConfettiBlast);

                ++blastIndex;
                if (blastIndex >= confettiBlast.Length)
                    blastIndex = 0;
                angle += 120f;
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.7f, 1f));
            }
        }

        private IEnumerator CoinFountainCoroutine(Vector2 position, float startRate, float duration)
        {
            coinFountain.gameObject.SetActive(false);
            coinFountain.transform.localPosition = PositionUIto3D(position);
            coinFountain.gameObject.SetActive(true);

            effectCoroutine_3.StartCoroutine(Lerp.EmissionModule_rateOverTimeMultiplier(coinFountain.emission, startRate, 0f, duration, EasingFunction.Ease.EaseInQuad, 0, null, false));

            float step = duration * 0.04f;
            for (float stepSum = 0f; stepSum <= duration; stepSum += step)
            {
                presentationSO.PlaySound(SoundCue.CoinTick, ToolBox.Map(0f, duration, 1f, 1.6f, stepSum));
                yield return new WaitForSeconds(step);
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                particles = new List<ParticleSystem>();
                var properties = GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance);
                foreach (var property in properties)
                {
                    if (property.Name == "particles" || property.Name == "screenSize" || property.Name.Contains("effectCoroutine"))
                        continue;

                    if (property.GetValue(this) == null)
                        throw new Exception();

                    if (property.GetValue(this) as ParticleSystem != null)
                    {
                        ParticleSystem particle = property.GetValue(this) as ParticleSystem;
                        particles.Add(particle);
                    }
                    else if (property.GetValue(this) as ParticleSystem[] != null)
                    {
                        ParticleSystem[] particleArray = property.GetValue(this) as ParticleSystem[];
                        if (particleArray.Length == 0)
                            throw new Exception();
                        foreach (var particle in particleArray)
                        {
                            if (particle == null)
                                throw new Exception();
                        }
                        particles.AddRange(particleArray);
                    }
                }
            }
            catch
            {
                Debug.LogError($"Incorrect UIEffect: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}
