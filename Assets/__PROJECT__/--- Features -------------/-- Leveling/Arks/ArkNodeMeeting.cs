using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ArkNodeMeeting
{
    public const int MaxPlayerParticipants = 2;
    public const int MaxNpcParticipants = 6;

    [Header("Максимум двое, Таро и/или Дия")]
    [SerializeField] private ArkCharacterData[] playerParticipants = Array.Empty<ArkCharacterData>();
    [Header("Максимум шестеро, NPC")]
    [SerializeField] private ArkCharacterData[] npcParticipants = Array.Empty<ArkCharacterData>();
    [SerializeField] private ArkMeetingMessage[] messages = Array.Empty<ArkMeetingMessage>();

    public IReadOnlyList<ArkCharacterData> PlayerParticipants => playerParticipants ?? Array.Empty<ArkCharacterData>();
    public IReadOnlyList<ArkCharacterData> NpcParticipants => npcParticipants ?? Array.Empty<ArkCharacterData>();
    public int MessageCount => messages?.Length ?? 0;
    public bool HasMessages => MessageCount > 0;
    public ArkMeetingMessage GetMessage(int index) => messages[index];

    public void ValidateOrThrow(string context, bool requireMessages = true)
    {
        int playerCount = PlayerParticipants.Count;
        int npcCount = NpcParticipants.Count;
        if (playerCount > MaxPlayerParticipants)
            throw new InvalidOperationException($"{context}: player side has {playerCount} participants; maximum is {MaxPlayerParticipants}.");
        if (npcCount > MaxNpcParticipants)
            throw new InvalidOperationException($"{context}: NPC side has {npcCount} participants; maximum is {MaxNpcParticipants}.");

        var roster = new HashSet<ArkCharacterData>();
        ValidateParticipants(PlayerParticipants, "player", roster, context);
        ValidateParticipants(NpcParticipants, "NPC", roster, context);

        if (requireMessages && !HasMessages)
            throw new InvalidOperationException($"{context}: meeting must contain at least one message.");

        for (int i = 0; i < MessageCount; i++)
        {
            ArkCharacterData speaker = messages[i].Speaker;
            if (speaker == null || !roster.Contains(speaker))
                throw new InvalidOperationException($"{context}: message {i + 1} must reference a character in this meeting's participant lists.");
        }
    }

    private static void ValidateParticipants(IReadOnlyList<ArkCharacterData> participants,
        string side, HashSet<ArkCharacterData> roster, string context)
    {
        for (int i = 0; i < participants.Count; i++)
        {
            ArkCharacterData character = participants[i];
            if (character == null)
                throw new InvalidOperationException($"{context}: {side} participant {i + 1} is missing.");
            if (!roster.Add(character))
                throw new InvalidOperationException($"{context}: character '{character.name}' appears more than once in the meeting.");
            character.ValidateOrThrow(context);
        }
    }
}

[Serializable]
public struct ArkMeetingMessage
{
    [SerializeField] private ArkCharacterData speaker;
    [SerializeField, TextArea] private string message;

    public ArkCharacterData Speaker => speaker;
    public string Message => message;
}
