using UnityEngine;
using UnityEngine.UI;

public class SingleSettingPanelController : MonoBehaviour
{
    SoundManager soundMgr => SoundManager.Instance;
    TileSpriteManager tileMgr => TileSpriteManager.Instance;
    [SerializeField] private SinglePlayerManager singleMgr;
    [SerializeField] Button singleGameStartBtn;

    //[Header("플레이어 닉네임 라벨")]
    //[SerializeField] private Text playerNameTxt;
    //[SerializeField] private Text computerNameTxt;

    [Header("난이도 관련")]
    [SerializeField] Button[] singleDifficultyButtons;
    Image[] singleDiffBtnImages;
    [SerializeField] Sprite selectedSprite;
    [SerializeField] Sprite deselectedSprite;    
    [SerializeField] Text singleDiffLabelText;
    [SerializeField] string[] singleDiffLabelStrings;
    SingleDifficulty singleDiff = SingleDifficulty.SingleDiffCount;

    [Header("선공 / 후공 (본인 기준)")]
    [SerializeField] private ToggleGroup firstToggleGroup;
    [SerializeField] private Toggle playerFirstToggle;
    [SerializeField] private Toggle playerSecondToggle;
    [SerializeField] private Toggle randomFirstToggle;

    [Header("CPU 타일 결정")]
    [SerializeField] private Button setCPUTileBtn;
    [SerializeField] private GameObject setCPUTilePanelObj;
    [SerializeField] private Button[] cpuColorButtons = new Button[8];
    [SerializeField] private GameObject[] cpuColorCheckImgObjs = new GameObject[8];
    [SerializeField] private Button[] cpuShapeButtons = new Button[8];
    [SerializeField] private GameObject[] cpuShapeCheckImgObjs = new GameObject[8];
    TileColor originalCPUTileColor;
    TileShape originalCPUTileShape;
    TileKind[] selectedTileKinds = new TileKind[2];
    [SerializeField] Image[] selectedTileImgs = new Image[2];
    private bool[] isBothSelected = new bool[2];

    [Header("Message Panel")]
    [SerializeField] private GameObject messagePanelObj;
    [SerializeField] private Text messageLabel;
    [SerializeField] private Text messageText;
    [SerializeField] private Button messageConfirmBtn;


