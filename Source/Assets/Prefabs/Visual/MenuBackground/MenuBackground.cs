using System.Linq;
using UnityEngine;



namespace CrazePath
{
    /// <summary>
    /// Presents the selected avatar and the animated pigeon against the baked menu garden.
    /// </summary>
    public class MenuBackground : Singleton<MenuBackground>
    {
        public Transform AvatarPointMain => avatarPointMain;
        public Transform PigeonPoint => pigeon.transform;

        [Tooltip("Shared CameraState contract.")][SerializeField] private CameraStateSO cameraSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;
        [Header("Presentation")]
        [SerializeField] private Transform cameraPosition;
        [SerializeField] private CameraController.FramingSettings framing;
        [SerializeField] private MenuBackdrop backdrop;
        [SerializeField] private Animator pigeon;
        [SerializeField] private MenuProjectedShadow avatarShadow;
        [SerializeField] private MenuProjectedShadow pigeonShadow;

        [Header("Selected avatar")]
        [SerializeField] private Transform avatarPointMain;
        [SerializeField] private Transform spawnsParent;

        private SpawnLink spawnedAvatarMain;



        #region Event Handlers
        private void OnAvatar()
        {
            if (gameObject.activeInHierarchy && PoolController.Instances["MenuPool"].LoadedSet == "Menu")
                Refresh();
        }
        #endregion

        #region MonoBehaviour Methods
        private void OnEnable()
        {
            accountSO.avatarChanged.OnRaised += OnAvatar;
        }

        private void OnDisable()
        {
            accountSO.avatarChanged.OnRaised -= OnAvatar;
            ClearAvatar();
        }
        #endregion

        #region Public Methods
        public void Begin()
        {
            gameObject.SetActive(true);
            cameraSO.Follow(cameraPosition, false, framing);
            pigeon.Play("Idle", 0, 0f);
            pigeonShadow.SetSource(pigeon.transform, pigeon.transform, cameraSO.Camera, LightController.Instance.Light);
            Refresh();
            backdrop.Refresh(cameraSO.Camera);
        }

        public void End()
        {
            gameObject.SetActive(false);
        }
        #endregion

        private void Refresh()
        {
            RefreshAvatar();
        }

        private void RefreshAvatar()
        {
            ClearAvatar();
            Avatar avatar = AvatarLibrary.Instance.GetAvatar(accountSO.SelectedAvatar);
            spawnedAvatarMain = PoolController.Instances["MenuPool"].Spawn(accountSO.SelectedAvatar, avatarPointMain.localPosition + avatar.positionCorrection_1, avatarPointMain.localRotation, spawnsParent, false);
            AvatarController avatarController = spawnedAvatarMain.S.GetComponent<AvatarController>();
            avatarController.Begin(accountSO.GetAvatarUpgrades(accountSO.SelectedAvatar).Where(element => element.equipped).ToList());
            avatarController.Idle();
            avatarShadow.SetSource(spawnedAvatarMain.S.transform, avatarPointMain, cameraSO.Camera, LightController.Instance.Light);
        }

        private void ClearAvatar()
        {
            if (spawnedAvatarMain != null)
            {
                avatarShadow.ClearSource();
                spawnedAvatarMain.Despawn();
                spawnedAvatarMain = null;
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            if (cameraPosition == null || framing == null || backdrop == null || pigeon == null || avatarShadow == null || pigeonShadow == null || avatarPointMain == null || spawnsParent == null)
                Debug.LogError($"Incorrect MenuBackground: {ToolBox.GetChildPath(root, toValidate, true)}");
        }
#endif
    }
}
