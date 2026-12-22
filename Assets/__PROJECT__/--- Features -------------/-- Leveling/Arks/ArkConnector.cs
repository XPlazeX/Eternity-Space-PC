using UnityEngine;

public class ArkConnector : MonoBehaviour
{
    public event System.Action ArkConnected;
    public event System.Action ArkDisconnected;

    [SerializeField] private ArkEnvironmentVisualizator arkEnvironmentVisualizator;
    [SerializeField] private float speedTolerance = 0.5f;
    [SerializeField] private float connectDistance = 1f;
    [SerializeField] private float connectCheckFrequency = 0.3f;
    [SerializeField] private ArkPlayerController arkPlayerController;

    private ArkPort _availiablePort;
    private ArkPort _connectingPort;
    private Transform _playerOriginalParent;
    private float _checkTimer;
    private static ArkAnchor _activeAnchor;

    public bool ConnectionAvailiable => _availiablePort != null;
    public bool ConnectedToEventPort => _connectingPort != null && _connectingPort.IsEventPort;
    public static ArkAnchor ActiveAnchor => _activeAnchor;

    private void OnEnable() {
        arkEnvironmentVisualizator.EnterAnimationFinished += OnEnterAnimationFinished;
        arkEnvironmentVisualizator.ExitAnimationFinished += OnExitAnimationFinished;
    }

    void OnDisable()
    {
        arkEnvironmentVisualizator.EnterAnimationFinished -= OnEnterAnimationFinished;
        arkEnvironmentVisualizator.ExitAnimationFinished -= OnExitAnimationFinished;
    }

    private void Update() {
        _checkTimer -= ESTime.unscaledDeltaTime;
        if (_checkTimer <= 0f)
        {
            _checkTimer = connectCheckFrequency;

            if (_connectingPort == null)
                CheckConnection();
            // else if (_connectingPort.Status == ArkPortStatus.TooHighSpeed && Player.CurrentSpeed <= speedTolerance)
            // {
                
            // }
        }
    }

    private void CheckConnection()
    {
        ArkPort[] ports = FindObjectsByType<ArkPort>(FindObjectsSortMode.None);

        ArkPort candidatePort = null;

        float minDistance = Mathf.Infinity;

        foreach (var port in ports)
        {
            if (port == _connectingPort || !port.IsActive)
                continue;

            float distance = Vector3.Distance(port.transform.position, Player.PlayerTransform.position);
            if (distance <= connectDistance && distance < minDistance)
            {
                candidatePort = port;
                minDistance = distance;
            }
        }

        if (candidatePort == null && _availiablePort != null)
        {
            _availiablePort.SetStatus(ArkPortStatus.Active);
        } 
        else if (_availiablePort != candidatePort)
        {
            if (_availiablePort != null)
                _availiablePort.SetStatus(ArkPortStatus.Active);

            if (Player.CurrentSpeed > speedTolerance)
            {
                candidatePort.SetStatus(ArkPortStatus.TooHighSpeed);
            } else
            {
                candidatePort.SetStatus(ArkPortStatus.CanConnecting);
            }
            
        } else if (candidatePort != null && (_availiablePort == candidatePort))
        {
            if (candidatePort.Status == ArkPortStatus.TooHighSpeed && Player.CurrentSpeed <= speedTolerance)
            {
                candidatePort.SetStatus(ArkPortStatus.CanConnecting);
            }
        }
        _availiablePort = candidatePort;
    }

    public bool TryConnect()
    {
        if (_availiablePort == null || _availiablePort.Status != ArkPortStatus.CanConnecting)
            return false;

        _connectingPort = _availiablePort;
        _activeAnchor = _connectingPort.ConnectionAnchor;
        _activeAnchor.Connect();
        ArkNode.NotifyStateUpdated();
        arkPlayerController.InitializePosition(_activeAnchor.AnchorPosition);
        _connectingPort.SetStatus(ArkPortStatus.Connected);

        if (_connectingPort.IsEventPort)
        {
            _playerOriginalParent = Player.PlayerTransform.parent;
            Player.PlayerTransform.SetParent(_connectingPort.transform, true);
            arkEnvironmentVisualizator.EnterPortAnimation();
        }
        else
        {
            arkEnvironmentVisualizator.EnterAnimation();
        }
        return true;
    }

    public bool TryDisconnect()
    {
        if (_connectingPort == null)
            return false;

        if (_connectingPort.IsEventPort)
            arkEnvironmentVisualizator.ExitPortAnimation();
        else
            arkEnvironmentVisualizator.ExitAnimation();
        return true;
    }

    private void OnEnterAnimationFinished()
    {
        if (_connectingPort.IsEventPort)
            _connectingPort.InvokeConnectedEvent();

        ArkConnected?.Invoke();
    }
    private void OnExitAnimationFinished()
    {
        if (_connectingPort.IsEventPort && Player.PlayerTransform != null)
        {
            Player.PlayerTransform.SetParent(_playerOriginalParent, true);
            _playerOriginalParent = null;
        }

        _activeAnchor.Disconnect();
        _activeAnchor = null;
        ArkNode.NotifyStateUpdated();
        _connectingPort.SetStatus(_connectingPort.IsActive ? ArkPortStatus.Active : ArkPortStatus.Inactive);
        _connectingPort = null;
        ArkDisconnected?.Invoke();
    }
}
