using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    public class DisplayEffect : MonoBehaviour
    {
        public void EnableScreen(float startDuration, float duration)
        {
            if (!gameObject.activeInHierarchy)
                return;
            ToolBox.StartCoroutineHolder(gameObject, ref effectCoroutine, EnableScreenCoroutine(startDuration, duration));
        }

        public void DisableScreen(float endDuration, float duration)
        {
            if (!gameObject.activeInHierarchy)
                return;
            ToolBox.StartCoroutineHolder(gameObject, ref effectCoroutine, DisableScreenCoroutine(endDuration, duration));
        }

        public void Flicker(float duration)
        {
            if (!gameObject.activeInHierarchy)
                return;
            ToolBox.StartCoroutineHolder(gameObject, ref effectCoroutine2, FlickerCoroutine(duration));
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        [SerializeField] private CanvasGroup    screen;
        [SerializeField] private AnimationCurve flickerCurve;

        private float originalScreenAlpha;

        private CoroutineHolder effectCoroutine;
        private CoroutineHolder effectCoroutine2;



        void Awake()
        {
            originalScreenAlpha = screen.alpha;
        }

        void OnDisable()
        {
            Revert();
        }

        private void Revert()
        {
            screen.alpha = originalScreenAlpha;
        }

        private IEnumerator EnableScreenCoroutine(float startDuration, float duration)
        {
            effectCoroutine.StartCoroutine(Lerp.CanvasGroup_alpha(screen,
                                                                  0f,
                                                                  1f,
                                                                  startDuration,
                                                                  EasingFunction.Ease.Linear, 0f, null, false));
            yield break;
        }

        private IEnumerator DisableScreenCoroutine(float endDuration, float duration)
        {
            effectCoroutine.StartCoroutine(Lerp.CanvasGroup_alpha(screen,
                                                                  1f,
                                                                  0f,
                                                                  endDuration,
                                                                  EasingFunction.Ease.Linear, 0f, null, false));
            yield break;
        }

        private IEnumerator FlickerCoroutine(float duration)
        {
            yield return Lerp.CanvasGroup_alpha(screen,
                                                0f,
                                                1f,
                                                duration,
                                                flickerCurve, 0f, null, false);
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                RectTransform rectTransform = GetComponent<RectTransform>();
                rectTransform.localRotation = Quaternion.identity;
                rectTransform.localScale    = Vector3.one;

                if (GetComponent<RectMask2D>() == null)
                    throw new Exception();

                screen.name = "Screen";

                if (flickerCurve == null)
                    throw new Exception();

                screen.alpha = 1f;
            }
            catch
            {
                Debug.LogError($"Incorrect DisplayEffect: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}