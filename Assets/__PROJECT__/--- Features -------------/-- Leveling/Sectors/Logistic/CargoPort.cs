using UnityEngine;

public class CargoPort : MonoBehaviour
{
    [SerializeField] private CargoData portingCargoData;
    [SerializeField] private Cargo _initCargo;
    [SerializeField] private bool strongGrip;
    [SerializeField] private float bendingTolerance = 0.1f;

    private Cargo _portedCargo;
    private Vector3 _portingLocalPosition;
    private bool _cargoWasManipulating;

    public string PortingCargoID => portingCargoData.id;
    public Cargo PortedCargo => _portedCargo;
    public bool HasPortedCargo => _portedCargo != null;

    void OnValidate()
    {
        if (_initCargo != null && portingCargoData == null)
        {
            portingCargoData = _initCargo.CargoData;
        }
    }

    void Start()
    {
        if (_initCargo != null)
        {
            PortCargo(_initCargo);
        }
    }

    void FixedUpdate()
    {
        if (_portedCargo == null || strongGrip)
            return;

        if ((_portedCargo.transform.localPosition - _portingLocalPosition).sqrMagnitude >
            bendingTolerance * bendingTolerance)
            TakeCargo();
    }

    public bool HasRequiringCargo()
    {
        return _portedCargo != null && _portedCargo.CargoData.id == portingCargoData.id;
    }

    public void PortCargo(Cargo cargo)
    {
        _portedCargo = cargo;
        _portedCargo.Port(this);
        _portingLocalPosition = cargo.transform.localPosition;

        if (!strongGrip) return;
        
        ManipulatingBody manipulatingBody = cargo.GetComponent<ManipulatingBody>();

        if (manipulatingBody != null && !manipulatingBody.IsLocked)
        {
            manipulatingBody.Lock();
            _cargoWasManipulating = true;
        }
    }

    public Cargo TakeCargo()
    {
        var cargo = _portedCargo;
        _portedCargo = null;
        cargo.Unport();

        if (_cargoWasManipulating)
        {
            ManipulatingBody manipulatingBody = cargo.GetComponent<ManipulatingBody>();
            if (manipulatingBody != null)
                manipulatingBody.Unlock();
            _cargoWasManipulating = false;
        }
        return cargo;
    }
}
