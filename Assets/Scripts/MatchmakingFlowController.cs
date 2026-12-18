using System.Collections;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UI;

public class MatchmakingFlowController : MonoBehaviour
{
    [Header("Managers")]
    [SerializeField] private RandomMatchManager matchManager;
    [SerializeField] private RoomCodeManager codeManager;
    [SerializeField] private ReadyRoomController roomController;
    PhotonConnectionManager connectionManager => PhotonConnectionManager.Instance;
    SoundManager soundMgr => SoundManager.Instance;
    VideoManager videoMgr => VideoManager.instance;

    [Header("Main Menu")]
    [SerializeField] private GameObject multiPanelObj;
    [SerializeField] private Button findGameBtn;
    [SerializeField] private Button createRoomBtn;
    [SerializeField] private Button joinCustomRoomBtn;
    [SerializeField] private Button backtoMainMenuBtn;
    [SerializeField] private Text connectionStatusText;

    public System.Action OnBackToModeSelect;


    [Header("Custom Code Panel(코드 입력)")]
    [SerializeField] private GameObject customCodePanelObj;
    [SerializeField] private InputField roomCodeInputField;
    [SerializeField] private Button customCodePanelConfirmBtn;
    [SerializeField] private Button customCodePanelCancelBtn;
    [SerializeField] private Text customCodePanelErrorTxt;

    [Header("Create Room Wait Panel (코드 표시 + 대기 + Ready)")]
    [SerializeField] private GameObject createRoomWaitPanelObj;
    [SerializeField] private Text createRoomCodeTxt;
    [SerializeField] private Text createRoomStatusTxt;
    [SerializeField] private Button leaveRoomBtn;

    [Header("Queue Wait Panel(랜덤 매칭 대기)")]
    [SerializeField] private GameObject queueWaitPanelObj;
    [SerializeField] private Text queueStatusText;
    [SerializeField] private Button queueCancelBtn;

    [Header("Battle Loading Panel (Scene 전환 대기 중 표시)")]
    [SerializeField] private GameObject battleLoadingPanelObj;
    [SerializeField] private string battleSceneName = "BattleReversi";
    private bool isSceneLoading = false;
    

    private void Awake()
    {
        if (!ValidateReferences())
        {
            return;
        }

        findGameBtn.onClick.AddListener(OnFindGameClicked);
        createRoomBtn.onClick.AddListener(OnCreateRoomClicked);
        joinCustomRoomBtn.onClick.AddListener(OnJoinCustomRoomClicked);
        backtoMainMenuBtn.onClick.AddListener(OnBacktoMainMenuClicked);
        customCodePanelConfirmBtn.onClick.AddListener(OnCustomCodePanelConfirmClicked);
        customCodePanelCancelBtn.onClick.AddListener(OnCustomCodePanelCancelClicked);
        leaveRoomBtn.onClick.AddListener(OnLeaveRoomClicked);
        queueCancelBtn.onClick.AddListener(OnQueueCancelClicked);

        if (isSceneLoading) isSceneLoading = false;

    }

    private bool ValidateReferences()
    {
        bool ok = true;
        ok &= LogIfNull(matchManager, nameof(matchManager));
        ok &= LogIfNull(codeManager, nameof(codeManager));
        ok &= LogIfNull(roomController, nameof(roomController));
        ok &= LogIfNull(multiPanelObj, nameof(multiPanelObj));
        ok &= LogIfNull(findGameBtn, nameof(findGameBtn));
        ok &= LogIfNull(createRoomBtn, nameof(createRoomBtn));
        ok &= LogIfNull(joinCustomRoomBtn, nameof(joinCustomRoomBtn));
        ok &= LogIfNull(customCodePanelObj, nameof(customCodePanelObj));
        ok &= LogIfNull(roomCodeInputField, nameof(roomCodeInputField));
        ok &= LogIfNull(customCodePanelConfirmBtn, nameof(customCodePanelConfirmBtn));
        ok &= LogIfNull(customCodePanelCancelBtn, nameof(customCodePanelCancelBtn));
        ok &= LogIfNull(createRoomWaitPanelObj, nameof(createRoomWaitPanelObj));
        ok &= LogIfNull(createRoomCodeTxt, nameof(createRoomCodeTxt));
        ok &= LogIfNull(createRoomStatusTxt, nameof(createRoomStatusTxt));
        ok &= LogIfNull(leaveRoomBtn, nameof(leaveRoomBtn));
        ok &= LogIfNull(queueWaitPanelObj, nameof(queueWaitPanelObj));
        ok &= LogIfNull(queueStatusText, nameof(queueStatusText));
        ok &= LogIfNull(queueCancelBtn, nameof(queueCancelBtn));
        ok &= LogIfNull(battleLoadingPanelObj, nameof(battleLoadingPanelObj));
        ok &= LogIfNull(connectionStatusText, nameof(connectionStatusText));
        return ok;        
    }

