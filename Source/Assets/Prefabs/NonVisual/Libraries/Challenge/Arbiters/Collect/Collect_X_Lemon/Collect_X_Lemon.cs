using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Collect_X_Lemon : ArbiterCollect
    {
        protected override void InitHUD()
        {
            ChallengeHUDPanel.Instance.Show(true, 0.15f, ChallengeHUDPanel.Option.FruitCollector);
            ChallengeHUDPanel.Instance.FruitCollector.Show(true, "Lemon");
        }

        protected override bool IsItemOfInterest(ItemCollected itemController)
        {
            return IsLemon(itemController);
        }

        bool IsLemon(ItemCollected itemController)
        {
            return itemController.LogConsumed && itemController.name == "Item_0";
        }
    }
}
