using System;
using System.Collections.Generic;
using UnityEngine;

public class DialogueMessagesPresenter : MonoBehaviour
{
    [SerializeField] private Transform messagesParent;
    [SerializeField] private DialogueMessageEntry messageEntryLeftPrefab;
    [SerializeField] private DialogueMessageEntry messageEntryRightPrefab;

    private readonly List<DialogueMessageEntry> messageEntries = new List<DialogueMessageEntry>();
    private DialogueMessageEntry currentMessageEntry;

    public bool IsPrinting => currentMessageEntry != null && currentMessageEntry.IsPrinting;

    public DialogueMessageEntry ShowMessage(DialogueMessageData messageData)
    {
        return ShowMessage(
            messageData.orientation,
            messageData.styleColor,
            messageData.speakerName,
            messageData.message,
            messageData.printSpeed);
    }

    public DialogueMessageEntry ShowMessage(
        DialogueOrientation orientation,
        Color styleColor,
        string speakerName,
        string message,
        float printSpeed)
    {
        var prefab = orientation == DialogueOrientation.Left
            ? messageEntryLeftPrefab
            : messageEntryRightPrefab;

        if (prefab == null)
        {
            Debug.LogError($"Dialogue message prefab for '{orientation}' orientation is not assigned.", this);
            return null;
        }

        ArchivizeCurrent();

        currentMessageEntry = Instantiate(prefab, messagesParent);
        messageEntries.Add(currentMessageEntry);
        currentMessageEntry.SetupMessage(speakerName, message, styleColor, printSpeed);
        return currentMessageEntry;
    }

    public void CompletePrinting()
    {
        if (currentMessageEntry != null)
        {
            currentMessageEntry.CompletePrinting();
        }
    }

    public void ArchivizeCurrent()
    {
        if (currentMessageEntry == null)
        {
            return;
        }

        currentMessageEntry.Archivize();
        currentMessageEntry = null;
    }

    public void Clear()
    {
        foreach (var messageEntry in messageEntries)
        {
            if (messageEntry != null)
            {
                Destroy(messageEntry.gameObject);
            }
        }

        messageEntries.Clear();
        currentMessageEntry = null;
    }
}

[Serializable]
public struct DialogueMessageData
{
    public DialogueOrientation orientation;
    public Color styleColor;
    public string speakerName;
    [TextArea] public string message;
    [Min(0f)] public float printSpeed;
}
