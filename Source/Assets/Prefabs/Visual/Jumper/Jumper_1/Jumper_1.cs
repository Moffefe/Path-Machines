using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Jumper_1 : BaseJumper
    {
        public override void StartAnimation()
        {
            ToolBox.StartCoroutineHolder(gameObject, ref animationCoroutine, AnimationCoroutine());
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private AnimationCurve scaleCurve;
        private CoroutineHolder animationCoroutine;



        private IEnumerator AnimationCoroutine()
        {
            IEnumerator AnimateArrow(Transform arrow, float time = 0.0f)
            {
                arrow.gameObject.SetActive(true);
                Vector3 scale     = arrow.localScale;
                Material material = arrow.GetComponent<MeshRenderer>().material;
                Color color       = material.color;

                while (true)
                {
                    animationCoroutine.StartCoroutine(Lerp.Transform_localScale(arrow,
                                                                                scale,
                                                                                new Vector3(scale.x, scale.y * 1.5f, scale.z),
                                                                                1.0f,
                                                                                scaleCurve,
                                                                                time));

                    animationCoroutine.StartCoroutine(Lerp.Material_color(material,
                                                                          color,
                                                                          Color.white,
                                                                          1.0f,
                                                                          scaleCurve,
                                                                          time));
                    yield return new WaitForSeconds(1.0f - 1.0f * time);
                    time = 0.0f;
                }
            }



            animationCoroutine.StartCoroutine(AnimateArrow(transform.Find("Arrow_1"), 0.4f));
            animationCoroutine.StartCoroutine(AnimateArrow(transform.Find("Arrow_2"), 0.2f));
            animationCoroutine.StartCoroutine(AnimateArrow(transform.Find("Arrow_3")));
            yield break;
        }
    }
}