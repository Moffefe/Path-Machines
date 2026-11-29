using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class LevelPlannerHistory
    {
        int                     maxCount;
        List<string>            list;
        Dictionary<string, int> dict;

        public LevelPlannerHistory(int maxCount)
        {
            this.maxCount = maxCount;
            list = new();
            dict = new();
        }

        public void Append(string id)
        {
            list.Add(id);

            if (dict.ContainsKey(id))
                dict[id] = dict[id] + 1;
            else
                dict.Add(id, 1);

            if (list.Count > maxCount)
            {
                var removedID = list[0];
                list.RemoveAt(0);

                var value = dict[removedID];
                if (value > 1)
                    dict[removedID] = value - 1;
                else
                    dict.Remove(removedID);
            }
        }

        public float GetWeightMultiplier(string id)
        {
            var p = 0f;
            if (dict.TryGetValue(id, out int value))
                p = value;
            return Mathf.Pow(0.5f, p);
        }
    }
}