using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class JumpController : MonoBehaviour
    {
        public float GroundY
        {
            get;
            private set;
        }

        public float JumpDuration
        {
            get { return 1f / (pathFollower.speed / 5.4f); }
        }

        public float JumpTimeNormalized
        {
            get;
            private set;
        }

        public bool IsJumping
        {
            get { return jumpCoroutine != null && jumpCoroutine.Running; }
        }

        public bool IsReverting
        {
            get { return revertCoroutine != null && revertCoroutine.Running; }
        }

        public bool IsGrounded
        {
            get { return transform.localPosition.y == GroundY; }
        }



        public void Begin()
        {
            ToolBox.StartCoroutineHolder(gameObject, ref groundCoroutine, GroundCoroutine());
        }

        public void End()
        {
            jumpCoroutine?.StopAllCoroutines();
            scaleCoroutine?.StopAllCoroutines();
            groundCoroutine?.StopAllCoroutines();
            revertCoroutine?.StopAllCoroutines();
            transform.localPosition = Vector3.zero;
            transform.localScale    = Vector3.one;

            GroundY            = 0f;
            JumpTimeNormalized = 0f;
        }

        public void Jump()
        {
            scaleCoroutine?.StopAllCoroutines();
            revertCoroutine?.StopAllCoroutines();
            ToolBox.StartCoroutineHolder(gameObject, ref jumpCoroutine, JumpCoroutine());
        }

        public void Revert(bool scaleAnimation = false)
        {
            jumpCoroutine?.StopAllCoroutines();
            scaleCoroutine?.StopAllCoroutines();
            ToolBox.StartCoroutineHolder(gameObject, ref revertCoroutine, RevertCoroutine(scaleAnimation));
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private AnimationCurve jumpCurve;
        [SerializeField] private AnimationCurve scaleCurve;

        private RaycastHit[] raycastHits;
        private PathFollower pathFollower;
        private float        scaleTimeNormalized;

        private CoroutineHolder jumpCoroutine;
        private CoroutineHolder scaleCoroutine;
        private CoroutineHolder groundCoroutine;
        private CoroutineHolder revertCoroutine;



        void Awake()
        {
            raycastHits  = new RaycastHit[1];
            pathFollower = GetComponentInParent<PathFollower>();
        }

        private bool BoundToGround(Vector3 localPosition)
        {
            bool result = false;

            if (localPosition.y < GroundY)
            {
                localPosition.y = GroundY;
                result = true;
            }

            transform.localPosition = localPosition;
            return result;
        }

        private IEnumerator JumpCoroutine()
        {
            IEnumerator Transform_localPosition(Vector3 a, Vector3 b, float duration)
            {
                JumpTimeNormalized = 0f;
                while (JumpTimeNormalized <= 1f)
                {
                    if (BoundToGround(Vector3.LerpUnclamped(a, b, jumpCurve.Evaluate(JumpTimeNormalized))))
                    {
                        Scale();
                        yield break;
                    }

                    JumpTimeNormalized += Time.deltaTime * (1f / duration);
                    yield return null;
                }

                BoundToGround(Vector3.LerpUnclamped(a, b, jumpCurve.Evaluate(1f)));
                Scale();
            }



            Scale();

            Vector3 a = new Vector3(0f, GroundY, 0f);
            Vector3 b = a + Vector3.up * 1.8f;
            yield return Transform_localPosition(a, b, JumpDuration);
        }

        private void Scale()
        {
            if (scaleCoroutine == null || !scaleCoroutine.Running || scaleTimeNormalized >= 0.6f)
                ToolBox.StartCoroutineHolder(gameObject, ref scaleCoroutine, ScaleCoroutine());
        }

        private IEnumerator ScaleCoroutine()
        {
            IEnumerator Transform_localScale(Vector3 a, Vector3 b, float duration)
            {
                scaleTimeNormalized = 0f;
                while (scaleTimeNormalized <= 1f)
                {
                    transform.localScale = Vector3.LerpUnclamped(a, b, scaleCurve.Evaluate(scaleTimeNormalized));
                    scaleTimeNormalized += Time.deltaTime * (1f / duration);
                    yield return null;
                }

                transform.localScale = Vector3.LerpUnclamped(a, b, scaleCurve.Evaluate(1f));
            }



            yield return Transform_localScale(Vector3.one, new Vector3(1.3f, 0.6f, 1.3f), JumpDuration * 0.4f);
        }

        private IEnumerator GroundCoroutine()
        {
            float step           = 0.2f;
            float radius         = 0.5f;
            float maxDistance    = 10f;
            Vector3 originOffset = (Vector3.up * step) + (Vector3.up * radius);
            int layerMask        = LayerMask.GetMask("Ground");
            float lastAbs        = 0f;

            while (true)
            {
                float newGroundY = 0f;
                int count = Physics.SphereCastNonAlloc(transform.position + originOffset,
                                                       radius,
                                                       Vector3.down,
                                                       raycastHits,
                                                       maxDistance,
                                                       layerMask);
                if (count != 0)
                    newGroundY = transform.parent.InverseTransformPoint(raycastHits[0].point).y;
                GroundY = newGroundY;

                if (!IsJumping && !IsReverting)
                {
                    float delta = transform.localPosition.y - GroundY;
                    float abs   = Mathf.Abs(delta);

                    Vector3 move = Vector3.down * Mathf.Sign(delta) * 30f * Time.deltaTime;
                    if (move.magnitude >= abs)
                    {
                        transform.localPosition = new Vector3(0f, GroundY, 0f);

                        if (abs > step || lastAbs > step)
                            Scale();
                    }
                    else
                    {
                        transform.localPosition += move;
                    }

                    lastAbs = abs;
                }

                yield return null;
            }
        }

        private IEnumerator RevertCoroutine(bool scale)
        {
            IEnumerator Lerp(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float duration)
            {
                float time = 0f;
                while (time <= 1f)
                {
                    if (BoundToGround(Vector3.LerpUnclamped(a, b, time)))
                    {
                        transform.localScale = Vector3.LerpUnclamped(c, d, 1f);
                        yield break;
                    }

                    transform.localScale = Vector3.LerpUnclamped(c, d, time);

                    time += Time.deltaTime * (1f / duration);
                    yield return null;
                }

                BoundToGround(Vector3.LerpUnclamped(a, b, 1f));
                transform.localScale = Vector3.LerpUnclamped(c, d, 1f);
            }



            Vector3 a      = transform.localPosition;
            Vector3 b      = new Vector3(0f, GroundY, 0f);
            float duration = Vector3.Distance(a, b) * 0.04f;
            yield return Lerp(a, b, transform.localScale, Vector3.one, duration);

            if (scale)
                Scale();
        }
    }
}