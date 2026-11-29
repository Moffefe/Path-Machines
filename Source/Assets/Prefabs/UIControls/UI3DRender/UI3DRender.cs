using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Owns a pooled UI model, its framing and a resizable HDR studio capture.</summary>
    public class UI3DRender : Multiton<UI3DRender>
    {
        public enum Effect
        {
            In,
            Out,
            TwistPulse,
            TwistPulseOut
        }



        public RenderTexture RenderTexture
        {
            get;
            private set;
        }
        public Transform Model => modelSpawn?.S != null ? modelSpawn.S.transform : null;
        public float Angle
        {
            get { return axle.localEulerAngles.y; }
        }



        public void SetModel(SpawnLink model, int slot, Vector3? positionCorrection = null, Quaternion? rotationCorrection = null, Vector3? scaleCorrection = null)
        {
            ClearModel(true, false);

            modelSpawn      = model;
            if (Model == null) return;
            axle            = slots[slot].GetChild(0);
            var placeholder = axle.GetChild(0);

            Model.SetParent(placeholder, false);
            Model.localPosition       = Vector3.zero;
            Model.localRotation       = Quaternion.identity;
            Model.localScale          = Vector3.one;
            placeholder.localPosition = positionCorrection ?? Vector3.zero;
            placeholder.localRotation = rotationCorrection ?? Quaternion.identity;
            placeholder.localScale    = scaleCorrection    ?? Vector3.one;

            camera.gameObject.SetActive(true);
            RefreshRenderTextures();
            ChangeLayer("Default", "UI3DRender");
            TurnOffParticles();
        }

        /// <summary>Updates attached meshes without resetting the camera, model placement or render ownership.</summary>
        public void RefreshModel(Action refresh)
        {
            ChangeLayer("UI3DRender", "Default");
            try
            {
                refresh();
            }
            finally
            {
                ChangeLayer("Default", "UI3DRender");
                TurnOffParticles();
            }
        }

        /// <summary>Fits the current model into the orthographic preview without changing the shared camera.</summary>
        public void FitModel(float padding = 0.12f)
        {
            if (Model == null) return;
            var renderers = Model.GetComponentsInChildren<Renderer>().Where(item => item.enabled && !(item is ParticleSystemRenderer) && !(item is TrailRenderer) && item.bounds.size.sqrMagnitude > 0.000001f).ToArray();
            if (renderers.Length == 0) return;
            for (int pass = 0; pass < 2; pass++)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (var item in renderers) bounds.Encapsulate(item.bounds);
                Vector2 minimum = Vector2.one * float.MaxValue;
                Vector2 maximum = Vector2.one * float.MinValue;
                for (int i = 0; i < 8; i++)
                {
                    var point = bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector2 projected = camera.WorldToViewportPoint(point);
                    minimum = Vector2.Min(minimum, projected);
                    maximum = Vector2.Max(maximum, projected);
                }
                if (pass == 0)
                    Model.parent.localScale *= (1f - padding * 2f) / Mathf.Max(maximum.x - minimum.x, maximum.y - minimum.y);
                else
                {
                    Vector2 offset = Vector2.one * .5f - (minimum + maximum) * .5f;
                    Model.parent.position += (camera.transform.right * offset.x * camera.aspect + camera.transform.up * offset.y) * (camera.orthographicSize * 2f);
                }
            }
        }

        /// <summary>Sets a camera-relative viewing angle without changing the shared camera or slot.</summary>
        public void SetViewRotation(float yaw, float elevation)
        {
            if (Model == null) return;
            axle.rotation = camera.transform.rotation * Quaternion.Euler(-elevation, 0f, 0f) * Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>Fits the visible meshes around their base, anchoring that base to a viewport point.</summary>
        public Rect FitModelOnBase(Vector2 viewportBase, float padding = .12f, float modelScale = 1f)
        {
            if (Model == null) return new Rect(viewportBase, Vector2.zero);
            var renderers = Model.GetComponentsInChildren<Renderer>().Where(item => item.enabled && !(item is ParticleSystemRenderer) && !(item is TrailRenderer) && item.localBounds.size.sqrMagnitude > .000001f).ToArray();
            if (renderers.Length == 0) return new Rect(viewportBase, Vector2.zero);
            Bounds localBounds = new Bounds();
            bool first = true;
            Vector2 minimum = Vector2.one * float.MaxValue;
            Vector2 maximum = Vector2.one * float.MinValue;
            foreach (var renderer in renderers)
            {
                Bounds bounds = renderer.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 point = renderer.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    Vector3 local = Model.InverseTransformPoint(point);
                    if (first) { localBounds = new Bounds(local, Vector3.zero); first = false; }
                    else localBounds.Encapsulate(local);
                    Vector2 projected = camera.WorldToViewportPoint(point);
                    minimum = Vector2.Min(minimum, projected);
                    maximum = Vector2.Max(maximum, projected);
                }
            }
            Vector3 basePoint = new Vector3(localBounds.center.x, localBounds.min.y, localBounds.center.z);
            Vector2 projectedBase = camera.WorldToViewportPoint(Model.TransformPoint(basePoint));
            float scale = float.MaxValue;
            if (projectedBase.x - minimum.x > .00001f) scale = Mathf.Min(scale, (viewportBase.x - padding) / (projectedBase.x - minimum.x));
            if (maximum.x - projectedBase.x > .00001f) scale = Mathf.Min(scale, (1f - padding - viewportBase.x) / (maximum.x - projectedBase.x));
            if (projectedBase.y - minimum.y > .00001f) scale = Mathf.Min(scale, (viewportBase.y - padding) / (projectedBase.y - minimum.y));
            if (maximum.y - projectedBase.y > .00001f) scale = Mathf.Min(scale, (1f - padding - viewportBase.y) / (maximum.y - projectedBase.y));
            scale = Mathf.Max(.0001f, scale * modelScale);
            var fitted = new Rect(viewportBase + (minimum - projectedBase) * scale, (maximum - minimum) * scale);
            Model.parent.localScale *= scale;
            projectedBase = camera.WorldToViewportPoint(Model.TransformPoint(basePoint));
            Vector2 offset = viewportBase - projectedBase;
            Model.parent.position += (camera.transform.right * offset.x * camera.aspect + camera.transform.up * offset.y) * (camera.orthographicSize * 2f);
            return fitted;
        }

        /// <summary>Fits a square UI preview on its plinth and returns the combined bounds in the preview slot.</summary>
        public Rect FitModelOnSurface(UnityEngine.UI.RawImage preview, UnityEngine.UI.Image plinth, Vector2 plinthContactPoint, float padding = .045f, float modelScale = 1f)
        {
            Rect slot = ((RectTransform)preview.transform.parent).rect;
            float size = Mathf.Min(slot.width, slot.height);
            preview.rectTransform.anchorMin = preview.rectTransform.anchorMax = new Vector2(.5f, 0f);
            preview.rectTransform.pivot = new Vector2(.5f, 0f);
            preview.rectTransform.sizeDelta = Vector2.one * size;
            preview.rectTransform.anchoredPosition = Vector2.zero;
            Rect surface = plinth.GetPixelAdjustedRect();
            float aspect = plinth.sprite.rect.width / plinth.sprite.rect.height;
            if (surface.width / surface.height > aspect) surface.width = surface.height * aspect;
            else surface.height = surface.width / aspect;
            Vector3 center = plinth.rectTransform.rect.center;
            Vector3 contact = plinth.rectTransform.TransformPoint(center + new Vector3((plinthContactPoint.x - .5f) * surface.width, (plinthContactPoint.y - .5f) * surface.height));
            Vector3 point = preview.rectTransform.InverseTransformPoint(contact);
            Rect image = preview.rectTransform.rect;
            var viewportBase = new Vector2((point.x - image.xMin) / image.width, (point.y - image.yMin) / image.height);
            Rect fitted = FitModelOnBase(viewportBase, padding, modelScale);
            if (surfaceEffects != null)
            {
                float depth = (camera.nearClipPlane + camera.farClipPlane) * .5f;
                surfaceEffects.position = camera.ViewportToWorldPoint(new Vector3(viewportBase.x, viewportBase.y, depth));
                float scale = 2f * camera.orthographicSize * camera.aspect * surface.width / image.width;
                surfaceEffects.localScale = new Vector3(scale, scale, 1f);
            }
            Vector2 imageOrigin = (Vector2)preview.rectTransform.localPosition + image.min;
            Vector2 surfaceCenter = (Vector2)plinth.rectTransform.localPosition + (Vector2)center;
            Vector2 min = Vector2.Min(imageOrigin + Vector2.Scale(fitted.min, image.size), surfaceCenter - surface.size * .5f);
            Vector2 max = Vector2.Max(imageOrigin + Vector2.Scale(fitted.max, image.size), surfaceCenter + surface.size * .5f);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>Mounts a stopped effect on the preview surface. Negative sorting orders go behind the model and positive ones in front.</summary>
        public ParticleSystem PrepareSurfaceEffect(ParticleSystem prefab, float surfaceWidth)
        {
            if (surfaceEffects == null)
            {
                surfaceEffects = new GameObject("Preview surface effects").transform;
                surfaceEffects.SetParent(camera.transform, false);
            }
            var effect = Instantiate(prefab, surfaceEffects, false);
            effect.transform.localScale = Vector3.Scale(effect.transform.localScale, new Vector3(1f / surfaceWidth, 1f / surfaceWidth, 1f));
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            int layer = LayerMask.NameToLayer("UI3DRender");
            float depthOffset = (camera.farClipPlane - camera.nearClipPlane) * .42f;
            foreach (var emitter in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                emitter.gameObject.layer = layer;
                if (emitter.sortingOrder != 0)
                    emitter.transform.position += camera.transform.forward * (emitter.sortingOrder < 0 ? depthOffset : -depthOffset);
            }
            return effect;
        }

        public void UnsetModel(bool despawn = true) => ClearModel(despawn, true);

        private void ClearModel(bool despawn, bool releaseCapture)
        {
            if (surfaceEffects != null)
            {
                surfaceEffects.gameObject.SetActive(false);
                Destroy(surfaceEffects.gameObject);
                surfaceEffects = null;
            }
            if (Model != null)
            {
                ChangeLayer("UI3DRender", "Default");
                if (!despawn) Model.SetParent(null);
            }
            Revert();

            SpawnLink previous = modelSpawn;
            modelSpawn = null;
            axle = null;
            if (despawn) previous?.Despawn();
            if (releaseCapture && captureTexture != null) captureTexture.Release();
        }

        public void Rotate(float angle, bool add = false)
        {
            if (Model == null)
                return;

            if (add)
                axle.Rotate(new Vector3(0f, angle, 0f), Space.Self);
            else
                axle.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        public void Rotate(bool toggle)
        {
            if (Model == null)
                return;

            if (toggle)
                fanAnimator.StartAnimation();
            else
                fanAnimator.StopAnimation();
        }

        public void StartEffect(Effect effect, float duration)
        {
            if (Model == null)
                return;

            switch (effect)
            {
                case Effect.In:
                    axle.localScale = Vector3.zero;
                    break;

                case Effect.Out:
                case Effect.TwistPulse:
                case Effect.TwistPulseOut:
                    axle.localScale = Vector3.one;
                    break;
            }
            ToolBox.StartCoroutineHolder(gameObject, ref effectCoroutine, EffectCoroutine(effect, duration));
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Serializable]
        private enum Size
        {
            Small,
            Medium,
            Large
        }



        [SerializeField] private RenderTexture   template;
        [SerializeField] private Size            size;
        [SerializeField] private Camera          camera;
        [SerializeField] private UI3DStudioCamera studio;
        [SerializeField] private List<Transform> slots;
        [SerializeField] private FanAnimator     fanAnimator;
        [SerializeField] private AnimationCurve  twistCurve;
        [SerializeField] private AnimationCurve  pulseCurve;

        private Transform       axle;
        private Transform surfaceEffects;
        private SpawnLink modelSpawn;
        private RenderTexture captureTexture;
        private CoroutineHolder effectCoroutine;



        protected override void Awake()
        {
            RenderTexture = new RenderTexture(template.descriptor) { name = name + " UI Portrait", filterMode = FilterMode.Bilinear };
            captureTexture = new RenderTexture(1, 1, 24, RenderTextureFormat.ARGBHalf) { name = name + " HDR Capture", filterMode = FilterMode.Bilinear };
            studio.SetOutput(RenderTexture);
            RefreshRenderTextures();
            base.Awake();
        }

        private void LateUpdate()
        {
            if (camera.gameObject.activeInHierarchy) RefreshRenderTextures();
        }

        protected override void OnDestroy()
        {
            UnsetModel();
            base.OnDestroy();
            if (camera != null) camera.targetTexture = null;
            if (RenderTexture != null)
            {
                RenderTexture.Release();
                Destroy(RenderTexture);
            }
            if (captureTexture != null)
            {
                captureTexture.Release();
                Destroy(captureTexture);
            }
        }

        private void RefreshRenderTextures()
        {
            int baseline = size == Size.Large ? 1024 : size == Size.Medium ? 512 : 256;
            int width = Mathf.Clamp(Mathf.CeilToInt(baseline * Screen.height / (1080f * 128f)) * 128, baseline / 2, baseline + baseline / 2);
            width = Mathf.Min(width, SystemInfo.maxTextureSize);
            if (RenderTexture.width != width || !RenderTexture.IsCreated())
            {
                var descriptor = new RenderTextureDescriptor(width, width, RenderTextureFormat.ARGB32, 0) { sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear };
                ResizeTexture(RenderTexture, descriptor);
            }
            if (camera.gameObject.activeInHierarchy && (captureTexture.width != width || !captureTexture.IsCreated()))
            {
                camera.targetTexture = null;
                var descriptor = new RenderTextureDescriptor(width, width, RenderTextureFormat.ARGBHalf, 24) { msaaSamples = 4, sRGB = false };
                descriptor.msaaSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);
                ResizeTexture(captureTexture, descriptor);
                camera.targetTexture = captureTexture;
            }
        }

        private static void ResizeTexture(RenderTexture texture, RenderTextureDescriptor descriptor)
        {
            texture.Release();
            texture.descriptor = descriptor;
            texture.Create();
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderTexture.active = texture;
                GL.Clear(true, true, Color.clear);
            }
            finally { RenderTexture.active = previous; }
        }

        private void Revert()
        {
            if (effectCoroutine != null) effectCoroutine.StopAllCoroutines();

            if (fanAnimator != null) fanAnimator.StopAnimation();
            if (camera != null) camera.gameObject.SetActive(false);
            if (axle != null)
            {
                axle.localPosition = Vector3.zero;
                axle.localRotation = Quaternion.identity;
                axle.localScale = Vector3.one;
            }
        }

        private void ChangeLayer(string from, string to)
        {
            List<GameObject> gameObjects = Model.GetComponentsInChildren<Renderer>(true).Select(element => element.gameObject)
                                           .Concat(Model.GetComponentsInChildren<Light>(true).Select(element => element.gameObject))
                                           .ToList();

            foreach (var gameObject in gameObjects)
            {
                if (gameObject.layer != LayerMask.NameToLayer(from))
                    continue;
                gameObject.layer = LayerMask.NameToLayer(to);
            }
        }

        private void TurnOffParticles()
        {
            ParticleSystem[] particles = Model.GetComponentsInChildren<ParticleSystem>();
            foreach (var particle in particles)
                particle.Stop();
        }

        private IEnumerator EffectCoroutine(Effect effect, float duration)
        {
            switch (effect)
            {
                case Effect.In:
                    yield return InCoroutine(duration);
                    break;
                case Effect.Out:
                    yield return OutCoroutine(duration);
                    break;
                case Effect.TwistPulse:
                    yield return TwistPulseCoroutine(duration);
                    break;
                case Effect.TwistPulseOut:
                    yield return TwistPulseOutCoroutine(duration);
                    break;
            }
        }

        private IEnumerator InCoroutine(float duration)
        {
            yield return Lerp.Transform_localScale(axle,
                                                   axle.localScale,
                                                   Vector3.one,
                                                   duration,
                                                   EasingFunction.Ease.Linear, 0, null, false);
        }

        private IEnumerator OutCoroutine(float duration)
        {
            yield return Lerp.Transform_localScale(axle,
                                                   axle.localScale,
                                                   Vector3.zero,
                                                   duration,
                                                   EasingFunction.Ease.Linear, 0, null, false);
        }

        private IEnumerator TwistPulseCoroutine(float duration)
        {
            effectCoroutine.StartCoroutine(Lerp.Transform_Rotate(axle,
                                                                 axle.localEulerAngles,
                                                                 axle.localEulerAngles + new Vector3(0f, 360f, 0f),
                                                                 duration,
                                                                 twistCurve,
                                                                 0, null, false));
            yield return Lerp.Transform_localScale(axle,
                                                   Vector3.one,
                                                   new Vector3(1.2f, 1.2f, 1.2f),
                                                   duration,
                                                   pulseCurve,
                                                   0, null, false);
        }

        private IEnumerator TwistPulseOutCoroutine(float duration)
        {
            effectCoroutine.StartCoroutine(TwistPulseCoroutine(duration));
            yield return new WaitForSeconds(duration * 0.7f);
            yield return OutCoroutine(duration * 0.3f);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                fanAnimator = GetComponent<FanAnimator>();
                if (template    == null ||
                    camera      == null ||
                    studio      == null ||
                    slots.Count == 0    ||
                    fanAnimator == null)
                {
                    throw new Exception();
                }

                camera.clearFlags          = CameraClearFlags.SolidColor;
                camera.backgroundColor     = Color.clear;
                camera.cullingMask         = 1 << LayerMask.NameToLayer("UI3DRender");
                camera.targetTexture       = template;
                camera.useOcclusionCulling = false;
                camera.renderingPath = RenderingPath.Forward;
                camera.allowHDR = true;
                camera.allowMSAA = true;
                camera.gameObject.SetActive(false);

                fanAnimator.fans = new List<Transform>();
                foreach (var slot in slots)
                {
                    Transform axle     = slot.Find("Axle");
                    axle.localPosition = Vector3.zero;
                    axle.localRotation = Quaternion.identity;
                    axle.localScale    = Vector3.one;
                    fanAnimator.fans.Add(axle);

                    Transform placeholder = axle.Find("Placeholder");
                    placeholder.localPosition = Vector3.zero;
                    placeholder.localRotation = Quaternion.identity;
                    placeholder.localScale    = Vector3.one;
                }
            }
            catch
            {
                Debug.LogError($"Incorrect UI3DRender: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}
