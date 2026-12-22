using UnityEngine;

public class Train : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] private float _targetSpeed = 5f;
    [SerializeField, Min(0.01f)] private float _acceleration = 2f;
    [SerializeField, Min(0.01f)] private float _braking = 3f;
    [SerializeField, Min(0.01f)] private float _brakingSmoothTime = 0.5f;
    [SerializeField, Min(0.01f)] private float _rotationSmoothTime = 0.15f;
    [SerializeField, Min(0)] private int observingRailSegmentIndex;
    [SerializeField, Min(0f)] private float _stopTolerance = 0.02f;

    private RailwayPath _path;
    private RailwayStop _nextStop;
    private float _distanceAlongPath;
    private float _distanceToStop;
    private float _currentSpeed;

    public float CurrentSpeed => _currentSpeed;
    public RailwayStop NextStop => _nextStop;

    public void SetRailway(RailwayPath path, RailwayStop firstStop)
    {
        _path = path;
        _distanceAlongPath = _path != null
            ? _path.GetClosestDistance(firstStop != null ? firstStop.transform.position : transform.position)
            : 0f;
        _currentSpeed = 0f;
        SetNextStop(firstStop, false);
        ApplyPose(true);
    }

    void Update()
    {
        if (_path == null || _path.Length <= Mathf.Epsilon || _nextStop == null)
            return;

        float deltaTime = ESTime.worldDeltaTime;
        if (deltaTime <= 0f)
            return;

        bool mustStop = !_nextStop.CanGo;
        float desiredSpeed = _targetSpeed;
        if (mustStop)
        {
            // Start a little earlier to compensate for the intentionally soft,
            // lerp-like response of the speed itself.
            float smoothingDistance = _currentSpeed * _brakingSmoothTime;
            float brakingDistance = Mathf.Max(0f, _distanceToStop - smoothingDistance);
            desiredSpeed = Mathf.Min(_targetSpeed, Mathf.Sqrt(2f * _braking * brakingDistance));

            float lerpFactor = 1f - Mathf.Exp(-deltaTime / _brakingSmoothTime);
            _currentSpeed = Mathf.Lerp(_currentSpeed, desiredSpeed, lerpFactor);
        }
        else
        {
            _currentSpeed = Mathf.MoveTowards(
                _currentSpeed, _targetSpeed, _acceleration * deltaTime);
        }

        float movement = _currentSpeed * deltaTime;
        if (mustStop && _distanceToStop <= _stopTolerance &&
            movement <= _distanceToStop + _stopTolerance)
        {
            _distanceAlongPath = _path.MoveDistance(_distanceAlongPath, _distanceToStop);
            _distanceToStop = 0f;
            _currentSpeed = 0f;
            ApplyPose(false);
            return;
        }

        MoveForward(movement);
        ApplyPose(false);
    }

    private void MoveForward(float movement)
    {
        float remainingMovement = movement;
        int guard = 0;

        while (remainingMovement > _distanceToStop + _stopTolerance && guard++ < 100)
        {
            remainingMovement -= _distanceToStop;
            _distanceAlongPath = _path.MoveDistance(_distanceAlongPath, _distanceToStop);

            RailwayStop followingStop = _nextStop.NextStop;
            if (followingStop == null)
            {
                _currentSpeed = 0f;
                return;
            }

            SetNextStop(followingStop, true);
        }

        _distanceAlongPath = _path.MoveDistance(_distanceAlongPath, remainingMovement);
        _distanceToStop = Mathf.Max(0f, _distanceToStop - remainingMovement);
    }

    private void SetNextStop(RailwayStop stop, bool requireForwardLap)
    {
        _nextStop = stop;
        if (_path == null || stop == null)
        {
            _distanceToStop = 0f;
            return;
        }

        float stopDistance = _path.GetClosestDistance(stop.transform.position);
        _distanceToStop = _path.GetForwardDistance(_distanceAlongPath, stopDistance);

        if (requireForwardLap && _path.IsLoop && _distanceToStop <= _stopTolerance)
            _distanceToStop = _path.Length;
    }

    private void ApplyPose(bool applyRotationImmediately)
    {
        if (_path == null)
            return;

        _path.Evaluate(
            _distanceAlongPath,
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
