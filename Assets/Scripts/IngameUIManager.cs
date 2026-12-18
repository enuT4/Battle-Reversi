using Photon.Pun;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
public enum ResultType
{
    FirstWin,
    SecondWin,
    Draw
}

public enum LocalResultType
{
    Win,
    Lose,
    Draw
}

public class IngameUIManager : MonoBehaviour
{
    SoundManager soundMgr => SoundManager.Instance;

    [SerializeField] private BGSpawner spawner;
    [SerializeField] private IngameNetworkController networkController;
    [SerializeField] private ReversiMapGenerator mapGenerator;

    [Header("-------- Ingame UI --------")]
    [SerializeField] private Button surrenderBtn;
    [SerializeField] private Button settingBtn;
    [SerializeField] private Button howtoPlayBtn;
    [SerializeField] private GameObject settingPanelObj;
    [SerializeField] private GameObject howtoPlayPanelObj;
    [SerializeField] private Text turnStatusText;
    [SerializeField] private GameObject noMoreMovesTextObj;

    [Header("-------- Result Panel ---------")]
    [SerializeField] private GameObject resultPanelObj;
    [SerializeField] private float resultPanelDelay = 0.8f;
    [SerializeField] private Button returntoRoomBtn;
    [SerializeField] private Text returntoRoomBtnLabel;
    [SerializeField] private Button gotoLobbyBtn;
    [SerializeField] private GameObject resultDrawTxtObj;
    private const string SurrenderKey = "항복으로 종료되었습니다.";
    private const string DisconnectedKey = "상대방이 게임을 나갔습니다.";
    private static readonly string[] ResultExternalReasons = new string[2] { DisconnectedKey, SurrenderKey };
    

    [Header("-------- Message Panel --------")]
    [SerializeField] private GameObject messagePanelObj;
    [SerializeField] private Text messageLabelText;
    [SerializeField] private Text messageText;
    [SerializeField] private Button messageYesBtn;
    [SerializeField] private Button messageNoBtn;
    [SerializeField] private Button messageConfirmBtn;
    MessageType currentMessType;
    private bool isYesNo = false;
    enum MessageType
    {
        Surrender,
        Disconnected,
        MessageTypeCount,
    }

    [Header("-------- Player1 --------")]
    [SerializeField] private Text player1NameTxt;
    [SerializeField] private Image player1TurnObj;
    [SerializeField] private Image player1SelfObj;
    [SerializeField] private GameObject player1VictoryObj;
    [SerializeField] private GameObject resultPlayer1VictoryObj;
    [SerializeField] private GameObject resultPlayer1DisconnectedObj;
    [SerializeField] private GameObject resultPlayer1SurrenderObj;
    [SerializeField] private Text resultPlayer1NameTxt;
    [SerializeField] private Text resultPlayer1TileCountTxt;
    TileKind player1TileKind;
    string player1Nickname;

    [Header("-------- Player2 --------")]
    [SerializeField] private Text player2NameTxt;
    [SerializeField] private Image player2TurnObj;
    [SerializeField] private Image player2SelfObj;
    [SerializeField] private GameObject player2VictoryObj;
    [SerializeField] private GameObject resultPlayer2VictoryObj;
    [SerializeField] private GameObject resultPlayer2DisconnectedObj;
    [SerializeField] private GameObject resultPlayer2SurrenderObj;
    [SerializeField] private Text resultPlayer2NameTxt;
    [SerializeField] private Text resultPlayer2TileCountTxt;
    TileKind player2TileKind;
    string player2Nickname;

    private Coroutine delayTurnSecondsCoroutine;
    private WaitForSeconds wfs = new WaitForSeconds(2f);
    bool isLocalWin;


    
    private bool _isSingleMatch = false;
    //private readonly

    private void Awake()
    {
        settingBtn.onClick.AddListener(OnSettingBtnClicked);
        howtoPlayBtn.onClick.AddListener(OnHowtoPlayBtnClicked);
        surrenderBtn.onClick.AddListener(OnSurrenderBtnClicked);
        returntoRoomBtn.onClick.AddListener(OnReturntoRoomBtnClicked);
        gotoLobbyBtn.onClick.AddListener(OnGotoLobbyBtnClicked);
        messageYesBtn.onClick.AddListener(OnMessageYesBtnClicked);
        messageNoBtn.onClick.AddListener(OnMessageNoBtnClicked);
        messageConfirmBtn.onClick.AddListener(OnMessageConfirmBtnClicked);
    }

