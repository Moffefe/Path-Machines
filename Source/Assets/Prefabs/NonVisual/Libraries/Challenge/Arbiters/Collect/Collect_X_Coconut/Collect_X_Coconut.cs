using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Collect_X_Coconut : ArbiterCollect
    {
        protected override void InitHUD()
        {
            ChallengeHUDPanel.Instance.Show(true, 0.15f, ChallengeHUDPanel.Option.FruitCollector);
            ChallengeHUDPanel.Instance.FruitCollector.Show(true, "Coconut");
        }

        protected override bool IsItemOfInterest(ItemCollected itemController)
        {
            return IsCoconut(itemController);
        }

        bool IsCoconut(ItemCollected itemController)
        {
            return itemController.LogConsumed && itemController.name == "Item_2";
        }
    }
}
