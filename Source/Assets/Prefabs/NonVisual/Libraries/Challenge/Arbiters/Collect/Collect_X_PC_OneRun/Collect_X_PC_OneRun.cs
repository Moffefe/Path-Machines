using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Collect_X_PC_OneRun : ArbiterCollectOneRun
    {
        protected override void InitHUD()
        {
            ChallengeHUDPanel.Instance.Show(true, 0.15f, ChallengeHUDPanel.Option.FruitCollector);
            ChallengeHUDPanel.Instance.FruitCollector.Show(true, "PC");
        }

        protected override bool IsItemOfInterest(ItemCollected itemController)
        {
            return IsPC(itemController);
        }

        bool IsPC(ItemCollected itemController)
        {
            bool result = false;

            var splits = itemController.name.Split('_');
            if (!itemController.LogConsumed &&
                splits.Length == 4          &&
                splits[1] == "VS"           &&
                splits[2] == "C"            &&
                splits[3] == "0")
            {
                result = true;
            }

            return result;
        }
    }
}
