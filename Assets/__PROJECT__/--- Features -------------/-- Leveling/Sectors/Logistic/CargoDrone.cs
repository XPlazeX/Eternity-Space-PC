using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CargoDrone : MonoBehaviour
{
    private enum DeliveryState { Idle, FlyingToCargo, FlyingToPort, ReturningToPort }

    [Header("Delivery")]
    [SerializeField] private CargoPort _servicingPort;
    [SerializeField] private Transform _cargoMountPoint;

    [Header("Movement")]
    [SerializeField, Min(0.01f)] private float _maxSpeed = 5f;
    [SerializeField, Min(0.01f)] private float _approachingDistance = 3f;
    [SerializeField, Min(0f)] private float _rotationSpeed = 180f;
    [SerializeField, Min(0.001f)] private float _waypointTolerance = 0.05f;
    [SerializeField, Range(0.01f, 10f)] private float _dockingAngleTolerance = 1f;

    [Header("Events")]
    [SerializeField] private UnityEvent _deliveryCompleted;

    private readonly List<Vector3> _route = new List<Vector3>();
    private Cargo _targetCargo;
    private DeliveryState _state;
    private int _routePointIndex;
    private float _currentSpeed;
    private float _previousWaypointDistance = float.MaxValue;
    private bool _wasGettingCloser;
    private bool _cargoWasManipulating;

    public CargoPort ServicingPort => _servicingPort;
    public Cargo TargetCargo => _targetCargo;
    public bool IsDelivering => _state != DeliveryState.Idle;
    public UnityEvent DeliveryCompleted => _deliveryCompleted;

    void Update()
    {
        if (_state == DeliveryState.Idle)
            return;

        if (_servicingPort == null)
        {
            CancelDelivery();
            return;
        }

        if (_targetCargo == null && _state != DeliveryState.ReturningToPort)
        {
            HandleLostCargo();
            return;
        }

        MoveAlongRoute();
    }

    private void HandleLostCargo()
    {
        UnlockCargoManipulation();
        _targetCargo = null;
        Cargo replacementCargo = FindNearestAvailableCargo();

        if (replacementCargo != null)
        {
            StartFlyingToCargo(replacementCargo);
            return;
        }

        _state = DeliveryState.ReturningToPort;
        BuildRoute(_servicingPort.transform.position);
    }

    public bool RequestDelivery()
    {
        if (IsDelivering || _servicingPort == null || _servicingPort.HasPortedCargo)
            return false;

        Cargo nearestCargo = FindNearestAvailableCargo();
        if (nearestCargo == null)
            return false;

        StartFlyingToCargo(nearestCargo);
        return true;
    }

    private Cargo FindNearestAvailableCargo()
    {
        Cargo[] cargos = FindObjectsByType<Cargo>(FindObjectsSortMode.None);
        float minSqrDistance = float.MaxValue;
        Cargo nearestCargo = null;

        for (int i = 0; i < cargos.Length; i++)
        {
            Cargo cargo = cargos[i];
            if (cargo.IsPorted || cargo.IsReserved || cargo.CargoID != _servicingPort.PortingCargoID)
                continue;

            float sqrDistance = (transform.position - cargo.transform.position).sqrMagnitude;
            if (sqrDistance < minSqrDistance)
            {
                minSqrDistance = sqrDistance;
                nearestCargo = cargo;
            }
        }

        return nearestCargo;
    }

    private void StartFlyingToCargo(Cargo cargo)
    {
        _targetCargo = cargo;
        _targetCargo.Reserve();
        _state = DeliveryState.FlyingToCargo;
        BuildRoute(_targetCargo.transform.position);
    }

    private void BuildRoute(Vector3 destination)
    {
        _route.Clear();
        _routePointIndex = 0;
        _currentSpeed = 0f;
        ResetWaypointTracking();

        _CargoNavigationPoint[] navigationPoints =
            FindObjectsByType<_CargoNavigationPoint>(FindObjectsSortMode.None);
        List<_CargoNavigationPoint> unusedPoints = new List<_CargoNavigationPoint>(navigationPoints);
        Vector3 routePosition = transform.position;

        while (unusedPoints.Count > 0)
        {
            float destinationSqrDistance = (destination - routePosition).sqrMagnitude;
            float nearestSqrDistance = float.MaxValue;
            int nearestIndex = -1;

            for (int i = 0; i < unusedPoints.Count; i++)
            {
                float sqrDistance = (unusedPoints[i].transform.position - routePosition).sqrMagnitude;
                if (sqrDistance < nearestSqrDistance)
                {
                    nearestSqrDistance = sqrDistance;
                    nearestIndex = i;
                }
            }

            if (nearestIndex < 0 || nearestSqrDistance >= destinationSqrDistance)
                break;

            routePosition = unusedPoints[nearestIndex].transform.position;
            _route.Add(routePosition);
            unusedPoints.RemoveAt(nearestIndex);
        }

        _route.Add(destination);
    }

    private void MoveAlongRoute()
    {
        if (_routePointIndex >= _route.Count)
        {
            ArriveAtDestination();
            return;
        }

        Vector3 waypoint = GetRoutePoint(_routePointIndex);
        Vector3 toWaypoint = waypoint - transform.position;
        float distanceToWaypoint = toWaypoint.magnitude;

        if (distanceToWaypoint <= _waypointTolerance)
        {
            transform.position = waypoint;
            ResetWaypointTracking();
            if (_routePointIndex == _route.Count - 1)
            {
                WaitForDockingRotation();
                return;
            }

            _routePointIndex++;
            return;
        }

        float acceleration = _maxSpeed * _maxSpeed / (2f * _approachingDistance);
        float remainingDistance = GetRemainingRouteDistance();
        float brakingSpeed = Mathf.Sqrt(2f * acceleration * remainingDistance);
        float desiredSpeed = Mathf.Min(_maxSpeed, brakingSpeed);
        _currentSpeed = Mathf.MoveTowards(_currentSpeed, desiredSpeed, acceleration * ESTime.worldDeltaTime);

        bool isFinalApproach =
            _routePointIndex == _route.Count - 1 && distanceToWaypoint <= _approachingDistance;
        Vector3 directionToWaypoint = toWaypoint / distanceToWaypoint;
        if (!isFinalApproach && HasMissedWaypoint(distanceToWaypoint))
        {
            _routePointIndex++;
            ResetWaypointTracking();
            return;
        }
        RotateDrone(directionToWaypoint, isFinalApproach);

        float movement = _currentSpeed * ESTime.worldDeltaTime;
        Vector3 previousPosition = transform.position;
        Vector3 movementDirection = isFinalApproach ? directionToWaypoint : transform.up;
        transform.position += movementDirection * Mathf.Min(movement, distanceToWaypoint);

        // A fast drone can cross the waypoint's capture radius between two frames.
        if (DistanceToSegment(waypoint, previousPosition, transform.position) <= _waypointTolerance)
        {
            transform.position = waypoint;
            if (_routePointIndex == _route.Count - 1)
            {
                _currentSpeed = 0f;
                ResetWaypointTracking();
                return;
            }

            _routePointIndex++;
            ResetWaypointTracking();
        }
    }

    private void RotateDrone(Vector3 movementDirection, bool isFinalApproach)
    {
        Vector3 targetUp = isFinalApproach
            ? GetDestinationUp()
            : movementDirection;
        Quaternion targetRotation = GetZRotation(targetUp);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            _rotationSpeed * ESTime.worldDeltaTime);
    }

    private float GetRemainingRouteDistance()
    {
        float distance = Vector3.Distance(transform.position, GetRoutePoint(_routePointIndex));
        for (int i = _routePointIndex; i < _route.Count - 1; i++)
            distance += Vector3.Distance(GetRoutePoint(i), GetRoutePoint(i + 1));
        return distance;
    }

    private Vector3 GetRoutePoint(int index)
    {
        if (index != _route.Count - 1)
            return _route[index];

        if (_state == DeliveryState.FlyingToCargo && _targetCargo != null)
            return _targetCargo.transform.position;

        return _servicingPort != null ? _servicingPort.transform.position : _route[index];
    }

    private static float DistanceToSegment(Vector3 point, Vector3 segmentStart, Vector3 segmentEnd)
    {
        Vector3 segment = segmentEnd - segmentStart;
        float sqrLength = segment.sqrMagnitude;
        if (sqrLength <= Mathf.Epsilon)
            return Vector3.Distance(point, segmentStart);

        float t = Mathf.Clamp01(Vector3.Dot(point - segmentStart, segment) / sqrLength);
        return Vector3.Distance(point, segmentStart + segment * t);
    }

    private bool HasMissedWaypoint(float distanceToWaypoint)
    {
        const float distanceEpsilon = 0.0001f;

        if (distanceToWaypoint < _previousWaypointDistance - distanceEpsilon)
            _wasGettingCloser = true;
        else if (_wasGettingCloser &&
                 distanceToWaypoint > _previousWaypointDistance + distanceEpsilon)
        {
            return true;
        }

        _previousWaypointDistance = distanceToWaypoint;
        return false;
    }

    private void ResetWaypointTracking()
    {
        _previousWaypointDistance = float.MaxValue;
        _wasGettingCloser = false;
    }

    private void WaitForDockingRotation()
    {
        _currentSpeed = 0f;
        Quaternion targetRotation = GetZRotation(GetDestinationUp());
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation, targetRotation, _rotationSpeed * ESTime.worldDeltaTime);

        if (Quaternion.Angle(transform.rotation, targetRotation) <= _dockingAngleTolerance)
            ArriveAtDestination();
    }

    private void ArriveAtDestination()
    {
        _currentSpeed = 0f;

        if (_state == DeliveryState.FlyingToCargo)
        {
            if (_targetCargo == null)
            {
                HandleLostCargo();
                return;
            }

            if (Vector3.Distance(transform.position, _targetCargo.transform.position) > _waypointTolerance)
            {
                BuildRoute(_targetCargo.transform.position);
                return;
            }

            AlignUpWithDestination();
            Transform mountPoint = _cargoMountPoint != null ? _cargoMountPoint : transform;
            _targetCargo.transform.SetParent(mountPoint, true);
            LockCargoManipulation();
            _state = DeliveryState.FlyingToPort;
            BuildRoute(_servicingPort.transform.position);
            return;
        }

        if (_state == DeliveryState.ReturningToPort)
        {
            AlignUpWithDestination();
            FinishEmptyReturn();
            return;
        }

        if (_targetCargo == null)
        {
            HandleLostCargo();
            return;
        }

        AlignUpWithDestination();
        Cargo deliveredCargo = _targetCargo;
        UnlockCargoManipulation();
        _servicingPort.PortCargo(deliveredCargo);
        deliveredCargo.Unreserve();

        _targetCargo = null;
        _route.Clear();
        _routePointIndex = 0;
        _state = DeliveryState.Idle;
        _deliveryCompleted?.Invoke();
    }

    private void FinishEmptyReturn()
    {
        _targetCargo = null;
        _route.Clear();
        _routePointIndex = 0;
        _currentSpeed = 0f;
        _state = DeliveryState.Idle;
    }

    private void AlignUpWithDestination()
    {
        transform.rotation = GetZRotation(GetDestinationUp());
    }

    private void LockCargoManipulation()
    {
        ManipulatingBody manipulatingBody = _targetCargo.GetComponent<ManipulatingBody>();
        if (manipulatingBody == null || manipulatingBody.IsLocked)
            return;

        manipulatingBody.Lock();
        _cargoWasManipulating = true;
    }

    private void UnlockCargoManipulation()
    {
        if (!_cargoWasManipulating)
            return;

        if (_targetCargo != null)
        {
            ManipulatingBody manipulatingBody = _targetCargo.GetComponent<ManipulatingBody>();
            if (manipulatingBody != null)
                manipulatingBody.Unlock();
        }

        _cargoWasManipulating = false;
    }

    private Vector3 GetDestinationUp()
    {
        return _state == DeliveryState.FlyingToCargo
            ? _targetCargo.transform.up
            : _servicingPort.transform.up;
    }

    private static Quaternion GetZRotation(Vector3 upDirection)
    {
        // The drone is a 2D object: its local up follows the route while X/Y tilt stays zero.
        float zAngle = Mathf.Atan2(upDirection.y, upDirection.x) * Mathf.Rad2Deg - 90f;
        return Quaternion.Euler(0f, 0f, zAngle);
    }

    private void CancelDelivery()
    {
        UnlockCargoManipulation();

        if (_targetCargo != null)
            _targetCargo.Unreserve();

        _targetCargo = null;
        _route.Clear();
        _routePointIndex = 0;
        _currentSpeed = 0f;
        ResetWaypointTracking();
        _state = DeliveryState.Idle;
    }

    void OnDestroy()
    {
        UnlockCargoManipulation();

        if (_targetCargo != null)
            _targetCargo.Unreserve();
    }

    void OnDrawGizmosSelected()
    {
        if (_route.Count == 0 || _routePointIndex >= _route.Count)
            return;

        Gizmos.color = Color.cyan;
        Vector3 previousPoint = transform.position;
        for (int i = _routePointIndex; i < _route.Count; i++)
        {
            Vector3 routePoint = GetRoutePoint(i);
            Gizmos.DrawLine(previousPoint, routePoint);
            Gizmos.DrawWireSphere(routePoint, 0.15f);
            previousPoint = routePoint;
        }
    }
}
