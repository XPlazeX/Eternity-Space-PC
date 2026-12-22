using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class BankedHoloprojector : MonoBehaviour
{
    [SerializeField] private CanvasGroup hologramCanvas;
    [SerializeField] private AnimationCurve densityProgression = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField][Min(0f)] private float blinkFrequency = 4f;
    [SerializeField][Min(1f)] private float maxBlinkFrequencyMultiplier = 3f;
    [SerializeField][Min(0f)] private float blinkRecoveryDuration = 0.1f;
    [SerializeField][Min(0f)] private float enableFadeDuration = 0.25f;
    [FormerlySerializedAs("minimumBlinkAlphaAtZeroDensity")]
    [SerializeField][Range(0f, 1f)] private float maximumBlinkAlphaAtZeroDensity = 0.25f;
    [SerializeField][Range(0, 1f)] private float startDensity = 1f;
    [SerializeField] private bool disableOnStart;
    [Header("Optional")]
    [SerializeField] private BankedImpactReceiver observingBankedReceiver;
    [Header("Debug")]
    [SerializeField] private float currentDensity = 0f;

    private float _density;
    private float _timeUntilNextBlink;
    private float _blinkStartAlpha;
    private float _blinkRecoveryProgress;
    private float _enableStartAlpha;
    private float _enableFadeProgress;
    private bool _isBlinkRecovering;
    private bool _isEnabling;
    private bool _isHologramEnabled = true;

    private void Awake()
    {
        SetDensity(startDensity);

        if (disableOnStart)
            Disable();
    }

    private IEnumerator Start()
    {
        // BankedImpactReceiver assigns its initial value in Start, so wait until
        // every Start callback for this frame has had a chance to run.
        if (observingBankedReceiver != null)
        {
            yield return null;
            SetDensity(observingBankedReceiver.ValueNormalized);
        }
    }

    private void Update()
    {
        if (!_isHologramEnabled || hologramCanvas == null)
            return;

        if (_isEnabling)
        {
            UpdateEnableFade();
            return;
        }

        RecoverFromBlink();

        if (blinkFrequency <= 0f)
            return;

        _timeUntilNextBlink -= Time.deltaTime;
        if (_timeUntilNextBlink <= 0f)
            Blink();
    }

    public void SetDensity(float densityNormalized)
    {
        float normalized = Mathf.Clamp01(densityNormalized);

        if (observingBankedReceiver != null)
        {
            normalized = observingBankedReceiver.ValueNormalized;
        }
        
        _density = Mathf.Clamp01(densityProgression.Evaluate(normalized));
        currentDensity = _density;

        _isBlinkRecovering = false;
        ResetBlinkTimer();

        if (!_isEnabling)
            ApplyAlpha(GetBaseAlpha());
    }

    public void Disable()
    {
        _isHologramEnabled = false;
        _isBlinkRecovering = false;
        _isEnabling = false;
        ApplyAlpha(0f);
    }

    public void EnableHologram()
    {
        _isBlinkRecovering = false;
        _enableStartAlpha = hologramCanvas != null ? hologramCanvas.alpha : 0f;
        _enableFadeProgress = 0f;
        _isHologramEnabled = true;
        _isEnabling = enableFadeDuration > 0f;

        if (!_isEnabling)
        {
            ApplyAlpha(GetBaseAlpha());
            ResetBlinkTimer();
        }
    }

    private void Blink()
    {
        // At zero density alpha blinks in the 0-maximum range. As density grows,
        // both ends of that range converge towards 1.
        float zeroDensityAlpha = Random.Range(0f, maximumBlinkAlphaAtZeroDensity);
        _blinkStartAlpha = Mathf.Lerp(zeroDensityAlpha, 1f, _density);
        _blinkRecoveryProgress = 0f;
        _isBlinkRecovering = blinkRecoveryDuration > 0f;

        ApplyAlpha(_isBlinkRecovering ? _blinkStartAlpha : GetBaseAlpha());
        ResetBlinkTimer();
    }

    private void RecoverFromBlink()
    {
        if (!_isBlinkRecovering)
            return;

        _blinkRecoveryProgress += Time.deltaTime / blinkRecoveryDuration;
        float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_blinkRecoveryProgress));
        ApplyAlpha(Mathf.Lerp(_blinkStartAlpha, GetBaseAlpha(), progress));

        if (_blinkRecoveryProgress >= 1f)
            _isBlinkRecovering = false;
    }

    private void UpdateEnableFade()
    {
        _enableFadeProgress += Time.deltaTime / enableFadeDuration;
        float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_enableFadeProgress));
        ApplyAlpha(Mathf.Lerp(_enableStartAlpha, GetBaseAlpha(), progress));

        if (_enableFadeProgress < 1f)
            return;

        _isEnabling = false;
        ResetBlinkTimer();
    }

    private void ResetBlinkTimer()
    {
        float frequencyMultiplier = Mathf.Lerp(maxBlinkFrequencyMultiplier, 1f, _density);
        _timeUntilNextBlink = blinkFrequency > 0f
            ? Random.Range(0.5f, 1.5f) / (blinkFrequency * frequencyMultiplier)
            : 0f;
    }

    private float GetBaseAlpha()
    {
        return Mathf.Lerp(maximumBlinkAlphaAtZeroDensity, 1f, _density);
    }

    private void ApplyAlpha(float alpha)
    {
        if (hologramCanvas != null)
            hologramCanvas.alpha = _isHologramEnabled ? alpha : 0f;
    }
}
