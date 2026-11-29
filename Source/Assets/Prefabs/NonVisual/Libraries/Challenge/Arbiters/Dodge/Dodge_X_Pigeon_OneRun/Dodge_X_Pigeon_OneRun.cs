using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Dodge_X_Pigeon_OneRun : ArbiterDodge
    {
        #region Event Handlers
        void OnTrigger(StaticObstacle so, int enableID)
        {
            if (!IsPigeon(so))
                return;

            Trigger(enableID);
        }
        void OnDamage(StaticObstacle so, int enableID)
        {
            if (!IsPigeon(so))
                return;

            Damage(enableID);
        }
        #endregion

        protected override void InitHUD()
        {
            ChallengeHUDPanel.Instance.Show(true, 0.15f, ChallengeHUDPanel.Option.FruitCollector);
            ChallengeHUDPanel.Instance.FruitCollector.Show(true, "GardenPigeon");
        }

        protected override void OnEnable()
        {
            StaticObstacle.Trigger += OnTrigger;
            StaticObstacle.Damage  += OnDamage;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            StaticObstacle.Trigger -= OnTrigger;
            StaticObstacle.Damage  -= OnDamage;
            base.OnDisable();
        }

        bool IsPigeon(StaticObstacle staticObstacle)
        {
            return staticObstacle.name == "GardenObstacle_VS_O_2";
        }
    }
}