using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class SeeResultBtn : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private CanvasGroup canvasGroup;
    float canvasAlpha;
    private const float alphaMin = 0.05f;
    private const float alphaMax = 1f;
    float alphaSpeed = 6f;
    bool isHolding;

    // Start is called before the first frame update
    void Start()
    {
        canvasAlpha = alphaMax;
        canvasGroup.alpha = canvasAlpha;
    }

    // Update is called once per frame
    void Update()
    {
        CanvasAlphaFunc();
    }

    private void OnDisable()
    {
        isHolding = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isHolding = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isHolding = false;
    }

    private void CanvasAlphaFunc()
    {
        float targetAlpha = isHolding ? alphaMin : alphaMax;

        canvasAlpha = Mathf.MoveTowards(canvasAlpha, targetAlpha, Time.deltaTime * alphaSpeed);
        canvasGroup.alpha = canvasAlpha;
    }
}
