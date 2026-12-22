using UnityEngine;

public class TrainVagon : MonoBehaviour
{
    [Tooltip("Coupling on the train or on the wagon directly in front of this one.")]
    [SerializeField] private Transform _coupling;
    [SerializeField, Min(0f)] private float _distanceFromCoupling = 1f;
    [SerializeField, Min(0.01f)] private float _rotationSmoothTime = 0.15f;
    [SerializeField, Min(0)] private int observingRailSegmentIndex;

    private RailwayPath _path;

    public void SetRailway(RailwayPath path)
    {
        _path = path;
        ApplyPose(true);
    }

    void LateUpdate()
    {
        ApplyPose(false);
    }

    private void ApplyPose(bool applyRotationImmediately)
    {
        if (_path == null || _coupling == null || _path.Length <= Mathf.Epsilon)
            return;

        float wagonDistance = _path.GetClosestDistance(_coupling.position) - _distanceFromCoupling;
        wagonDistance = _path.IsLoop
            ? Mathf.Repeat(wagonDistance, _path.Length)
            : Mathf.Max(0f, wagonDistance);

        _path.Evaluate(
            wagonDistance,
            out Vector3 position,
            out Vector3 direction,
            observingRailSegmentIndex);
        transform.position = position;
        if (direction.sqrMagnitude > Mathf.Epsilon)
        {
            Quaternion targetRotation = Quaternion.FromToRotation(Vector3.up, direction);
            if (applyRotationImmediately)
            {
                transform.rotation = targetRotation;
            }
            else
            {
                float lerpFactor = 1f - Mathf.Exp(-ESTime.worldDeltaTime / _rotationSmoothTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, lerpFactor);
            }
        }
    }
}
