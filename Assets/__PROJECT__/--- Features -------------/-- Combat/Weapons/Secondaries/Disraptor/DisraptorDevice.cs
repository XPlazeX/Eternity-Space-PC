using UnityEngine;

public class DisraptorDevice : Device
{
    [SerializeField] private float chargePerShotInSeconds = 2f;
    [SerializeField] private int maxAmmo = 2;
    [SerializeField] private int bulletsPerBarrel = 4;

    private float _charge;

    public override float GetChargeNormalized()
    {
        return _charge / (chargePerShotInSeconds * maxAmmo);
    }

    public override float GetChargeRaw()
    {
        return _charge;
    }

    protected override void Update()
    {
        _charge = Mathf.Clamp(_charge + ESTime.worldDeltaTime, 0, chargePerShotInSeconds * maxAmmo);

        base.Update();
        if (!MainWeaponHandler.CanUseWeapons) return;

        if (Active && PlayerInput.SecondaryFireDown && _charge >= chargePerShotInSeconds)
        {
            StartRelease();
        }
    }

    public override void StartRelease()
    {
        _charge = Mathf.Clamp(_charge - chargePerShotInSeconds, 0f, chargePerShotInSeconds * maxAmmo);

        for (int i = 0; i < _barrels.Length; i++)
        {
            for (int l = 0; l < bulletsPerBarrel; l++)
            {
                SpawnBullet(_barrels[i].position, Player.Orientation.eulerAngles.z);
            }
            MuzzleFlash(_barrels[i].position);
        }

        PlaySound();

        base.StartRelease();
    }
}
