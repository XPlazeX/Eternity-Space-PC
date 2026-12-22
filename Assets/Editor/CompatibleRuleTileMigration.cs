using System.IO;
using UnityEditor;
using UnityEngine;

public static class CompatibleRuleTileMigration
{
    private const string MenuPath = "Assets/Tiles/Create Compatible Rule Tile Copy";

    [MenuItem(MenuPath, true)]
    private static bool ValidateCreateCopy()
    {
        return Selection.activeObject is RuleTile &&
               Selection.activeObject is not CompatibleRuleTile;
    }

    [MenuItem(MenuPath)]
    private static void CreateCopy()
    {
        var source = (RuleTile)Selection.activeObject;
        var sourcePath = AssetDatabase.GetAssetPath(source);
        var directory = Path.GetDirectoryName(sourcePath)?.Replace('\\', '/');
        var fileName = Path.GetFileNameWithoutExtension(sourcePath);
        var destinationPath = AssetDatabase.GenerateUniqueAssetPath(
            $"{directory}/{fileName} Compatible.asset");

        var copy = ScriptableObject.CreateInstance<CompatibleRuleTile>();
        copy.name = $"{source.name} Compatible";
        copy.m_DefaultSprite = source.m_DefaultSprite;
        copy.m_DefaultGameObject = source.m_DefaultGameObject;
        copy.m_DefaultColliderType = source.m_DefaultColliderType;

        foreach (var rule in source.m_TilingRules)
            copy.m_TilingRules.Add(rule.Clone());

        AssetDatabase.CreateAsset(copy, destinationPath);
        AssetDatabase.SaveAssets();

        Selection.activeObject = copy;
        EditorGUIUtility.PingObject(copy);

        Debug.Log($"Created Compatible Rule Tile copy at '{destinationPath}'.", copy);
    }
}
