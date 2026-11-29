using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
    {
        public static event Action InstanceSet;



        public static T Instance
        {
            get { return instance; }

            protected set { instance = value; }
        }

        public static bool InstanceExists
        {
            get { return instance != null; }
        }



        private static T instance;



        protected virtual void Awake()
        {
            if (instance != null)
            {
                Debug.LogWarning($"{name} singleton duplicate detected");
                Destroy(gameObject);
            }
            else
            {
                instance = (T)this;
                InstanceSet?.Invoke();
            }
        }

        protected virtual void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }
    }
}