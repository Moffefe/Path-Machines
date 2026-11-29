using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class BalustradeLampAnimator : BaseAnimator
    {
        public List<Transform> lamps;
        public Light           light;
        public float           duration;
        public Color           onColor;
        public Color           offColor;
        public AnimationCurve  lightCurve;



        public override void StartAnimation()
        {
            if (!gameObject.activeInHierarchy)
                return;

            ToolBox.StartCoroutineHolder(gameObject, ref animationCoroutine, AnimationCoroutine());
            base.StartAnimation();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        protected override void Awake()
        {
            base.Awake();

            if (!saveDefaults)
                return;

            lamps.ForEach(element =>
            {
                Material material = element.GetComponent<MeshRenderer>().material;
                defaultValues.Add(new DefaultValue("color", material, material.color));
            });
        }

        private IEnumerator AnimationCoroutine()
        {
            IEnumerator AnimateLamp(Transform lamp, Material material)
            {
                animationCoroutine.StartCoroutine(Lerp.Material_color(material, offColor, onColor, duration, lightCurve, 0, tracker));
                yield return new WaitForSeconds(duration * 0.1f);

                if (tracker == null || tracker.IsNear)
                {
                    light.gameObject.SetActive(true);
                    light.transform.position = lamp.position;
                }
                else
                {
                    light.gameObject.SetActive(false);
                }

                if (this.lamps.Count < 2)
                {
                    yield return new WaitForSeconds(duration * 0.4f);
                    light.gameObject.SetActive(false);
                }
            }



            List<List<object>> lamps = new List<List<object>>();
            foreach (Transform lamp in this.lamps)
            {
                Material material = lamp.GetComponent<MeshRenderer>().material;
                lamps.Add(new List<object>() { lamp, material });
            }

            while (true)
            {
                foreach (var lamp in lamps)
                {
                    animationCoroutine.StartCoroutine(AnimateLamp((Transform)lamp[0], (Material)lamp[1]));
                    yield return new WaitForSeconds(duration * (1f / lamps.Count));
                }
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (lamps.Count < 1                                                    ||
                    lamps.Distinct().Count() != lamps.Count                            ||
                    lamps.Any(element => element.GetComponent<MeshRenderer>() == null) ||
                    light == null                                                      ||
                    duration <= 0f                                                     ||
                    onColor == offColor                                                ||
                    onColor.a != 1f                                                    ||
                    offColor.a != 1f                                                   ||
                    lightCurve.length < 2)
                {
                    throw new System.Exception();
                }
            }
            catch
            {
                Debug.LogError($"Incorrect BalustradeLampAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
        }
#endif
    }
}