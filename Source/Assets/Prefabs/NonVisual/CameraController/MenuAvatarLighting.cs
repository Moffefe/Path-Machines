using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Keeps a soft, local camera-side fill on the menu characters without lighting UI previews.
    /// The menu background owns and retains the helper light between visits.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MenuBackground))]
    public sealed class MenuAvatarLighting : VisualEnvironmentModule
    {
        [Header("Avatar fill")]
        [SerializeField] [Tooltip("Light position relative to the menu avatar point, in background axes.")] private Vector3 offsetFromAvatar = new Vector3(1.5f, 3.4f, -2.6f);
        [SerializeField] [Min(0f)] [Tooltip("Height above the avatar point towards which the fill is aimed.")] private float focusHeight = 1.3f;
        [SerializeField] [Range(20f, 120f)] [Tooltip("Soft cone covering the selected robot and its immediate surroundings.")] private float spotAngle = 70f;
        [SerializeField] [Min(1f)] [Tooltip("Local reach of the camera-side fill in world units.")] private float range = 6f;
        [SerializeField] [Range(0f, 3f)] [Tooltip("Low-intensity fill keeping the face and shaded robot surfaces readable.")] private float intensity = 1.2f;
        [SerializeField] [ColorUsage(false)] [Tooltip("Cool sky fill balanced against the warm menu sun.")] private Color color = new Color(0.64f, 0.8f, 1f);
        [SerializeField] [Tooltip("World layers receiving the fill. Menu decoration and UI previews are excluded.")] private LayerMask affectedLayers = 769;
        [SerializeField] [Range(0f, 3f)] [Tooltip("Separate sky fill keeping the pigeon readable against the baked garden.")] private float pigeonIntensity = 0.55f;

        private MenuBackground menuBackground;
        private Light fillLight;
        private Light pigeonFillLight;



        #region MonoBehaviour Methods
        private void Awake()
        {
            menuBackground = GetComponent<MenuBackground>();
        }

        private void LateUpdate()
        {
            bool isMenuReady = Application.isPlaying && IsEnvironmentActive;
            if (!isMenuReady)
            {
                if (fillLight != null)
                    fillLight.enabled = false;
                if (pigeonFillLight != null)
                    pigeonFillLight.enabled = false;
                return;
            }

            RefreshFill(ref fillLight, menuBackground.AvatarPointMain, intensity, "Menu Avatar Fill");
            RefreshFill(ref pigeonFillLight, menuBackground.PigeonPoint, pigeonIntensity, "Menu Pigeon Fill");
        }

        protected override void OnDisable()
        {
            if (fillLight != null)
                fillLight.enabled = false;
            if (pigeonFillLight != null)
                pigeonFillLight.enabled = false;
            base.OnDisable();
        }

        protected override void OnEnvironmentReleased()
        {
            if (fillLight != null) fillLight.enabled = false;
            if (pigeonFillLight != null) pigeonFillLight.enabled = false;
        }

        private void OnDestroy()
        {
            if (fillLight != null)
                Destroy(fillLight.gameObject);
            if (pigeonFillLight != null)
                Destroy(pigeonFillLight.gameObject);
        }

        private void OnValidate()
        {
            focusHeight = Mathf.Max(0f, focusHeight);
            spotAngle = Mathf.Clamp(spotAngle, 20f, 120f);
            range = Mathf.Max(1f, range);
            intensity = Mathf.Clamp(intensity, 0f, 3f);
        }
        #endregion

        private void RefreshFill(ref Light light, Transform anchor, float strength, string lightName)
        {
            if (light == null)
            {
                var lightObject = new GameObject(lightName) { hideFlags = HideFlags.DontSave };
                lightObject.transform.SetParent(transform, false);
                light = lightObject.AddComponent<Light>();
                light.enabled = false;
                light.type = LightType.Spot;
#if UNITY_EDITOR
                light.lightmapBakeType = LightmapBakeType.Realtime;
#endif
                light.renderMode = LightRenderMode.ForcePixel;
                light.shadows = LightShadows.None;
                light.bounceIntensity = 0f;
            }

            Vector3 focus = anchor.position + transform.up * focusHeight;
            Vector3 position = anchor.position + transform.TransformVector(offsetFromAvatar);
            light.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position, transform.up));
            light.spotAngle = spotAngle;
            light.innerSpotAngle = spotAngle * 0.7f;
            light.range = range;
            light.intensity = strength;
            light.color = color;
            light.cullingMask = affectedLayers;
            bool canCastShadows;
            light.enabled = Context != null && Context.TryUseLight(light, false, out canCastShadows);
        }
    }
}
