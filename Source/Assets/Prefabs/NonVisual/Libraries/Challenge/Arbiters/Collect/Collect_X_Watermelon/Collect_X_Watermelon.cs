using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Collect_X_Watermelon : ArbiterCollect
    {
        protected override void InitHUD()
        {
            ChallengeHUDPanel.Instance.Show(true, 0.15f, ChallengeHUDPanel.Option.FruitCollector);
            ChallengeHUDPanel.Instance.FruitCollector.Show(true, "Watermelon");
        }

        protected override bool IsItemOfInterest(ItemCollected itemController)
        {
            return IsWatermelon(itemController);
        }

        bool IsWatermelon(ItemCollected itemController)
        {
            return itemController.LogConsumed && itemController.name == "Item_1";
        }
    }
}
