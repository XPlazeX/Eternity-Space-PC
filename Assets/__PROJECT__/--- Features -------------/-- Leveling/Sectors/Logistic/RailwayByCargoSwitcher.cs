using UnityEngine;

public class RailwayByCargoSwitcher : MonoBehaviour
{
    [SerializeField] private RailwayStop controllingStop;
    [SerializeField] private RailwayPortPair[] cargoPortsRequirements;
    [SerializeField] private float checkTime = 0.3f;
    [SerializeField] private bool expiringSwitch;

    private float _checkTimer;
    private bool _lastState;
    private bool _expired = false;

    private void Start() {
        bool go = CheckRequirements();
        controllingStop.SetGoState(go);
        _lastState = go;
    }

    void Update()
    {
        if (_expired) return;

        _checkTimer -= ESTime.unscaledDeltaTime;

        if (_checkTimer <= 0f)
        {
            bool go = CheckRequirements();

            if (go != _lastState)
            {
                controllingStop.SetGoState(go);
                if (expiringSwitch)
                {
                    _expired = true;
                }
                _lastState = go;
            }

            _checkTimer = checkTime;
        }
    }

    private bool CheckRequirements()
    {
        for (int i = 0; i < cargoPortsRequirements.Length; i++)
        {
            if (cargoPortsRequirements[i].observingPort.HasPortedCargo != cargoPortsRequirements[i].requireCargo)
                return false;
        }

        return true;
    }


    [System.Serializable]
    public struct RailwayPortPair
    {
        public CargoPort observingPort;
        public bool requireCargo;
    } 
}
