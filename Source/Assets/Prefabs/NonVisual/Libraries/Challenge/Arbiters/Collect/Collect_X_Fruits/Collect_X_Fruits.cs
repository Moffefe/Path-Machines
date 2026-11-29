using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Collect_X_Fruits : ArbiterCollectOneRun
    {
        protected override void InitHUD()
        {
            ChallengeHUDPanel.Instance.Show(true, 0.15f, ChallengeHUDPanel.Option.FruitCollector);
            ChallengeHUDPanel.Instance.FruitCollector.Show(true, "FruitAny");
        }

        protected override bool IsItemOfInterest(ItemCollected itemController)
        {
            return IsFruit(itemController);
        }

        bool IsFruit(ItemCollected itemController)
        {
            return itemController.LogConsumed;
        }
    }
}