    private void Awake()
    {
        singleGameStartBtn.onClick.AddListener(OnSingleGameStartBtnClicked);

        //난이도
        singleDiffBtnImages = new Image[singleDifficultyButtons.Length];
        for (int ii = 0; ii < singleDiffBtnImages.Length; ii++)
            singleDiffBtnImages[ii] = singleDifficultyButtons[ii].GetComponent<Image>();
        singleDiffLabelText.text = singleDiffLabelStrings[3];
        for (int ii = 0; ii < singleDifficultyButtons.Length; ii++)
        {
            int index = ii;
            singleDifficultyButtons[ii].onClick.AddListener(() => OnSingleDifficultyButtonsClicked(index));
        }

        //선공, 후공
        playerFirstToggle.onValueChanged.AddListener(isOn => { if (isOn) OnFirstModeToggleChanged(SingleFirstPlayerMode.Player); });
        playerSecondToggle.onValueChanged.AddListener(isOn => { if (isOn) OnFirstModeToggleChanged(SingleFirstPlayerMode.CPU); });
        randomFirstToggle.onValueChanged.AddListener(isOn => { if (isOn) OnFirstModeToggleChanged(SingleFirstPlayerMode.Random); });

        //CPU 타일 결정
        setCPUTileBtn.onClick.AddListener(OnSetCPUTileBtnClicked);
        for (int ii = 0; ii < cpuColorButtons.Length; ii++)
        {
            int index = ii;

            cpuColorButtons[index].onClick.AddListener(() =>
            {
                soundMgr.PlayButtonClickFunc();
                CheckImgOnOffFunc(true, index);
                SelectColorFunc((TileColor)index);
                ApplyCPUTileSettingFunc();
            });
        }

        for (int ii = 0; ii < cpuShapeButtons.Length; ii++)
        {
            int index = ii;

            cpuShapeButtons[index].onClick.AddListener(() =>
            {
                soundMgr.PlayButtonClickFunc();
                CheckImgOnOffFunc(false, index);
                SelectShapeFunc((TileShape)index);
                ApplyCPUTileSettingFunc();
            });
        }
        InitSingleSettingFunc();

        messageConfirmBtn.onClick.AddListener(OnMessageConfirmBtnClicked);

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

    private void OnEnable()
    {
        randomFirstToggle.isOn = true;
        singleDiff = SingleDifficulty.SingleDiffCount;
        for (int ii = 0; ii < singleDifficultyButtons.Length; ii++)
            singleDiffBtnImages[ii].sprite = deselectedSprite;
        singleDiffLabelText.text = singleDiffLabelStrings[3];
        RefreshPlayerTileImage();
        isBothSelected[0] = false;
        isBothSelected[1] = false;
        CheckImgOnOffFunc(true, (int)selectedTileKinds[1].tileColor);
        CheckImgOnOffFunc(false, (int)selectedTileKinds[1].tileShape);
        setCPUTilePanelObj.SetActive(false);
        UpdateGameStartBtn();
        SettingPanel.OnTileKindChanged += RefreshPlayerTileImage;
    }

    private void OnDisable()
    {
        SettingPanel.OnTileKindChanged -= RefreshPlayerTileImage;
        RollBackCPUTileKindFunc();
    }

    private void OnDestroy()
    {
        singleGameStartBtn.onClick.RemoveListener(OnSingleGameStartBtnClicked);

        for (int ii = 0; ii < singleDifficultyButtons.Length; ii++)
            singleDifficultyButtons[ii].onClick.RemoveAllListeners();

        playerFirstToggle.onValueChanged.RemoveAllListeners();
        playerSecondToggle.onValueChanged.RemoveAllListeners();
        randomFirstToggle.onValueChanged.RemoveAllListeners();

        setCPUTileBtn.onClick.RemoveListener(OnSetCPUTileBtnClicked);
        foreach (var btn in cpuColorButtons) btn.onClick.RemoveAllListeners();
        foreach (var btn in cpuShapeButtons) btn.onClick.RemoveAllListeners();

        messageConfirmBtn.onClick.RemoveListener(OnMessageConfirmBtnClicked);
    }

    private void SetOriginalCPUTileKindFunc()
    {
        originalCPUTileColor = selectedTileKinds[1].tileColor;
        originalCPUTileShape = selectedTileKinds[1].tileShape;
    }

    private void RollBackCPUTileKindFunc()
    {
        selectedTileKinds[1].tileColor = originalCPUTileColor;
        selectedTileKinds[1].tileShape = originalCPUTileShape;
        selectedTileImgs[1].sprite = tileMgr.GetTilesSprite(selectedTileKinds[1]);
        CheckImgOnOffFunc(true, (int)selectedTileKinds[1].tileColor);
        CheckImgOnOffFunc(false, (int)selectedTileKinds[1].tileShape);
        isBothSelected[0] = false;
        isBothSelected[1] = false;
    }

    private void UpdateGameStartBtn()
    {
        singleGameStartBtn.interactable = IsSettingComplete();
    }

    private bool IsSettingComplete()
    {
        //난이도 설정이 되어있는지
        if (singleDiff == SingleDifficulty.SingleDiffCount)
            return false;
        if (setCPUTilePanelObj.activeSelf)
            return false;

        return true;
    }

    void OnSingleDifficultyButtonsClicked(int idx)
    {
        soundMgr.PlayButtonClickFunc();
        singleDiff = (SingleDifficulty)idx;

        for (int ii = 0; ii < singleDifficultyButtons.Length; ii++)
        {
            singleDiffBtnImages[ii].sprite = ii <= idx ? selectedSprite : deselectedSprite;
            singleDiffLabelText.text = singleDiffLabelStrings[idx];
        }

        UpdateGameStartBtn();
    }


    void InitSingleSettingFunc()
    {
        selectedTileKinds[0] = tileMgr.GetTileFunc(0);
        selectedTileImgs[0].sprite = tileMgr.GetTilesSprite(selectedTileKinds[0]);
        selectedTileKinds[1] = tileMgr.GetCPUTileFunc();
        selectedTileImgs[1].sprite = tileMgr.GetTilesSprite(selectedTileKinds[1]);
        SetOriginalCPUTileKindFunc();
        UpdateGameStartBtn();
    }

    void PreventSameCPUTileKindFunc()
    {
        for (int ii = 0; ii < cpuColorButtons.Length; ii++)
            cpuColorButtons[ii].interactable = !(ii == (int)selectedTileKinds[0].tileColor);
        for (int ii = 0; ii < cpuShapeButtons.Length; ii++)
            cpuShapeButtons[ii].interactable = !(ii == (int)selectedTileKinds[0].tileShape);
    }

    void OnSingleGameStartBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        if (selectedTileKinds[0].tileColor == selectedTileKinds[1].tileColor ||
            selectedTileKinds[0].tileShape == selectedTileKinds[1].tileShape)
        {
            messageLabel.text = "★ 오 류 ★";
            messageText.text = "플레이어의 타일 색상/모양이 컴퓨터의 타일 색상/모양과 겹칩니다.\n" +
                "확인을 누르시면 임의로 컴퓨터의 타일을 변경합니다.";
            messagePanelObj.SetActive(true);
            return;
        }

        SingleFirstPlayerMode singleFirstMode = playerFirstToggle.isOn ? SingleFirstPlayerMode.Player 
            : playerSecondToggle.isOn ? SingleFirstPlayerMode.CPU 
            : SingleFirstPlayerMode.Random;

        tileMgr.SaveCPUTileSettingFunc();

        SinglePlayerSettings.firstMode = singleFirstMode;
        SinglePlayerSettings.difficulty = singleDiff;
        SinglePlayerSettings.playerTileKind = selectedTileKinds[0];
        SinglePlayerSettings.cpuTileKind = selectedTileKinds[1];

        singleMgr.CheckOfflineBeforeStartFunc();
    }

