using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class RectTransformScaler : MonoBehaviour
    {
        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        private RectTransform rectTransform;
        private Vector3       originalScale;



        void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            originalScale = rectTransform.localScale;

        }

        void Start()
        {
            SetScale();
        }

        private void SetScale()
        {
            rectTransform.localScale = originalScale * (cameraSO.Width / 1080f);
        }
        private void OnViewChanged(CameraStateSO _) => SetScale();
        private void OnEnable() => cameraSO.screenSizeChanged.OnRaised += OnViewChanged;
        private void OnDisable() => cameraSO.screenSizeChanged.OnRaised -= OnViewChanged;

    }
}
