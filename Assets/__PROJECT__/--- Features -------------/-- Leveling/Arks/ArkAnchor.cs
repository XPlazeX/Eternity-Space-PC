using UnityEngine;

public class ArkAnchor : MonoBehaviour
{
    [SerializeField] private float incapsulateRadius = 50f;
    [SerializeField] private ArkFlag[] arkFlags;
    [Header("Visual")]
    [SerializeField] private CircleLineRenderer radiusCircleRenderer;

    public float IncapsulateRadius => incapsulateRadius;
    public Vector3 AnchorPosition => transform.position;
    public ArkFlag[] ArkFlags => arkFlags;

    public void Connect()
    {
        if (radiusCircleRenderer != null)
        {
            radiusCircleRenderer.SetRadius(incapsulateRadius);
            radiusCircleRenderer.enabled = true;
        }
    }

    public void Disconnect()
    {
        if (radiusCircleRenderer != null)
        {
            radiusCircleRenderer.enabled = false;
        }
    }

    public bool GetFlagValue(string flagName)
    {
        if (TryGetFlagValue(flagName, out bool value))
            return value;

        throw new System.Exception($"Отсутствует флаг с именем {flagName} в якоре {gameObject.name}");
    }

    public bool TryGetFlagValue(string flagName, out bool value)
    {
        for (int i = 0; arkFlags != null && i < arkFlags.Length; i++)
        {
            if (arkFlags[i].name == flagName)
            {
                value = arkFlags[i].value;
                return true;
            }
        }

        value = false;
        return false;
    }

    public void SetFlag(string flagName, bool value)
    {
        for (int i = 0; arkFlags != null && i < arkFlags.Length; i++)
        {
            if (arkFlags[i].name == flagName)
            {
                if (arkFlags[i].value != value)
                {
                    arkFlags[i].value = value;
                    ArkNode.NotifyStateUpdated();
                }
                return;
            }
        }

        throw new System.Exception($"Отсутствует флаг с именем {flagName} в якоре {gameObject.name}");
    }

    public void SetFlag(ArkFlag arkFlag) => SetFlag(arkFlag.name, arkFlag.value);

    public void ActivateFlag(string flagName) => SetFlag(flagName, true);
    public void DeactivateFlag(string flagName) => SetFlag(flagName, false);

    private void OnValidate()
    {
        if (Application.isPlaying)
            ArkNode.NotifyStateUpdated();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(AnchorPosition, IncapsulateRadius);
    }
}

[System.Serializable]
public struct ArkFlag
{
    public string name;
    public bool value;

    public ArkFlag(string name)
    {
        this.name = name;
        value = false;
    }

    public ArkFlag(string name, bool value)
    {
        this.name = name;
        this.value = value;
    }
}
