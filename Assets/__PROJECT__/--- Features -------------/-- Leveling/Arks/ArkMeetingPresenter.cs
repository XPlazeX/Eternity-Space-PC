using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
public class ArkMeetingPresenter : MonoBehaviour
{
    [SerializeField] private Transform meetingTransform;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private ArkMeetingParticipant participantPrefab;
    [Tooltip("Index 0 is the one-player layout; index 1 is the two-player layout.")]
    [SerializeField] private ArkMeetingParticipantPositionSlots[] playerPositionSlots;
    [Tooltip("Index 0 is the one-NPC layout, then two NPCs, up to six.")]
    [SerializeField] private ArkMeetingParticipantPositionSlots[] npcPositionSlots;
    [SerializeField] private Color avatarInactiveColor = Color.gray;
    [SerializeField] private Color messageInactiveColor = Color.gray;
    [SerializeField, Min(0f)] private float printSpeed = 40f;
    [Header("Animation")]
    [FormerlySerializedAs("animationTime")]
    [SerializeField, Min(0f)] private float speakerAnimationTime = 0.3f;
    [SerializeField, Min(0f)] private float appearanceAnimationTime = 0.3f;
    [SerializeField, Min(0f)] private float disappearanceAnimationTime = 0.3f;
    [Header("Reading")]
    [Tooltip("Separate charging indicator, outside the fading meeting CanvasGroup.")]
    [SerializeField] private GameObject readingObject;
    [SerializeField] private Image fillUI;

    private readonly Dictionary<ArkCharacterData, ArkMeetingParticipant> _participants = new();
    private readonly List<ArkMeetingParticipant> _spawnedParticipants = new();
    private ArkNodeMeeting _meeting;
    private ArkMeetingParticipant _activeParticipant;
    private PresentationStage _stage;
    private int _messageIndex;
    private int _startedFrame;
    private float _fadeElapsed;
    private float _fadeFrom;

    private enum PresentationStage
    {
        Idle,
        Reading,
        FadingIn,
        Active,
        FadingOut
    }

    public bool IsConfigured => meetingTransform != null && canvasGroup != null && participantPrefab != null;
    public bool IsBusy => _stage != PresentationStage.Idle;
    public bool IsMeetingOpen => _stage == PresentationStage.FadingIn || _stage == PresentationStage.Active;
    public bool IsTyping => IsMeetingOpen && _activeParticipant != null && _activeParticipant.IsTyping;

    public event Action MeetingCompleted;
    public event Action MeetingCancelled;

    private void Awake()
    {
        ValidateTemplateHierarchyOrThrow();
        HideSceneTemplate();
        ClearPresentation();
    }

    private void OnDisable()
    {
        CancelMeeting(true);
    }

    private void OnValidate()
    {
        printSpeed = Mathf.Max(0f, printSpeed);
        speakerAnimationTime = Mathf.Max(0f, speakerAnimationTime);
        appearanceAnimationTime = Mathf.Max(0f, appearanceAnimationTime);
        disappearanceAnimationTime = Mathf.Max(0f, disappearanceAnimationTime);
        bool validateHierarchy = meetingTransform != null && canvasGroup != null && participantPrefab != null;
        ValidateLayouts(playerPositionSlots, 2, "player", validateHierarchy);
        ValidateLayouts(npcPositionSlots, 6, "NPC", validateHierarchy);
        ValidateTemplateHierarchyOrThrow();
        if (meetingTransform != null && canvasGroup != null)
        {
            ValidateReadingObject(readingObject);
            if (fillUI != null)
                ValidateReadingObject(fillUI.gameObject);
        }
    }

    private void Update()
    {
        UpdateFade();
    }

    private void LateUpdate()
    {
        // The reader starts meetings earlier in LateUpdate. Its initiating press is not an advance.
        if (Time.frameCount != _startedFrame && ESTime.arkDeltaTime > 0f && PlayerInput.SecondaryFireDown)
            AdvanceMeeting();
    }

