using UnityEngine;

public class GammaScanner : Device
{
    [SerializeField] private Transform scannerTransform;
    [SerializeField] private ParticleSystem[] scanEmitters;
    [SerializeField] private ScannerModule scannerModule;

    private bool _working;

    private void OnEnable() {
        SledgeDirector.PlayerCatchStarted += EndRelease;
        EndRelease();
        scannerModule.ClearGammaScanTarget();
    }

    void OnDisable()
    {
        SledgeDirector.PlayerCatchStarted -= EndRelease;
    }

    public override float GetChargeNormalized()
    {
        return _working ? 1f : 0f;
    }

    protected override void Update()
    {
        base.Update();

        if (!MainWeaponHandler.CanUseWeapons) return;

        if (Active && (PlayerInput.SecondaryFireDown || (!_working && PlayerInput.SecondaryFirePressed)))
        {
            StartRelease();   
        }
        else if (Active && (PlayerInput.SecondaryFireUp || (_working && !PlayerInput.SecondaryFirePressed)))
        {
            EndRelease();
        }
        scannerTransform.position = Player.Position;
    }

    public override void StartRelease()
    {
        if (_working)
        {
            EndRelease();
        }

        for (int i = 0; i < scanEmitters.Length; i++)
        {
            scanEmitters[i].Play();
        }
        _working = true;
        scannerModule.ClearGammaScanTarget();

        base.StartRelease();
    }

    public override void EndRelease()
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

        base.EndRelease();
    }
}
