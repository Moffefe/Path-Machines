using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class ColorVariant : BaseVariant
    {
        [Serializable]
        public struct HueWeight
        {
            public MaterialHue hue;
            public float       weight;

            public HueWeight(MaterialHue hue, float weight)
            {
                this.hue    = hue;
                this.weight = weight;
            }
        }

        [Serializable]
        public struct ValueWeight
        {
            public int   value;
            public float weight;

            public ValueWeight(int value, float weight)
            {
                this.value  = value;
                this.weight = weight;
            }
        }



        [Header("Randomization")]
        public List<HueWeight>   hueWeights;
        public List<ValueWeight> valueWeights;
        [Header("Current")]
        public MaterialHue       hue;
        public int               value;



        public override void Randomize()
        {
            hue   = hueWeights[ToolBox.GetRandomWeightedIndex(hueWeights.Select(element => element.weight).ToArray())].hue;
            value = valueWeights[ToolBox.GetRandomWeightedIndex(valueWeights.Select(element => element.weight).ToArray())].value;
            Refresh();
        }

        public override void Default()
        {
            base.Default();

            hue   = hueWeights[0].hue;
            value = valueWeights[0].value;
            Refresh();
        }

        public override void Refresh()
        {
            GetComponent<Renderer>().material = Resources.Load<Material>($"Materials/StandardPalette/{hue}_{value}");
        }

        public override void Validate()
        {
            if (hueWeights.Count == 0 || valueWeights.Count == 0)
                Debug.LogError($"Incorrect settings in: {GetPath()}");
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

#if UNITY_EDITOR
        [Header("Helpers")]
        [SerializeField] private bool addAllHues;
        [SerializeField] private bool addAllValues;



        void OnValidate()
        {
            if (addAllHues)
            {
                addAllHues = false;
                hueWeights.Clear();

                foreach (MaterialHue hue in (MaterialHue[])Enum.GetValues(typeof(MaterialHue)))
                    hueWeights.Add(new HueWeight(hue, 1.0f));

                ToolBox.DirtyPrefab();
            }

            if (addAllValues)
            {
                addAllValues = false;
                valueWeights.Clear();

                for (int i = 0; i < 5; ++i)
                    valueWeights.Add(new ValueWeight(i, 1.0f));

                ToolBox.DirtyPrefab();
            }
        }
#endif
    }
}