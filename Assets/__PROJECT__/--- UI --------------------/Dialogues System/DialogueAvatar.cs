using UnityEngine;
using UnityEngine.UI;

public class DialogueAvatar : MonoBehaviour
{
    [SerializeField] private string avatarKey;
    [SerializeField] private RectTransform rootTransform;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private DialogueOrientation orientation;
    [SerializeField] private bool isTopLayer = false;
    [SerializeField] private Vector2 targetPosition;
    [SerializeField] private DialogueAvatarFeature[] features;
    [SerializeField] private DialogueAvatarPreset[] presets;

    public string AvatarKey => avatarKey;
    public RectTransform RootTransform => rootTransform;
    public DialogueOrientation Orientation => orientation;
    public Vector2 TargetPosition => targetPosition;
    public float Alpha => canvasGroup.alpha;
    public bool IsTopLayer => isTopLayer;

    public void SetAlpha(float alpha)
    {
        canvasGroup.alpha = alpha;
    }

    public void SetFeature(string featureKey, string typeKey)
    {
        SetFeatureInternal(featureKey, typeKey);
    }

    public void SetFeature(DialogueAvatarFeaturePair featurePreset)
    {
        SetFeatureInternal(featurePreset.featureKey, featurePreset.typeKey);
    }

    public void SetPreset(string presetKey)
    {
        foreach (var preset in presets)
        {
            if (preset.presetKey == presetKey)
            {
                foreach (var featurePreset in preset.featurePresets)
                {
                    SetFeatureInternal(featurePreset.featureKey, featurePreset.typeKey);
                }
                return;
            }
        }

        Debug.LogError($"Preset with key '{presetKey}' not found in avatar '{gameObject.name}'.");
    }

    public void SetDefaultFeatures()
    {
        foreach (var feature in features)
        {
            feature.SetDefault();
        }
    }

    private void SetFeatureInternal(string featureKey, string typeKey)
    {
        foreach (var feature in features)
        {
            if (feature.FeatureKey == featureKey)
            {
                feature.SetType(typeKey);
                return;
            }
        }

        Debug.LogError($"Feature with key '{featureKey}' not found in avatar '{gameObject.name}'.");
    }

    
}

[System.Serializable]
public class DialogueAvatarFeature
{
    [SerializeField] private string featureKey;
    [SerializeField] private DialogueAvatarFeatureType[] featureTypes;

    public string FeatureKey => featureKey;

    public void SetDefault()
    {
        if (featureTypes.Length > 0)
        {
            SetType(featureTypes[0].key);
        }
    }

    public void SetType(string key)
    {
        foreach (var featureType in featureTypes)
        {
            featureType.featureObject.SetActive(featureType.key == key);
        }
    }
}

[System.Serializable]
public struct DialogueAvatarFeatureType
{
    public string key;
    public GameObject featureObject;
}

[System.Serializable]
public struct DialogueAvatarPreset
{
    public string presetKey;
    public DialogueAvatarFeaturePair[] featurePresets;
}

[System.Serializable]
public struct DialogueAvatarFeaturePair
{
    public string featureKey;
    public string typeKey;
}

public enum DialogueOrientation
{
    Left,
    Right
}
