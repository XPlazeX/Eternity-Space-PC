using UnityEngine;

[CreateAssetMenu(fileName = "DialogueData", menuName = "Dialogues/DialogueData", order = 0)]
public class DialogueData : ScriptableObject 
{
    [SerializeField] private string id = "_dialogue";
    [SerializeField] private string developmentName = "ДИАЛОГ";
    [SerializeField] private DialogueStep[] dialogueSteps;
    [SerializeField] private bool hasExitAnimation;
    [SerializeField] private DialogueAnimationData exitAnimationData;

    public string Id => id;
    public string DevelopmentName => developmentName;
    public DialogueStep[] DialogueSteps => dialogueSteps;
    public bool HasExitAnimation => hasExitAnimation;
    public DialogueAnimationData ExitAnimationData => exitAnimationData;
}

[System.Serializable]
public struct DialogueStep
{
    public string[] avatarExits;
    public DialogueAvatar[] avatarEntrances;
    public DialogueAvatarPresetStep[] avatarPresetSteps;
    public DialogueAvatarStep[] avatarSteps;
    public bool hasMessage;
    public DialogueMessageData messageData;
    public bool hasAnimation;
    public DialogueAnimationData animationData;
    [Space()]
    public float unskippableTime;
    [Space()]
    public GameObject[] customScriptedObjects;
}

[System.Serializable]
public struct DialogueAvatarStep
{
    public string avatarKey;
    public string featureKey;
    public string featureTypeKey;
}

[System.Serializable]
public struct DialogueAvatarPresetStep
{
    public string avatarKey;
    public string presetKey;
}