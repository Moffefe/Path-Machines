using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class Collect_X_Component_OneRun : ArbiterCollectOneRun
    {
        protected override void InitHUD()
        {
            ChallengeHUDPanel.Instance.Show(true, 0.15f, ChallengeHUDPanel.Option.FruitCollector);
            ChallengeHUDPanel.Instance.FruitCollector.Show(true, "ComponentAny");
        }

        protected override bool IsItemOfInterest(ItemCollected itemController)
        {
            return IsComponent(itemController);
        }

        bool IsComponent(ItemCollected itemController)
        {
            bool result = false;

            var splits = itemController.name.Split('_');
            if (!itemController.LogConsumed &&
                splits.Length == 2          &&
                splits[0] == "Item")
            {
                if (int.TryParse(splits[1], out int parseResult))
                {
                    if (parseResult >= 100 && parseResult <= 199)
                        result = true;
                }
            }

            return result;
        }
    }
}
