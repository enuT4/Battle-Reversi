using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HowtoPlayPanel : MonoBehaviour
{
    [SerializeField] private Button prevBtn;
    [SerializeField] private Button nextBtn;
    [SerializeField] private Button closeBtn;
    [SerializeField] private Text explanationText;
    [SerializeField] private string[] explanationStrings;

    int currentPageIdx = 0;
    private const int videoCount = 6;
    SoundManager soundMgr => SoundManager.Instance;
    [SerializeField] private VideoManager videoMgr;

    private void Awake()
    {
        prevBtn.onClick.AddListener(OnPrevBtnClicked);
        nextBtn.onClick.AddListener(OnNextBtnClicked);
        closeBtn.onClick.AddListener(OnCloseBtnClicked);
    }

    private void OnDestroy()
    {
        prevBtn.onClick.RemoveListener(OnPrevBtnClicked);
        nextBtn.onClick.RemoveListener(OnNextBtnClicked);
        closeBtn.onClick.RemoveListener(OnCloseBtnClicked);
    }

    private void OnEnable()
    {
        currentPageIdx = 0;
        UpdateBtnInteractableFunc(currentPageIdx);
        videoMgr.PlayVideoFunc(currentPageIdx);
        explanationText.text = explanationStrings[currentPageIdx];
    }

    void UpdateBtnInteractableFunc(int idx)
    {
        prevBtn.interactable = idx == 0 ? false : true;
        nextBtn.interactable = idx == videoCount - 1 ? false : true;
    }

    private void OnPrevBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        currentPageIdx--;
        if (currentPageIdx >= 0)
            explanationText.text = explanationStrings[currentPageIdx];
        videoMgr.PreviousVideoFunc();
        UpdateBtnInteractableFunc(currentPageIdx);
    }

    private void OnNextBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        currentPageIdx++;
        if (currentPageIdx < videoCount)
            explanationText.text = explanationStrings[currentPageIdx];
        videoMgr.NextVideoFunc();
        UpdateBtnInteractableFunc(currentPageIdx);
    }

    private void OnCloseBtnClicked()
    {
        soundMgr.PlayButtonClickFunc();
        gameObject.SetActive(false);
    }
}
