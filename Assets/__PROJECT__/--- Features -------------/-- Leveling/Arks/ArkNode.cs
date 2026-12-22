using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class ArkNode : MonoBehaviour
{
    private static readonly List<ArkNode> RegisteredNodes = new();
    private static readonly IReadOnlyList<ArkNode> RegisteredNodesView = RegisteredNodes.AsReadOnly();

    public static event Action ArkStateUpdated;
    public static event Action NodesChanged;
    public static IReadOnlyList<ArkNode> Nodes => RegisteredNodesView;

    [SerializeField] private ArkFlag[] requiringFlagStates = Array.Empty<ArkFlag>();
    [SerializeField] private ArkNode[] parentControllingNodes = Array.Empty<ArkNode>();
    [Header("Reading")]
    [SerializeField] private bool readable = true;
    [FormerlySerializedAs("localizedPreviewMessage")]
    [SerializeField, TextArea] private string previewMessage;
    [SerializeField, Min(0f)] private float readRadius = 3f;
    [Tooltip("Seconds of holding SecondaryFire before the main meeting opens.")]
    [SerializeField, Min(0f)] private float readingTime = 2f;
    [SerializeField] private ArkNodeMeeting accessDeniedMeeting = new();
    [SerializeField] private ArkNodeMeeting mainMeeting = new();
    [SerializeField] private UnityEvent onDialogueReaded = new();
    [Header("Preview")]
    [SerializeField] private bool showPreviewOnStart = true;
    [SerializeField] private bool showPreviewAfterReading = true;
    [Tooltip("Separate preview window; must not be this node or its ancestor.")]
    [SerializeField] private GameObject previewObject;
    [SerializeField] private TypingAnimatedText previewText;
    [SerializeField, Min(0f)] private float previewSymbolsPerSecond = 30f;
    [Header("Particles")]
    [SerializeField, Min(0f)] private float particlesVisualAnimationTime = 0.5f;
    [SerializeField] private ParticleSystem particlesVisual;
    [SerializeField] private ArkNodeVisualProfile inactiveVisual = new(Color.gray, 0.2f);
    [SerializeField] private ArkNodeVisualProfile awaitingPlayerVisual = new(Color.white, 1f);
    [SerializeField] private ArkNodeVisualProfile activeVisual = new(Color.cyan, 2f);

    private bool _readed;
    private ArkNodeState _state;
    private ArkNodeReader _readingReader;
    private float _readingProgress;
    private bool _previewInitialized;
    private bool _previewRequested;
    private bool _previewHiding;
    private bool _visualInitialized;
    private bool _visualTransitioning;
    private bool _readingVisualTransition;
    private float _visualElapsed;
    private ArkNodeVisualProfile _visualCurrent;
    private ArkNodeVisualProfile _visualFrom;
    private ArkNodeVisualProfile _visualTo;
    private ArkNodeVisualProfile _readingVisualFrom;
    private ParticleSystem.Particle[] _particles;

    public ArkNodeState State => _state;
    // Completion is permanent for this node's lifetime, even if flags change.
    public bool IsActive => _readed;
    public bool IsReading => _readingReader != null;
    public bool Readable => readable;
    public bool CanRead => isActiveAndEnabled && readable && AreParentsActive() && GetAccess();
    public float ReadRadius => readRadius;
    public float ReadingTime => readingTime;
    public IReadOnlyList<ArkNode> ParentControllingNodes => parentControllingNodes;
    public ArkNodeMeeting AccessDeniedMeeting => accessDeniedMeeting;
    public ArkNodeMeeting MainMeeting => mainMeeting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry()
    {
        RegisteredNodes.Clear();
        ArkStateUpdated = null;
        NodesChanged = null;
    }

    private void OnEnable()
    {
        if (!RegisteredNodes.Contains(this))
            RegisteredNodes.Add(this);

        RefreshState();
        if (!_previewInitialized)
        {
            _previewInitialized = true;
            _previewRequested = showPreviewOnStart;
        }
        if (_previewRequested)
            ShowPreview();
        else
            HidePreviewImmediately();
        NodesChanged?.Invoke();
    }

    private void Start()
    {
        // Refresh the text after the scene's UI components have initialized.
        if (_previewRequested)
            ShowPreview();
        else
            HidePreviewImmediately();
    }

    private void Update()
    {
        if (_previewHiding && (previewText == null || !previewText.isActiveAndEnabled || previewText.IsComplete))
            HidePreviewImmediately();

        if (!_visualTransitioning)
            return;

        _visualElapsed += Time.deltaTime;
        float progress = particlesVisualAnimationTime <= 0f ? 1f :
            Mathf.Clamp01(_visualElapsed / particlesVisualAnimationTime);
        SetCurrentVisual(LerpVisual(_visualFrom, _visualTo, progress));
        if (progress >= 1f)
            _visualTransitioning = false;
    }

    private void OnDisable()
    {
        _readingReader = null;
        _readingProgress = 0f;
        _readingVisualTransition = false;
        _visualTransitioning = false;
        _visualInitialized = false;
        HidePreviewImmediately();
        RegisteredNodes.Remove(this);
        NodesChanged?.Invoke();
    }

    private void OnValidate()
    {
        readRadius = Mathf.Max(0f, readRadius);
        readingTime = Mathf.Max(0f, readingTime);
        previewSymbolsPerSecond = Mathf.Max(0f, previewSymbolsPerSecond);
        particlesVisualAnimationTime = Mathf.Max(0f, particlesVisualAnimationTime);

        mainMeeting?.ValidateOrThrow($"ArkNode '{name}' main meeting", false);
        accessDeniedMeeting?.ValidateOrThrow($"ArkNode '{name}' access denied meeting", false);

        if (Application.isPlaying)
            NotifyStateUpdated();
    }

    public bool AreParentsActive()
    {
        if (parentControllingNodes == null)
            return true;

        foreach (ArkNode parent in parentControllingNodes)
        {
            // A missing parent is an unmet condition, not a free pass.
            if (parent == null || !parent.IsActive)
                return false;
        }

        return true;
    }

    public bool GetAccess()
    {
        if (requiringFlagStates == null || requiringFlagStates.Length == 0)
            return true;

        ArkAnchor anchor = ArkConnector.ActiveAnchor;
        if (anchor == null)
            return false;

        foreach (ArkFlag flag in requiringFlagStates)
        {
            if (!anchor.TryGetFlagValue(flag.name, out bool value) || value != flag.value)
                return false;
        }

        return true;
    }

    public void RefreshState()
    {
        bool canRead = CanRead;
        _state = _readed ? ArkNodeState.Active :
            canRead ? ArkNodeState.AwaitingPlayer : ArkNodeState.Inactive;

        // Completion stays permanent; current availability independently controls the particles.
        if (canRead && _readingVisualTransition && IsReading)
            SetCurrentVisual(LerpVisual(_readingVisualFrom, activeVisual, _readingProgress));
        else
            SetVisualTarget(!canRead ? inactiveVisual : _readed ? activeVisual : awaitingPlayerVisual);
    }

    public void SetReadable(bool readable)
    {
        if (this.readable == readable)
            return;

        this.readable = readable;
        if (!readable && _readingReader != null)
        {
            ArkNodeReader reader = _readingReader;
            reader.CancelReading();
            CancelReading(reader);
        }
        RefreshState();
        NotifyStateUpdated();
    }

    // Refresh every node before notifying readers and connection renderers.
    public static void NotifyStateUpdated()
    {
        foreach (ArkNode node in RegisteredNodes)
        {
            if (node != null)
                node.RefreshState();
        }

        ArkStateUpdated?.Invoke();
    }

    public bool ContainsPosition(Vector3 position)
    {
        return (position - transform.position).sqrMagnitude <= readRadius * readRadius;
    }

    public bool IsReadingBy(ArkNodeReader reader)
    {
        return reader != null && _readingReader == reader;
    }

    // Also reserves the node while its access-denied meeting is displayed.
    public bool TryBeginReading(ArkNodeReader reader)
    {
        if (reader == null || !isActiveAndEnabled || !readable || IsReading || !AreParentsActive())
            return false;

        RefreshState();
        _readingReader = reader;
        _readingProgress = _readed ? 1f : 0f;
        _readingVisualTransition = !_readed && CanRead;
        _readingVisualFrom = _visualCurrent;
        if (_readingVisualTransition)
            _visualTransitioning = false;
        RefreshState();
        return true;
    }

    public void SetReadingProgress(ArkNodeReader reader, float progress)
    {
        if (_readingReader != reader || reader == null || !CanRead)
            return;

        _readingProgress = Mathf.Clamp01(progress);
        RefreshState();
        if (_readingProgress >= 1f)
            HidePreview();
    }

    public void CancelReading(ArkNodeReader reader)
    {
        if (_readingReader != reader || reader == null)
            return;

        _readingReader = null;
        _readingProgress = 0f;
        _readingVisualTransition = false;
        RefreshState();
    }

    public bool CompleteReading(ArkNodeReader reader)
    {
        RefreshState();
        if (_readingReader != reader || reader == null || _readingProgress < 1f ||
            !CanRead || mainMeeting == null || !mainMeeting.HasMessages)
            return false;

        mainMeeting.ValidateOrThrow($"ArkNode '{name}' main meeting");

        bool firstReading = !_readed;
        _readed = true;
        _readingReader = null;
        _readingProgress = 0f;
        _readingVisualTransition = false;
        NotifyStateUpdated();

        if (showPreviewAfterReading)
            ShowPreview();

        if (firstReading)
            onDialogueReaded?.Invoke();

        return true;
    }

    public void ShowPreview()
    {
        _previewInitialized = true;
        _previewRequested = true;
        _previewHiding = false;
        if (!isActiveAndEnabled)
            return;

        SetPreviewObjectVisible(true);
        if (previewText != null && previewText.isActiveAndEnabled)
            previewText.ShowText(previewMessage, previewSymbolsPerSecond);
    }

    public void HidePreview()
    {
        _previewInitialized = true;
        _previewRequested = false;
        if (_previewHiding)
            return;

        if (!isActiveAndEnabled || previewText == null || !previewText.isActiveAndEnabled)
        {
            HidePreviewImmediately();
            return;
        }

        // Keep the window enabled until TypingAnimatedText has erased its visible characters.
        _previewHiding = true;
        previewText.Clear(previewSymbolsPerSecond);
        if (previewText.IsComplete)
            HidePreviewImmediately();
    }

    private void HidePreviewImmediately()
    {
        _previewHiding = false;
        if (previewText != null)
            previewText.ClearImmediately();
        SetPreviewObjectVisible(false);
    }

    private void SetPreviewObjectVisible(bool visible)
    {
        if (previewObject != null && previewObject != gameObject &&
            !transform.IsChildOf(previewObject.transform) && previewObject.activeSelf != visible)
            previewObject.SetActive(visible);
    }

    private void SetVisualTarget(ArkNodeVisualProfile target)
    {
        if (!_visualInitialized)
        {
            _visualInitialized = true;
            _visualTo = target;
            SetCurrentVisual(target);
            return;
        }

        if (_visualTransitioning && SameVisual(_visualTo, target))
            return;
        if (SameVisual(_visualCurrent, target) || particlesVisualAnimationTime <= 0f)
        {
            _visualTransitioning = false;
            _visualTo = target;
            SetCurrentVisual(target);
            return;
        }

        _visualFrom = _visualCurrent;
        _visualTo = target;
        _visualElapsed = 0f;
        _visualTransitioning = true;
    }

    private static bool SameVisual(ArkNodeVisualProfile first, ArkNodeVisualProfile second)
    {
        return first.color.Equals(second.color) && first.speedMultiplier == second.speedMultiplier;
    }

    private static ArkNodeVisualProfile LerpVisual(ArkNodeVisualProfile from, ArkNodeVisualProfile to, float progress)
    {
        return new ArkNodeVisualProfile(Color.Lerp(from.color, to.color, progress),
            Mathf.Lerp(from.speedMultiplier, to.speedMultiplier, progress));
    }

    private void SetCurrentVisual(ArkNodeVisualProfile profile)
    {
        _visualCurrent = profile;
        if (particlesVisual == null)
            return;

        var main = particlesVisual.main;
        main.startColor = profile.color;
        var velocity = particlesVisual.velocityOverLifetime;
        velocity.enabled = true;
        velocity.speedModifierMultiplier = profile.speedMultiplier;

        // startColor affects new particles; update existing ones for an immediate transition.
        int count = particlesVisual.particleCount;
        if (count == 0)
            return;

        if (_particles == null || _particles.Length < count)
            _particles = new ParticleSystem.Particle[count];

        count = particlesVisual.GetParticles(_particles);
        for (int i = 0; i < count; i++)
            _particles[i].startColor = profile.color;
        particlesVisual.SetParticles(_particles, count);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = _readed ? activeVisual.color : awaitingPlayerVisual.color;
        Gizmos.DrawWireSphere(transform.position, readRadius);
    }
}

public enum ArkNodeState
{
    Inactive,
    AwaitingPlayer,
    Active
}

[Serializable]
public struct ArkNodeVisualProfile
{
    public Color color;
    [Min(0f)] public float speedMultiplier;

    public ArkNodeVisualProfile(Color color, float speedMultiplier)
    {
        this.color = color;
        this.speedMultiplier = speedMultiplier;
    }
}

