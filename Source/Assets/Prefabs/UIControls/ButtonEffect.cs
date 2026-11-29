using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    public class ButtonEffect : MonoBehaviour
    {
        public enum EffectTrigger
        {
            Click,
            PointerDown,
            PointerUp,
            PointerEnter,
            PointerExit
        }

        public enum Effect
        {
            Pulse,
            Push,
            Color
        }



        public void StartEffect(Effect effect, EffectTrigger effectTrigger, float effectStrength, float duration)
        {
            if (!gameObject.activeInHierarchy)
                return;
            ToolBox.StartCoroutineHolder(gameObject, ref effectCoroutine, EffectCoroutine(effect, effectTrigger, effectStrength, duration));
        }

        public void StartEffectLoop(Effect effect, float effectStrength, float duration)
        {
            if (!gameObject.activeInHierarchy)
                return;
            ToolBox.StartCoroutineHolder(gameObject, ref effectCoroutine2, EffectLoopCoroutine(effect, effectStrength, duration));
        }

        public void StopEffect()
        {
            effectCoroutine?.StopAllCoroutines();
            effectCoroutine2?.StopAllCoroutines();
            Revert();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private EffectTrigger effectTrigger  = EffectTrigger.PointerDown;
        [SerializeField] private Effect        effect         = Effect.Push;
        [SerializeField] private float         effectStrength = 0.07f;
        [SerializeField] private float         duration       = 0.17f;
        [SerializeField] private Color         color;
        [SerializeField] private Image         effectImage;

        private Vector3         originalImageScale;
        private Vector3         originalImagePosition;
        private Color           originalImageColor;
        private CoroutineHolder effectCoroutine;
        private CoroutineHolder effectCoroutine2;



        void Awake()
        {
            effectImage = effectImage ?? GetComponent<Image>();
            if (effectImage != null)
            {
                originalImageScale    = effectImage.rectTransform.localScale;
                originalImagePosition = effectImage.rectTransform.localPosition;
                originalImageColor    = effectImage.color;
            }

            ButtonExposed button = GetComponent<ButtonExposed>();
            switch (effectTrigger)
            {
                case EffectTrigger.Click:
                    button.onClick.AddListener(() => StartEffect(effect, EffectTrigger.Click, effectStrength, duration));
                    break;

                case EffectTrigger.PointerDown:
                    button.onPointerDown.AddListener(() => StartEffect(effect, EffectTrigger.PointerDown, effectStrength, duration));
                    button.onPointerUp.AddListener(() => StartEffect(effect, EffectTrigger.PointerUp, effectStrength, duration));
                    break;

                case EffectTrigger.PointerEnter:
                    button.onPointerEnter.AddListener(() => StartEffect(effect, EffectTrigger.PointerEnter, effectStrength, duration));
                    button.onPointerExit.AddListener(() => StartEffect(effect, EffectTrigger.PointerExit, effectStrength, duration));
                    break;
            }
        }

        void OnDisable()
        {
            Revert();
        }

        private void Revert()
        {
            if (effectImage != null)
            {
                effectImage.rectTransform.localScale    = originalImageScale;
                effectImage.rectTransform.localPosition = originalImagePosition;
                effectImage.color                       = originalImageColor;
            }
        }

        private IEnumerator EffectCoroutine(Effect effect, EffectTrigger effectTrigger, float effectStrength, float duration)
        {
            switch (effect)
            {
                case Effect.Pulse:
                    switch (effectTrigger)
                    {
                        case EffectTrigger.Click:
                            {
                                yield return PulseDown(effectStrength, duration);
                                yield return PulseUp(duration);
                                break;
                            }

                        case EffectTrigger.PointerDown:
                        case EffectTrigger.PointerEnter:
                            {
                                yield return PulseDown(effectStrength, duration);
                                break;
                            }

                        case EffectTrigger.PointerUp:
                        case EffectTrigger.PointerExit:
                            {
                                yield return PulseUp(duration);
                                break;
                            }
                    }
                    break;

                case Effect.Push:
                    switch (effectTrigger)
                    {
                        case EffectTrigger.Click:
                        {
                            yield return PushDown(effectStrength, duration);
                            yield return PushUp(duration);
                            break;
                        }

                        case EffectTrigger.PointerDown:
                        case EffectTrigger.PointerEnter:
                        {
                            yield return PushDown(effectStrength, duration);
                            break;
                        }

                        case EffectTrigger.PointerUp:
                        case EffectTrigger.PointerExit:
                        {
                            yield return PushUp(duration);
                            break;
                        }
                    }
                    break;

                case Effect.Color:
                    switch (effectTrigger)
                    {
                        case EffectTrigger.Click:
                            {
                                yield return ColorDown(duration);
                                yield return ColorUp(duration);
                                break;
                            }

                        case EffectTrigger.PointerDown:
                        case EffectTrigger.PointerEnter:
                            {
                                yield return ColorDown(duration);
                                break;
                            }

                        case EffectTrigger.PointerUp:
                        case EffectTrigger.PointerExit:
                            {
                                yield return ColorUp(duration);
                                break;
                            }
                    }
                    break;
            }

            yield break;
        }

        private IEnumerator EffectLoopCoroutine(Effect effect, float effectStrength, float duration)
        {
            while (true)
                yield return EffectCoroutine(effect, EffectTrigger.Click, effectStrength, duration);
        }

        private IEnumerator PulseDown(float effectStrength, float duration)
        {
            yield return Lerp.RectTransform_localScale(effectImage.rectTransform,
                                                       originalImageScale,
                                                       originalImageScale * (1f + effectStrength),
                                                       duration * 0.7f,
                                                       EasingFunction.Ease.EaseOutCubic, 0f, null, false);
        }

        private IEnumerator PulseUp(float duration)
        {
            yield return Lerp.RectTransform_localScale(effectImage.rectTransform,
                                                       originalImageScale * (1f + effectStrength),
                                                       originalImageScale,
                                                       duration * 0.3f,
                                                       EasingFunction.Ease.Linear, 0f, null, false);
        }

        private IEnumerator PushDown(float effectStrength, float duration)
        {
            yield return Lerp.RectTransform_localPosition(effectImage.rectTransform,
                                                          originalImagePosition,
                                                          originalImagePosition + Vector3.down * effectImage.rectTransform.rect.height * effectStrength,
                                                          duration * 0.2f,
                                                          EasingFunction.Ease.EaseOutCubic, 0f, null, false);
            yield return new WaitForSeconds(duration * 0.5f);
        }

        private IEnumerator PushUp(float duration)
        {
            yield return Lerp.RectTransform_localPosition(effectImage.rectTransform,
                                                          originalImagePosition + Vector3.down * effectImage.rectTransform.rect.height * effectStrength,
                                                          originalImagePosition,
                                                          duration * 0.3f,
                                                          EasingFunction.Ease.Linear, 0f, null, false);
        }

        private IEnumerator ColorDown(float duration)
        {
            effectImage.color = color;
            yield return new WaitForSecondsRealtime(duration * 0.5f);
        }

        private IEnumerator ColorUp(float duration)
        {
            effectImage.color = originalImageColor;
            yield return new WaitForSecondsRealtime(duration * 0.5f);
        }
    }
}