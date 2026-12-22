using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueMessageEntry : MonoBehaviour
{
    [SerializeField] private TMP_Text speakerNameLabel;
    [SerializeField] private TypingAnimatedText messageAnimatedLabel;
    [SerializeField] private Image borderImage;
    [SerializeField] private CanvasGroup contentGroup;
    [Space()]
    [SerializeField] private float fadeDuration = 0.5f;

    private Coroutine archiveAnimation;

    public bool IsPrinting => !messageAnimatedLabel.IsComplete;

    public void SetupMessage(string speakerName, string message, Color styleColor, float printSpeed)
    {
        StopArchiveAnimation();
        messageAnimatedLabel.ClearImmediately();
        speakerNameLabel.text = speakerName;
        speakerNameLabel.color = styleColor;
        borderImage.color = styleColor;
        contentGroup.alpha = 1f;

        gameObject.SetActive(true);
        messageAnimatedLabel.ShowText(message, printSpeed);
    }

    public void CompletePrinting()
    {
        messageAnimatedLabel.Complete();
    }

    public void Archivize()
    {
        CompletePrinting();
        StopArchiveAnimation();
        archiveAnimation = StartCoroutine(ArchivizeRoutine());
    }

    private IEnumerator ArchivizeRoutine()
    {
        var startBorderColor = borderImage.color;
        var startAlpha = contentGroup.alpha;

        if (fadeDuration > 0f)
        {
            var elapsedTime = 0f;
            while (elapsedTime < fadeDuration)
            {
                elapsedTime += ESTime.unscaledDeltaTime;
                var progress = Mathf.Clamp01(elapsedTime / fadeDuration);
                borderImage.color = Color.Lerp(startBorderColor, Color.clear, progress);
                contentGroup.alpha = Mathf.Lerp(startAlpha, 0.33f, progress);
                yield return null;
            }
        }

        borderImage.color = Color.clear;
        contentGroup.alpha = 0.33f;
        archiveAnimation = null;
    }

    private void StopArchiveAnimation()
    {
        if (archiveAnimation == null)
        {
            return;
        }

        StopCoroutine(archiveAnimation);
        archiveAnimation = null;
    }
}
