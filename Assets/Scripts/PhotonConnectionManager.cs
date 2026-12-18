using Photon.Pun;
using Photon.Realtime;
using System.Collections;
using UnityEngine;

public class PhotonConnectionManager : MonoBehaviourPunCallbacks
{
    private const string GameVersion = "1.0";

    [Header("Region")]
    [SerializeField] private string fixedRegion = "kr";

    public System.Action OnConnectedReady;

    public System.Action<string> OnConnectionLost;
    int reconnectCount = 0;
    public static PhotonConnectionManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void ConnectFunc()
    {
        PhotonNetwork.OfflineMode = false;

        if (PhotonNetwork.IsConnected)
        {
            Debug.Log("[PhotonConnectionManager] 이미 연결되어 있습니다.");
            OnConnectedReady?.Invoke();
            return;
        }

        if (string.IsNullOrEmpty(PhotonNetwork.NickName))
            PhotonNetwork.NickName = GenerateDisplayName();
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.GameVersion = GameVersion;

        if (!string.IsNullOrEmpty(fixedRegion))
        {
            PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion = fixedRegion;
        }

        Debug.Log($"[PhotonConnectionManager] 서버 연결 시도. Nickname: {PhotonNetwork.NickName}, Region : {(string.IsNullOrEmpty(fixedRegion) ? "Best(자동)" : fixedRegion)}");
        PhotonNetwork.ConnectUsingSettings();
    }

    private string GenerateDisplayName()
    {
        int tag = Random.Range(0, 10000);
        return $"플레이어#{tag:D4}";
    }

    public override void OnConnectedToMaster()
    {
        Debug.Log("[PhotonConnectionManager] Master 서버 연결 완료");

        if (PhotonNetwork.OfflineMode)
            return;

        PhotonNetwork.JoinLobby();
    }

    public override void OnJoinedLobby()
    {
        Debug.Log("[PhotonConnectionManager] 로비 입장 완료 - 매칭 가능 상태");
        reconnectCount = 0;
        OnConnectedReady?.Invoke();
    }

    public override void OnLeftRoom()
    {
        Debug.Log("[PhotonConnectionManager] 방에서 나감 - 마스터 서버 재연결 대기 중");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning($"[PhotonConnectionManager] 연결 끊김: {cause}");
        OnConnectionLost?.Invoke(cause.ToString());

        bool shouldAutoReconnect = cause != DisconnectCause.DisconnectByClientLogic
            && cause != DisconnectCause.InvalidAuthentication
            && cause != DisconnectCause.CustomAuthenticationFailed
            && cause != DisconnectCause.AuthenticationTicketExpired
            && cause != DisconnectCause.MaxCcuReached
            && cause != DisconnectCause.InvalidRegion;

        if (shouldAutoReconnect)
        {
            StartCoroutine(SetDelayConnection());
        }
    }

    private IEnumerator SetDelayConnection()
    {
        reconnectCount++;
        if (reconnectCount > 12)
        {
            reconnectCount = 0;
            Debug.Log("[PhotonConnectionManager] 연결 실패");
            yield break;
        }
        Debug.Log("[PhotonConnectionManager] 자동 재연결 시도");
        yield return new WaitForSeconds(5.0f);
        ConnectFunc();
    }

}