    private bool LogIfNull(Object obj, string fieldName)
    {
        if (obj == null)
        {
            Debug.LogError($"[MatchmakingFlowController] Inspector 필드 '{fieldName}'가 비어있습니다. 연결해주세요.");
            return false;
        }
        return true;
    }

    public void ActivateMultiPlayerFlow()
    {
        if (PhotonNetwork.InRoom)
        {
            TurnOnPanelFunc(createRoomWaitPanelObj);
            createRoomCodeTxt.text = PhotonNetwork.CurrentRoom.Name;
            createRoomStatusTxt.text = "설정을 확인하고 레디를 눌러주세요.";
            roomController.InitializeForRoomFunc();
        }
        else
        {
            TurnOnPanelFunc(multiPanelObj);
        }

        bool alreadtyConnected = PhotonNetwork.IsConnectedAndReady;
        SetMultiPanelButtonsInteractableFunc(alreadtyConnected);
        SetConnectionStatusTextFunc(alreadtyConnected ? string.Empty : "서버에 연결하는 중...");

        if (!alreadtyConnected)
            StartCoroutine(WaitForConnectionReady());
    }

    private IEnumerator WaitForConnectionReady()
    {
        while (!PhotonNetwork.IsConnectedAndReady)
        {
            yield return null;
        }

        HandleConnectedReady();
    }

    private void OnDestroy()
    {
        findGameBtn.onClick.RemoveListener(OnFindGameClicked);
        createRoomBtn.onClick.RemoveListener(OnCreateRoomClicked);
        joinCustomRoomBtn.onClick.RemoveListener(OnJoinCustomRoomClicked);
        backtoMainMenuBtn.onClick.RemoveListener(OnBacktoMainMenuClicked);
        customCodePanelConfirmBtn.onClick.RemoveListener(OnCustomCodePanelConfirmClicked);
        customCodePanelCancelBtn.onClick.RemoveListener(OnCustomCodePanelCancelClicked);
        leaveRoomBtn.onClick.RemoveListener(OnLeaveRoomClicked);
        queueCancelBtn.onClick.RemoveListener(OnQueueCancelClicked);

        if (PhotonConnectionManager.Instance != null)
        {
            connectionManager.OnConnectedReady -= HandleConnectedReady;
            connectionManager.OnConnectionLost -= HandleConnectionLost;
        }
    }

    private void OnEnable()
    {
        codeManager.OnRoomCreated += HandleRoomCreated;
        codeManager.OnRoomCreateFailedFinal += HandleRoomCreateFailed;
        codeManager.OnRoomJoinFailedEvent += HandleRoomJoinFailed;
        codeManager.OnOpponentJoined += HandleCodeRoomOpponentJoined;
        codeManager.OnOpponentLeft += HandleRoomOpponentLeft;
        codeManager.OnRoomCancelled += HandleRoomCancelled;

        roomController.OnReadyToStartBattle += HandleMatchStart;

        matchManager.OnSearchStarted += HandleQueueSearchStarted;
        matchManager.OnWaitingForOpponent += HandleQueueWaitingForOpponent;
        matchManager.OnMatchFound += HandleMatchStart;
        matchManager.OnQueueFailed += HandleQueueFailed;
        matchManager.OnQueueCancelled += HandleQueueCanceled;
    }

