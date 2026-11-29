using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class DistanceDecoration : MonoBehaviour
    {
        [SerializeField] private DecorationController decoration;
        [SerializeField] private float                playerDistanceMin;
        [SerializeField] private float                playerDistanceMax;

        private Transform player;



        void Awake()
        {
            player = GameObject.Find("Player").transform;
        }

        void OnEnable()
        {
            StartCoroutine(WaitForPlayer());
        }

        private IEnumerator WaitForPlayer()
        {
            decoration.Idle();
            float playerDistance = UnityEngine.Random.Range(playerDistanceMin, playerDistanceMax);
            yield return new WaitUntil(() => Vector3.Distance(transform.position, player.position) <= playerDistance);

            decoration.WakeUp();
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (decoration == null      ||
                    playerDistanceMin <= 0f ||
                    playerDistanceMax < playerDistanceMin)
                {
                    throw new Exception();
                }
            }
            catch (Exception e)
            {
                var st = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect DistanceDecoration: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}