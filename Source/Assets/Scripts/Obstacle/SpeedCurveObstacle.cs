using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class SpeedCurveObstacle : MonoBehaviour
    {
        ISpeedSettableObstacle          obstacle;
        [SerializeField] AnimationCurve curve;
        [SerializeField] bool           multiplierMode;

        float durationOriginal;
        float durationAssaultOriginal;
        float animatorSpeedOriginal;



        void Awake()
        {
            obstacle                = GetComponentInChildren<ISpeedSettableObstacle>();
            durationOriginal        = obstacle.Duration;
            durationAssaultOriginal = obstacle.DurationAssault;
            animatorSpeedOriginal   = obstacle.AnimatorSpeed;
        }

        void OnEnable()
        {
            if (!LevelPlanner.InstanceExists)
                return;

            var eval                 = curve.Evaluate(LevelPlanner.Instance.Duration);
            obstacle.Duration        = multiplierMode ?        durationOriginal * eval : eval;
            obstacle.DurationAssault = multiplierMode ? durationAssaultOriginal * eval : eval;
            obstacle.AnimatorSpeed   = multiplierMode ?   animatorSpeedOriginal * eval : eval;
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                obstacle = GetComponentInChildren<ISpeedSettableObstacle>();
                if (obstacle == null || curve.length < 2)
                    throw new Exception();
            }
            catch (Exception e)
            {
                var st = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect SpeedCurveObstacle: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}