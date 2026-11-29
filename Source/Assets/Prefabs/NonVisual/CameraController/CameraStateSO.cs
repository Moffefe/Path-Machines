using System;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Shares the current view and camera commands while framing remains local to the rig.</summary>
    [CreateAssetMenu(fileName = "CameraState", menuName = "Path Machines/Camera State")]
    public class CameraStateSO : ScriptableObject
    {
        public int Width { get; internal set; }
        public int Height { get; internal set; }
        public float Ratio { get; internal set; }
        public Camera Camera { get; internal set; }
        public Transform Rig { get; internal set; }
        public Transform Target { get; internal set; }
        public Rigidbody TargetRB { get; internal set; }
        public bool OnPath { get; internal set; }

        [SubAsset] public ScriptableEventCameraState screenSizeChanged;
        [SubAsset] public ScriptableEventCameraState projectionChanged;
        [SubAsset] public ScriptableEventCameraFollow requestFollow;
        [SubAsset] public ScriptableEventBool requestFocus;
        [SubAsset] public ScriptableEventFloat requestShake;



        #region Public Methods
        public void Follow(Transform target, bool onPath, CameraController.FramingSettings framing = null) => requestFollow.Raise(new CameraFollowRequest { target = target, onPath = onPath, framing = framing });
        public void Focus(bool toggle) => requestFocus.Raise(toggle);
        public void Shake(float duration = 0f) => requestShake.Raise(duration);
        #endregion
    }

    [Serializable]
    public struct CameraFollowRequest
    {
        public Transform target;
        public bool onPath;
        public CameraController.FramingSettings framing;
    }
}