    private void OnDisable()
    {
        codeManager.OnRoomCreated -= HandleRoomCreated;
        codeManager.OnRoomCreateFailedFinal -= HandleRoomCreateFailed;
        codeManager.OnRoomJoinFailedEvent -= HandleRoomJoinFailed;
        codeManager.OnOpponentJoined -= HandleCodeRoomOpponentJoined;
        codeManager.OnOpponentLeft -= HandleRoomOpponentLeft;
        codeManager.OnRoomCancelled -= HandleRoomCancelled;

        roomController.OnReadyToStartBattle -= HandleMatchStart;

        matchManager.OnSearchStarted -= HandleQueueSearchStarted;
        matchManager.OnWaitingForOpponent -= HandleQueueWaitingForOpponent;
        matchManager.OnMatchFound -= HandleMatchStart;
        matchManager.OnQueueFailed -= HandleQueueFailed;
        matchManager.OnQueueCancelled -= HandleQueueCanceled;
    }

    private void Start()
    {
        connectionManager.OnConnectedReady += HandleConnectedReady;
        connectionManager.OnConnectionLost += HandleConnectionLost;

        soundMgr.StopResultSoundFunc();
        soundMgr.PlayReadyBGMFunc();
    }

    #region 버튼 클릭

    private void OnBacktoMainMenuClicked()
    {
        soundMgr.PlayButtonClickFunc();
        TurnOnPanelFunc(null);

        if (PhotonNetwork.IsConnected)
            PhotonNetwork.Disconnect();

        OnBackToModeSelect?.Invoke();
    }

    private void OnFindGameClicked()
    {
        soundMgr.PlayButtonClickFunc();
        queueStatusText.text = "상대를 찾는 중...";
        TurnOnPanelFunc(queueWaitPanelObj);
        matchManager.EnterQueueFunc();
    }

    private void OnCreateRoomClicked()
    {
        soundMgr.PlayButtonClickFunc();
        createRoomCodeTxt.text = "----";
        createRoomStatusTxt.text = "코드 생성 중...";
        leaveRoomBtn.interactable = false;
        TurnOnPanelFunc(createRoomWaitPanelObj);
        codeManager.CreateRoomWithCodeFunc();
    }

    private void OnJoinCustomRoomClicked()
    {
        soundMgr.PlayButtonClickFunc();
        roomCodeInputField.text = string.Empty;
        SetCustomCodeErrorFunc(string.Empty);
        customCodePanelConfirmBtn.interactable = true;
        TurnOnPanelFunc(customCodePanelObj);
    }

    private void OnCustomCodePanelConfirmClicked()
    {
        soundMgr.PlayButtonClickFunc();
        string normalized = roomCodeInputField.text.Trim().ToUpperInvariant();

        if (string.IsNullOrEmpty(normalized))
        {
            SetCustomCodeErrorFunc("코드를 입력해주세요.");
            return;
        }

        if (normalized.Length != RoomCodeManager.codeLength)
        {
            SetCustomCodeErrorFunc($"코드는 {RoomCodeManager.codeLength}자리여야 합니다. \n ({normalized.Length}자 입력됨)");
            return;
        }

        foreach (char c in normalized)
        {
            if (RoomCodeManager.AllowedChars.IndexOf(c) < 0)
            {
                SetCustomCodeErrorFunc("코드에 사용할 수 없는 문자가 포함되어 있습니다. (0, O, 1, I, L 제외)");
                return;
            }
        }

        customCodePanelConfirmBtn.interactable = false;
        SetCustomCodeErrorFunc(string.Empty);
        codeManager.JoinRoomWithCode(normalized);
    }

    private void OnCustomCodePanelCancelClicked()
    {
        soundMgr.PlayButtonClickFunc();
        TurnOnPanelFunc(multiPanelObj);
    }

    private void OnLeaveRoomClicked()
    {
        soundMgr.PlayButtonClickFunc();
        leaveRoomBtn.interactable = false;
        codeManager.LeaveRoom();
        SetMultiPanelButtonsInteractableFunc(false);
        SetConnectionStatusTextFunc("서버에 연결하는 중...");
    }

    private void OnQueueCancelClicked()
    {
        soundMgr.PlayButtonClickFunc();
        queueCancelBtn.interactable = false;
        matchManager.CancelQueueFunc();
        SetMultiPanelButtonsInteractableFunc(false);
        SetConnectionStatusTextFunc("서버에 연결하는 중...");
    }

    #endregion


    #region RoomCodeManager 이벤트

    private void HandleRoomCreated(string code)
    {
        createRoomCodeTxt.text = code;
        createRoomStatusTxt.text = "상대를 기다리는 중...";
        leaveRoomBtn.interactable = true;
        roomController.InitializeForRoomFunc();
    }

