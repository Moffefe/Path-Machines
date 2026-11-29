using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Collect_X_Plant_OneRun : ArbiterCollectOneRun
    {
        protected override void InitHUD()
        {
            ChallengeHUDPanel.Instance.Show(true, 0.15f, ChallengeHUDPanel.Option.FruitCollector);
            ChallengeHUDPanel.Instance.FruitCollector.Show(true, "Plant");
        }

        protected override bool IsItemOfInterest(ItemCollected itemController)
        {
            return IsPlant(itemController);
        }

        bool IsPlant(ItemCollected itemController)
        {
            bool result = false;

            var splits = itemController.name.Split('_');
            if (!itemController.LogConsumed &&
                splits.Length == 4          &&
                splits[1] == "VS"           &&
                splits[2] == "Plant")
            {
                if (int.TryParse(splits[3], out int parseResult))
                {
                    if (parseResult >= 0 && parseResult <= 3)
                        result = true;
                }
            }

            return result;
        }
    }
}
