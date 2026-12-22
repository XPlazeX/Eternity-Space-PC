using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class ArkPort : MonoBehaviour
{
    [SerializeField] private bool isActive = true;
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private bool showStatusLabel = true;
    [SerializeField] private ArkAnchor connectionAnchor;
    [SerializeField] private bool isEventPort = false;
    [SerializeField] private UnityEvent onConnectedEvent;

    private ArkPortStatus _status = ArkPortStatus.Inactive;
    public ArkPortStatus Status => _status;
    public bool IsActive => isActive;
    public bool IsEventPort => isEventPort;
    public ArkAnchor ConnectionAnchor=> connectionAnchor;

    private void Start() {
        if (statusLabel != null)
            statusLabel.gameObject.SetActive(showStatusLabel);

        if (isActive)
            SetStatus(ArkPortStatus.Active);
        else
            SetStatus(ArkPortStatus.Inactive);
    }

    public void SetStatus(ArkPortStatus status)
    {
        _status = status;

        if (statusLabel == null)
            return;

        switch (status)
        {
            case ArkPortStatus.Inactive:
                statusLabel.text = "НЕДОСТУПНО";
                break;
            case ArkPortStatus.Active:
                statusLabel.text = "ДОСТУПНО";
                break;
            case ArkPortStatus.CanConnecting:
                statusLabel.text = "ГОТОВ К ПОДКЛЮЧЕНИЮ";
                break;
            case ArkPortStatus.TooHighSpeed:
                statusLabel.text = "СБАВЬ СКОРОСТЬ";
                break;
            case ArkPortStatus.Connected:
                statusLabel.text = "ПОДКЛЮЧЕНО";
                break;
            default:
                break;
        }
    }

    public void InvokeConnectedEvent()
    {
        if (isEventPort)
            onConnectedEvent?.Invoke();
    }
}

public enum ArkPortStatus
{
    Inactive,
    Active,
    CanConnecting,
    TooHighSpeed,
    Connected
}