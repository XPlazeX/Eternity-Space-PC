using UnityEngine;

public class ArkPlayerController : MonoBehaviour
{
    [SerializeField] private Transform controllingTransform;
    [SerializeField] private float controllingSpeed;
    [SerializeField] private float maxSpeed;
    [Header("Visual")]
    [SerializeField] private ParticleSystem[] psRenderers;
    [SerializeField] private float psRadialPower = 10f;

    private bool _canControl = false;

    public void StartControlling()
    {
        _canControl = true;
    }

    public void InitializePosition(Vector3 startPosition)
    {
        controllingTransform.position = startPosition;
    }

    public void StopControlling()
    {
        _canControl = false;
    }

    void Update()
    {
        if (!_canControl || ArkConnector.ActiveAnchor == null)
        {
            return;
        }

        Vector3 dragDelta = PlayerInput.PointerDrag;

        if (dragDelta.magnitude > 0f)
        {
            Vector3 targetDelta = (dragDelta * controllingSpeed * ESTime.arkDeltaTime);
            if (targetDelta.magnitude > maxSpeed * ESTime.arkDeltaTime)
            {
                targetDelta = targetDelta.normalized * maxSpeed * ESTime.arkDeltaTime;
            }

            controllingTransform.position = controllingTransform.position + targetDelta;
        }

        ArkAnchor arkAnchor = ArkConnector.ActiveAnchor;
        if ((controllingTransform.position - arkAnchor.AnchorPosition).magnitude > arkAnchor.IncapsulateRadius)
        {
            controllingTransform.position = arkAnchor.AnchorPosition +
                (controllingTransform.position - arkAnchor.AnchorPosition).normalized * arkAnchor.IncapsulateRadius;
        }

        UpdateRenderers();
    }

    private void UpdateRenderers()
    {
        float targetRadialMultiplier = PlayerInput.MainFirePressed ? -psRadialPower : 0f;

        for (int i = 0; i < psRenderers.Length; i++)
        {
            ParticleSystem ps = psRenderers[i];

            var velocityOverLifetime = ps.velocityOverLifetime;

            velocityOverLifetime.radialMultiplier = targetRadialMultiplier;
        }
    }
}
