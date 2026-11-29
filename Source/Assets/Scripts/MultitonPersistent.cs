using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class MultitonPersistent<T> : Multiton<T> where T : Multiton<T>
    {
        protected override void Awake()
        {
            base.Awake();
            DontDestroyOnLoad(gameObject);
        }
    }
}