using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;



namespace CrazePath
{
    public class DebugCanvas : SingletonPersistent<DebugCanvas>
    {
        [SerializeField] RectTransform debugPanel;

        [SerializeField] ButtonController toggle;
        [SerializeField] List<GameObject> blocks;
        [SerializeField] ScrollRect       scrollRect;

        [SerializeField] ButtonController deleteSave;
        [SerializeField] ButtonController addEnergy;
        [SerializeField] ButtonController addKeys;
        [SerializeField] ButtonController toggleUI;
        [SerializeField] InputField DrawNewChallenge_if;
        [SerializeField] ButtonController DrawNewChallenge;
        [SerializeField] ButtonController addNanoCrystals;

        List<Text> blocks_text;



#if DEBUGGING_MODE
        #region Event Handlers
        void OnToggleClick()
        {
            if (SceneManager.GetActiveScene().name != "Game")
                return;

            debugPanel.gameObject.SetActive(!debugPanel.gameObject.activeSelf);
            scrollRect.velocity = Vector2.zero;
            scrollRect.verticalNormalizedPosition = 1f;
        }
        void OnDeleteSaveClick()
        {
            if (!accountSO.isReady.Value)
                return;

            accountSO.requestDelete.Raise();
        }
        void OnAddEnergyClick()
        {
            if (!accountSO.isReady.Value)
                return;

            accountSO.AddMAH(1000);
            accountSO.requestSave.Raise();
        }
        void OnAddKeysClick()
        {
            if (!accountSO.isReady.Value)
                return;

            accountSO.AddKeys(accountSO.SelectedSet, 5);
            accountSO.Validate();
            accountSO.requestSave.Raise();
        }

        void OnToggleUIClick()
        {
            if (!accountSO.isReady.Value)
                return;

            var canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            canvas.enabled = !canvas.enabled;
        }

        void OnDrawNewChallengeClick()
        {
            if (!accountSO.isReady.Value)
                return;

            Challenge challengeNew = null;
            if (!string.IsNullOrEmpty(DrawNewChallenge_if.text))
            {
                var filtered = ChallengeLibrary.Instance.GetAllChallengeIDs().Where(element => element.Contains(DrawNewChallenge_if.text)).ToList();
                if (filtered.Count > 0)
                    challengeNew = ChallengeLibrary.Instance.GetChallenge(filtered[Random.Range(0, filtered.Count)]);
            }
            challengeSO.DrawNewChallenge(challengeNew);
        }

        void OnAddNanoCrystalsClick()
        {
            if (!accountSO.isReady.Value)
                return;

            accountSO.AddNanoCrystal(20);
            accountSO.requestSave.Raise();
        }
        #endregion

        [Tooltip("Shared ChallengeState contract.")][SerializeField] private ChallengeStateSO challengeSO;
        [Tooltip("Shared GameFlow contract.")][SerializeField] private GameFlowSO gameFlowSO;
        [Tooltip("Shared AccountState contract.")][SerializeField] private AccountStateSO accountSO;
        protected override void Awake()
        {
            base.Awake();
            toggle.ButtonExposed.onClick.AddListener(OnToggleClick);
            deleteSave.ButtonExposed.onClick.AddListener(OnDeleteSaveClick);
            addEnergy.ButtonExposed.onClick.AddListener(OnAddEnergyClick);
            addKeys.ButtonExposed.onClick.AddListener(OnAddKeysClick);
            toggleUI.ButtonExposed.onClick.AddListener(OnToggleUIClick);
            DrawNewChallenge.ButtonExposed.onClick.AddListener(OnDrawNewChallengeClick);
            addNanoCrystals.ButtonExposed.onClick.AddListener(OnAddNanoCrystalsClick);

            blocks_text = blocks.Select(element => element.transform.Find("Text").GetComponent<Text>()).ToList();

            debugPanel.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!LoadingPanel.InstanceExists || LoadingPanel.Instance.Interactable)
            {
                if (debugPanel.gameObject.activeInHierarchy)
                    debugPanel.gameObject.SetActive(false);
                return;
            }

            if (!debugPanel.gameObject.activeInHierarchy)
                return;

            FilterOptions();
            Refresh();
        }

        void FilterOptions()
        {
            bool isInMenu = gameFlowSO.ActualState == GameFlowSO.State.Menu;
            bool isInLevel = gameFlowSO.ActualState == GameFlowSO.State.Level;

            blocks[0].SetActive(isInMenu);
            blocks[1].SetActive(isInMenu);
            blocks[2].SetActive(isInMenu);
            blocks[3].SetActive(true);
            blocks[4].SetActive(isInMenu);
            blocks[5].SetActive(isInMenu);
        }

        void Refresh()
        {
            if (challengeSO.Arbiter)
                blocks_text[4].text = $"Current active quest\nname: {challengeSO.Arbiter.Challenge.Name}\nID:{challengeSO.Arbiter.Challenge.name}";
            else
                blocks_text[4].text = $"Current active quest\nNone";
        }
#else
        protected override void Awake()
        {
            base.Awake();
            Destroy(gameObject);
        }
#endif
    }
}
