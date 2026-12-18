using Photon.Pun;
using UnityEngine;
using UnityEngine.UI;

public class ReadyUIManager : MonoBehaviour
{
    SoundManager soundMgr => SoundManager.Instance;
    PhotonConnectionManager connectionManager => PhotonConnectionManager.Instance;

    [SerializeField] private BGSpawner spawner;

    [Header("-------- Managers --------")]
    [SerializeField] private MatchmakingFlowController flowController;

    [Header("-------- Main Panel --------")]
    [SerializeField] GameObject mainPanelObj;
    [SerializeField] Button gameStartBtn;
    [SerializeField] Button howtoplayBtn;
    [SerializeField] Button settingBtn;

    [Header("-------- HowtoPlay Panel --------")]
    [SerializeField] GameObject howtoplayPanelObj;

    [Header("-------- Setting Panel --------")]
    [SerializeField] GameObject settingPanelObj;

    [Header("-------- Choice Panel --------")]
    [SerializeField] GameObject choicePanelObj;
    [SerializeField] Button choiceSinglePlayBtn;
    [SerializeField] Button choiceMultiPlayBtn;

    [Header("-------- Single Difficulty Panel --------")]
    [SerializeField] GameObject singleDifficultyPanelObj;
    [SerializeField] Button singleBackBtn;
    


    private void Awake()
    {
        //Main Panel
        gameStartBtn.onClick.AddListener(OnGameStartBtnClicked);
        howtoplayBtn.onClick.AddListener(OnHowtoPlayBtnClicked);
        settingBtn.onClick.AddListener(OnSettingBtnClicked);

        //ChoicePanel
        choiceSinglePlayBtn.onClick.AddListener(OnChoiceSinglePlayBtnClicked);
        choiceMultiPlayBtn.onClick.AddListener(OnChoiceMultiPlayBtnClicked);

        //SingleDifficultyPanel
        singleBackBtn.onClick.AddListener(OnSingleBackBtnClicked);
        

    }

    // Start is called before the first frame update
    void Start()
    {
        spawner.InitBGFunc();

        bool isReallyOnline = PhotonNetwork.IsConnected && !PhotonNetwork.OfflineMode;

        if (isReallyOnline)
        {
            HideAllPanelsFunc();
            flowController.ActivateMultiPlayerFlow();
            return;
        }
    }

    //void Update() => UpdateFunc();
    // Update is called once per frame
    void UpdateFunc()
    {
        
    }

    private void OnEnable()
    {
        flowController.OnBackToModeSelect += HandleBackFromMultiPanel;
    }

    private void OnDisable()
    {
        flowController.OnBackToModeSelect -= HandleBackFromMultiPanel;
    }

    private void HandleBackFromMultiPanel()
    {
        TurnOnPanelFunc(mainPanelObj);
    }

    private void OnDestroy()
    {
        gameStartBtn.onClick.RemoveListener(OnGameStartBtnClicked);
        howtoplayBtn.onClick.RemoveListener(OnHowtoPlayBtnClicked);
        settingBtn.onClick.RemoveListener(OnSettingBtnClicked);
        choiceSinglePlayBtn.onClick.RemoveListener(OnChoiceSinglePlayBtnClicked);
        choiceMultiPlayBtn.onClick.RemoveListener(OnChoiceMultiPlayBtnClicked);
        singleBackBtn.onClick.RemoveListener(OnSingleBackBtnClicked);
        
    }

    #region MainPanel

    void OnGameStartBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        TurnOnPanelFunc(choicePanelObj);
    }

    void OnHowtoPlayBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        howtoplayPanelObj.SetActive(true);
    }

    void OnSettingBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        settingPanelObj.SetActive(true);
    }

    #endregion

    #region ChoicePanel

    void OnChoiceSinglePlayBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        TurnOnPanelFunc(singleDifficultyPanelObj);
    }

    void OnChoiceMultiPlayBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        HideAllPanelsFunc();
        connectionManager.ConnectFunc();
        flowController.ActivateMultiPlayerFlow();
    }

    #endregion

    #region SingleDifficultyPanel

    void OnSingleBackBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        TurnOnPanelFunc(choicePanelObj);
    }

    #endregion


    //public void SpawnBG(Vector2 startPos)
    //{
    //    spawner.SpawnBGFunc(startPos);
    //}
    

    void TurnOnPanelFunc(GameObject targetPanel)
    {
        mainPanelObj.SetActive(mainPanelObj == targetPanel);
        choicePanelObj.SetActive(choicePanelObj == targetPanel);
        singleDifficultyPanelObj.SetActive(singleDifficultyPanelObj == targetPanel);
    }

    void HideAllPanelsFunc()
    {
        mainPanelObj.SetActive(false);
        singleDifficultyPanelObj.SetActive(false);
        choicePanelObj.SetActive(false);
    }
}
