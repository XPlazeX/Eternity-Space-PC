using UnityEngine;

public class SenergyTurbine : MonoBehaviour
{
    [SerializeField] private Transform[] rotorTransforms;
    [SerializeField] private float baseRotationSpeed = 10f;
    [SerializeField] private SectorEnergyPort senergyPort;

    void Update()
    {
        float rotationSpeed = senergyPort.GetProfit() * baseRotationSpeed;

        foreach (var rotor in rotorTransforms)
        {
            rotor.Rotate(Vector3.forward, rotationSpeed * ESTime.worldDeltaTime);
        }
    }
}
