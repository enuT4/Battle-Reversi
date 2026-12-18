using System.Text;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class RoomCodeManager : MonoBehaviourPunCallbacks
{
    public const string AllowedChars = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    public const int codeLength = 6;
    private const int maxCreateRetry = 5;

    private const int emptyRoomTtlMs = 0;
    private const int playerTtlMs = 0;

    private const int joinCooldownFailCount = 5;
    private const float joinCooldownSeconds = 3f;
    private int _joinFailStreak = 0;
    private float _joinCooldownUntil = 0f;

    private int _createRetryCount = 0;
    private string _pendingCode;

    private bool _isInCodeRoom = false;
    private bool _isCreatingRoom = false;
    public string CurrentRoomCode { get; private set; }

    public bool IsHost { get; private set; }

    public System.Action<string> OnRoomCreated;
    public System.Action<string> OnRoomCreateFailedFinal;
    public System.Action<string> OnRoomJoinFailedEvent;
    public System.Action OnOpponentJoined;
    public System.Action OnOpponentLeft;
    public System.Action OnRoomCancelled;

    private void Start()
    {
        if (IsCodeRoom())
            _isInCodeRoom = true;
    }

    public void CreateRoomWithCodeFunc()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("[RoomCodeManager] Photon Master 서버에 연결되어 있지 않습니다.");
            OnRoomCreateFailedFinal?.Invoke("서버에 연결되어 있지 않습니다.");
            return;
        }

        _createRetryCount = 0;
        TryCreateRoomFunc();
    }

    private void TryCreateRoomFunc()
    {
        _pendingCode = GenerateRoomCodeFunc(codeLength);
        RoomOptions options = new RoomOptions
        {
            MaxPlayers = 2,
            IsVisible = false,
            IsOpen = true,
            EmptyRoomTtl = emptyRoomTtlMs,
            PlayerTtl = playerTtlMs,
            CustomRoomProperties = new Hashtable
            {
                {RoomMatchType.PropertyKey, RoomMatchType.Code }
            },
            CustomRoomPropertiesForLobby = new string[] {RoomMatchType.PropertyKey}
        };

        Debug.Log($"[RoomCodeManager] 방 생성 시도: {_pendingCode} ({_createRetryCount + 1}/{maxCreateRetry})");
        _isCreatingRoom = true;
        TilePreference.SyncLocaltoRoom();
        PhotonNetwork.CreateRoom(_pendingCode, options);
    }

    public override void OnCreatedRoom()
    {
        if (!IsCodeRoom()) return;
        CurrentRoomCode = _pendingCode;
        IsHost = true;
        _isInCodeRoom = true;
        Debug.Log($"[RoomCodeManager] 방 생성 성공. 코드:{CurrentRoomCode}");
        _isCreatingRoom = false;
        OnRoomCreated?.Invoke(CurrentRoomCode);
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        if (!_isCreatingRoom) return;
        Debug.LogWarning($"[RoomCodeManager] 방 생성 실패 ({returnCode}): {message}");

        if (returnCode == ErrorCode.GameIdAlreadyExists && _createRetryCount < maxCreateRetry - 1)
        {
            _createRetryCount++;
            TryCreateRoomFunc();
        }
        else
        {
            string errMsg = "방 생성에 반복 실패했습니다. 잠시 후 다시 시도해주세요.";
            Debug.LogError($"[RoomCodeManager] {errMsg}");
            _isCreatingRoom = false;
            OnRoomCreateFailedFinal?.Invoke(errMsg);
        }
    }

    public static string GenerateRoomCodeFunc(int length)
    {
        var sb = new StringBuilder(length);
        for (int ii = 0; ii < length; ii++)
        {
            int idx = Random.Range(0, AllowedChars.Length);
            sb.Append(AllowedChars[idx]);
        }
        return sb.ToString();
    }


    public void LeaveRoom()
    {
        if (PhotonNetwork.InRoom)
            PhotonNetwork.LeaveRoom();
    }

    public void JoinRoomWithCode(string code)
    {
        if (Time.unscaledTime < _joinCooldownUntil)
        {
            float remain = _joinCooldownUntil - Time.unscaledTime;
            Debug.LogWarning($"[RoomCodeManager] 연속 실패로 인해 {remain:F1}초 후 다시 시도할 수 있습니다.");
            OnRoomJoinFailedEvent?.Invoke($"잠시 후 다시 시도해주세요. ({remain:F0}초)");
            return;
        }

        if (string.IsNullOrEmpty(code))
        {
            Debug.LogWarning("[RoomCodeManager] 코드가 비어 있습니다.");
            return;
        }

        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("[RoomCodeManager] Photon Master 서버에 연결되어 있지 않습니다.");
            OnRoomJoinFailedEvent?.Invoke("서버에 연결되어 있지 않습니다.");
            return;
        }

        string normalized = code.Trim().ToUpperInvariant();
        Debug.Log($"[RoomCodeManager] 방 입장 시도: {normalized}");
        TilePreference.SyncLocaltoRoom();
        PhotonNetwork.JoinRoom(normalized);
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        string errMsg;
        if (returnCode == ErrorCode.GameDoesNotExist)
            errMsg = "존재하지 않는 코드입니다.";
        else if (returnCode == ErrorCode.GameFull)
            errMsg = "이미 대전 상대가 입장한 방입니다.";
        else
            errMsg = $"방 입장에 실패했습니다. ({message})";

        Debug.LogWarning($"[RoomCodeManager] {errMsg}");
        OnRoomJoinFailedEvent?.Invoke(errMsg);

        _joinFailStreak++;
        if (_joinFailStreak >= joinCooldownFailCount)
        {
            _joinCooldownUntil = Time.unscaledTime + joinCooldownSeconds;
            _joinFailStreak = 0;
            Debug.LogWarning("[RoomCodeManager] 연속 입장 실패 감지 - 쿨다운 적용.");
        }
    }

    public override void OnJoinedRoom()
    {
        if (!IsCodeRoom()) return;
        _joinFailStreak = 0;
        CurrentRoomCode = PhotonNetwork.CurrentRoom.Name;
        IsHost = PhotonNetwork.CurrentRoom.PlayerCount == 1;
        _isInCodeRoom = true;

        Debug.Log($"[RoomCodeManager] 방 입장 완료. 코드: {CurrentRoomCode}, 인원: {PhotonNetwork.CurrentRoom.PlayerCount}/{PhotonNetwork.CurrentRoom.MaxPlayers}");

        if (!IsHost && PhotonNetwork.CurrentRoom.PlayerCount == PhotonNetwork.CurrentRoom.MaxPlayers)
            OnOpponentJoined?.Invoke();
    }


    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (!IsCodeRoom()) return;
        Debug.Log($"[RoomCodeManager] 플레이어 입장:  {newPlayer.NickName} ({PhotonNetwork.CurrentRoom.PlayerCount}/{PhotonNetwork.CurrentRoom.MaxPlayers}");

        if (PhotonNetwork.CurrentRoom.PlayerCount == PhotonNetwork.CurrentRoom.MaxPlayers)
            OnOpponentJoined?.Invoke();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (!IsCodeRoom()) return;
        Debug.Log($"[RoomCodeManager] 플레이어 퇴장: {otherPlayer.NickName}");
        OnOpponentLeft?.Invoke();
    }

    public override void OnLeftRoom()
    {
        if (!_isInCodeRoom) return;
        Debug.Log("[RoomCodeManager] 방에서 나왔습니다.");
        CurrentRoomCode = null;
        _isInCodeRoom = false;
        IsHost = false;
        OnRoomCancelled?.Invoke();
    }

    public bool IsCodeRoom()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
        {
            return false;
        }
        return PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(RoomMatchType.PropertyKey, out object value)
            && RoomMatchType.Code.Equals(value as string);
    }
}
