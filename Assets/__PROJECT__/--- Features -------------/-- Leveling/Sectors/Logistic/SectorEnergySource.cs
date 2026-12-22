using UnityEngine;

public class SectorEnergySource : MonoBehaviour
{
    [SerializeField] private float energyProduction = 100f;
    [SerializeField] private bool useFromPort = false;
    [SerializeField] private SectorEnergyPort productionPort;

    private SectorEnergyPort _connectedPort;

    public bool IsConnectedToPort => _connectedPort != null;
    public SectorEnergyPort ConnectedPort => _connectedPort;
    public float EnergyProduction => useFromPort ? productionPort.CurrentEnergyProduction : energyProduction;

    public bool TryConnect(SectorEnergyPort port) // вызывается из стороннего источника
    {
        if (IsConnectedToPort)
            return false;

        _connectedPort = port;
        _connectedPort.ConnectSource(this);
        return true;
    }

    public void Disconnect() // сторонние источники - отключаем себя у порта
    {
        if (_connectedPort == null) return;
            _connectedPort.DisconnectSource(this);

        _connectedPort = null;
    }

    void OnDisable() // при уничтожении отключаем себя у порта
    {
        Disconnect();
    }
}