    public bool StartMeeting(ArkNodeMeeting meeting, Vector3 position)
    {
        if (meeting == null)
            throw new ArgumentNullException(nameof(meeting));

        string context = $"ArkMeetingPresenter '{name}'";
        meeting.ValidateOrThrow(context);
        if (!isActiveAndEnabled || IsMeetingOpen || _stage == PresentationStage.FadingOut)
            return false;

        ValidateConfigurationOrThrow();

        IReadOnlyList<Transform> playerSlots = GetSlots(playerPositionSlots, meeting.PlayerParticipants.Count, "player");
        IReadOnlyList<Transform> npcSlots = GetSlots(npcPositionSlots, meeting.NpcParticipants.Count, "NPC");
        ValidateSelectedSlots(playerSlots, npcSlots);

        bool wasReading = _stage == PresentationStage.Reading;
        float previousProgress = fillUI != null ? fillUI.fillAmount : 0f;
        Vector3 previousPosition = meetingTransform.position;

        try
        {
            HideSceneTemplate();
            SetReadingVisible(false);
            SetCanvasState(0f, false);
            meetingTransform.position = position;
            _meeting = meeting;
            _messageIndex = 0;
            _startedFrame = Time.frameCount;
            _stage = PresentationStage.FadingIn;
            _fadeElapsed = 0f;
            _fadeFrom = 0f;

            SpawnParticipants(meeting.PlayerParticipants, playerSlots);
            SpawnParticipants(meeting.NpcParticipants, npcSlots);
            ShowCurrentMessage();

            if (appearanceAnimationTime <= 0f)
            {
                _stage = PresentationStage.Active;
                SetCanvasState(1f, true);
            }

            return true;
        }
        catch
        {
            ClearPresentation();
            meetingTransform.position = previousPosition;
            if (wasReading && isActiveAndEnabled)
                ShowReading(previousProgress);
            throw;
        }
    }

    public void ShowReading(float progress)
    {
        if (IsMeetingOpen || _stage == PresentationStage.FadingOut)
            throw new InvalidOperationException($"ArkMeetingPresenter '{name}' cannot charge while a meeting is open or fading out.");

        if (_stage != PresentationStage.Reading)
            ValidateConfigurationOrThrow();

        _stage = PresentationStage.Reading;
        SetCanvasState(0f, false);
        SetReadingVisible(true);
        if (fillUI != null)
            fillUI.fillAmount = Mathf.Clamp01(progress);
    }

    public bool AdvanceMeeting()
    {
        if (!IsMeetingOpen || Time.frameCount == _startedFrame || ESTime.arkDeltaTime <= 0f)
            return false;

        if (IsTyping)
        {
            _activeParticipant.CompleteMessage();
            return false;
        }

        if (_messageIndex + 1 < _meeting.MessageCount)
        {
            _messageIndex++;
            ShowCurrentMessage();
            return false;
        }

        // Close the input session before callbacks can change node state or start other work.
        BeginFadeOut();
        try
        {
            MeetingCompleted?.Invoke();
        }
        finally
        {
            if (_stage == PresentationStage.FadingOut && disappearanceAnimationTime <= 0f)
                ClearPresentation();
        }
        return true;
    }

    public void CancelMeeting(bool immediate = false)
    {
        if (!IsBusy)
            return;

        bool notifyCancelled = _stage == PresentationStage.Reading || IsMeetingOpen;
        if (immediate || _stage == PresentationStage.Reading)
            ClearPresentation();
        else if (_stage != PresentationStage.FadingOut)
            BeginFadeOut();

        try
        {
            if (notifyCancelled)
                MeetingCancelled?.Invoke();
        }
        finally
        {
            if (_stage == PresentationStage.FadingOut && disappearanceAnimationTime <= 0f)
                ClearPresentation();
        }
    }

