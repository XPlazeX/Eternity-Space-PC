using UnityEngine;

[CreateAssetMenu(fileName = "ArkCharacterData", menuName = "Arks/ArkCharacterData", order = 0)]
public class ArkCharacterData : ScriptableObject
{
    [SerializeField] private string id = "_arkCharacter";
    [SerializeField] private string localizedName = "Имя";
    [SerializeField] private Material avatarWavedMaterial;
    [SerializeField] private Color characterColor = Color.white;

    public string Id => id;
    public string CharacterName => localizedName;
    public Material AvatarWavedMaterial => avatarWavedMaterial;
    public Color CharacterColor => characterColor;

    public void ValidateOrThrow(string context)
    {
        if (!IsFinite(characterColor.r) || !IsFinite(characterColor.g) ||
            !IsFinite(characterColor.b) || !IsFinite(characterColor.a))
            throw new System.InvalidOperationException($"{context}: character '{name}' color must contain finite values.");

        UIWaveCompositeImage.ValidateMaterialOrThrow(avatarWavedMaterial,
            $"{context}: character '{name}'");
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
