using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class ParticleScanReceiver : ImpactDealer
{
    [SerializeField] private ScannerModule scannerModule;
    [SerializeField] private ScanKey scanKey;
    [SerializeField] private bool dealImpacts;

    public void OnParticleCollision(GameObject other)
    {
        if (!other.TryGetComponent(out ScanTarget target))
        {
            target = other.GetComponentInChildren<ScanTarget>();
        }

        if (target == null)
        {
            return;
        }


        if (scanKey == ScanKey.MRT)
        {
            scannerModule.MRTScanContact(target);
        }
        else if (scanKey == ScanKey.Gamma)
        {
            scannerModule.GammaScanContact(target);
        }

        if (dealImpacts)
        {
            DealImpact(other);
        }
    }

    private void DealImpact(GameObject other)
    {
        IImpactReceiver impactReceiver = other.GetComponentInParent<IImpactReceiver>();

        if (impactReceiver == null)
            return;

        DealImpact(impactReceiver, new ImpactContext
        {
            Source = gameObject,
            Instigator = gameObject,
            Point = other.transform.position,
            Direction = (other.transform.position - transform.position).normalized,
            Impacts = base.Impacts
        });
    }
}
