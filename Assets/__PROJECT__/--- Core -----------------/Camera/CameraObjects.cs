using UnityEngine;

[AddComponentMenu("Camera/Camera Objects")]
public class CameraObjects : MonoBehaviour
{
    private const float MIN_CAMERA_SCALE = 0.0001f;

    private Camera _camera;
    private Transform cameraTransform;

    [Header("Ближе - Основной слой - Дальше")]
    [Range(-1f, 1f)]
    public float paralaxSpeed;

    [SerializeField] private bool _notChangeScale = false;
    [SerializeField] private Camera customCamera;
    [SerializeField] private bool recalculatePositions;

    private Vector3 _defaultPosition;
    private Vector3 _scenePosition;
    private Vector3 _defaultSize;
    private Vector3 _baseCameraPosition;
    private Quaternion _baseCameraRotation;
    private float _baseCameraScale = 1f;
    private float _cameraScale = 1f;
    private Vector3 _parallaxCameraPosition;

    private Vector3 _lastAppliedPosition;
    private bool _hasAppliedState;
    private Vector3 _lastMovedCameraPosition;
    private float _lastScale = 1f;

    public float LocalParallaxMultiplier { get; private set; } = 1f;

    void Awake()
    {
        CacheDefaultState();

        if (recalculatePositions)
            CalculatePositionForPlayer(FindAnyObjectByType<InitialSpawnPoint>().transform.position);
    }

    /// <summary>
    /// Смещает объект относительно стартовой позиции камеры так, чтобы
    /// при достижении позиции объекта он оказался там, где размещён в сцене.
    /// </summary>
    public void CalculatePositionForPlayer(Vector3 cameraPosition)
    {
        if (cameraTransform == null)
            CacheDefaultState();

        if (cameraTransform == null)
            return;

        _cameraScale = Mathf.Max(_camera.orthographicSize, MIN_CAMERA_SCALE);
        LocalParallaxMultiplier = paralaxSpeed;
        Vector3 calculatedPosition = Vector3.LerpUnclamped(
            _scenePosition,
            (Vector3)SceneStatics.FlatVector(cameraPosition),
            paralaxSpeed
        );

        // Debug.Log(
        //     $"Player: {Player.Position}, " +
        //     $"Camera: {cameraTransform.position}, " +
        //     $"Scene: {_scenePosition}, " +
        //     $"Object: {transform.position}, " +
        //     $"Parallax: {LocalParallaxMultiplier}, " +
        //     $"Camera scale: {_cameraScale}, Base scale: {_baseCameraScale}"
        // );
        transform.position = calculatedPosition;
        _defaultPosition = calculatedPosition;
        _baseCameraPosition = (Vector3)SceneStatics.FlatVector(cameraPosition);
        _parallaxCameraPosition = _baseCameraPosition;
        _lastAppliedPosition = calculatedPosition;
        _lastMovedCameraPosition = (Vector3)SceneStatics.FlatVector(cameraPosition);
        _hasAppliedState = true;
    }

    private void OnEnable() {
        if (cameraTransform == null)
            CacheDefaultState();

        CameraController.Moved += OnMoved;
        CameraController.ScaleChanged += ChangeScale;
        CameraController.Teleported += OnCameraTeleported;
    }

    void OnDisable()
    {
        CameraController.Moved -= OnMoved;
        CameraController.ScaleChanged -= ChangeScale;
        CameraController.Teleported -= OnCameraTeleported;
    }

    void OnMoved(){
        ApplyCameraState();
    }

    void OnCameraTeleported(Vector3 position)
    {
        // if (recalculatePositions)
        //     CalculatePositionForPlayer(position);
    }

    private void ChangeScale(float oldScale, float newScale)
    {
        _cameraScale = Mathf.Max(_camera.orthographicSize, MIN_CAMERA_SCALE);
        ApplyCameraState();
    }

    private void CacheDefaultState()
    {
        Camera mainCamera = CameraController.instance.ControllingCamera;
        if (customCamera != null)
        {
            mainCamera = customCamera;
        } 

        if (mainCamera == null)
            return;

        _camera = mainCamera;
        cameraTransform = mainCamera.transform;
        _defaultPosition = transform.position;
        _scenePosition = transform.position;
        _defaultSize = transform.localScale;
        _baseCameraPosition = cameraTransform.position;
        _parallaxCameraPosition = cameraTransform.position;
        _baseCameraRotation = cameraTransform.rotation;
        _baseCameraScale = Mathf.Max(mainCamera.orthographicSize, MIN_CAMERA_SCALE);
        _cameraScale = _baseCameraScale;
        LocalParallaxMultiplier = paralaxSpeed;
        _lastAppliedPosition = transform.position;
        _hasAppliedState = true;
        _lastScale = transform.localScale.x;
        _lastMovedCameraPosition = cameraTransform.position;
    }

    private void ApplyCameraState()
    {
        if (cameraTransform == null)
            return;

        if (_hasAppliedState)
        {
            Vector3 externalDelta = transform.position - _lastAppliedPosition;
            _defaultPosition += externalDelta;
        }

        Vector3 cameraDelta = (Vector3)SceneStatics.FlatVector(
            cameraTransform.position - _lastMovedCameraPosition
        );
        _parallaxCameraPosition += cameraDelta;

        _cameraScale = Mathf.Max(_camera.orthographicSize, MIN_CAMERA_SCALE);
        float scaleRatio = _cameraScale / _baseCameraScale;
        float objectScaleMultiplier = Mathf.Pow(scaleRatio, paralaxSpeed);
        LocalParallaxMultiplier = paralaxSpeed;

        Vector3 positionByMovement = _defaultPosition
            + (_parallaxCameraPosition - _baseCameraPosition) * paralaxSpeed;
        Vector3 relativeToCamera = positionByMovement - _parallaxCameraPosition;
        Vector3 calculatedPosition = _parallaxCameraPosition
            + relativeToCamera * objectScaleMultiplier;
        calculatedPosition.z = _scenePosition.z;

        transform.position = calculatedPosition;

        if (!_notChangeScale)
            transform.localScale = _defaultSize * objectScaleMultiplier;

        _lastScale = transform.localScale.x;
        _lastAppliedPosition = transform.position;
        _hasAppliedState = true;
        _lastMovedCameraPosition = cameraTransform.position;
    }

}
