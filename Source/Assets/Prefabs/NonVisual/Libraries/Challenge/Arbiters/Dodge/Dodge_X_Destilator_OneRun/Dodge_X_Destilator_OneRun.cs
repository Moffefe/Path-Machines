using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Dodge_X_Destilator_OneRun : ArbiterDodge
    {
        #region Event Handlers
        void OnTrigger(WalkingObstacle wo, int enableID)
        {
            if (!IsDestilator(wo))
                return;

            Trigger(enableID);
        }
        void OnDamage(WalkingObstacle wo, int enableID)
        {
            if (!IsDestilator(wo))
                return;

            Damage(enableID);
        }
        #endregion

        protected override void InitHUD()
        {
            ChallengeHUDPanel.Instance.Show(true, 0.15f, ChallengeHUDPanel.Option.FruitCollector);
            ChallengeHUDPanel.Instance.FruitCollector.Show(true, "Destilator");
        }

        protected override void OnEnable()
        {
            WalkingObstacle.Trigger += OnTrigger;
            WalkingObstacle.Damage  += OnDamage;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            WalkingObstacle.Trigger -= OnTrigger;
            WalkingObstacle.Damage  -= OnDamage;
            base.OnDisable();
        }

        bool IsDestilator(WalkingObstacle walkingObstacle)
        {
            return walkingObstacle.transform.parent != null &&
                   walkingObstacle.transform.parent.name == "BasementObstacle_Walking_1";
        }
    }
}