using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DialogueAnimationPresenter : MonoBehaviour
{
    private static readonly int ChromaticStrength = Shader.PropertyToID("_Strength");

    [SerializeField] private CanvasGroup dialogueCanvasGroup;
    [SerializeField] private Image backgroundDarkerer;
    [SerializeField] private Image backgroundGradient;
    [SerializeField] private Image topChromaticDarkerer;
    [SerializeField] private CanvasGroup topCanvasGroup;

    private Material chromaticMaterial;
    private Coroutine backgroundDarkererAnimation;
    private Coroutine backgroundGradientAnimation;
    private Coroutine topChromaticDarkererAnimation;
    private Coroutine topCanvasGroupAnimation;
    private Coroutine dialogueCanvasGroupAnimation;

    private void Awake()
    {
        SetDialogueInteraction(dialogueCanvasGroup.alpha);
        chromaticMaterial = Instantiate(topChromaticDarkerer.material);
        topChromaticDarkerer.material = chromaticMaterial;
    }

    private void OnDestroy()
    {
        if (chromaticMaterial != null)
        {
            Destroy(chromaticMaterial);
        }
    }

    public void Play(DialogueAnimationData data)
    {
        if (data == null)
        {
            Debug.LogError("Cannot play a null dialogue animation.", this);
            return;
        }

        if (data.AffectBackgroundDarkerer)
        {
            StopAnimation(ref backgroundDarkererAnimation);
            backgroundDarkererAnimation = StartCoroutine(AnimateImageColor(
                backgroundDarkerer,
                data.TargetColorBGD,
                data.AnimationTimeBGD,
                () => backgroundDarkererAnimation = null));
        }

        if (data.AffectBackgroundGradient)
        {
            StopAnimation(ref backgroundGradientAnimation);
            backgroundGradientAnimation = StartCoroutine(AnimateGradient(
                data.ColorProgressionBGG,
                data.AnimationTimeBGG,
                data.LoopBGG));
        }

        if (data.AffectTopChromaticDarkerer)
        {
            StopAnimation(ref topChromaticDarkererAnimation);
            topChromaticDarkererAnimation = StartCoroutine(AnimateChromaticDarkerer(
                data.TargetColorTCD,
                data.TargetChromaticStrengthTCD,
                data.AnimationTimeTCD));
        }

        if (data.AffectTopCanvasGroup)
        {
            StopAnimation(ref topCanvasGroupAnimation);
            topCanvasGroupAnimation = StartCoroutine(AnimateCanvasGroup(
                topCanvasGroup,
                data.TargetAlphaTCG,
                data.AnimationTimeTCG,
                () => topCanvasGroupAnimation = null));
        }

        if (data.AffectDialogueCanvasGroup)
        {
            StopAnimation(ref dialogueCanvasGroupAnimation);
            dialogueCanvasGroupAnimation = StartCoroutine(AnimateCanvasGroup(
                dialogueCanvasGroup,
                data.TargetAlphaDCG,
                data.AnimationTimeDCG,
                () => dialogueCanvasGroupAnimation = null));
        }
    }

    public void Clear()
    {
        StopAnimation(ref backgroundDarkererAnimation);
        StopAnimation(ref backgroundGradientAnimation);
        StopAnimation(ref topChromaticDarkererAnimation);
        StopAnimation(ref topCanvasGroupAnimation);
        StopAnimation(ref dialogueCanvasGroupAnimation);

        backgroundDarkerer.color = Color.clear;
        backgroundGradient.color = Color.clear;
        chromaticMaterial.color = Color.white;
        chromaticMaterial.SetFloat(ChromaticStrength, 0f);
        topCanvasGroup.alpha = 0f;
        dialogueCanvasGroup.alpha = 0f;
        SetDialogueInteraction(0f);
    }

    private void SetDialogueInteraction(float alpha)
    {
        var isVisible = alpha > 0f;
        dialogueCanvasGroup.blocksRaycasts = isVisible;
        dialogueCanvasGroup.interactable = isVisible;
    }

    private IEnumerator AnimateImageColor(Image image, Color targetColor, float duration, System.Action onComplete)
    {
        var startColor = image.color;

        if (duration > 0f)
        {
            var elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += ESTime.unscaledDeltaTime;
                image.color = Color.Lerp(startColor, targetColor, Mathf.Clamp01(elapsedTime / duration));
                yield return null;
            }
        }

        image.color = targetColor;
        onComplete?.Invoke();
    }

    private IEnumerator AnimateGradient(Gradient gradient, float duration, bool loop)
    {
        if (gradient == null)
        {
            backgroundGradient.color = Color.clear;
            backgroundGradientAnimation = null;
            yield break;
        }

        backgroundGradient.color = gradient.Evaluate(0f);

        if (duration <= 0f)
        {
            backgroundGradient.color = gradient.Evaluate(loop ? 0f : 1f);
            backgroundGradientAnimation = null;
            yield break;
        }

        do
        {
            var elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += ESTime.unscaledDeltaTime;
                backgroundGradient.color = gradient.Evaluate(Mathf.Clamp01(elapsedTime / duration));
                yield return null;
            }

            if (loop)
            {
                backgroundGradient.color = gradient.Evaluate(0f);
            }
        }
        while (loop);

        backgroundGradient.color = gradient.Evaluate(1f);
        backgroundGradientAnimation = null;
    }

    private IEnumerator AnimateChromaticDarkerer(Color targetColor, float targetStrength, float duration)
    {
        var startColor = chromaticMaterial.color;
        var startStrength = chromaticMaterial.GetFloat(ChromaticStrength);

        if (duration > 0f)
        {
            var elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += ESTime.unscaledDeltaTime;
                var progress = Mathf.Clamp01(elapsedTime / duration);
                chromaticMaterial.color = Color.Lerp(startColor, targetColor, progress);
                chromaticMaterial.SetFloat(ChromaticStrength, Mathf.Lerp(startStrength, targetStrength, progress));
                yield return null;
            }
        }

        chromaticMaterial.color = targetColor;
        chromaticMaterial.SetFloat(ChromaticStrength, targetStrength);
        topChromaticDarkererAnimation = null;
    }

    private IEnumerator AnimateCanvasGroup(
        CanvasGroup canvasGroup,
        float targetAlpha,
        float duration,
        System.Action onComplete)
    {
        var startAlpha = canvasGroup.alpha;

        if (canvasGroup == dialogueCanvasGroup)
        {
            SetDialogueInteraction(targetAlpha);
        }

        if (duration > 0f)
        {
            var elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += ESTime.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsedTime / duration));
                yield return null;
            }
        }

        canvasGroup.alpha = targetAlpha;
        onComplete?.Invoke();
    }

    private void StopAnimation(ref Coroutine animation)
    {
        if (animation == null)
        {
            return;
        }

        StopCoroutine(animation);
        animation = null;
    }
}
