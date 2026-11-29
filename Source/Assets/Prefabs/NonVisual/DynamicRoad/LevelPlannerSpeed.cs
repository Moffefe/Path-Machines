using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class LevelPlannerSpeed : MonoBehaviour
    {
        [SerializeField] float defaultSpeed = 10f;
        PathFollower player;



        #region Event Handlers
        void OnLevelCurveChange()
        {
            player.speed = LevelPlanner.Instance.Speed;
        }
        #endregion

        void Awake()
        {
            player = GameObject.Find("Player").GetComponent<PathFollower>();
        }

        void OnEnable()
        {
            player.speed = defaultSpeed;
            LevelPlanner.LevelCurveChange += OnLevelCurveChange;
        }

        void OnDisable()
        {
            player.speed = defaultSpeed;
            LevelPlanner.LevelCurveChange -= OnLevelCurveChange;
        }
    }
}