    private void OnDestroy()
    {
        settingBtn.onClick.RemoveListener(OnSettingBtnClicked);
        howtoPlayBtn.onClick.RemoveListener(OnHowtoPlayBtnClicked);
        surrenderBtn.onClick.RemoveListener(OnSurrenderBtnClicked);
        returntoRoomBtn.onClick.RemoveListener(OnReturntoRoomBtnClicked);
        gotoLobbyBtn.onClick.RemoveListener(OnGotoLobbyBtnClicked);
        messageYesBtn.onClick.RemoveListener(OnMessageYesBtnClicked);
        messageNoBtn.onClick.RemoveListener(OnMessageNoBtnClicked);
        messageConfirmBtn.onClick.RemoveListener(OnMessageConfirmBtnClicked);
    }

    private void OnEnable()
    {
        networkController.OnMatchContextReady += HandleMatchContextReady;
        networkController.OnMatchDataReady += HandleMatchDataReady;

        mapGenerator.OnTurnChanged += HandleTurnChanged;
        mapGenerator.OnGameplayLocked += HandleGamePlayLocked;
        mapGenerator.OnGameEnded += HandleGameEnded;
        mapGenerator.OnConnectionLost += HandleConnectionLost;

        soundMgr.OnSoundFinished += HandleSoundFinished;
    }
    
    private void OnDisable()
    {
        networkController.OnMatchContextReady -= HandleMatchContextReady;
        networkController.OnMatchDataReady -= HandleMatchDataReady;

        mapGenerator.OnTurnChanged -= HandleTurnChanged;
        mapGenerator.OnGameplayLocked -= HandleGamePlayLocked;
        mapGenerator.OnGameEnded -= HandleGameEnded;
        mapGenerator.OnConnectionLost -= HandleConnectionLost;

        soundMgr.OnSoundFinished -= HandleSoundFinished;
    }


    // Start is called before the first frame update
    void Start()
    {
        spawner.InitBGFunc();
    }

    

