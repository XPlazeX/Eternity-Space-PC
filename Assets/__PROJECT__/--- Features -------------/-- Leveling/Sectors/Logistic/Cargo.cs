using UnityEngine;

public class Cargo : MonoBehaviour
{
    [SerializeField] private CargoData cargoData;
    [SerializeField] private bool initReserved;

    private CargoPort _currentPort;
    private bool _reserved;
    private bool _wasManipulating;

    public string CargoID => cargoData.id;
    public CargoData CargoData => cargoData;
    public CargoPort CurrentPort => _currentPort;
    public bool IsPorted => _currentPort != null;
    public bool IsReserved => _reserved;

    void Start()
    {
        if (initReserved)
        {
            _reserved = true;
        }
    }

    public void Port(CargoPort port)
    {
        _currentPort = port;
        _reserved = false;
        transform.SetParent(port.transform, true);
    }

    public void Unport()
    {
        if (_currentPort != null && transform.IsChildOf(_currentPort.transform))
            transform.SetParent(null, true);

        _currentPort = null;
    }

    public void Reserve()
    {
        _reserved = true;
    }

    public void Unreserve()
    {
        _reserved = false;
    }
}
