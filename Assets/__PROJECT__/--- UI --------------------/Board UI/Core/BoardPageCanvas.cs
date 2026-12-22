using System.Collections;
using UnityEngine;
using BoardUI;
using TMPro;

public class BoardPageCanvas : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Transform targetBubblePivot;
    [SerializeField] private float targetBubbleIconSize = 1f;
    [SerializeField] private float enableAlphaTime = 0.2f;

    private float _enableTimer;

    public Transform TargetBubbleTransform => targetBubblePivot == null ? transform : targetBubblePivot;
    public float TargetBubbleIconSize => targetBubbleIconSize;

    public void Enable()
    {
        _enableTimer = enableAlphaTime;
        if (_enableTimer <= 0f)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
    }

    protected virtual void Update()
    {
        if (_enableTimer > 0f)
        {
            canvasGroup.alpha = Mathf.Lerp(0, 1f, 1f - (_enableTimer / enableAlphaTime));

            _enableTimer -= ESTime.uiDeltaTime;

            if (_enableTimer <= 0f)
            {
               canvasGroup.alpha = 1f;
               canvasGroup.interactable = true; 
               canvasGroup.blocksRaycasts = true;
            }
                
        }
    }

    public void Disable()
    {
        _enableTimer = 0f;
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false; 
        canvasGroup.blocksRaycasts = false;
    }

    public virtual IEnumerator ShowAnimation(KnoweledgeNode knoweledgeNode)
    {
        yield return null;
    }

    public virtual IEnumerator HideAnimation()
    {
        yield return null;
    }
}
