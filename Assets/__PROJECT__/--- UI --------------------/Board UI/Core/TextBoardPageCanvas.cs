using System.Collections;
using BoardUI;
using UnityEngine;

public class TextBoardPageCanvas : BoardPageCanvas
{
    [SerializeField] private TypingAnimatedText titleTypingText;
    [SerializeField] private float titleTypingCharactersPerSecond = 26f;
    [SerializeField] private TypingAnimatedText leftMessageTypingText;
    [SerializeField] private TypingAnimatedText centerMessageTypingText;
    [SerializeField] private TypingAnimatedText rightMessageTypingText;
    [SerializeField] private float messagesTypingCharactersPerSecond = 26f;
    [SerializeField] private float descriptionSpeedBoosterDivider = 100f;
    [Space()]
    [SerializeField] private float clearingCharactersPerSecond = 40f;
    [SerializeField] private float timeJitterForShow = 0.5f;
    [SerializeField] private float timeJitterForHide = 0.3f;
    // [Space()]
    // [SerializeField] private LineRenderer centerCircleLR;
    // [SerializeField] private float lrAnimationTime = 0.3f;

    private GradientAlphaKey[] _centerCircleVisibleAlphaKeys;

    public override IEnumerator ShowAnimation(KnoweledgeNode knoweledgeNode)
    {
        if (knoweledgeNode is not TextKnoweledgeNode)
        {
            Debug.LogError("Попытка отобразить KnoweledgeNode, не являющимся TextKnoweledgeNode.");
            yield break;
        }

        TextKnoweledgeNode tkn = (TextKnoweledgeNode)knoweledgeNode;

        titleTypingText.ShowText(tkn.localizedName, titleTypingCharactersPerSecond);

        float descriptionSpeed = Mathf.Max(1f, (float)tkn.localizedLeftText.Length / descriptionSpeedBoosterDivider);
        leftMessageTypingText.ShowText(tkn.localizedLeftText, messagesTypingCharactersPerSecond * descriptionSpeed);

        descriptionSpeed = Mathf.Max(1f, (float)tkn.localizedCenterText.Length / descriptionSpeedBoosterDivider);
        centerMessageTypingText.ShowText(tkn.localizedCenterText, messagesTypingCharactersPerSecond * descriptionSpeed);
        
        descriptionSpeed = Mathf.Max(1f, (float)tkn.localizedRightText.Length / descriptionSpeedBoosterDivider);
        rightMessageTypingText.ShowText(tkn.localizedRightText, messagesTypingCharactersPerSecond * descriptionSpeed);

        yield return new WaitForSeconds(timeJitterForShow);
        // yield return AnimateCenterCircleAlpha(false);
    }

    public override IEnumerator HideAnimation()
    {
        titleTypingText.Clear(clearingCharactersPerSecond);
        leftMessageTypingText.Clear(clearingCharactersPerSecond);
        centerMessageTypingText.Clear(clearingCharactersPerSecond);
        rightMessageTypingText.Clear(clearingCharactersPerSecond);

        yield return new WaitForSeconds(timeJitterForHide);
        // yield return AnimateCenterCircleAlpha(true);
    }

    // private IEnumerator AnimateCenterCircleAlpha(bool show)
    // {
    //     if (centerCircleLR == null)
    //         yield break;

    //     Gradient gradient = centerCircleLR.colorGradient;
    //     GradientAlphaKey[] currentAlphaKeys = gradient.alphaKeys;

    //     if (_centerCircleVisibleAlphaKeys == null)
    //         _centerCircleVisibleAlphaKeys = (GradientAlphaKey[])currentAlphaKeys.Clone();

    //     GradientAlphaKey[] startAlphaKeys = show
    //         ? CreateZeroAlphaKeys(_centerCircleVisibleAlphaKeys)
    //         : currentAlphaKeys;
    //     GradientAlphaKey[] targetAlphaKeys = show
    //         ? _centerCircleVisibleAlphaKeys
    //         : CreateZeroAlphaKeys(currentAlphaKeys);

    //     float elapsed = 0f;
    //     while (elapsed < lrAnimationTime)
    //     {
    //         float progress = lrAnimationTime <= 0f ? 1f : elapsed / lrAnimationTime;
    //         SetCenterCircleAlphaKeys(gradient, startAlphaKeys, targetAlphaKeys, progress);

    //         elapsed += Time.deltaTime;
    //         yield return null;
    //     }

    //     SetCenterCircleAlphaKeys(gradient, startAlphaKeys, targetAlphaKeys, 1f);
    // }

    // private void SetCenterCircleAlphaKeys(
    //     Gradient gradient,
    //     GradientAlphaKey[] startAlphaKeys,
    //     GradientAlphaKey[] targetAlphaKeys,
    //     float progress)
    // {
    //     GradientAlphaKey[] alphaKeys = new GradientAlphaKey[targetAlphaKeys.Length];
    //     for (int i = 0; i < alphaKeys.Length; i++)
    //     {
    //         alphaKeys[i] = targetAlphaKeys[i];
    //         alphaKeys[i].alpha = Mathf.Lerp(startAlphaKeys[i].alpha, targetAlphaKeys[i].alpha, progress);
    //     }

    //     gradient.SetKeys(gradient.colorKeys, alphaKeys);
    //     centerCircleLR.colorGradient = gradient;
    // }

    // private static GradientAlphaKey[] CreateZeroAlphaKeys(GradientAlphaKey[] source)
    // {
    //     GradientAlphaKey[] alphaKeys = (GradientAlphaKey[])source.Clone();
    //     for (int i = 0; i < alphaKeys.Length; i++)
    //         alphaKeys[i].alpha = 0f;

    //     return alphaKeys;
    // }
}