    private void HandleRoomCreateFailed(string errorMessage)
    {
        Debug.LogWarning($"[MatchmakingFlowController] 방 생성 실패: {errorMessage}");
        TurnOnPanelFunc(multiPanelObj);
    }

    private void HandleRoomJoinFailed(string errorMessage)
    {
        customCodePanelConfirmBtn.interactable = true;
        SetCustomCodeErrorFunc(errorMessage);
    }

    private void HandleCodeRoomOpponentJoined()
    {
        TurnOnPanelFunc(createRoomWaitPanelObj);
        createRoomCodeTxt.text = PhotonNetwork.CurrentRoom.Name;
        createRoomStatusTxt.text = "설정을 확인하고 레디를 눌러주세요.";
        roomController.InitializeForRoomFunc();
    }

    private void HandleRoomOpponentLeft()
    {
        createRoomStatusTxt.text = "상대가 나갔습니다. \n 다시 대기 중...";
    }

    private void HandleRoomCancelled()
    {
        leaveRoomBtn.interactable = true;
        TurnOnPanelFunc(multiPanelObj);
    }

    #endregion


    #region QueueMatchManager 이벤트

    private void HandleQueueSearchStarted()
    {
        queueStatusText.text = "상대를 찾는 중...";
    }

    private void HandleQueueWaitingForOpponent()
    {
        queueStatusText.text = "매칭 상대를 기다리는 중...";
    }

    private void HandleQueueFailed(string errorMessage)
    {
        Debug.LogWarning($"[MatchmakingFlowController] 대기열 매칭 실패: {errorMessage}");
        TurnOnPanelFunc(multiPanelObj);
    }

    private void HandleQueueCanceled()
    {
        queueCancelBtn.interactable = true;
        TurnOnPanelFunc(multiPanelObj);
    }

    #endregion


    #region PhotonConnectionManager 이벤트

    private void HandleConnectedReady()
    {
        SetMultiPanelButtonsInteractableFunc(true);
        SetConnectionStatusTextFunc(string.Empty);
    }

    private void HandleConnectionLost(string reason)
    {
        Debug.LogWarning($"[MatchmakingFlowController] 서버 연결 끊김: {reason}");
        if (reason == DisconnectCause.DisconnectByClientLogic.ToString())
        {
            SetMultiPanelButtonsInteractableFunc(false);
            SetConnectionStatusTextFunc("서버에 연결하는 중...");
            return;
        }

        SetMultiPanelButtonsInteractableFunc(false);
        SetConnectionStatusTextFunc("서버 연결이 끊겼습니다. 재연결 중...");
        TurnOnPanelFunc(multiPanelObj);
    }

    #endregion


    private void HandleMatchStart()
    {
        TurnOnPanelFunc(battleLoadingPanelObj);
        Debug.Log("[MatchmakingFlowController] 매칭 완료 - 대전 씬으로 전환");
        StartBattleFunc();
    }

    private void StartBattleFunc()
    {
        if (PhotonNetwork.IsMasterClient && !isSceneLoading)
        {
            PhotonNetwork.LoadLevel(battleSceneName);
            isSceneLoading = true;
        }
    }


    private void TurnOnPanelFunc(GameObject targetPanel)
    {
        multiPanelObj.SetActive(targetPanel == multiPanelObj);
        customCodePanelObj.SetActive(targetPanel == customCodePanelObj);
        createRoomWaitPanelObj.SetActive(targetPanel == createRoomWaitPanelObj);
        queueWaitPanelObj.SetActive(targetPanel ==  queueWaitPanelObj);
        battleLoadingPanelObj.SetActive(targetPanel == battleLoadingPanelObj);
    }

    private void SetCustomCodeErrorFunc(string message)
    {
        if (customCodePanelErrorTxt != null)
            customCodePanelErrorTxt.text = message;
    }

    private void SetMultiPanelButtonsInteractableFunc(bool isInteractable)
    {
        findGameBtn.interactable = isInteractable;
        createRoomBtn.interactable = isInteractable;
        joinCustomRoomBtn.interactable = isInteractable;
        backtoMainMenuBtn.interactable = isInteractable;
    }

    private void SetConnectionStatusTextFunc(string message)
    {
        if (connectionStatusText != null)
            connectionStatusText.text = message;
    }
}
