using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class BaseVariant : PrefabBehaviour
    {
        [Header("Main Settings")]
        public bool blockRandomize;



        public virtual void Randomize()
        {}

        public virtual void Default()
        {
            blockRandomize = false;
        }

        public virtual void Refresh()
        {}

        public virtual void Validate()
        {}

        public string GetPath()
        {
            return ToolBox.GetChildPath(GetComponentInParent<VariantRoot>().transform, transform, true);
        }
    }
}