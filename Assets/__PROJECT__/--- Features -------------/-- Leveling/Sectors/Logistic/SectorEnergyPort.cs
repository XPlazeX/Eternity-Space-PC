using System.Collections.Generic;
using UnityEngine;

public class SectorEnergyPort : MonoBehaviour
{
    [SerializeField] private float maxCapacity = 200f;
    [SerializeField] private AnimationCurve profitProgression = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    [Header("Debug")]
    [SerializeField] private float currentEnergy;

    private HashSet<SectorEnergySource> _connectedSources = new HashSet<SectorEnergySource>();

    public float MaxCapacity => maxCapacity;
    public float CurrentEnergyProduction
    {
        get
        {
            float totalEnergyProduction = 0f;
            foreach (var source in _connectedSources)
            {
                totalEnergyProduction += source.EnergyProduction;
            }
            return Mathf.Clamp(totalEnergyProduction, 0f, maxCapacity);
        }
    }

    public float GetProfit()
    {
        float totalEnergyProduction = 0f;
        foreach (var source in _connectedSources)
        {
            totalEnergyProduction += source.EnergyProduction;
        }

        float profitRatio = Mathf.Clamp01(totalEnergyProduction / maxCapacity);
        return profitProgression.Evaluate(profitRatio);
    }

    public bool ConnectSource(SectorEnergySource energySource) // вызывается из источника
    {
        if (energySource == null || _connectedSources.Contains(energySource))
        {
            return false;
        }

        _connectedSources.Add(energySource);
        currentEnergy = CurrentEnergyProduction;
        return true;
    }

    public void DisconnectSource(SectorEnergySource energySource) // вызывается из источника
    {
        if (energySource == null || !_connectedSources.Contains(energySource))
        {
            return;
        }

        _connectedSources.Remove(energySource);
        currentEnergy = CurrentEnergyProduction;
    }
}