using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class PrefabBehaviour : MonoBehaviour
    {
        protected new void Destroy(Object obj)
        {
#if UNITY_EDITOR
            DestroyImmediate(obj);
#else
            Object.Destroy(obj);
#endif
        }

        protected new void StartCoroutine(IEnumerator routine, System.Action done = null)
        {
            IEnumerator DoneWrapperCoroutine()
            {
                yield return routine;
                done();
            }



#if UNITY_EDITOR
            EditorCoroutines.Execute(done != null ? DoneWrapperCoroutine() : routine);
#else
            base.StartCoroutine(done != null ? DoneWrapperCoroutine() : routine);
#endif
        }

        protected void DestroyChildren(Transform parent, List<Transform> except = null)
        {
            List<Transform> children = new List<Transform>();
            foreach (Transform child in parent)
            {
                if (except == null || !except.Contains(child))
                    children.Add(child);
            }

            foreach (Transform child in children)
                Destroy(child.gameObject);
        }

        protected Transform AddObjectIfMissing(string name)
        {
            Transform result = transform.Find(name);
            if (result == null)
            {
                result = new GameObject(name).GetComponent<Transform>();
                result.SetParent(transform);
            }

            return result;
        }
    }
}