using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CargoManipulator : MonoBehaviour
{
    private enum ManipulatorState
    {
        Idle, WaitingForCargo, MovingToCargo, LoadingCargo,
        MovingToPort, ReleasingCargo, ParkingWithCargo, ReturningToDock
    }

    [Header("Delivery")]
    [SerializeField] private CargoPort servicingPort;
    [SerializeField] private Transform manipulatorTransform;
    [SerializeField] private Transform dockingTransform;
    [SerializeField] private bool alwaysServicing;
    [SerializeField, Min(0f)] private float loadingTime = 0.5f;

    [Header("Movement")]
    [SerializeField, Min(0.01f)] private float manipulatorMaxRadius = 4f;
    [SerializeField, Min(0f)] private float manipulatorAvoidanceRadius = 0.5f;
    [SerializeField, Min(0.01f)] private float movementSpeed = 2f;
    [SerializeField, Min(0.001f)] private float destinationTolerance = 0.02f;
    [SerializeField, Min(0.001f)] private float cargoFollowTolerance = 0.05f;
    [SerializeField, Range(2, 64)] private int arcSegments = 16;

    [Header("Events")]
    [SerializeField] private UnityEvent loadStarted;
    [SerializeField] private UnityEvent loadingReleasing;
    [SerializeField] private UnityEvent loadReleaseStarted;
    [SerializeField] private UnityEvent _deliveryCompleted;

    private readonly List<Vector3> _path = new List<Vector3>();
    private ManipulatorState _state;
    private Cargo _targetCargo;
    private int _pathPointIndex;
    private float _loadingTimer;
    private bool _requestActive;
    private Vector3 _defaultDockPosition;
    private Vector3 _cargoLocalPosition;

    public CargoPort ServicingPort => servicingPort;
    public Cargo TargetCargo => _targetCargo;
    public bool IsServicing => _requestActive || _targetCargo != null;
    public UnityEvent LoadStarted => loadStarted;
    public UnityEvent LoadingReleasing => loadingReleasing;
    public UnityEvent LoadReleaseStarted => loadReleaseStarted;
    public UnityEvent DeliveryCompleted => _deliveryCompleted;

    void Awake()
    {
        if (manipulatorTransform == null)
            manipulatorTransform = transform;
        _defaultDockPosition = manipulatorTransform.position;
    }

    void Start()
    {
        ReturnToDock();
    }

    void Update()
    {
        if (manipulatorTransform == null)
            return;

        if (servicingPort == null)
        {
            CancelDelivery();
            MoveToDockIfNeeded();
            return;
        }

        if (alwaysServicing && !servicingPort.HasPortedCargo)
            _requestActive = true;

        switch (_state)
        {
            case ManipulatorState.Idle:
                if (_requestActive && !servicingPort.HasPortedCargo)
                    _state = ManipulatorState.WaitingForCargo;
                else
                    MoveToDockIfNeeded();
                break;
            case ManipulatorState.WaitingForCargo:
                if (servicingPort.HasPortedCargo)
                {
                    FinishRequest();
                    ReturnToDock();
                    break;
                }
                Cargo cargo = FindNearestAvailableCargo();
                if (cargo != null)
                    StartMovingToCargo(cargo);
                else
                    MoveToDockIfNeeded();
                break;
            case ManipulatorState.MovingToCargo:
                if (_targetCargo == null)
                    LoseCargoAndWait();
                else if (!IsInsideWorkingRadius(_targetCargo.transform.position))
                    AbandonCargoOutsideRadius();
                else if (FollowTargetCargo())
                    BeginLoading();
                break;
            case ManipulatorState.LoadingCargo:
                if (_targetCargo == null)
                    LoseCargoAndWait();
                else if (!IsInsideWorkingRadius(_targetCargo.transform.position))
                    AbandonCargoOutsideRadius();
                else if (!IsAt(_targetCargo.transform.position))
                {
                    loadingReleasing?.Invoke();
                    _state = ManipulatorState.MovingToCargo;
                    BuildArcPath(_targetCargo.transform.position);
                }
                else if (TickTimer())
                    PickUpCargo();
                break;
            case ManipulatorState.MovingToPort:
                if (_targetCargo == null)
                    LoseCargoAndWait();
                else if (!IsInsideWorkingRadius(servicingPort.transform.position))
                    StartParkingWithCargo();
                else
                {
                    bool arrived = MoveAlongPath();
                    if (!CargoFollowsManipulator())
                        RetryLoadingAfterLostGrip();
                    else if (arrived)
                        BeginRelease();
                }
                break;
            case ManipulatorState.ReleasingCargo:
                if (_targetCargo == null)
                    LoseCargoAndWait();
                else if (!IsInsideWorkingRadius(servicingPort.transform.position))
                    StartParkingWithCargo();
                else if (!CargoFollowsManipulator())
                    RetryLoadingAfterLostGrip();
                else if (TickTimer())
                    ReleaseCargo();
                break;
            case ManipulatorState.ParkingWithCargo:
                if (_targetCargo == null)
                    LoseCargoAndWait();
                else if (!CargoFollowsManipulator())
                    RetryLoadingAfterLostGrip();
                else if (IsInsideWorkingRadius(servicingPort.transform.position))
                    StartMovingToPort();
                else
                    MoveAlongPath();
                break;
            case ManipulatorState.ReturningToDock:
                if (_requestActive && !servicingPort.HasPortedCargo)
                    _state = ManipulatorState.WaitingForCargo;
                else if (MoveAlongPath())
                    _state = ManipulatorState.Idle;
                break;
        }
    }

    public bool RequestDelivery()
    {
        if (servicingPort == null || servicingPort.HasPortedCargo || _requestActive)
            return false;

        _requestActive = true;
        if (_state == ManipulatorState.Idle || _state == ManipulatorState.ReturningToDock)
            _state = ManipulatorState.WaitingForCargo;
        return true;
    }

    private Cargo FindNearestAvailableCargo()
    {
        Cargo[] cargos = FindObjectsByType<Cargo>(FindObjectsSortMode.None);
        Cargo nearestCargo = null;
        float nearestSqrDistance = float.MaxValue;
        float maxSqrDistance = manipulatorMaxRadius * manipulatorMaxRadius;

        for (int i = 0; i < cargos.Length; i++)
        {
            Cargo cargo = cargos[i];
            if (cargo == null || cargo.IsReserved || cargo.CargoID != servicingPort.PortingCargoID)
                continue;

            if ((cargo.transform.position - transform.position).sqrMagnitude > maxSqrDistance)
                continue;

            float sqrDistance = (cargo.transform.position - manipulatorTransform.position).sqrMagnitude;
            if (sqrDistance < nearestSqrDistance)
            {
                nearestSqrDistance = sqrDistance;
                nearestCargo = cargo;
            }
        }

        return nearestCargo;
    }

    private void StartMovingToCargo(Cargo cargo)
    {
        _targetCargo = cargo;
        if (_targetCargo.CurrentPort != null)
            _targetCargo.CurrentPort.TakeCargo();
        _targetCargo.Reserve();
        _state = ManipulatorState.MovingToCargo;
        BuildArcPath(_targetCargo.transform.position);
    }

    private void BeginLoading()
    {
        if (!IsAt(_targetCargo.transform.position))
        {
            BuildArcPath(_targetCargo.transform.position);
            return;
        }
        _state = ManipulatorState.LoadingCargo;
        _loadingTimer = loadingTime;
        loadStarted?.Invoke();
    }

    private void PickUpCargo()
    {
        if (!IsAt(_targetCargo.transform.position))
        {
            _state = ManipulatorState.MovingToCargo;
            BuildArcPath(_targetCargo.transform.position);
            return;
        }

        _targetCargo.transform.SetParent(manipulatorTransform, true);
        _cargoLocalPosition = _targetCargo.transform.localPosition;
        if (IsInsideWorkingRadius(servicingPort.transform.position))
            StartMovingToPort();
        else
            StartParkingWithCargo();
    }

    private void StartMovingToPort()
    {
        _state = ManipulatorState.MovingToPort;
        BuildArcPath(servicingPort.transform.position);
    }

    private void StartParkingWithCargo()
    {
        _state = ManipulatorState.ParkingWithCargo;
        BuildArcPath(GetDockPosition());
    }

    private bool CargoFollowsManipulator()
    {
        Vector3 expectedPosition = manipulatorTransform.TransformPoint(_cargoLocalPosition);
        return Vector3.Distance(_targetCargo.transform.position, expectedPosition) <= cargoFollowTolerance;
    }

    private void RetryLoadingAfterLostGrip()
    {
        loadingReleasing?.Invoke();
        _targetCargo.transform.SetParent(null, true);

        if (!IsInsideWorkingRadius(_targetCargo.transform.position))
        {
            AbandonCargoOutsideRadius();
            return;
        }

        _state = ManipulatorState.MovingToCargo;
        BuildArcPath(_targetCargo.transform.position);
    }

    private void AbandonCargoOutsideRadius()
    {
        if (_targetCargo != null)
        {
            if (_targetCargo.transform.parent == manipulatorTransform)
                _targetCargo.transform.SetParent(null, true);
            _targetCargo.Unreserve();
        }

        _targetCargo = null;
        ReturnToDock();
    }

    private void BeginRelease()
    {
        if (!IsAt(servicingPort.transform.position))
        {
            BuildArcPath(servicingPort.transform.position);
            return;
        }
        _state = ManipulatorState.ReleasingCargo;
        _loadingTimer = loadingTime;
        loadReleaseStarted?.Invoke();
    }

    private void ReleaseCargo()
    {
        Cargo deliveredCargo = _targetCargo;
        servicingPort.PortCargo(deliveredCargo);
        _targetCargo = null;
        FinishRequest();
        _deliveryCompleted?.Invoke();
        ReturnToDock();
    }

    private bool TickTimer()
    {
        _loadingTimer -= ESTime.worldDeltaTime;
        return _loadingTimer <= 0f;
    }

    private bool FollowTargetCargo()
    {
        // Cargo can be moved by the player's manipulator while we are approaching it.
        // Rebuilding from the current position keeps the arc aimed at its live position.
        BuildArcPath(_targetCargo.transform.position);
        return MoveAlongPath();
    }

    private void BuildArcPath(Vector3 destination)
    {
        _path.Clear();
        _pathPointIndex = 0;
        Vector3 center = transform.position;
        Vector3 startOffset = ClampToWorkingRadius(manipulatorTransform.position - center);
        Vector3 endOffset = ClampToWorkingRadius(destination - center);
        Vector3 startDirection = GetSafeDirection(startOffset, Vector3.up);
        Vector3 endDirection = GetSafeDirection(endOffset, startDirection);
        float angle = Vector3.Angle(startDirection, endDirection);
        int segmentCount = Mathf.Max(1, Mathf.CeilToInt(arcSegments * angle / 180f));

        for (int i = 1; i <= segmentCount; i++)
        {
            float t = i / (float)segmentCount;
            Vector3 direction = SlerpDirection(startDirection, endDirection, t);
            float radius = Mathf.Lerp(startOffset.magnitude, endOffset.magnitude, t);
            _path.Add(center + direction * radius);
        }
    }

    private bool MoveAlongPath()
    {
        if (_pathPointIndex >= _path.Count)
            return true;

        Vector3 point = _path[_pathPointIndex];
        manipulatorTransform.position = Vector3.MoveTowards(
            manipulatorTransform.position, point, movementSpeed * ESTime.worldDeltaTime);
        manipulatorTransform.position = transform.position + ClampToWorkingRadius(
            manipulatorTransform.position - transform.position);
        if (Vector3.Distance(manipulatorTransform.position, point) <= destinationTolerance)
        {
            manipulatorTransform.position = point;
            _pathPointIndex++;
        }
        return _pathPointIndex >= _path.Count;
    }

    private Vector3 ClampToWorkingRadius(Vector3 offset)
    {
        float minRadius = Mathf.Min(manipulatorAvoidanceRadius, manipulatorMaxRadius);
        float radius = Mathf.Clamp(offset.magnitude, minRadius, manipulatorMaxRadius);
        return GetSafeDirection(offset, Vector3.up) * radius;
    }

    private static Vector3 GetSafeDirection(Vector3 vector, Vector3 fallback)
    {
        if (vector.sqrMagnitude > 0.000001f)
            return vector.normalized;
        return fallback.sqrMagnitude > 0.000001f ? fallback.normalized : Vector3.up;
    }

    private static Vector3 SlerpDirection(Vector3 from, Vector3 to, float t)
    {
        float dot = Mathf.Clamp(Vector3.Dot(from, to), -1f, 1f);
        if (dot > -0.9999f)
            return Vector3.Slerp(from, to, t).normalized;

        Vector3 axis = Vector3.Cross(from, Vector3.forward);
        if (axis.sqrMagnitude < 0.000001f)
            axis = Vector3.Cross(from, Vector3.up);
        return (Quaternion.AngleAxis(180f * t, axis.normalized) * from).normalized;
    }

    private bool IsAt(Vector3 position)
    {
        return Vector3.Distance(manipulatorTransform.position, position) <= destinationTolerance;
    }

    private bool IsInsideWorkingRadius(Vector3 position)
    {
        return (position - transform.position).sqrMagnitude <=
               manipulatorMaxRadius * manipulatorMaxRadius;
    }

    private void MoveToDockIfNeeded()
    {
        if (IsAt(GetDockPosition()))
            return;
        if (_state != ManipulatorState.ReturningToDock)
            ReturnToDock();
        MoveAlongPath();
    }

    private void ReturnToDock()
    {
        _state = ManipulatorState.ReturningToDock;
        BuildArcPath(GetDockPosition());
    }

    private Vector3 GetDockPosition()
    {
        return dockingTransform != null ? dockingTransform.position : _defaultDockPosition;
    }

    private void FinishRequest()
    {
        if (!alwaysServicing)
            _requestActive = false;
    }

    private void LoseCargoAndWait()
    {
        _targetCargo = null;
        _state = ManipulatorState.WaitingForCargo;
    }

    private void CancelDelivery()
    {
        if (_targetCargo != null)
            _targetCargo.Unreserve();
        _targetCargo = null;
        _requestActive = false;
    }

    void OnDisable()
    {
        if (_targetCargo != null)
            _targetCargo.Unreserve();
    }

    void OnValidate()
    {
        manipulatorMaxRadius = Mathf.Max(0.01f, manipulatorMaxRadius);
        manipulatorAvoidanceRadius = Mathf.Clamp(manipulatorAvoidanceRadius, 0f, manipulatorMaxRadius);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, manipulatorMaxRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, manipulatorAvoidanceRadius);
        if (manipulatorTransform == null || _pathPointIndex >= _path.Count)
            return;

        Gizmos.color = Color.yellow;
        Vector3 previous = manipulatorTransform.position;
        for (int i = _pathPointIndex; i < _path.Count; i++)
        {
            Gizmos.DrawLine(previous, _path[i]);
            previous = _path[i];
        }
    }
}
