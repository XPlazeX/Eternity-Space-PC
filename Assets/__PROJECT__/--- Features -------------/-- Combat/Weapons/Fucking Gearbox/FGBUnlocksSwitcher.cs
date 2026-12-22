using UnityEngine;

public class FGBUnlocksSwitcher : MonoBehaviour
{
    [SerializeField] private bool autostart = false;
    [SerializeField] private  FGBSwitch[] switches;

    private void Start() {
        if (autostart) Invoke("Switch", 1f);
    }

    public void Switch()
    {
        FGB fgb = Player.PlayerObject != null
            ? Player.PlayerObject.GetComponentInChildren<FGB>(true)
            : null;

        if (fgb == null)
        {
            Debug.LogError("Не найден ни один FGB");
            return;
        }

        for (int i = 0; i < switches.Length; i++)
        {
            if (switches[i].availiability)
            {
                fgb.UnlockGear(switches[i].gearSlot);
            } else
            {
                fgb.LockGear(switches[i].gearSlot);
            }
        }
    }

    [System.Serializable]
    public struct FGBSwitch
    {
        public GearSlot gearSlot;
        public bool availiability;
    }
}
