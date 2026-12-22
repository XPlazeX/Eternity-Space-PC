using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Bloom = UnityEngine.Rendering.PostProcessing.Bloom;
using PostProcessLayer = UnityEngine.Rendering.PostProcessing.PostProcessLayer;
using PostProcessManager = UnityEngine.Rendering.PostProcessing.PostProcessManager;
using PostProcessVolume = UnityEngine.Rendering.PostProcessing.PostProcessVolume;

public class BoardUIDirector : MonoBehaviour
{
    private const string PauseReason = "BOARD_UI";

    [Header("References")]
    [SerializeField] private Image blendMinDarkerer;
    [SerializeField] private CanvasGroup boardCanvas;
    [SerializeField] private Camera uiCamera;
    [SerializeField] private LineRenderer[] lineDecorators;

    [Header("Background")]
    [SerializeField] private Gradient showDarkererGradient = new Gradient();
    [Min(0f)] [SerializeField] private float showDarkererAnimationTime = 0.35f;
    [SerializeField] private Gradient hideDarkererGradient = new Gradient();
    [Min(0f)] [SerializeField] private float hideDarkererAnimationTime = 0.35f;

    [Header("Show")]
    [Min(0f)] [SerializeField] private float showWaitTime = 0.1f;
    [Min(0f)] [SerializeField] private float boardShowAnimationTime = 0.25f;
    [SerializeField] private AnimationCurve boardShowProgression = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Min(0f)] [SerializeField] private float lineShowAnimationTime = 0.25f;
    [SerializeField] private AnimationCurve lineShowProgression = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Min(0f)] [SerializeField] private float bloomShowAnimationTime = 0.25f;
    [Min(0f)] [SerializeField] private float targetBloomIntensity = 5f;

    [Header("Hide")]
    [Min(0f)] [SerializeField] private float hideAnimationTime = 0.2f;

    private PauseHandle _worldPauseHandle;
    private Coroutine _animationCoroutine;
    private Bloom _bloom;
    private bool _isOpen;

    public bool IsInteractable => _isOpen && boardCanvas != null && boardCanvas.interactable;

    private void Awake()
    {
        CacheBloom();
        ApplyClosedState();
        CursorManager.CursorRelease();
    }

    private void Update()
    {
        if (!ArkDirector.IsArked && PlayerInput.PauseReleased)
            SetOpen(!_isOpen);
    }

    private void OnDisable()
    {
        if (_animationCoroutine != null)
        {
            StopCoroutine(_animationCoroutine);
            _animationCoroutine = null;
        }

        _isOpen = false;
        ApplyClosedState();
        ReleaseWorldPause();
    }

    public void Show()
    {
        SetOpen(true);
    }

    public void Hide()
    {
        SetOpen(false);
    }

    private void SetOpen(bool open)
    {
        if (_isOpen == open)
            return;

        _isOpen = open;

        if (_isOpen)
        {
            PlayerController.StopInput();
            CursorManager.CursorRequest();
        } else
        {
            CursorManager.CursorRelease();
        }

        if (_animationCoroutine != null)
            StopCoroutine(_animationCoroutine);

        _animationCoroutine = StartCoroutine(open ? ShowRoutine() : HideRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        AcquireWorldPause();

        boardCanvas.alpha = 0f;
        boardCanvas.interactable = false;
        boardCanvas.blocksRaycasts = false;
        SetLineDecoratorsAlpha(0f);
        SetBloomIntensity(0f);

        float elapsed = 0f;
        float revealElapsed = -showWaitTime;
        bool cameraEnabled = false;
        float totalTime = Mathf.Max(
            showDarkererAnimationTime,
            showWaitTime + Mathf.Max(boardShowAnimationTime, lineShowAnimationTime, bloomShowAnimationTime));

        while (elapsed < totalTime)
        {
            elapsed += Time.unscaledDeltaTime;
            SetDarkererColor(showDarkererGradient, NormalizedTime(elapsed, showDarkererAnimationTime));

            revealElapsed += Time.unscaledDeltaTime;
            if (revealElapsed >= 0f)
            {
                if (!cameraEnabled)
                {
                    uiCamera.enabled = true;
                    cameraEnabled = true;
                }

                boardCanvas.alpha = Evaluate(boardShowProgression, revealElapsed, boardShowAnimationTime);
                SetLineDecoratorsAlpha(Evaluate(lineShowProgression, revealElapsed, lineShowAnimationTime));
                SetBloomIntensity(targetBloomIntensity * NormalizedTime(revealElapsed, bloomShowAnimationTime));
            }

            yield return null;
        }

        SetDarkererColor(showDarkererGradient, 1f);
        uiCamera.enabled = true;
        boardCanvas.alpha = 1f;
        boardCanvas.interactable = true;
        boardCanvas.blocksRaycasts = true;
        SetLineDecoratorsAlpha(1f);
        SetBloomIntensity(targetBloomIntensity);
        _animationCoroutine = null;
    }

    private IEnumerator HideRoutine()
    {
        boardCanvas.interactable = false;
        boardCanvas.blocksRaycasts = false;

        float startBoardAlpha = boardCanvas.alpha;
        float startLineAlpha = GetLineDecoratorsAlpha();
        float startBloomIntensity = GetBloomIntensity();
        float elapsed = 0f;

        while (elapsed < hideAnimationTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = NormalizedTime(elapsed, hideAnimationTime);
            boardCanvas.alpha = Mathf.Lerp(startBoardAlpha, 0f, progress);
            SetLineDecoratorsAlpha(Mathf.Lerp(startLineAlpha, 0f, progress));
            SetBloomIntensity(Mathf.Lerp(startBloomIntensity, 0f, progress));
            yield return null;
        }

        boardCanvas.alpha = 0f;
        SetLineDecoratorsAlpha(0f);
        SetBloomIntensity(0f);
        uiCamera.enabled = false;

        elapsed = 0f;
        while (elapsed < hideDarkererAnimationTime)
        {
            elapsed += Time.unscaledDeltaTime;
            SetDarkererColor(hideDarkererGradient, NormalizedTime(elapsed, hideDarkererAnimationTime));
            yield return null;
        }

        SetDarkererColor(hideDarkererGradient, 1f);
        ReleaseWorldPause();
        _animationCoroutine = null;
    }

    private void CacheBloom()
    {
        if (uiCamera == null)
            return;

        PostProcessLayer postProcessLayer = uiCamera.GetComponent<PostProcessLayer>();
        if (postProcessLayer == null)
            return;

        // Animate the volume profile rather than the layer's temporary blended copy:
        // PostProcessLayer rebuilds that copy immediately before rendering every frame.
        PostProcessVolume volume = uiCamera.GetComponent<PostProcessVolume>();
        if (volume == null)
            volume = PostProcessManager.instance.GetHighestPriorityVolume(postProcessLayer);

        if (volume != null && volume.profile != null && volume.profile.TryGetSettings(out Bloom bloom))
            _bloom = bloom;
        else
            _bloom = postProcessLayer.GetSettings<Bloom>();
    }

    private void ApplyClosedState()
    {
        if (boardCanvas != null)
        {
            boardCanvas.alpha = 0f;
            boardCanvas.interactable = false;
            boardCanvas.blocksRaycasts = false;
        }

        SetLineDecoratorsAlpha(0f);
        SetBloomIntensity(0f);

        if (uiCamera != null)
            uiCamera.enabled = false;

        SetDarkererColor(hideDarkererGradient, 1f);
    }

    private void AcquireWorldPause()
    {
        if (_worldPauseHandle == null)
            _worldPauseHandle = ESTime.AcquirePause(new PauseRequest(TimeDomain.World, PauseReason));
    }

    private void ReleaseWorldPause()
    {
        if (_worldPauseHandle == null)
            return;

        ESTime.Release(_worldPauseHandle);
        _worldPauseHandle = null;
    }

    private void SetDarkererColor(Gradient gradient, float progress)
    {
        if (blendMinDarkerer != null && gradient != null)
            blendMinDarkerer.color = gradient.Evaluate(progress);
    }

    private void SetLineDecoratorsAlpha(float alpha)
    {
        if (lineDecorators == null)
            return;

        foreach (LineRenderer lineDecorator in lineDecorators)
        {
            if (lineDecorator == null)
                continue;

            Gradient gradient = lineDecorator.colorGradient;
            GradientAlphaKey[] alphaKeys = gradient.alphaKeys;

            if (alphaKeys.Length == 0)
            {
                alphaKeys = new[]
                {
                    new GradientAlphaKey(alpha, 0f),
                    new GradientAlphaKey(alpha, 1f)
                };
            }
            else
            {
                for (int i = 0; i < alphaKeys.Length; i++)
                    alphaKeys[i].alpha = alpha;
            }

            gradient.SetKeys(gradient.colorKeys, alphaKeys);
            lineDecorator.colorGradient = gradient;
        }
    }

    private void SetBloomIntensity(float intensity)
    {
        if (_bloom != null)
            _bloom.intensity.value = intensity;
    }

    private float GetLineDecoratorsAlpha()
    {
        if (lineDecorators == null)
            return 0f;

        foreach (LineRenderer lineDecorator in lineDecorators)
        {
            if (lineDecorator == null)
                continue;

            GradientAlphaKey[] alphaKeys = lineDecorator.colorGradient.alphaKeys;
            if (alphaKeys.Length > 0)
                return alphaKeys[0].alpha;
        }

        return 0f;
    }

    private float GetBloomIntensity()
    {
        return _bloom == null ? 0f : _bloom.intensity.value;
    }

    private static float Evaluate(AnimationCurve curve, float elapsed, float duration)
    {
        float progress = NormalizedTime(elapsed, duration);
        return curve == null ? progress : Mathf.Clamp01(curve.Evaluate(progress));
    }

    private static float NormalizedTime(float elapsed, float duration)
    {
        return duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
    }
}
