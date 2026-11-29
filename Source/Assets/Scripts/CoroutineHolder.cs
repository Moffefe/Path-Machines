using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    // https://forum.unity.com/threads/a-more-flexible-coroutine-interface.94220/?_ga=2.119379022.677039953.1575144421-1285661948.1561906375
    public class CoroutineHolder : MonoBehaviour
    {
        public bool Running
        {
            get { return managedCoroutines.Count > 0; }
        }

        public int Count
        {
            get { return managedCoroutines.Count; }
        }



        public new void StartCoroutine(IEnumerator coroutine)
        {
            ManagedCoroutine managedCoroutine = new ManagedCoroutine
            {
                coroutine = coroutine,
                running   = true
            };

            managedCoroutines.Add(managedCoroutine);
            base.StartCoroutine(WrapperCoroutine(managedCoroutine));
        }

        public new void StopAllCoroutines()
        {
            base.StopAllCoroutines();
            managedCoroutines.Clear();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        private class ManagedCoroutine
        {
            public IEnumerator coroutine;
            public bool running;
        }



        private List<ManagedCoroutine> managedCoroutines;



        void Awake()
        {
            managedCoroutines = new List<ManagedCoroutine>();
        }

        void OnDisable()
        {
            managedCoroutines.Clear();
        }

        private IEnumerator WrapperCoroutine(ManagedCoroutine managedCoroutine)
        {
            yield return null;

            while (managedCoroutine.running)
            {
                if (managedCoroutine.coroutine != null && managedCoroutine.coroutine.MoveNext())
                    yield return managedCoroutine.coroutine.Current;
                else
                    managedCoroutine.running = false;
            }

            managedCoroutines.Remove(managedCoroutine);
        }
    }
}