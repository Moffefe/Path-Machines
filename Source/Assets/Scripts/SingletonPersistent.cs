using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class SingletonPersistent<T> : Singleton<T> where T : Singleton<T>
    {
        protected override void Awake()
        {
            base.Awake();
            DontDestroyOnLoad(gameObject);
        }
    }
}