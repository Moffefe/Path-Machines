using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class ArbiterBase : MonoBehaviour
    {
        [Tooltip("Shared RunSession contract.")][SerializeField] protected RunSessionSO runSessionSO;
        [Tooltip("Shared Presentation contract.")][SerializeField] protected PresentationSO presentationSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] protected GameFlowSO gameFlowSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] protected AccountStateSO accountSO;

        public Challenge Challenge { get; protected set; }
        public DataStore.Keys Prize { get; protected set; }
        public float Duration { get; protected set; }
        public int EnergyForSkip { get; protected set; }



        public virtual bool IsCompleted()
        {
            return false;
        }

        public virtual float GetProgressNormalized()
        {
            return 0f;
        }

        public virtual void Init(Challenge challenge)
        {
            Challenge = challenge;
            Prize = new DataStore.Keys("", 0);
        }

        public virtual string Serialize()
        {
            return "";
        }

        public virtual void Deserialize(string str)
        {
            
        }

        public virtual string GetCompleteDescription()
        {
            return Challenge.Description;
        }

        public virtual bool IsLevelCompatible(string levelID)
        {
            return Challenge.compatibleLevels.Count == 0 || Challenge.compatibleLevels.Contains(levelID);
        }

        public virtual bool IsPossible()
        {
            return true;
        }

#if UNITY_EDITOR
        public virtual void Validate(Transform root, Transform toValidate){}
#endif
    }
}
