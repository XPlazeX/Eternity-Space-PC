using UnityEngine;

public class SectorEnergyPrismReceiver : MonoBehaviour
{
    [SerializeField] private SectorEnergyPort senergyPort;

    public SectorEnergyPort EnergyPort => senergyPort;
}
