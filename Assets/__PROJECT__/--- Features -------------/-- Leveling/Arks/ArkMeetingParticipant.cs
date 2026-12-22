using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ArkMeetingParticipant : MonoBehaviour
{
    [SerializeField] private UIWaveCompositeImage compositeWavedAvatar;
    [SerializeField] private Image qrBorderImage;
    [SerializeField] private TypingAnimatedText speakerNameTypingText;
    [SerializeField] private TypingAnimatedText messageTypingText;

    private ArkCharacterData character;
    private Coroutine speakingAnimation;

    public bool IsTyping => messageTypingText != null && !messageTypingText.IsComplete;

    public void ValidateConfigurationOrThrow()
    {
        if (compositeWavedAvatar == null || compositeWavedAvatar.GetComponent<Image>() == null)
            throw new InvalidOperationException(name + ": assign the participant's UIWaveCompositeImage avatar.");
        if (qrBorderImage == null)
            throw new InvalidOperationException(name + ": assign the participant's QR border Image.");
        if (speakerNameTypingText == null || speakerNameTypingText.Label == null)
            throw new InvalidOperationException(name + ": assign the participant's name TypingAnimatedText and its TMP label.");
        if (messageTypingText == null || messageTypingText.Label == null)
            throw new InvalidOperationException(name + ": assign the participant's message TypingAnimatedText and its TMP label.");

        ValidateOwnedComponent(compositeWavedAvatar, "avatar");
        ValidateOwnedComponent(qrBorderImage, "QR border");
        ValidateOwnedComponent(speakerNameTypingText, "name typing component");
        ValidateOwnedComponent(messageTypingText, "message typing component");
        ValidateOwnedComponent(speakerNameTypingText.Label, "name label");
        ValidateOwnedComponent(messageTypingText.Label, "message label");
        if (speakerNameTypingText == messageTypingText || speakerNameTypingText.Label == messageTypingText.Label)
            throw new InvalidOperationException(name + ": participant name and message require distinct typing components and TMP labels.");
    }

    private void ValidateOwnedComponent(Component component, string field)
    {
        if (!component.transform.IsChildOf(transform))
            throw new InvalidOperationException(name + ": the " + field + " must belong to this participant's hierarchy.");
    }

    public void Initialize(ArkCharacterData characterData, float printSpeed, Color inactiveAvatarColor, Color inactiveMessageColor)
    {
        ValidateConfigurationOrThrow();
        if (characterData == null)
            throw new ArgumentNullException(nameof(characterData), name + ": a participant requires character data.");
        characterData.ValidateOrThrow(name);
        ValidateDuration(printSpeed, nameof(printSpeed));
        ValidateColor(inactiveAvatarColor, nameof(inactiveAvatarColor));
        ValidateColor(inactiveMessageColor, nameof(inactiveMessageColor));
        if (!speakerNameTypingText.isActiveAndEnabled || !messageTypingText.isActiveAndEnabled)
            throw new InvalidOperationException(name + ": participant typing components must be active during initialization.");

        StopSpeakingAnimation();
        compositeWavedAvatar.InitializeMaterial(characterData.AvatarWavedMaterial);
        character = characterData;
        speakerNameTypingText.Label.color = characterData.CharacterColor;
        messageTypingText.ClearImmediately();
        ApplySpeakingState(inactiveAvatarColor, 0f, inactiveMessageColor);
        speakerNameTypingText.ShowText(characterData.CharacterName, printSpeed);
    }

    public void SetSpeaking(bool speaking, Color inactiveAvatarColor, Color inactiveMessageColor, float animationTime)
    {
        RequireInitialized();
        ValidateDuration(animationTime, nameof(animationTime));
        ValidateColor(inactiveAvatarColor, nameof(inactiveAvatarColor));
        ValidateColor(inactiveMessageColor, nameof(inactiveMessageColor));
        if (animationTime > 0f && !isActiveAndEnabled)
            throw new InvalidOperationException(name + ": the participant must be active to animate a speaker change.");

        StopSpeakingAnimation();
        Color avatarColor = speaking ? character.CharacterColor : inactiveAvatarColor;
        Color messageColor = speaking ? Color.white : inactiveMessageColor;
        float timeScale = speaking ? 1f : 0f;
        if (animationTime == 0f)
        {
            ApplySpeakingState(avatarColor, timeScale, messageColor);
            return;
        }

        speakingAnimation = StartCoroutine(AnimateSpeakingState(avatarColor, timeScale, messageColor, animationTime));
    }

    public void ShowMessage(string message, float printSpeed)
    {
        RequireInitialized();
        ValidateDuration(printSpeed, nameof(printSpeed));
        if (!messageTypingText.isActiveAndEnabled)
            throw new InvalidOperationException(name + ": the message typing component must be active to print a message.");
        messageTypingText.ShowText(message, printSpeed);
    }

    public void CompleteMessage()
    {
        RequireInitialized();
        messageTypingText.Complete();
    }

    private IEnumerator AnimateSpeakingState(Color targetAvatarColor, float targetTimeScale, Color targetMessageColor, float duration)
    {
        // Read the displayed state, including a partially completed previous
        // animation, so changing speaker again never resets the transition.
        Color initialAvatarColor = compositeWavedAvatar.WaveColor;
        float initialTimeScale = compositeWavedAvatar.TimeScale;
        Color initialMessageColor = messageTypingText.Label.color;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Min(1f, elapsed / duration);
            ApplySpeakingState(Color.LerpUnclamped(initialAvatarColor, targetAvatarColor, progress),
                Mathf.LerpUnclamped(initialTimeScale, targetTimeScale, progress),
                Color.LerpUnclamped(initialMessageColor, targetMessageColor, progress));
            yield return null;
        }

        ApplySpeakingState(targetAvatarColor, targetTimeScale, targetMessageColor);
        speakingAnimation = null;
    }

    private void ApplySpeakingState(Color avatarColor, float timeScale, Color messageColor)
    {
        compositeWavedAvatar.SetWaveState(avatarColor, timeScale);
        qrBorderImage.color = avatarColor;
        // TypingAnimatedText reapplies its hidden vertices when TMP regenerates
        // colors, so a tint change cannot reveal future message characters.
        messageTypingText.Label.color = messageColor;
    }

    private void RequireInitialized()
    {
        if (character == null)
            throw new InvalidOperationException(name + ": initialize the participant before presenting dialogue.");
    }

    private void StopSpeakingAnimation()
    {
        if (speakingAnimation == null)
            return;
        StopCoroutine(speakingAnimation);
        speakingAnimation = null;
    }

    private void OnDisable()
    {
        StopSpeakingAnimation();
    }

    private void OnDestroy()
    {
        StopSpeakingAnimation();
        if (compositeWavedAvatar != null)
            compositeWavedAvatar.ReleaseOwnedMaterial();
    }

    private static void ValidateDuration(float value, string parameter)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            throw new ArgumentOutOfRangeException(parameter, "The value must be finite and nonnegative.");
    }

    private static void ValidateColor(Color color, string parameter)
    {
        if (float.IsNaN(color.r) || float.IsInfinity(color.r)
            || float.IsNaN(color.g) || float.IsInfinity(color.g)
            || float.IsNaN(color.b) || float.IsInfinity(color.b)
            || float.IsNaN(color.a) || float.IsInfinity(color.a))
            throw new ArgumentOutOfRangeException(parameter, "Color components must be finite.");
    }
}
