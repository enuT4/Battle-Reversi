using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using Photon.Pun;

public class SettingPanel : MonoBehaviour
{
    public static event Action OnTileKindChanged;
    private const string IsReadyKey = "isReady";
    [SerializeField] Button applyBtn;
    [SerializeField] Button CloseBtn;
    private float originalMusicVolume;
    private float originalSoundVolume;
    private bool originalMusicMute;
    private bool originalSoundMute;
    [SerializeField] private TileKind[] originalTiles = new TileKind[2];    

    SoundManager SoundMgr => SoundManager.Instance;
    TileSpriteManager tileMgr => TileSpriteManager.Instance;

    [Header("-------- Music Setting --------")]
    [SerializeField] Slider musicSlider;
    [SerializeField] Image musicMuteImg;
    [SerializeField] Button musicMuteBtn;
    [SerializeField] Image musicSwitchImg;
    Vector2 musicSwitchPos1;
    Vector2 musicSwitchPos2;
    bool isMusicMute = false;

    [Header("-------- Sound Setting --------")]
    [SerializeField] Slider soundSlider;
    [SerializeField] Image soundMuteImg;
    [SerializeField] Button soundMuteBtn;
    [SerializeField] Image soundSwitchImg;
    Vector2 soundSwitchPos1;
    Vector2 soundSwitchPos2;
    bool isSoundMute = false;

    [Header("-------- Custom Setting --------")]
    //[SerializeField] Button custom1Btn;
    //[SerializeField] Button custom2Btn;
    //Image custom1Img;
    //Image custom2Img;
    [SerializeField] Button[] customBtns = new Button[2];
    Image[] customImgs = new Image[2];
    static readonly Color selectedColor = new Color(0.5f, 0.5f, 0.5f);
    static readonly Color normalColor = Color.white;
    private int selectedSlotIndex;
    private bool[] isBothSelected = new bool[2];
    [SerializeField] GameObject colorList;
    [SerializeField] Button[] colorButtons = new Button[8];
    [SerializeField] GameObject[] colorCheckImgs = new GameObject[8];
    [SerializeField] GameObject shapeList;
    [SerializeField] Button[] shapeButtons = new Button[8];
    [SerializeField] GameObject[] shapeCheckImgs = new GameObject[8];
    TileKind[] preferredTiles = new TileKind[2];
    TileKind selectedTile = TileKind.noneKind;
    [SerializeField] Image[] preferredTileImages;
    [SerializeField] Text customBtnNoticeTxt;



    private void Awake()
    {
        applyBtn.onClick.AddListener(OnApplyBtnClicked);
        CloseBtn.onClick.AddListener(OnCloseBtnClicked);

        musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
        musicMuteBtn.onClick.AddListener(OnMusicMuteBtnClicked);

        soundSlider.onValueChanged.AddListener(OnSoundSliderChanged);
        soundMuteBtn.onClick.AddListener(OnSoundMuteBtnClicked);

        for (int ii = 0; ii < customBtns.Length; ii++)
        {
            int slotIdx = ii;
            if (!customImgs[slotIdx]) customImgs[slotIdx] = customBtns[slotIdx].GetComponent<Image>();
            customBtns[slotIdx].onClick.AddListener(()=> OnCustomBtnClicked(slotIdx));
        }

        for (int ii = 0; ii < colorButtons.Length; ii++)
        {
            int index = ii;

            colorButtons[index].onClick.AddListener(() =>
            {
                SoundMgr.PlayButtonClickFunc();
                CheckImgOnOffFunc(true, index);
                SelectColorFunc((TileColor)index);
                TurnOffPopupFunc();
            });
        }

        for (int ii = 0; ii < shapeButtons.Length; ii++)
        {
            int index = ii;

            shapeButtons[index].onClick.AddListener(() =>
            {
                SoundMgr.PlayButtonClickFunc();
                CheckImgOnOffFunc(false, index);
                SelectShapeFunc((TileShape)index);
                TurnOffPopupFunc();
            });
        }

        SetMusicSwitchPosFunc();
        SetSoundSwitchPosFunc();
    }

