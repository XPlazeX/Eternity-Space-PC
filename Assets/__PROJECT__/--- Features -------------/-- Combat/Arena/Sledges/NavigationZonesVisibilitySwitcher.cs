using UnityEngine;

public class NavigationZonesVisibilitySwitcher : MonoBehaviour
{
    [SerializeField] private bool autostart = true;
    [SerializeField] private ZoneSwitch[] zoneSwitches;

    private void Start() {
        if (autostart)
            Switch();
    }

    public void Switch()
    {
        SledgeNavigator sledgeNavigator = FindAnyObjectByType<SledgeNavigator>(FindObjectsInactive.Include);

        if (sledgeNavigator == null)
        {
            Debug.LogError("Не найден ни один SledgeNavigator");
            return;
        }

        for (int i = 0; i < zoneSwitches.Length; i++)
        {
            sledgeNavigator.UpdateHandVisibility(zoneSwitches[i].zoneID, zoneSwitches[i].visibility);
        }
    }

    [System.Serializable]
    public struct ZoneSwitch
    {
        public string zoneID;
        public bool visibility;
    }
}
