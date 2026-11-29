using Lean.Pool;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Owns one active pooled instance until it is returned or invalidated by its pool controller.</summary>
    public sealed class SpawnLink
    {
        public GameObject S => spawn;
        internal PoolController Owner { get; }
        internal LeanGameObjectPool Pool { get; }
        internal bool Active { get; private set; }

        private GameObject spawn;



        internal SpawnLink(PoolController owner, LeanGameObjectPool pool, GameObject spawn)
        {
            Owner = owner;
            Pool = pool;
            this.spawn = spawn;
            Active = true;
        }

        public void Despawn()
        {
            if (Owner != null) Owner.Return(this);
            else Invalidate();
        }



        internal GameObject Invalidate()
        {
            Active = false;
            GameObject result = spawn;
            spawn = null;
            return result;
        }
    }
}