    private void OnEnable()
    {
        originalMusicVolume = SoundMgr.MusicVolume;
        originalSoundVolume = SoundMgr.SoundVolume;
        originalMusicMute = SoundMgr.MusicMuted;
        originalSoundMute = SoundMgr.SoundMuted;
        
        musicSlider.value = originalMusicVolume;
        isMusicMute = originalMusicMute;
        soundSlider.value = originalSoundVolume;
        isSoundMute = originalSoundMute;
                
        musicSwitchImg.rectTransform.anchoredPosition = isMusicMute ? musicSwitchPos1 : musicSwitchPos2;
        musicMuteImg.gameObject.SetActive(isMusicMute);
        soundSwitchImg.rectTransform.anchoredPosition = isSoundMute ? soundSwitchPos1 : soundSwitchPos2;
        soundMuteImg.gameObject.SetActive(isSoundMute);

        for (int ii = 0; ii < originalTiles.Length; ii++)
        {
            originalTiles[ii] = tileMgr.GetTileFunc(ii);
            selectedTile = originalTiles[ii];
            UpdateSelectedTileFunc(ii);
        }

        InitPreferredFunc();
        CheckCustomBtnFunc();
        UpdateApplyBtnState();
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    //void Update() => UpdateFunc();
    // Update is called once per frame
    void UpdateFunc()
    {
        
    }


    private void OnDestroy()
    {
        applyBtn.onClick.RemoveListener(OnApplyBtnClicked);
        CloseBtn.onClick.RemoveListener(OnCloseBtnClicked);

        musicSlider.onValueChanged.RemoveListener(OnMusicSliderChanged);
        musicMuteBtn.onClick.RemoveListener(OnMusicMuteBtnClicked);

        soundSlider.onValueChanged.RemoveListener(OnSoundSliderChanged);
        soundMuteBtn.onClick.RemoveListener(OnSoundMuteBtnClicked);

        foreach (var btn in customBtns) btn.onClick.RemoveAllListeners();
    }

    void CheckCustomBtnFunc()
    {
        string keyword = "";
        if (IsGamePlaying())
            keyword = "게임 중에는 ";
        else if (IsRoomReady())
            keyword = "레디 상태에서는 ";
        else if (IsMatchMaking())
            keyword = "매칭 중에는 ";
        bool isinteractable = string.IsNullOrEmpty(keyword);
        customBtns[0].interactable = isinteractable;
        customBtns[1].interactable = isinteractable;
        customBtnNoticeTxt.text = isinteractable ?
            "모양과 색상을 중복되게 선택할 수 없습니다." : keyword + "모양/색상을 변경할 수 없습니다.";
    }

    private bool IsRoomReady()
    {
        if (!PhotonNetwork.InRoom) return false;
        return PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(IsReadyKey, out object readyObj) && readyObj is bool b && b;       
    }

    private bool IsMatchMaking()
    {
        if (!PhotonNetwork.InRoom) return false;
        return PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(RoomMatchType.PropertyKey, out object value)
            && RoomMatchType.Queue.Equals(value as string);
    }
    private bool IsGamePlaying()
    {
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "BattleReversi";
    }

    void OnApplyBtnClicked()
    {
        SoundMgr.PlayButtonClickFunc();
        SoundMgr.SaveSettingFunc();

        originalMusicVolume = SoundMgr.MusicVolume;
        originalSoundVolume = SoundMgr.SoundVolume;
        originalMusicMute = SoundMgr.MusicMuted;
        originalSoundMute = SoundMgr.SoundMuted;

        if (IsTileChanged())
        {
            //로컬 저장
            tileMgr.SaveTileSettingFunc();
            originalTiles[0] = tileMgr.GetTileFunc(0);
            originalTiles[1] = tileMgr.GetTileFunc(1);
            if (!PhotonNetwork.OfflineMode)
                TilePreference.SyncLocaltoRoom();
            OnTileKindChanged?.Invoke();
        }

        UpdateApplyBtnState();
    }

    void OnCloseBtnClicked()
    {
        //적용 안한건 원래대로
        SoundMgr.SetMusicVolumeFunc(originalMusicVolume);
        SoundMgr.SetSoundVolumeFunc(originalSoundVolume);
        SoundMgr.SetMusicMuteFunc(originalMusicMute);
        SoundMgr.SetSoundMuteFunc(originalSoundMute);

        for (int ii = 0; ii < originalTiles.Length; ii++)
        {
            tileMgr.SetTileFunc(ii, originalTiles[ii]);
            selectedTile = originalTiles[ii];
            UpdateSelectedTileFunc(ii);
        }
        UpdateApplyBtnState();

        SoundMgr.PlayButtonClickFunc();
        gameObject.SetActive(false);
    }

    void UpdateApplyBtnState()
    {
        applyBtn.interactable = IsSettingsChanged();
    }

    bool IsSettingsChanged()
    {
        return !Mathf.Approximately(SoundMgr.MusicVolume, originalMusicVolume)
            || !Mathf.Approximately(SoundMgr.SoundVolume, originalSoundVolume)
            || SoundMgr.MusicMuted != originalMusicMute
            || SoundMgr.SoundMuted != originalSoundMute
            || IsTileChanged();
    }

    bool IsTileChanged()
    {
        return tileMgr.GetTileFunc(0) != originalTiles[0] ||
            tileMgr.GetTileFunc(1) != originalTiles[1];
    }

    void OnMusicSliderChanged(float value)
    {
        SoundMgr.SetMusicVolumeFunc(value);
        UpdateApplyBtnState();
    }

    void OnMusicMuteBtnClicked()
    {
        isMusicMute = !isMusicMute;
        SoundMgr.SetMusicMuteFunc(isMusicMute);
        UpdateApplyBtnState();
        musicSwitchImg.rectTransform.anchoredPosition = isMusicMute ? musicSwitchPos1 : musicSwitchPos2;
        musicMuteImg.gameObject.SetActive(isMusicMute);
    }

    void SetMusicSwitchPosFunc()
    {
        Vector2 startPos = musicSwitchImg.rectTransform.anchoredPosition;
        musicSwitchPos1 = startPos;
        musicSwitchPos2 = startPos + Vector2.right * 30.0f;
    }

    void OnSoundSliderChanged(float value)
    {
        SoundMgr.SetSoundVolumeFunc(value);
        UpdateApplyBtnState();
    }

    void OnSoundMuteBtnClicked()
    {
        isSoundMute = !isSoundMute;
        SoundMgr.SetSoundMuteFunc(isSoundMute);
        UpdateApplyBtnState();
        soundSwitchImg.rectTransform.anchoredPosition = isSoundMute ? soundSwitchPos1 : soundSwitchPos2;
        soundMuteImg.gameObject.SetActive(isSoundMute);
    }

    void SetSoundSwitchPosFunc()
    {
        Vector2 startPos = soundSwitchImg.rectTransform.anchoredPosition;
        soundSwitchPos1 = startPos;
        soundSwitchPos2 = startPos + Vector2.right * 30.0f;
    }

    void SetCustomBtnColorFunc(int slotIdx)
    {
        for (int ii = 0; ii < customImgs.Length; ii++)
            customImgs[ii].color = (ii == slotIdx) ? selectedColor : normalColor;
    }

    void OnCustomBtnClicked(int slotIdx)
    {
        selectedSlotIndex = slotIdx;
        selectedTile = preferredTiles[slotIdx];
        SetCustomBtnColorFunc(slotIdx);
        Array.Clear(isBothSelected, 0, isBothSelected.Length);
        if (!colorList.activeSelf) colorList.SetActive(true);
        if (!shapeList.activeSelf) shapeList.SetActive(true);
        int idx = 1 - slotIdx; 
        CheckDuplicateFunc(idx);

        for (int ii = 0; ii < colorCheckImgs.Length; ii++)
            if (colorCheckImgs[ii].activeSelf) colorCheckImgs[ii].SetActive(false);
        for (int ii = 0; ii < shapeCheckImgs.Length; ii++)
            if (shapeCheckImgs[ii].activeSelf) shapeCheckImgs[ii].SetActive(false);
    }


    void SelectColorFunc(TileColor color)
    {
        selectedTile.tileColor = color;
        isBothSelected[0] = true;
        UpdateSelectedTileFunc(selectedSlotIndex);
    }

    void SelectShapeFunc(TileShape shape)
    {
        selectedTile.tileShape = shape;
        isBothSelected[1] = true;
        UpdateSelectedTileFunc(selectedSlotIndex);
    }

    void TurnOffPopupFunc()
    {
        if (!isBothSelected[0] || !isBothSelected[1]) return;
        tileMgr.SetTileFunc(selectedSlotIndex, selectedTile);
        shapeList.SetActive(false);
        colorList.SetActive(false);
        SetCustomBtnColorFunc(-1);
        UpdateApplyBtnState();
    }

    void InitPreferredFunc()
    {
        if(shapeList.activeSelf)shapeList.SetActive(false);
        if(colorList.activeSelf)colorList.SetActive(false);

        //체크 이미지 초기화
        for (int ii = 0; ii < colorButtons.Length; ii++)
            colorButtons[ii].transform.GetChild(0).gameObject.SetActive(false);
        for (int ii = 0; ii < shapeButtons.Length; ii++)
            shapeButtons[ii].transform.GetChild(0).gameObject.SetActive(false);

    }

    void CheckDuplicateFunc(int idx)
    {
        for (int ii = 0; ii < colorButtons.Length; ii++)
            colorButtons[ii].interactable = !(ii == (int)preferredTiles[idx].tileColor);
        for (int ii = 0; ii < shapeButtons.Length; ii++)
            shapeButtons[ii].interactable = !(ii == (int)preferredTiles[idx].tileShape);
    }

    void CheckImgOnOffFunc(bool isColor, int idx)
    {
        var checks = isColor ? colorCheckImgs : shapeCheckImgs;
        for (int ii = 0; ii < checks.Length; ii++)
        {
            if (checks[ii])
                checks[ii].SetActive(ii == idx);
        }
    }

    void UpdateSelectedTileFunc(int idx)
    {
        preferredTiles[idx] = selectedTile;
        preferredTileImages[idx].sprite = tileMgr.GetTilesSprite(selectedTile);
    }

    

}
