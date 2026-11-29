using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Dodge_X_Spider_OneRun : ArbiterDodge
    {
        #region Event Handlers
        void OnTrigger(SpiderObstacle so, int enableID)
        {
            if (!IsSpider(so))
                return;

            Trigger(enableID);
        }
        void OnDamage(SpiderObstacle so, int enableID)
        {
            if (!IsSpider(so))
                return;

            Damage(enableID);
        }
        #endregion

        protected override void InitHUD()
        {
            ChallengeHUDPanel.Instance.Show(true, 0.15f, ChallengeHUDPanel.Option.FruitCollector);
            ChallengeHUDPanel.Instance.FruitCollector.Show(true, "BasementSpider");
        }

        protected override void OnEnable()
        {
            SpiderObstacle.Trigger += OnTrigger;
            SpiderObstacle.Damage  += OnDamage;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            SpiderObstacle.Trigger -= OnTrigger;
            SpiderObstacle.Damage  -= OnDamage;
            base.OnDisable();
        }

        bool IsSpider(SpiderObstacle spiderObstacle)
        {
            return spiderObstacle.name == "BasementObstacle_Trap_2";
        }
    }
}