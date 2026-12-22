using System.Collections;
using UnityEngine;

public class ManipulatorDevice : Device
{
    public const string MANIPULATOR_FREEZE_CONTROLLING_CODE = "manipulator_device";

    [SerializeField] private Transform pivotTransform;
    [SerializeField] private Transform attractorTransform;
    [SerializeField] private AttractorPoint attractorPoint;
    [Space()]
    [SerializeField] private Transform craneTransform;
    [SerializeField] private float craneRadius = 10f;
    [SerializeField] private float craneSpeed = 1f;
    [SerializeField] private float craneTopSpeed = 5f;
    [SerializeField] private _ManipulatorCollider manipulatorCollider;
    [Space()]
    [SerializeField] private CircleLineRenderer craneRadiusCircle;
    [SerializeField] private LineRenderer[] attractorVisuals;
    [SerializeField] private Gradient lineGradient;
    [SerializeField] private float visualAnimationTime = 0.5f;
    // [SerializeField] private LineRenderer tentacle

    private bool _working;
    private float _visualColorProgress;
    private Coroutine _visualAnimation;

    private void OnEnable() {
        SledgeDirector.PlayerCatchStarted += EndRelease;
        EndRelease();
        SetVisualColor(0f);
        attractorPoint.ToggleActive(false);
        craneRadiusCircle.SetRadius(craneRadius);
        craneTransform.position = Player.Position;
    }

    void OnDisable()
    {
        SledgeDirector.PlayerCatchStarted -= EndRelease;

        if (_visualAnimation != null)
        {
            StopCoroutine(_visualAnimation);
            _visualAnimation = null;
        }

        SetVisualColor(0f);
    }

    public override float GetChargeNormalized()
    {
        return _working ? 1f : 0f;
    }

    public override void OnDeselected()
    {
        EndRelease();
        manipulatorCollider.enabled = false;
        base.OnDeselected();
    }

    public override void OnSelected()
    {
        manipulatorCollider.enabled = true;
        base.OnSelected();
    }

    protected override void Update()
    {
        base.Update();

        if (!MainWeaponHandler.CanUseWeapons) return;

        if (Active && (PlayerInput.SecondaryFireDown || (!_working && PlayerInput.SecondaryFirePressed)))
        {
            StartRelease();   
        }
        else if (Active && (PlayerInput.SecondaryFireUp || (_working && !PlayerInput.SecondaryFirePressed)))
        {
            EndRelease();
        }

        pivotTransform.position = Player.Position;
        pivotTransform.rotation = Player.Orientation;

        if (_working)
        {
            Vector3 delta = PlayerInput.PointerDelta * craneSpeed;
            if (delta.magnitude > craneTopSpeed)
            {
                delta = delta.normalized * craneTopSpeed;
            }

            craneTransform.localPosition = craneTransform.localPosition + (delta * ESTime.worldDeltaTime);

            if ((craneTransform.position - attractorTransform.position).magnitude > craneRadius)
            {
                craneTransform.localPosition = craneTransform.localPosition.normalized * craneRadius;
            }
        }
    }

    public override void StartRelease()
    {
        if (_working)
        {
            EndRelease();
        }

        _working = true;
        attractorPoint.ToggleActive(true);
        AnimateVisualColor(1f);
        PlayerController.FreezeControllingRequest(MANIPULATOR_FREEZE_CONTROLLING_CODE);

        base.StartRelease();
    }

    public override void EndRelease()
    {
        if (!_working)
        {
            return;
        }

        craneTransform.position = Player.Position;
        attractorPoint.ToggleActive(false);
        _working = false;
        AnimateVisualColor(0f);
        PlayerController.UnfreezeControlling(MANIPULATOR_FREEZE_CONTROLLING_CODE);

        base.EndRelease();
    }

    private void AnimateVisualColor(float targetProgress)
    {
        if (_visualAnimation != null)
            StopCoroutine(_visualAnimation);

        _visualAnimation = StartCoroutine(AnimateVisualColorRoutine(targetProgress));
    }

    private IEnumerator AnimateVisualColorRoutine(float targetProgress)
    {
        float startProgress = _visualColorProgress;

        if (visualAnimationTime <= 0f)
        {
            SetVisualColor(targetProgress);
            _visualAnimation = null;
            yield break;
        }

        float elapsedTime = 0f;
        while (elapsedTime < visualAnimationTime)
        {
            elapsedTime += Time.deltaTime;
            SetVisualColor(Mathf.Lerp(startProgress, targetProgress,
                elapsedTime / visualAnimationTime));
            yield return null;
        }

        SetVisualColor(targetProgress);
        _visualAnimation = null;
    }

    private void SetVisualColor(float progress)
    {
        _visualColorProgress = progress;

        if (lineGradient == null || attractorVisuals == null)
            return;

        Color color = lineGradient.Evaluate(progress);

        foreach (LineRenderer attractorVisual in attractorVisuals)
        {
            if (attractorVisual == null)
                continue;

            Gradient gradient = attractorVisual.colorGradient;
            GradientColorKey[] colorKeys = gradient.colorKeys;

            for (int i = 0; i < colorKeys.Length; i++)
                colorKeys[i].color = color;

            gradient.SetKeys(colorKeys, gradient.alphaKeys);
            attractorVisual.colorGradient = gradient;
        }
    }
}
