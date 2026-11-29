using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class ChallengeLibrary : SingletonPersistent<ChallengeLibrary>
    {
        public Challenge GetChallenge(string challengeID)
        {
            var result = Instantiate(challenges.Find(element => element.name == challengeID));
            result.name = challengeID;
            return result;
        }

        public List<string> GetAllChallengeIDs()
        {
            return challenges.Select(element => element.name).ToList();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] List<Challenge> challenges;

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            List<string> paths = AssetDatabase.FindAssets("t:Challenge", new[] { "Assets/Prefabs/NonVisual/Libraries/Challenge/Files" })
                                 .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                 .ToList();

            challenges = new();
            foreach (string path in paths)
                challenges.Add(AssetDatabase.LoadAssetAtPath<Challenge>(path));

            var levelPaths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/NonVisual/Libraries/Level/Files" })
                             .Select(element => AssetDatabase.GUIDToAssetPath(element))
                             .ToList();
            var levels = levelPaths.Select(element => AssetDatabase.LoadAssetAtPath<Level>(element)).ToList();

            foreach (var challenge in challenges)
            {
                try
                {
                    if (!ToolBox.CheckLocalizedString(challenge.NameReference) || !ToolBox.CheckLocalizedString(challenge.DescriptionReference))
                        throw new Exception();

                    var arbiter = challenge.arbiter.GetComponent<ArbiterBase>();
                    if (arbiter == null                           ||
                        arbiter.gameObject.name != challenge.name ||
                        arbiter.GetType().Name != challenge.name)
                    {
                        throw new Exception();
                    }

                    if (arbiter.GetComponentsInChildren<ArbiterBase>(true).Length != 1)
                        throw new Exception();

                    arbiter.Validate(root, toValidate);

                    arbiter.gameObject.transform.localPosition = Vector3.zero;
                    arbiter.gameObject.transform.localRotation = Quaternion.identity;
                    arbiter.gameObject.transform.localScale    = Vector3.one;

                    foreach (var level in challenge.compatibleLevels)
                    {
                        if (!levels.Any(element => element.name == level))
                            throw new Exception();
                    }

                    if (challenge.minKeys < 0)
                        throw new Exception();
                }
                catch
                {
                    Debug.LogError($"Incorrect challenge in library: {challenge.name}");
                }
            }
        }
#endif
    }
}