using System.Collections;
using UnityEngine;

public class AttractorWeapon : AttackPattern
{
    [SerializeField] private Transform attractorTransform;
    [SerializeField] private AttractorPoint attractorPoint;
    [Space()]
    [SerializeField] private SpriteRenderer attractorVisual;
    [SerializeField] private float visualTopAlpha = 0.33f;
    [SerializeField] private float visualAnimationTime = 0.5f;

    private bool _working;
    private Coroutine _visualAnimation;

    private void OnEnable() {
        SledgeDirector.PlayerCatchStarted += StopFiring;
        StopFiring();
        SetVisualAlpha(0f);

        attractorPoint.ToggleActive(false);
    }

    void OnDisable()
    {
        SledgeDirector.PlayerCatchStarted -= StopFiring;

        if (_visualAnimation != null)
        {
            StopCoroutine(_visualAnimation);
            _visualAnimation = null;
        }

        SetVisualAlpha(0f);
    }

    protected override void Update()
    {
        base.Update();
        attractorTransform.position = Player.Position;
    }

    public override void StartFiring()
    {
        if (_working)
        {
            StopFiring();
        }

        _working = true;
        attractorPoint.ToggleActive(true);
        AnimateVisualAlpha(visualTopAlpha);

        base.StartFiring();
        base.Fire();
    }

    public override void StopFiring()
    {
        if (!_working)
        {
            return;
        }

        attractorPoint.ToggleActive(false);
        _working = false;
        AnimateVisualAlpha(0f);

        base.StopFiring();
    }

    private void AnimateVisualAlpha(float targetAlpha)
    {
        if (_visualAnimation != null)
        {
            StopCoroutine(_visualAnimation);
        }

        _visualAnimation = StartCoroutine(AnimateVisualAlphaRoutine(targetAlpha));
    }

    private IEnumerator AnimateVisualAlphaRoutine(float targetAlpha)
    {
        float startAlpha = attractorVisual.color.a;

        if (visualAnimationTime <= 0f)
        {
            SetVisualAlpha(targetAlpha);
            _visualAnimation = null;
            yield break;
        }

        float elapsedTime = 0f;
        while (elapsedTime < visualAnimationTime)
        {
            elapsedTime += Time.deltaTime;
            SetVisualAlpha(Mathf.Lerp(startAlpha, targetAlpha, elapsedTime / visualAnimationTime));
            yield return null;
        }

        SetVisualAlpha(targetAlpha);
        _visualAnimation = null;
    }

    private void SetVisualAlpha(float alpha)
    {
        Color color = attractorVisual.color;
        color.a = alpha;
        attractorVisual.color = color;
    }
}
