using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public interface ISpeedSettableObstacle
    {
        float Duration { get; set; }
        float DurationAssault { get; set; }
        float AnimatorSpeed { get; set; }
    }
}