    private void SpawnParticipants(IReadOnlyList<ArkCharacterData> characters, IReadOnlyList<Transform> slots)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            ArkMeetingParticipant participant = Instantiate(participantPrefab, slots[i], false);
            _spawnedParticipants.Add(participant);
            participant.transform.localPosition = Vector3.zero;
            participant.transform.localRotation = Quaternion.identity;
            participant.gameObject.SetActive(true);
            participant.Initialize(characters[i], printSpeed, avatarInactiveColor, messageInactiveColor);
            _participants.Add(characters[i], participant);
        }
    }

    private void ShowCurrentMessage()
    {
        ArkMeetingMessage message = _meeting.GetMessage(_messageIndex);
        if (!_participants.TryGetValue(message.Speaker, out ArkMeetingParticipant speaker) || speaker == null)
            throw new InvalidOperationException($"ArkMeetingPresenter '{name}' has no participant for message {_messageIndex}.");

        _activeParticipant = speaker;
        foreach (ArkMeetingParticipant participant in _spawnedParticipants)
            participant.SetSpeaking(participant == speaker, avatarInactiveColor, messageInactiveColor, speakerAnimationTime);

        speaker.ShowMessage(message.Message, printSpeed);
    }

    private void BeginFadeOut()
    {
        _stage = PresentationStage.FadingOut;
        _fadeElapsed = 0f;
        _fadeFrom = canvasGroup != null ? canvasGroup.alpha : 0f;
        SetCanvasState(_fadeFrom, false);
        SetReadingVisible(false);
    }

    private void UpdateFade()
    {
        if (_stage != PresentationStage.FadingIn && _stage != PresentationStage.FadingOut)
            return;

        _fadeElapsed += Time.unscaledDeltaTime;
        bool appearing = _stage == PresentationStage.FadingIn;
        float duration = appearing ? appearanceAnimationTime : disappearanceAnimationTime;
        float progress = duration <= 0f ? 1f : Mathf.Clamp01(_fadeElapsed / duration);
        SetCanvasState(Mathf.Lerp(_fadeFrom, appearing ? 1f : 0f, progress), false);

        if (progress < 1f)
            return;

        if (appearing)
        {
            _stage = PresentationStage.Active;
            SetCanvasState(1f, true);
        }
        else
        {
            ClearPresentation();
        }
    }

    private void ClearPresentation()
    {
        _stage = PresentationStage.Idle;
        _meeting = null;
        _activeParticipant = null;
        _messageIndex = 0;
        _fadeElapsed = 0f;
        SetCanvasState(0f, false);
        SetReadingVisible(false);

        foreach (ArkMeetingParticipant participant in _spawnedParticipants)
        {
            if (participant == null)
                continue;

            participant.gameObject.SetActive(false);
            if (Application.isPlaying)
                Destroy(participant.gameObject);
            else
                DestroyImmediate(participant.gameObject);
        }
        _spawnedParticipants.Clear();
        _participants.Clear();
    }

    private void SetCanvasState(float alpha, bool interactive)
    {
        if (canvasGroup == null)
            return;

        canvasGroup.alpha = alpha;
        canvasGroup.interactable = interactive;
        canvasGroup.blocksRaycasts = interactive;
    }

    private void SetReadingVisible(bool visible)
    {
        SetReadingObjectVisible(readingObject, visible);
        if (fillUI != null)
        {
            SetReadingObjectVisible(fillUI.gameObject, visible);
            if (!visible)
                fillUI.fillAmount = 0f;
        }
    }

    private void SetReadingObjectVisible(GameObject indicator, bool visible)
    {
        // Keep malformed inspector assignments from disabling the presenter during cleanup.
        if (indicator != null && !transform.IsChildOf(indicator.transform) &&
            (meetingTransform == null || !meetingTransform.IsChildOf(indicator.transform)))
            indicator.SetActive(visible);
    }

    private void ValidateConfigurationOrThrow()
    {
        string context = $"ArkMeetingPresenter '{name}'";
        if (!IsConfigured)
            throw new InvalidOperationException($"{context} requires meetingTransform, canvasGroup and participantPrefab.");

        if (float.IsNaN(printSpeed) || float.IsInfinity(printSpeed) || printSpeed < 0f ||
            float.IsNaN(speakerAnimationTime) || float.IsInfinity(speakerAnimationTime) || speakerAnimationTime < 0f ||
            float.IsNaN(appearanceAnimationTime) || float.IsInfinity(appearanceAnimationTime) || appearanceAnimationTime < 0f ||
            float.IsNaN(disappearanceAnimationTime) || float.IsInfinity(disappearanceAnimationTime) || disappearanceAnimationTime < 0f)
            throw new InvalidOperationException($"{context} printSpeed and animation durations must be finite and nonnegative.");
        ValidateColor(avatarInactiveColor, "avatarInactiveColor");
        ValidateColor(messageInactiveColor, "messageInactiveColor");
        ValidateTemplateHierarchyOrThrow();
        participantPrefab.ValidateConfigurationOrThrow();
        ValidateLayouts(playerPositionSlots, 2, "player");
        ValidateLayouts(npcPositionSlots, 6, "NPC");
        ValidateReadingObject(readingObject);
        if (fillUI != null)
            ValidateReadingObject(fillUI.gameObject);
    }

    private void ValidateLayouts(ArkMeetingParticipantPositionSlots[] layouts, int maximum, string side, bool validateHierarchy = true)
    {
        if (layouts == null)
            return;
        if (layouts.Length > maximum)
            throw new InvalidOperationException($"ArkMeetingPresenter '{name}' supports at most {maximum} {side} layouts.");

        for (int i = 0; i < layouts.Length; i++)
        {
            List<Transform> slots = layouts[i].slots;
            if (slots == null || slots.Count != i + 1)
                throw new InvalidOperationException($"ArkMeetingPresenter '{name}' {side} layout {i} must contain exactly {i + 1} slots.");

            var uniqueSlots = new HashSet<Transform>();
            foreach (Transform slot in slots)
            {
                if (slot == null || !uniqueSlots.Add(slot))
                    throw new InvalidOperationException($"ArkMeetingPresenter '{name}' {side} layout {i} contains a missing or duplicate slot.");
                if (validateHierarchy && (!slot.IsChildOf(meetingTransform) || !slot.IsChildOf(canvasGroup.transform)))
                    throw new InvalidOperationException($"ArkMeetingPresenter '{name}' {side} layout {i} slots must be inside meetingTransform and its fading CanvasGroup.");
                if (participantPrefab != null && slot.IsChildOf(participantPrefab.transform))
                    throw new InvalidOperationException($"ArkMeetingPresenter '{name}' {side} layout {i} cannot use slots inside participantPrefab.");
            }
        }
    }

    private IReadOnlyList<Transform> GetSlots(ArkMeetingParticipantPositionSlots[] layouts, int count, string side)
    {
        if (count == 0)
            return Array.Empty<Transform>();
        if (layouts == null || count > layouts.Length)
            throw new InvalidOperationException($"ArkMeetingPresenter '{name}' has no layout for {count} {side} participants.");

        return layouts[count - 1].slots;
    }

    private void ValidateSelectedSlots(IReadOnlyList<Transform> playerSlots, IReadOnlyList<Transform> npcSlots)
    {
        var uniqueSlots = new HashSet<Transform>();
        foreach (Transform slot in playerSlots)
            uniqueSlots.Add(slot);
        foreach (Transform slot in npcSlots)
        {
            if (!uniqueSlots.Add(slot))
                throw new InvalidOperationException($"ArkMeetingPresenter '{name}' cannot place a player and an NPC in the same slot.");
        }
    }

    private void ValidateReadingObject(GameObject indicator)
    {
        if (indicator != null && (transform.IsChildOf(indicator.transform) || meetingTransform.IsChildOf(indicator.transform)))
            throw new InvalidOperationException($"ArkMeetingPresenter '{name}' reading indicator must be separate from the presenter and meeting root.");
        if (indicator != null && indicator.transform.IsChildOf(canvasGroup.transform))
            throw new InvalidOperationException($"ArkMeetingPresenter '{name}' reading indicator must be outside the fading CanvasGroup.");
        if (indicator != null && participantPrefab != null && indicator.transform.IsChildOf(participantPrefab.transform))
            throw new InvalidOperationException($"ArkMeetingPresenter '{name}' reading indicator must be outside participantPrefab.");
    }

    private void ValidateTemplateHierarchyOrThrow()
    {
        if (participantPrefab == null)
            return;

        Transform template = participantPrefab.transform;
        if (participantPrefab.GetComponentInChildren<ArkMeetingPresenter>(true) != null || transform.IsChildOf(template) ||
            (meetingTransform != null && meetingTransform.IsChildOf(template)) ||
            (canvasGroup != null && canvasGroup.transform.IsChildOf(template)))
            throw new InvalidOperationException($"ArkMeetingPresenter '{name}' participantPrefab must not contain a presenter, meeting root or fading CanvasGroup.");
    }

    private void HideSceneTemplate()
    {
        // An existing scene template is hidden; prefab assets are never changed.
        if (participantPrefab != null && participantPrefab.gameObject.scene.IsValid())
            participantPrefab.gameObject.SetActive(false);
    }

    private void ValidateColor(Color color, string field)
    {
        if (float.IsNaN(color.r) || float.IsInfinity(color.r) || float.IsNaN(color.g) || float.IsInfinity(color.g) ||
            float.IsNaN(color.b) || float.IsInfinity(color.b) || float.IsNaN(color.a) || float.IsInfinity(color.a))
            throw new InvalidOperationException($"ArkMeetingPresenter '{name}' {field} must have finite color components.");
    }
}

[Serializable]
public struct ArkMeetingParticipantPositionSlots
{
    public List<Transform> slots;
}
