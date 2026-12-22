using UnityEngine;

public class CustomGearSetter : Module
{
    [SerializeField] private string _customWeaponModel;
    [SerializeField] private int _customShipID = -1;
    [SerializeField] private bool _maxWeaponUpgrade;
    [SerializeField] private bool _fixWeaponUpgrade;

    public override void Asquiring()
    {
        GameSessionSave save = GameSessionInfoHandler.GetSessionSave();

        if (!string.IsNullOrEmpty(_customWeaponModel))
        {
            save.WeaponModel = _customWeaponModel;
        }    

        if (_customShipID != -1)
        {
            save.ShipModel = _customShipID;
        }

        GameSessionInfoHandler.RewriteSessionSave(save);

        WeaponService ws = GameObject.FindAnyObjectByType<WeaponService>();

        if (_maxWeaponUpgrade)
        {
            for (int i = 0; i < 5; i++)
            {
                ws.Upgrade(false);
            }
        }

        if (_fixWeaponUpgrade)
        {
            ws.FixUpgrades();
        }
    }
}
