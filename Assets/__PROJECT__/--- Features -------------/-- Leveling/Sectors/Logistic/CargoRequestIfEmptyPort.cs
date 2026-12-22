using UnityEngine;

public class CargoRequestIfEmptyPort : MonoBehaviour
{
    [SerializeField] private CargoPort cargoPort;
    [SerializeField] private CargoDrone cargoDrone;
    [SerializeField] private float requestDelay = 1f;

    private float _requestTimer;

    void Update()
    {
        if (cargoPort == null)
            return;

        _requestTimer -= ESTime.worldDeltaTime;

        if (_requestTimer <= 0f)
        {
            _requestTimer = requestDelay;

            if (!cargoPort.HasPortedCargo)
            {
                cargoDrone.RequestDelivery();
            }
        }
    }
}