    void OnFirstModeToggleChanged(SingleFirstPlayerMode firstPlayerMode)
    {
        
    }

    void OnSetCPUTileBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        bool isCPUPanelOn = setCPUTilePanelObj.activeSelf;
        setCPUTilePanelObj.SetActive(!isCPUPanelOn);
        singleGameStartBtn.interactable = isCPUPanelOn;
        if (isCPUPanelOn)
            RollBackCPUTileKindFunc();
        else
            LoadCPUTilePanelFunc();
    }

    void LoadCPUTilePanelFunc()
    {
        PreventSameCPUTileKindFunc();
    }

    void CheckImgOnOffFunc(bool isColor, int idx)
    {
        var checks = isColor ? cpuColorCheckImgObjs : cpuShapeCheckImgObjs;
        for (int ii = 0; ii < checks.Length; ii++)
        {
            if (checks[ii])
                checks[ii].SetActive(ii == idx);
        }
    }

    void SelectColorFunc(TileColor color)
    {
        selectedTileKinds[1].tileColor = color;
        isBothSelected[0] = true;
        selectedTileImgs[1].sprite = tileMgr.GetTilesSprite(selectedTileKinds[1]);
        ApplyCPUTileSettingFunc();
    }

    void SelectShapeFunc(TileShape shape)
    {
        selectedTileKinds[1].tileShape = shape;
        isBothSelected[1] = true;
        selectedTileImgs[1].sprite = tileMgr.GetTilesSprite(selectedTileKinds[1]);
        ApplyCPUTileSettingFunc();
    }


    void ApplyCPUTileSettingFunc()
    {
        if (!isBothSelected[0] || !isBothSelected[1]) return;
        tileMgr.SetCPUTileFunc(selectedTileKinds[1]);
        SetOriginalCPUTileKindFunc();
        setCPUTilePanelObj.SetActive(false);
        isBothSelected[0] = false;
        isBothSelected[1] = false;
        UpdateGameStartBtn();
    }

    private void RefreshPlayerTileImage()
    {
        selectedTileKinds[0] = tileMgr.GetTileFunc(0);
        selectedTileImgs[0].sprite = tileMgr.GetTilesSprite(selectedTileKinds[0]);
        while (selectedTileKinds[1].tileColor == selectedTileKinds[0].tileColor ||
            selectedTileKinds[1].tileShape == selectedTileKinds[0].tileShape)
        {
            int randomColor = Random.Range(0, 8);
            int randomShape = Random.Range(0, 8);
            selectedTileKinds[1].tileColor = (TileColor)randomColor;
            selectedTileKinds[1].tileShape = (TileShape)randomShape;
            SetOriginalCPUTileKindFunc();
        }
        selectedTileImgs[1].sprite = tileMgr.GetTilesSprite(selectedTileKinds[1]);
        CheckImgOnOffFunc(true, (int)selectedTileKinds[1].tileColor);
        CheckImgOnOffFunc(false, (int)selectedTileKinds[1].tileShape);
        PreventSameCPUTileKindFunc();
    }

    private void OnMessageConfirmBtnClicked()
    {
        messagePanelObj.SetActive(false);
        RefreshPlayerTileImage();
    }
}
