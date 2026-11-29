using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class ArbiterCollectOneRun : ArbiterBase
    {
        public int Target { get; private set; }
        public int Collected { get; private set; }



        public override bool IsCompleted()
        {
            return Collected >= Target;
        }

        public override float GetProgressNormalized()
        {
            return (float)Collected / Target;
        }

        public override void Init(Challenge challenge)
        {
            Challenge     = challenge;
            Prize         = new DataStore.Keys(accountSO.SelectedSet, 1);
            Duration      = 60f * 60f * 24f;
            EnergyForSkip = (int)ToolBox.RoundUpToNearest(skipPriceCurve.Evaluate(accountSO.Keys), 100f);
            Target        = Mathf.FloorToInt(difficultyCurve.Evaluate(accountSO.Keys));

            RejectProgress(true);
        }

        public override string Serialize()
        {
            var serial = new Serial(Target);
            return serial.ToJson();
        }

        public override void Deserialize(string str)
        {
            var serial = new Serial(str);
            if (serial.Validate())
                Target = serial.target;
        }

        public override string GetCompleteDescription()
        {
            return Challenge.GetDescription(Target);
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Serializable]
        class Serial
        {
            public int target;

            public Serial(int target)
            {
                this.target = target;
            }

            public Serial(string json)
            {
                JsonUtility.FromJsonOverwrite(json, this);
            }

            public string ToJson()
            {
                return JsonUtility.ToJson(this);
            }

            public bool Validate()
            {
                return target > 0;
            }
        }



        [SerializeField] AnimationCurve difficultyCurve;
        [SerializeField] AnimationCurve skipPriceCurve;

        bool   completed;
        string levelID;



        #region To Override
        protected virtual void InitHUD()
        {

        }

        protected virtual bool IsItemOfInterest(ItemCollected itemController)
        {
            return false;
        }
        #endregion

        #region Event Handlers
        void OnGo(StartSegment ss)
        {
            if (!IsLevelCompatible(levelID))
                return;

            InitHUD();
            UpdateHUD();
        }

        void OnLevel(LevelRequest request)
        {
            string setID = request.setID;
            string levelID = request.levelID;
            int? seed = request.Seed;
            this.levelID = levelID;
            RejectProgress();
        }
        void OnMenu(GameFlowSO gc)
        {
            RejectProgress();
        }
        void OnCollect(ItemCollected ic)
        {
            if (!IsLevelCompatible(levelID) || IsCompleted())
                return;

            if (IsItemOfInterest(ic))
                ++Collected;

            UpdateHUD();
        }
        #endregion

        protected virtual void OnEnable()
        {
            StartSegment.OnGo      += OnGo;
            gameFlowSO.levelEntered.OnRaised += OnLevel;
            gameFlowSO.menuEntered.OnRaised  += OnMenu;
            runSessionSO.itemCollected.OnRaised += OnCollect;
        }

        protected virtual void OnDisable()
        {
            StartSegment.OnGo      -= OnGo;
            gameFlowSO.levelEntered.OnRaised -= OnLevel;
            gameFlowSO.menuEntered.OnRaised  -= OnMenu;
            runSessionSO.itemCollected.OnRaised -= OnCollect;
        }

        protected void RejectProgress(bool force = false)
        {
            if (force || !IsCompleted())
            {
                Collected = 0;
                completed = false;
            }
        }

        protected void UpdateHUD()
        {
            ChallengeHUDPanel.Instance.FruitCollector.UpdateCounterText(Collected, Target);
            ChallengeHUDPanel.Instance.FruitCollector.UpdateBG(IsCompleted());

            if (IsCompleted() && !completed)
            {
                completed = true;
                presentationSO.PlaySound(SoundCue.ChallengeComplete);
            }
        }

#if UNITY_EDITOR
        public override void Validate(Transform root, Transform toValidate)
        {
            try
            {
                if (difficultyCurve.length < 2 ||
                    skipPriceCurve.length < 2)
                    throw new Exception();
            }
            catch
            {
                Debug.LogError($"Incorrect Arbiter: {name}");
            }
        }
#endif
    }
}
