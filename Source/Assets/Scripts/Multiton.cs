using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public abstract class Multiton<T> : MonoBehaviour where T : Multiton<T>
    {
        public static event Action InstanceSet;



        public static Dictionary<string, T> Instances
        {
            get;
            private set;
        }



        public static bool InstanceExists(string name)
        {
            return Instances != null && Instances.ContainsKey(name);
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        protected virtual void Awake()
        {
            if (Instances == null)
                Instances = new Dictionary<string, T>();

            name = name.Replace("(Clone)", "");
            if (InstanceExists(name))
            {
                Debug.LogWarning($"{name} multiton key duplicate detected");
                Destroy(gameObject);
            }
            else
            {
                Instances.Add(name, (T)this);
                InstanceSet?.Invoke();
            }
        }

        protected virtual void OnDestroy()
        {
            if (Instances[name] == (T)this)
                Instances.Remove(name);
        }
    }
}