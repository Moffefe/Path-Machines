using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    // Dodawac ten komponent do
    // attackboxa|roota przeszkody
    public class ObstacleAttacker : MonoBehaviour
    {
        public enum Obstacle
        {
            Wall,
            Mine,
            Fall,
            Catapult,
            Default,
            Crush,
            Spark_0,
            Spark_1,
            Electric,
            Hit,
            Hole,
            WaterRiver_0
        }



        public Obstacle obstacle;
        public bool     changePath;
        public float    spawnOffset;

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        void Awake()
        {
            GetComponentInChildren<AttackBox>().OnAttack += (attackbox, hitbox, damage) =>
            {
                PlayerController playerController = hitbox.GetComponentInParent<PlayerController>();
                if (playerController != null && playerController.PathFollower.IsFollowing)
                    playerController.ObstacleAttackerReceiver.ReceiveAttack(this, damage);
            };
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                bool IsStopObstacle()
                {
                    return obstacle == Obstacle.Wall     ||
                           obstacle == Obstacle.Fall     ||
                           obstacle == Obstacle.Catapult ||
                           obstacle == Obstacle.Crush    ||
                           obstacle == Obstacle.Hit      ||
                           obstacle == Obstacle.Hole     ||
                           obstacle == Obstacle.WaterRiver_0;
                }



                if (changePath && !IsStopObstacle())
                    throw new System.Exception();

                if (spawnOffset != 0f)
                {
                    if (!IsStopObstacle())
                        throw new System.Exception();
                }

                if (GetComponentsInChildren<AttackBox>().Count(element => element.GetComponentInParent<ObstacleAttacker>() == this) != 1)
                    throw new System.Exception();
            }
            catch (System.Exception e)
            {
                var st    = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line  = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect ObstacleAttacker: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}