using UnityEngine;

public class TomographScanner : AttackPattern
{
    [SerializeField] private Transform scannerTransform;
    [SerializeField] private ParticleSystem[] scanEmitters;
    [SerializeField] private ScannerModule scannerModule;

    private bool _working;

    private void OnEnable() {
        SledgeDirector.PlayerCatchStarted += StopFiring;
        StopFiring();
        scannerModule.ClearMRTScanTarget();
    }

    void OnDisable()
    {
        SledgeDirector.PlayerCatchStarted -= StopFiring;
    }

    protected override void Update()
    {
        base.Update();
        scannerTransform.position = Player.Position;
    }

    public override void StartFiring()
    {
        if (_working)
        {
            StopFiring();
        }

        for (int i = 0; i < scanEmitters.Length; i++)
        {
            scanEmitters[i].Play();
        }
        _working = true;
        scannerModule.ClearMRTScanTarget();

        base.StartFiring();
        base.Fire();
    }

    public override void StopFiring()
    {
        if (!_working)
        {
            return;
        }

        for (int i = 0; i < scanEmitters.Length; i++)
        {
            scanEmitters[i].Stop();
        }
        _working = false;

        base.StopFiring();
    }
}
