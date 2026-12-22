using System.Collections;
using UnityEngine;

public class BulletLightningTrail : MonoBehaviour
{
    [SerializeField] private Bullet observingBullet;
    [SerializeField] private TrailRenderer lightningTrail;
    [SerializeField][Min(0f)] private float fadeDuration = 0.25f;

    private Coroutine _fadeCoroutine;
    private float _initialWidth;
    private GradientColorKey[] _initialColorKeys;
    private GradientAlphaKey[] _initialAlphaKeys;

    private void Awake()
    {
        _initialWidth = lightningTrail.widthMultiplier;

        Gradient gradient = lightningTrail.colorGradient;
        _initialColorKeys = gradient.colorKeys;
        _initialAlphaKeys = gradient.alphaKeys;
    }

    private void OnEnable()
    {
        observingBullet.Hitted += OnBulletHitted;

        RestoreGradient();
        lightningTrail.widthMultiplier = 0f;
        lightningTrail.Clear();
    }

    private void OnDisable()
    {
        observingBullet.Hitted -= OnBulletHitted;

        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }
    }

    private void OnBulletHitted()
    {
        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);

        RestoreGradient();
        lightningTrail.widthMultiplier = _initialWidth;
        _fadeCoroutine = StartCoroutine(FadeTrail());
    }

    private IEnumerator FadeTrail()
    {
        if (fadeDuration <= 0f)
        {
            SetGradientAlpha(0f);
            _fadeCoroutine = null;
            yield break;
        }

        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += ESTime.worldDeltaTime;
            SetGradientAlpha(1f - Mathf.Clamp01(elapsedTime / fadeDuration));
            yield return null;
        }

        SetGradientAlpha(0f);
        _fadeCoroutine = null;
    }

    private void RestoreGradient()
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(_initialColorKeys, _initialAlphaKeys);
        lightningTrail.colorGradient = gradient;
    }

    private void SetGradientAlpha(float multiplier)
    {
        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[_initialAlphaKeys.Length];

        for (int i = 0; i < alphaKeys.Length; i++)
        {
            GradientAlphaKey initialKey = _initialAlphaKeys[i];
            alphaKeys[i] = new GradientAlphaKey(initialKey.alpha * multiplier, initialKey.time);
        }

        Gradient gradient = new Gradient();
        gradient.SetKeys(_initialColorKeys, alphaKeys);
        lightningTrail.colorGradient = gradient;
    }
}
