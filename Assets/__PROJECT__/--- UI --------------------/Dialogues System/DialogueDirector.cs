using System;
using UnityEngine;

public class DialogueDirector : MonoBehaviour
{
    [SerializeField] private DialogueController dialogueController;

    private static DialogueDirector instance;

    public static event Action Started;
    public static event Action Finished;

    public static bool IsPlaying { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        IsPlaying = false;
        Started = null;
        Finished = null;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogError("More than one DialogueDirector exists in the scene.", this);
            return;
        }

        if (dialogueController == null)
        {
            Debug.LogError("DialogueController is not assigned.", this);
            enabled = false;
            return;
        }

        instance = this;
        dialogueController.Finished += OnDialogueFinished;
    }

    private void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }

        if (dialogueController != null)
        {
            dialogueController.Finished -= OnDialogueFinished;
        }
        instance = null;

        if (IsPlaying)
        {
            IsPlaying = false;
            Finished?.Invoke();
        }
    }

    public static void StartDialogue(DialogueData dialogueData)
    {
        if (instance == null)
        {
            Debug.LogError("DialogueDirector is not present in the active scene.");
            return;
        }

        if (dialogueData == null)
        {
            Debug.LogError("Cannot start a null dialogue.", instance);
            return;
        }

        instance.dialogueController.StartDialogue(dialogueData);
        IsPlaying = true;
        Started?.Invoke();
    }

    private void OnDialogueFinished()
    {
        if (!IsPlaying)
        {
            return;
        }

        IsPlaying = false;
        Finished?.Invoke();
    }
}
