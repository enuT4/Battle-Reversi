using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class ReadyRoomController : MonoBehaviourPunCallbacks
{
    private const string FirstModeKey = "firstMode";
    private const string SettingsVerKey = "settingsVer";
    private const string IsReadyKey = "isReady";

    [SerializeField] RoomCodeManager roomCodeMgr;

    [Header("랜덤 시 선공/후공 결정")]
    [SerializeField] private ToggleGroup firstToggleGroup;
    [SerializeField] private Toggle hostFirstToggle;
    [SerializeField] private Toggle guestFirstToggle;
    [SerializeField] private Toggle randomFirstToggle;

    [Header("Ready")]
    [SerializeField] private Button readyBtn;
    [SerializeField] private Text readyBtnLabel;
    [SerializeField] private Text opponentReadyStatusTxt;

    [Header("Player Info")]
    [SerializeField] private Text player1NameTxt;
    [SerializeField] private GameObject player1ReadyIndicatorObj;
    [SerializeField] private Image[] player1TileKindImg;
    [SerializeField] private Text player2NameTxt;
    [SerializeField] private GameObject player2ReadyIndicatorObj;
    [SerializeField] private Image[] player2TileKindImg;
    Player opponent;

    [SerializeField] private GameObject unreadyTxtObj;
    private Coroutine unreadyCoroutine;
    private WaitForSeconds wfs = new WaitForSeconds(2.0f);


    public System.Action OnReadyToStartBattle;

    private bool _isLocalReady = false;
    private bool _applyingRemoteState = false;
    private bool _isMatchStart = false;

    private void Awake()
    {
        hostFirstToggle.onValueChanged.AddListener(isOn => { if (isOn) OnFirstModeToggleChanged(FirstPlayerMode.Host); });
        guestFirstToggle.onValueChanged.AddListener(isOn => { if (isOn) OnFirstModeToggleChanged(FirstPlayerMode.Guest); });
        randomFirstToggle.onValueChanged.AddListener(isOn => { if (isOn) OnFirstModeToggleChanged(FirstPlayerMode.Random); });

        readyBtn.onClick.AddListener(OnReadyBtnClicked);
    }
    private void OnDestroy()
    {
        hostFirstToggle.onValueChanged.RemoveAllListeners();
        guestFirstToggle.onValueChanged.RemoveAllListeners();
        randomFirstToggle.onValueChanged.RemoveAllListeners();
        readyBtn.onClick.RemoveAllListeners();
    }

    public override void OnEnable()
    {
        base.OnEnable();
        SettingPanel.OnTileKindChanged += RefreshTileImages;
        SettingPanel.OnTileKindChanged += UndoReadySinceTileChanged;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        SettingPanel.OnTileKindChanged -= RefreshTileImages;
        SettingPanel.OnTileKindChanged -= UndoReadySinceTileChanged;
    }

    private void RefreshTileImages()
    {
        if (PhotonNetwork.LocalPlayer == null) return;
        Image[] targetImages = PhotonNetwork.IsMasterClient ? player1TileKindImg : player2TileKindImg;
        Image[] leftImages = PhotonNetwork.IsMasterClient ? player2TileKindImg : player1TileKindImg;
        SetTileKindSprite(TileSpriteManager.Instance.GetTileFunc(0), TileSpriteManager.Instance.GetTileFunc(1), targetImages);
        if (opponent == null)
        {
            foreach (Image img in leftImages)
                img.gameObject.SetActive(false);
        }
        else
        {
            TilePreference.GetOrDefault(opponent, out TileKind homeTile, out TileKind awayTile);
            SetTileKindSprite(homeTile, awayTile, leftImages);
        }
    }

    private void UndoReadySinceTileChanged()
    {
        if (!roomCodeMgr.IsCodeRoom()) return;
        int currentVer = PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(SettingsVerKey, out object verObj) ? (int)verObj : 0;

        var props = new Hashtable
        {
            {SettingsVerKey, currentVer + 1}
        };
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
    }

    private IEnumerator ShowUnreadyText()
    {
        unreadyTxtObj.SetActive(true);
        yield return wfs;
        unreadyTxtObj.SetActive(false);
    }

    public void InitializeForRoomFunc()
    {
        _isLocalReady = false;
        UpdateReadyBtnLabelFunc();

        bool currentServerReady = PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(IsReadyKey, out object readyObj) && (bool)readyObj;
        if (currentServerReady)
        {
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { IsReadyKey, false } });
        }

        bool isHost = PhotonNetwork.IsMasterClient;

        opponent = SetOpponent();


        SetToggleGroupInteractable(firstToggleGroup, isHost);

        if (isHost)
        {
            var props = PhotonNetwork.CurrentRoom.CustomProperties;
            if (!props.ContainsKey(FirstModeKey))
            {
                var initial = new Hashtable
                {
                    {FirstModeKey, (int)FirstPlayerMode.Random },
                    {SettingsVerKey, 0 }
                };
                PhotonNetwork.CurrentRoom.SetCustomProperties(initial);
            }
        }

        ApplyRoomPropertiestoUIFunc(PhotonNetwork.CurrentRoom.CustomProperties);
        RefreshPlayerDisplaysFunc();
    }

    private Player SetOpponent()
    {
        foreach (Player p in PhotonNetwork.PlayerList)
        {
            if (p != PhotonNetwork.LocalPlayer)
                return p;
        }
        return null;
    }

    private void OnFirstModeToggleChanged(FirstPlayerMode mode)
    {
        if (_applyingRemoteState || !PhotonNetwork.IsMasterClient)
            return;

        PushSettingsChangeFunc(FirstModeKey, (int)mode);
    }
    

    private void PushSettingsChangeFunc(string key, int value)
    {
        int currentVer = PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(SettingsVerKey, out object verObj) ? (int)verObj : 0;

        var props = new Hashtable
        {
            {key, value },
            {SettingsVerKey, currentVer + 1}
        };
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
    }

    private void OnReadyBtnClicked()
    {
        SoundManager.Instance?.PlayButtonClickFunc();
        _isLocalReady = !_isLocalReady;
        UpdateReadyBtnLabelFunc();

        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { IsReadyKey, _isLocalReady } });
    }

    private void UpdateReadyBtnLabelFunc()
    {
        readyBtnLabel.text = _isLocalReady ? "준비 취소" : "게임 준비";
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (!roomCodeMgr.IsCodeRoom()) return;
        if (propertiesThatChanged.ContainsKey(MatchStartData.FirstPlayerIDKey))
        {
            OnReadyToStartBattle?.Invoke();
            return;
        }

        if (propertiesThatChanged.ContainsKey(SettingsVerKey) && _isLocalReady)
        {
            _isLocalReady = false;
            UpdateReadyBtnLabelFunc();
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { IsReadyKey, false } });

            if (unreadyCoroutine != null)
                StopCoroutine(unreadyCoroutine);
            unreadyCoroutine = StartCoroutine(ShowUnreadyText());
        }

        ApplyRoomPropertiestoUIFunc(PhotonNetwork.CurrentRoom.CustomProperties);
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (!roomCodeMgr.IsCodeRoom()) return;
        if (changedProps.ContainsKey(IsReadyKey))
        {
            RefreshPlayerDisplaysFunc();

            if (PhotonNetwork.IsMasterClient)
                TryFinalizeMatchStartFunc();
        }

        if (changedProps.ContainsKey(TilePreference.HomeKey) ||
            changedProps.ContainsKey(TilePreference.AwayKey))
            RefreshPlayerDisplaysFunc();

        
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (!roomCodeMgr.IsCodeRoom()) return;
        opponent = newPlayer;
        RefreshPlayerDisplaysFunc();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (!roomCodeMgr.IsCodeRoom()) return;
        opponent = null;
        RefreshPlayerDisplaysFunc();
    }

    private void TryFinalizeMatchStartFunc()
    {
        if (_isMatchStart) return;
        if (PhotonNetwork.CurrentRoom.PlayerCount < 2) 
            return;

        foreach (Player p in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (p.IsInactive) continue;

            bool ready = p.CustomProperties.TryGetValue(IsReadyKey, out object readyObj) && (bool)readyObj;
            if (!ready) return;
        }
        _isMatchStart = true;
        MatchStartData matchData = BuildMatchStartData();
        PhotonNetwork.CurrentRoom.SetCustomProperties(matchData.ToRoomProperties());

        PhotonNetwork.SendAllOutgoingCommands();
    }

    private MatchStartData BuildMatchStartData()
    {
        var props = PhotonNetwork.CurrentRoom.CustomProperties;
        FirstPlayerMode mode = props.TryGetValue(FirstModeKey, out object modeObj) ? (FirstPlayerMode)(int)modeObj : FirstPlayerMode.Host;

        Player hostPlayer = PhotonNetwork.MasterClient;
        Player guestPlayer = null;
        foreach (Player p in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (p.ActorNumber != hostPlayer.ActorNumber && !p.IsInactive)
            {
                guestPlayer = p;
                break;
            }
        }
        bool hostisFirst = mode switch
        {
            FirstPlayerMode.Guest => false,
            FirstPlayerMode.Random => Random.value < 0.5f,
            _ => true
        };

        Player firstPlayer = hostisFirst ? hostPlayer : guestPlayer;
        Player secondPlayer = hostisFirst ? guestPlayer : hostPlayer;

        TilePreference.GetOrDefault(firstPlayer, out TileKind firstHome, out TileKind firstAway);
        TilePreference.GetOrDefault(secondPlayer, out TileKind secondHome, out TileKind secondAway);
        TileResolver.TileResolveFunc(firstHome, firstAway, secondHome, secondAway, out TileKind firstTile, out TileKind secondTile);
        List<Vector2Int> blockStonePositions = BlockTilePlacer.GeneratePositions();
        BlockTilePlacer.SplitPosFunc(blockStonePositions, out int[] xPos, out int[] yPos);

        return new MatchStartData(firstPlayer.ActorNumber, secondPlayer.ActorNumber, xPos, yPos, firstTile, secondTile);
    }

    private void ApplyRoomPropertiestoUIFunc(Hashtable properties)
    {
        if (!properties.TryGetValue(FirstModeKey, out object modeObj))
            return;

        _applyingRemoteState = true;

        try
        {
            FirstPlayerMode mode = (FirstPlayerMode)(int)modeObj;

            hostFirstToggle.SetIsOnWithoutNotify(mode == FirstPlayerMode.Host);
            guestFirstToggle.SetIsOnWithoutNotify(mode == FirstPlayerMode.Guest);
            randomFirstToggle.SetIsOnWithoutNotify(mode == FirstPlayerMode.Random);
        }
        finally
        {
            _applyingRemoteState = false;
        }
        
    }

    private void RefreshPlayerDisplaysFunc()
    {
        if (PhotonNetwork.CurrentRoom == null)
            return;

        Player host = PhotonNetwork.MasterClient;
        Player guest = null;
        foreach (Player p in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (p.ActorNumber != host.ActorNumber && !p.IsInactive)
            {
                guest = p;
                break;
            }
        }

        if (player1NameTxt != null)
            player1NameTxt.text = host.NickName;
        if (player1ReadyIndicatorObj != null)
        {
            bool hostReady = host.CustomProperties.TryGetValue(IsReadyKey, out object hostReadyObj) && (bool)hostReadyObj;
            player1ReadyIndicatorObj.SetActive(hostReady);
        }
        //if (player1SelfTextObj != null)
        //    player1SelfTextObj.SetActive(host.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber);
        //SetTileKindSprite(host, player1TileKindImg);


        if (guest != null)
        {
            if (player2NameTxt != null)
                player2NameTxt.text = guest.NickName;
            if (player2ReadyIndicatorObj != null)
            {
                bool guestReady = guest.CustomProperties.TryGetValue(IsReadyKey, out object guestReadyObj) && (bool)guestReadyObj;
                player2ReadyIndicatorObj.SetActive(guestReady);
            }
            //if (player2SelfTextObj != null)
            //    player2SelfTextObj.SetActive(guest.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber);
            
        }
        else
        {
            if (player2NameTxt != null)
                player2NameTxt.text = string.Empty;
            if (player2ReadyIndicatorObj != null)
                player2ReadyIndicatorObj.SetActive(false);
            //if (player2SelfTextObj != null)
            //    player2SelfTextObj.SetActive(false);
            
        }
        RefreshTileImages();
        //SetTileKindSprite(guest, player2TileKindImg);

        if (opponentReadyStatusTxt != null)
        {
            int readyCount = 0;
            foreach (Player p in PhotonNetwork.CurrentRoom.Players.Values)
            {
                if (p.IsInactive)
                    continue;
                if (p.CustomProperties.TryGetValue(IsReadyKey, out object readyObj) && (bool)readyObj)
                    readyCount++;
            }
            opponentReadyStatusTxt.text = $"준비 {readyCount}/{PhotonNetwork.CurrentRoom.MaxPlayers}";
        }

    }

    public void SetTileKindSprite(TileKind homeTile, TileKind awayTile, Image[] imgArr)
    {
        if (homeTile == null || awayTile == null)
        {
            foreach (Image img in imgArr)
                img.gameObject.SetActive(false);
            return;
        }
        if (imgArr == null || imgArr.Length < 2) return;
        imgArr[0].sprite = TileSpriteManager.Instance.GetTilesSprite(homeTile);
        imgArr[1].sprite = TileSpriteManager.Instance.GetTilesSprite(awayTile);
        foreach (Image img in imgArr)
            img.gameObject.SetActive(true);
    }

    private void SetToggleGroupInteractable(ToggleGroup group, bool isInteractable)
    {
        foreach (var toggle in group.GetComponentsInChildren<Toggle>(true))
        {
            toggle.interactable = isInteractable;
        }
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        if (!roomCodeMgr.IsCodeRoom()) return;
        base.OnMasterClientSwitched(newMasterClient);
        InitializeForRoomFunc();
    }
}
