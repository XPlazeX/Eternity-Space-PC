using UnityEditor;

[CustomEditor(typeof(ScanTarget))]
public class ScanTargetEditor : Editor
{
    private SerializedProperty _scanDensity;
    private SerializedProperty _scanKey;
    private SerializedProperty _mrtScanData;
    private SerializedProperty _gammaScanData;

    private void OnEnable()
    {
        _scanDensity = serializedObject.FindProperty("scanDensity");
        _scanKey = serializedObject.FindProperty("scanKey");
        _mrtScanData = serializedObject.FindProperty("mrtScanData");
        _gammaScanData = serializedObject.FindProperty("gammaScanData");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(_scanDensity);
        EditorGUILayout.PropertyField(_scanKey);

        EditorGUILayout.Space();

        switch ((ScanKey)_scanKey.enumValueIndex)
        {
            case ScanKey.MRT:
                EditorGUILayout.PropertyField(_mrtScanData, true);
                break;

            case ScanKey.Gamma:
                EditorGUILayout.PropertyField(_gammaScanData, true);
                break;
        }

        serializedObject.ApplyModifiedProperties();
    }
}