    void OnSettingBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        settingPanelObj.SetActive(true);
    }

    void OnHowtoPlayBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        howtoPlayPanelObj.SetActive(true);
    }

    void OnSurrenderBtnClicked()
    {
        if (mapGenerator.IsGameOver) return;
        soundMgr.PlayButtonClickFunc();
        currentMessType = MessageType.Surrender;
        SetMessageFunc(currentMessType);
    }

    void SetMessageFunc(MessageType msgType)
    {
        string message = "";
        string label = "";
        switch (msgType)
        {
            case MessageType.Surrender:
                label = "★ 주 의 ★";
                message = "정말로 항복하시겠습니까?";
                isYesNo = true;
                break;
            case MessageType.Disconnected:
                label = "★ 오 류 ★";
                message = "연결이 끊겼습니다.\n로비로 돌아갑니다.";
                isYesNo = false;
                break;
        }
        OnSetMessageTypeFunc(isYesNo);
        messageText.text = message;
        messageLabelText.text = label;
        messagePanelObj.SetActive(true);
    }

    private void OnSetMessageTypeFunc(bool isMessYesNo)
    {
        messageYesBtn.gameObject.SetActive(isMessYesNo);
        messageNoBtn.gameObject.SetActive(isMessYesNo);
        messageConfirmBtn.gameObject.SetActive(!isMessYesNo);
    }

    void OnMessageYesBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        if (currentMessType == MessageType.Surrender)
            mapGenerator.RequestSurrender();
        messagePanelObj.SetActive(false);
    }

    void OnMessageNoBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        currentMessType = MessageType.MessageTypeCount;
        messagePanelObj.SetActive(false);
    }

    void OnMessageConfirmBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        UnityEngine.SceneManagement.SceneManager.LoadScene("ReadyScene");
    }

    void OnReturntoRoomBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        networkController.ReturnToReadyRoomOfRematchFunc();
    }

    void OnGotoLobbyBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        networkController.GotoLobbyFunc();
    }

    #region IngameNetworkmanager

    private void HandleMatchContextReady()
    {
        if (returntoRoomBtn == null || returntoRoomBtnLabel == null) return;
        if (networkController.IsQueueMatch)
        {
            returntoRoomBtnLabel.text = "다시하기";
            returntoRoomBtn.interactable = false;
        }
        else if (networkController.IsSingleMatch)
        {
            returntoRoomBtnLabel.text = "다시하기";
            if (!returntoRoomBtn.interactable)
                returntoRoomBtn.interactable = true;
        }
        else if (!networkController.IsMasterClient)
        {
            returntoRoomBtnLabel.text = "방장을 \n기다리는 중...";
            returntoRoomBtn.interactable = false;
        }

    }

    private void HandleMatchDataReady(MatchStartData matchData)
    {
        player1Nickname = networkController.GetPlayerNickname(matchData.firstPlayerID);
        player2Nickname = networkController.GetPlayerNickname(matchData.secondPlayerID);
        string aiFallback = networkController.IsSingleMatch ? $"컴퓨터 ({SingleDifficultyLabel.Get(SinglePlayerSettings.difficulty)})" : "Player";

        player1Nickname = player1Nickname ?? aiFallback;
        player2Nickname = player2Nickname ?? aiFallback;

        player1NameTxt.text = ParseNickname(player1Nickname) ?? aiFallback;
        resultPlayer1NameTxt.text = ParseNickname(player1Nickname) ?? aiFallback;
        player2NameTxt.text = ParseNickname(player2Nickname) ?? aiFallback;
        resultPlayer2NameTxt.text = ParseNickname(player2Nickname) ?? aiFallback;

        player1TileKind = matchData.firstPlayerTile;
        player2TileKind = matchData.secondPlayerTile;
        HandleTurnChanged(player1TileKind, false);


        int myActor = networkController.LocalActorNumber;
        if (player1SelfObj != null)
        {
            player1SelfObj.sprite = TileSpriteManager.Instance.GetTilesSprite(matchData.firstPlayerTile);
            player1SelfObj.transform.GetChild(0).gameObject.SetActive(myActor == matchData.firstPlayerID);
        }
        if (player2SelfObj != null)
        {
            player2SelfObj.sprite = TileSpriteManager.Instance.GetTilesSprite(matchData.secondPlayerTile);
            player2SelfObj.transform.GetChild(0).gameObject.SetActive(myActor == matchData.secondPlayerID);
        }

        player1VictoryObj.SetActive(false);
        player2VictoryObj.SetActive(false);

        //resultPanel
        if (resultDrawTxtObj != null && resultDrawTxtObj.gameObject.activeSelf)
            resultDrawTxtObj.gameObject.SetActive(false);
        if (resultPlayer1DisconnectedObj != null && resultPlayer1DisconnectedObj.activeSelf)
            resultPlayer1DisconnectedObj.SetActive(false);
        if (resultPlayer1SurrenderObj != null && resultPlayer1SurrenderObj.activeSelf)
            resultPlayer1SurrenderObj.SetActive(false);
        if (resultPlayer1VictoryObj != null && resultPlayer1VictoryObj.activeSelf)
            resultPlayer1VictoryObj.SetActive(false);
        if (resultPlayer2DisconnectedObj != null && resultPlayer2DisconnectedObj.activeSelf)
            resultPlayer2DisconnectedObj.SetActive(false);
        if (resultPlayer2SurrenderObj != null && resultPlayer2SurrenderObj.activeSelf)
            resultPlayer2SurrenderObj.SetActive(false);
        if (resultPlayer2VictoryObj != null && resultPlayer2VictoryObj.activeSelf)
            resultPlayer2VictoryObj.SetActive(false);
    }

    string ParseNickname(string nickname)
    {
        if (string.IsNullOrEmpty(nickname))
            return nickname;

        int index = nickname.LastIndexOf("#");

        if (index < 0) return nickname;

        string name = nickname.Substring(0, index);
        string tag = nickname.Substring(index);

        return name + "\n" + tag;
    }

    #endregion

    #region ReversiMapGenerator

    private void HandleTurnChanged(TileKind tileTurn, bool noMoreMoves)
    {
        bool isFirstTurn = tileTurn == player1TileKind;
        
        player1TurnObj.enabled = isFirstTurn;
        player2TurnObj.enabled = !isFirstTurn;
        string turnplayerNick = isFirstTurn? player1Nickname : player2Nickname;
        turnStatusText.text = "현재 " + turnplayerNick + "의 턴입니다.";
        if (delayTurnSecondsCoroutine != null)
        {
            StopCoroutine(delayTurnSecondsCoroutine);
            noMoreMovesTextObj.SetActive(false);
        }
        if (noMoreMoves)
            delayTurnSecondsCoroutine = StartCoroutine(DelayTurnText());
    }

    private IEnumerator DelayTurnText()
    {
        noMoreMovesTextObj.SetActive(true);
        yield return wfs;
        noMoreMovesTextObj.SetActive(false);
    }

    private void HandleGamePlayLocked()
    {
        if (surrenderBtn != null)
            surrenderBtn.gameObject.SetActive(false);
    }

    private void HandleGameEnded(int[] finalCount, string extraNote)
    {
        surrenderBtn.interactable = false;
        noMoreMovesTextObj.SetActive(false);
        
        StartCoroutine(DelayShowResultPanel(finalCount, extraNote));        
    }

    private IEnumerator DelayShowResultPanel(int[] finalCount, string extraNote)
    {
        if (extraNote == null)
            turnStatusText.text = "게임이 종료되었습니다.";
        else
            turnStatusText.text = extraNote;
        yield return wfs;
        ShowResultPanel(finalCount, extraNote);
    }

    private void ShowResultPanel(int[] finalCount, string extraNote = null)
    {
        if (resultPanelObj == null) return;

        resultPlayer1TileCountTxt.text = finalCount[0].ToString();
        resultPlayer2TileCountTxt.text = finalCount[1].ToString();
        resultPlayer1TileCountTxt.gameObject.SetActive(true);
        resultPlayer2TileCountTxt.gameObject.SetActive(true);

        ResultType currentResultType = JudgeWinnerFunc(finalCount);
        
        player1VictoryObj.SetActive(currentResultType == ResultType.FirstWin);
        resultPlayer1VictoryObj.SetActive(currentResultType == ResultType.FirstWin);
        player2VictoryObj.SetActive(currentResultType == ResultType.SecondWin);
        resultPlayer2VictoryObj.SetActive(currentResultType == ResultType.SecondWin);
        resultDrawTxtObj.SetActive(currentResultType == ResultType.Draw);

        if (extraNote != null && currentResultType != ResultType.Draw)
        {
            if (extraNote == ResultExternalReasons[0])
            {
                GameObject disconnectedObj = currentResultType == ResultType.FirstWin ? resultPlayer2DisconnectedObj : resultPlayer1DisconnectedObj;
                disconnectedObj.SetActive(true);
            }
            else if (extraNote == ResultExternalReasons[1])
            {
                GameObject surrenderObj = currentResultType == ResultType.FirstWin ? resultPlayer2SurrenderObj : resultPlayer1SurrenderObj;
                surrenderObj.SetActive(true);
            }
            resultPlayer1TileCountTxt.gameObject.SetActive(false);
            resultPlayer2TileCountTxt.gameObject.SetActive(false);
        }

        LocalResultType currentLocalResult = DetermineLocalResult(currentResultType);

        //returntoRoomBtn.interactable = false;
        soundMgr.PlaySoundThenBGMFunc(currentLocalResult);
        resultPanelObj.SetActive(true);
    }

    private ResultType JudgeWinnerFunc(int[] finalCount)
    {
        if (finalCount[0] == finalCount[1]) return ResultType.Draw;
        else if (finalCount[0] > finalCount[1]) return ResultType.FirstWin;
        else return ResultType.SecondWin;
    }

    private LocalResultType DetermineLocalResult(ResultType rType)
    {
        if (rType == ResultType.Draw)
            return LocalResultType.Draw;

        if ((rType == ResultType.FirstWin && mapGenerator.LocalPlayerTileKind == player1TileKind) ||
            (rType == ResultType.SecondWin && mapGenerator.LocalPlayerTileKind == player2TileKind))
            return LocalResultType.Win;

        return LocalResultType.Lose;
    }


    private void HandleConnectionLost()
    {
        if (resultPanelObj == null) return;
        currentMessType = MessageType.Disconnected;
        SetMessageFunc(currentMessType);
        messagePanelObj.SetActive(true);
    }

    #endregion

    private void HandleSoundFinished()
    {
        if (networkController.IsQueueMatch) return;
        if (!networkController.IsMasterClient) return;
        //returntoRoomBtn.interactable = true;
    }

}
