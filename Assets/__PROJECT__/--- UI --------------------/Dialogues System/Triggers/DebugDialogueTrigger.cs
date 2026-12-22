using UnityEngine;

public class DebugDialogueTrigger : MonoBehaviour
{
    [SerializeField] private DialogueData dialogueData;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T) && dialogueData != null)
        {
            DialogueDirector.StartDialogue(dialogueData);
        }
    }
}
