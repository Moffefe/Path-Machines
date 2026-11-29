using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    [Serializable]
    public class ChallengeHistory
    {
        int                           maxCount;
        [SerializeField] List<string> list;
        Dictionary<string, int>       dict;
        float                         weightFactor;
        bool                          zeroWeightInLast;



        public ChallengeHistory(int maxCount, float weightFactor, bool zeroWeightInLast)
        {
            this.maxCount = maxCount;
            list = new();
            dict = new();
            this.weightFactor = weightFactor;
            this.zeroWeightInLast = zeroWeightInLast;
        }

        public ChallengeHistory(int maxCount, float weightFactor, bool zeroWeightInLast, string json)
        {
            JsonUtility.FromJsonOverwrite(json, this);
            this.maxCount = maxCount;

            dict = new();
            foreach (var id in list)
            {
                if (dict.ContainsKey(id))
                    dict[id] = dict[id] + 1;
                else
                    dict.Add(id, 1);
            }

            this.weightFactor = weightFactor;
            this.zeroWeightInLast = zeroWeightInLast;
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(this);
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
            if (zeroWeightInLast && list.Count > 0 && list[^1] == id)
                return 0f;

            var p = 0f;
            if (dict.TryGetValue(id, out int value))
                p = value;
            return Mathf.Pow(weightFactor, p);
        }
    }
}