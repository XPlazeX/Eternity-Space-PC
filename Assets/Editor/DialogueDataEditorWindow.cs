using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DialogueData))]
public sealed class DialogueDataInspector : Editor
{
    public override void OnInspectorGUI()
    {
        if (GUILayout.Button("Open Dialogue Constructor", GUILayout.Height(32f)))
            DialogueDataEditorWindow.Open((DialogueData)target);

        EditorGUILayout.Space();
        DrawDefaultInspector();
    }
}

public sealed class DialogueDataEditorWindow : EditorWindow
{
    private const string DefaultFolder = "Assets/__PROJECT__/--- Content --------------/Dialogues/Unsorted";
    private const float RegistryWidth = 290f;

    private DialogueData _dialogue;
    private SerializedObject _serializedDialogue;
    private Vector2 _mainScroll;
    private Vector2 _registryScroll;
    [SerializeField] private List<DialogueAvatar> _avatarSources = new List<DialogueAvatar>();
    private GUIStyle _titleStyle;
    private GUIStyle _stepTitleStyle;

    private sealed class AvatarInfo
    {
        public DialogueAvatar Source;
        public string Key;
        public readonly Dictionary<string, List<string>> Features = new Dictionary<string, List<string>>();
        public readonly List<string> Presets = new List<string>();
    }

    [MenuItem("Tools/Eternity Space/Dialogue Constructor")]
    private static void OpenFromMenu()
    {
        Open(Selection.activeObject as DialogueData);
    }

    public static void Open(DialogueData dialogue)
    {
        DialogueDataEditorWindow window = GetWindow<DialogueDataEditorWindow>("Dialogue Constructor");
        window.minSize = new Vector2(900f, 560f);
        window.SetDialogue(dialogue);
        window.Show();
        window.Focus();
    }

    private void OnEnable()
    {
        if (_dialogue == null && Selection.activeObject is DialogueData selected)
            SetDialogue(selected);
    }

    private void OnSelectionChange()
    {
        if (Selection.activeObject is DialogueData selected && selected != _dialogue)
        {
            SetDialogue(selected);
            Repaint();
        }
    }

    private void OnGUI()
    {
        EnsureStyles();
        DrawToolbar();

        if (_dialogue == null)
        {
            DrawEmptyState();
            return;
        }

        EnsureSerializedDialogue();
        _serializedDialogue.Update();

        EditorGUILayout.BeginHorizontal();
        _mainScroll = EditorGUILayout.BeginScrollView(_mainScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        DrawDialogue();
        EditorGUILayout.EndScrollView();

        DrawAvatarRegistry();
        EditorGUILayout.EndHorizontal();

        if (_serializedDialogue.ApplyModifiedProperties())
            EditorUtility.SetDirty(_dialogue);
    }

    private void EnsureStyles()
    {
        if (_titleStyle == null)
        {
            _titleStyle = new GUIStyle(EditorStyles.textField)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                fixedHeight = 26f
            };
            _stepTitleStyle = new GUIStyle(EditorStyles.foldoutHeader)
            {
                fontStyle = FontStyle.Bold
            };
        }
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        EditorGUI.BeginChangeCheck();
        DialogueData selected = (DialogueData)EditorGUILayout.ObjectField(_dialogue, typeof(DialogueData), false, GUILayout.MinWidth(220f));
        if (EditorGUI.EndChangeCheck())
            SetDialogue(selected);

        if (GUILayout.Button("New", EditorStyles.toolbarButton, GUILayout.Width(52f)))
            CreateDialogue();

        using (new EditorGUI.DisabledScope(_dialogue == null))
        {
            if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(52f)))
            {
                _serializedDialogue?.ApplyModifiedProperties();
                EditorUtility.SetDirty(_dialogue);
                AssetDatabase.SaveAssets();
            }

            if (GUILayout.Button("Ping", EditorStyles.toolbarButton, GUILayout.Width(48f)))
                EditorGUIUtility.PingObject(_dialogue);
        }

        GUILayout.FlexibleSpace();
        EditorGUILayout.LabelField(DefaultFolder, EditorStyles.miniLabel, GUILayout.MaxWidth(390f));
        EditorGUILayout.EndHorizontal();
    }

    private void DrawEmptyState()
    {
        GUILayout.FlexibleSpace();
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(430f));
        EditorGUILayout.LabelField("Dialogue Constructor", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Select an existing DialogueData asset or create a new one.", MessageType.Info);
        if (GUILayout.Button("Create DialogueData", GUILayout.Height(30f)))
            CreateDialogue();
        EditorGUILayout.EndVertical();
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
        GUILayout.FlexibleSpace();
    }

    private void DrawDialogue()
    {
        SerializedProperty developmentName = _serializedDialogue.FindProperty("developmentName");
        SerializedProperty id = _serializedDialogue.FindProperty("id");
        SerializedProperty steps = _serializedDialogue.FindProperty("dialogueSteps");
        SerializedProperty hasExit = _serializedDialogue.FindProperty("hasExitAnimation");
        SerializedProperty exitAnimation = _serializedDialogue.FindProperty("exitAnimationData");

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Development name", EditorStyles.miniBoldLabel);
        developmentName.stringValue = EditorGUILayout.TextField(developmentName.stringValue, _titleStyle);
        EditorGUILayout.PropertyField(id, new GUIContent("Dialogue ID"));
        EditorGUILayout.Space(8f);

        steps.isExpanded = EditorGUILayout.BeginFoldoutHeaderGroup(steps.isExpanded, $"Dialogue Steps ({steps.arraySize})");
        if (steps.isExpanded)
        {
            EditorGUI.indentLevel++;
            for (int i = 0; i < steps.arraySize; i++)
                DrawStep(steps, i);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(EditorGUI.indentLevel * 15f);
            if (GUILayout.Button("+ Add dialogue step", GUILayout.Height(28f)))
                AddStep(steps);
            EditorGUILayout.EndHorizontal();
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        EditorGUILayout.Space(8f);
        bool oldHasExit = hasExit.boolValue;
        EditorGUILayout.PropertyField(hasExit, new GUIContent("Has exit animation"));
        if (hasExit.boolValue)
        {
            if (!oldHasExit)
                GUI.FocusControl(null);
            DrawAnimationReference(exitAnimation, "Exit animation");
        }
        EditorGUILayout.Space(16f);
    }

    private void DrawStep(SerializedProperty steps, int index)
    {
        SerializedProperty step = steps.GetArrayElementAtIndex(index);
        Color previousBackground = GUI.backgroundColor;
        GUI.backgroundColor = index % 2 == 0
            ? new Color(0.48f, 0.54f, 0.63f)
            : new Color(0.14f, 0.17f, 0.22f);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        GUI.backgroundColor = previousBackground;

        EditorGUILayout.BeginHorizontal();
        step.isExpanded = EditorGUILayout.Foldout(step.isExpanded, $"Step {index + 1:00}{GetStepCaption(step)}", true, _stepTitleStyle);
        GUILayout.FlexibleSpace();
        using (new EditorGUI.DisabledScope(index == 0))
        {
            if (GUILayout.Button("▲", EditorStyles.miniButtonLeft, GUILayout.Width(28f)))
            {
                steps.MoveArrayElement(index, index - 1);
                steps.serializedObject.ApplyModifiedProperties();
                GUIUtility.ExitGUI();
            }
        }
        using (new EditorGUI.DisabledScope(index >= steps.arraySize - 1))
        {
            if (GUILayout.Button("▼", EditorStyles.miniButtonMid, GUILayout.Width(28f)))
            {
                steps.MoveArrayElement(index, index + 1);
                steps.serializedObject.ApplyModifiedProperties();
                GUIUtility.ExitGUI();
            }
        }
        if (GUILayout.Button(new GUIContent("⧉", "Duplicate this step"), EditorStyles.miniButtonMid, GUILayout.Width(28f)))
        {
            steps.InsertArrayElementAtIndex(index);
            steps.MoveArrayElement(index, index + 1);
            steps.serializedObject.ApplyModifiedProperties();
            GUIUtility.ExitGUI();
        }
        if (GUILayout.Button("×", EditorStyles.miniButtonRight, GUILayout.Width(28f)))
        {
            steps.DeleteArrayElementAtIndex(index);
            steps.serializedObject.ApplyModifiedProperties();
            GUIUtility.ExitGUI();
        }
        EditorGUILayout.EndHorizontal();

        if (step.isExpanded)
        {
            EditorGUI.indentLevel++;
            List<AvatarInfo> infos = BuildAvatarInfos();
            DrawStringList(step.FindPropertyRelative("avatarExits"), "Avatar exits", infos.Select(x => x.Key).ToList());
            DrawObjectList(step.FindPropertyRelative("avatarEntrances"), "Avatar entrances");
            DrawPresetList(step.FindPropertyRelative("avatarPresetSteps"), infos);
            DrawFeatureList(step.FindPropertyRelative("avatarSteps"), infos);

            SerializedProperty hasMessage = step.FindPropertyRelative("hasMessage");
            bool hadMessage = hasMessage.boolValue;
            EditorGUILayout.PropertyField(hasMessage, new GUIContent("Has message"));
            if (hasMessage.boolValue)
            {
                SerializedProperty message = step.FindPropertyRelative("messageData");
                if (!hadMessage && Mathf.Approximately(message.FindPropertyRelative("printSpeed").floatValue, 0f))
                    message.FindPropertyRelative("printSpeed").floatValue = 24f;
                DrawMessage(message);
            }

            SerializedProperty hasAnimation = step.FindPropertyRelative("hasAnimation");
            EditorGUILayout.PropertyField(hasAnimation, new GUIContent("Has animation"));
            if (hasAnimation.boolValue)
                DrawAnimationReference(step.FindPropertyRelative("animationData"), "Animation");

            EditorGUILayout.PropertyField(step.FindPropertyRelative("unskippableTime"), new GUIContent("Unskippable time"));
            DrawObjectList(step.FindPropertyRelative("customScriptedObjects"), "Custom scripted objects");
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(3f);
    }

    private static string GetStepCaption(SerializedProperty step)
    {
        SerializedProperty hasMessage = step.FindPropertyRelative("hasMessage");
        if (!hasMessage.boolValue)
            return string.Empty;
        string speaker = step.FindPropertyRelative("messageData").FindPropertyRelative("speakerName").stringValue;
        return string.IsNullOrWhiteSpace(speaker) ? " — Message" : " — " + speaker;
    }

    private static void DrawMessage(SerializedProperty message)
    {
        Color previousBackground = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.10f, 0.12f, 0.16f);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        GUI.backgroundColor = previousBackground;
        EditorGUILayout.LabelField("Message", EditorStyles.boldLabel);

        SerializedProperty orientation = message.FindPropertyRelative("orientation");
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PrefixLabel("Orientation");
        if (GUILayout.Toggle(orientation.enumValueIndex == (int)DialogueOrientation.Left, "Left", EditorStyles.miniButtonLeft))
            orientation.enumValueIndex = (int)DialogueOrientation.Left;
        if (GUILayout.Toggle(orientation.enumValueIndex == (int)DialogueOrientation.Right, "Right", EditorStyles.miniButtonRight))
            orientation.enumValueIndex = (int)DialogueOrientation.Right;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.PropertyField(message.FindPropertyRelative("styleColor"), new GUIContent("Style color"));
        EditorGUILayout.PropertyField(message.FindPropertyRelative("speakerName"), new GUIContent("Speaker"));
        EditorGUILayout.PropertyField(message.FindPropertyRelative("message"), new GUIContent("Text"));
        EditorGUILayout.PropertyField(message.FindPropertyRelative("printSpeed"), new GUIContent("Print speed"));
        EditorGUILayout.EndVertical();
    }

    private void DrawPresetList(SerializedProperty list, List<AvatarInfo> infos)
    {
        DrawListHeader(list, "Avatar preset steps");
        if (!list.isExpanded)
            return;

        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty item = list.GetArrayElementAtIndex(i);
            SerializedProperty avatar = item.FindPropertyRelative("avatarKey");
            SerializedProperty preset = item.FindPropertyRelative("presetKey");
            EditorGUILayout.BeginHorizontal();
            DrawStringPopup(avatar, GUIContent.none, infos.Select(x => x.Key));
            AvatarInfo info = infos.FirstOrDefault(x => x.Key == avatar.stringValue);
            DrawStringPopup(preset, GUIContent.none, info != null ? info.Presets : Enumerable.Empty<string>());
            if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(24f)))
            {
                list.DeleteArrayElementAtIndex(i);
                list.serializedObject.ApplyModifiedProperties();
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawFeatureList(SerializedProperty list, List<AvatarInfo> infos)
    {
        DrawListHeader(list, "Avatar feature steps");
        if (!list.isExpanded)
            return;

        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty item = list.GetArrayElementAtIndex(i);
            SerializedProperty avatar = item.FindPropertyRelative("avatarKey");
            SerializedProperty feature = item.FindPropertyRelative("featureKey");
            SerializedProperty type = item.FindPropertyRelative("featureTypeKey");
            AvatarInfo info = infos.FirstOrDefault(x => x.Key == avatar.stringValue);

            EditorGUILayout.BeginHorizontal();
            DrawStringPopup(avatar, GUIContent.none, infos.Select(x => x.Key));
            info = infos.FirstOrDefault(x => x.Key == avatar.stringValue);
            DrawStringPopup(feature, GUIContent.none, info != null ? info.Features.Keys : Enumerable.Empty<string>());
            IEnumerable<string> types = info != null && info.Features.TryGetValue(feature.stringValue, out List<string> found)
                ? found
                : Enumerable.Empty<string>();
            DrawStringPopup(type, GUIContent.none, types);
            if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(24f)))
            {
                list.DeleteArrayElementAtIndex(i);
                list.serializedObject.ApplyModifiedProperties();
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private static void DrawStringList(SerializedProperty list, string label, List<string> choices)
    {
        DrawListHeader(list, label);
        if (!list.isExpanded)
            return;

        for (int i = 0; i < list.arraySize; i++)
        {
            EditorGUILayout.BeginHorizontal();
            DrawStringPopup(list.GetArrayElementAtIndex(i), GUIContent.none, choices);
            if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(24f)))
            {
                list.DeleteArrayElementAtIndex(i);
                list.serializedObject.ApplyModifiedProperties();
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private static void DrawObjectList(SerializedProperty list, string label)
    {
        DrawListHeader(list, label);
        if (!list.isExpanded)
            return;

        for (int i = 0; i < list.arraySize; i++)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(list.GetArrayElementAtIndex(i), GUIContent.none);
            if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(24f)))
            {
                DeleteArrayElement(list, i);
                list.serializedObject.ApplyModifiedProperties();
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private static void DrawListHeader(SerializedProperty list, string label)
    {
        EditorGUILayout.BeginHorizontal();
        list.isExpanded = EditorGUILayout.Foldout(list.isExpanded, $"{label} ({list.arraySize})", true);
        if (GUILayout.Button("+", EditorStyles.miniButton, GUILayout.Width(26f)))
        {
            int index = list.arraySize;
            list.arraySize++;
            ResetArrayItem(list.GetArrayElementAtIndex(index));
            list.isExpanded = true;
        }
        EditorGUILayout.EndHorizontal();
    }

    private static void DrawStringPopup(SerializedProperty property, GUIContent label, IEnumerable<string> source)
    {
        List<string> values = source.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        if (!string.IsNullOrEmpty(property.stringValue) && !values.Contains(property.stringValue))
            values.Insert(0, property.stringValue);
        values.Insert(0, "<None>");

        int current = string.IsNullOrEmpty(property.stringValue) ? 0 : Mathf.Max(0, values.IndexOf(property.stringValue));
        int selected = EditorGUILayout.Popup(label, current, values.ToArray());
        property.stringValue = selected <= 0 ? string.Empty : values[selected];
    }

    private static void DrawAnimationReference(SerializedProperty reference, string label)
    {
        EditorGUILayout.PropertyField(reference, new GUIContent(label));
    }

    private void DrawAvatarRegistry()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(RegistryWidth), GUILayout.ExpandHeight(true));
        EditorGUILayout.LabelField("Avatar sources", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Drag DialogueAvatar prefabs here. Their avatar, preset, feature and type keys will become dropdown choices.", MessageType.Info);

        Rect dropRect = GUILayoutUtility.GetRect(0f, 46f, GUILayout.ExpandWidth(true));
        GUI.Box(dropRect, "Drop avatar prefabs here", EditorStyles.helpBox);
        HandleAvatarDrop(dropRect);

        _registryScroll = EditorGUILayout.BeginScrollView(_registryScroll);
        for (int i = 0; i < _avatarSources.Count; i++)
        {
            DialogueAvatar source = _avatarSources[i];
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            DialogueAvatar changed = (DialogueAvatar)EditorGUILayout.ObjectField(source, typeof(DialogueAvatar), false);
            if (changed != source)
                _avatarSources[i] = changed;
            if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(24f)))
            {
                _avatarSources.RemoveAt(i);
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();

            AvatarInfo info = ReadAvatarInfo(_avatarSources[i]);
            if (info != null)
            {
                EditorGUILayout.LabelField(string.IsNullOrEmpty(info.Key) ? "<empty avatar key>" : info.Key, EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"{info.Presets.Count} presets · {info.Features.Count} features", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndVertical();
        }
        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("+ Add avatar source"))
            _avatarSources.Add(null);
        EditorGUILayout.EndVertical();
    }

    private void HandleAvatarDrop(Rect rect)
    {
        Event evt = Event.current;
        if (!rect.Contains(evt.mousePosition) || (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform))
            return;

        bool hasAvatar = DragAndDrop.objectReferences.Any(x => GetDialogueAvatarFromObject(x) != null);
        DragAndDrop.visualMode = hasAvatar ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected;
        if (evt.type == EventType.DragPerform && hasAvatar)
        {
            DragAndDrop.AcceptDrag();
            foreach (UnityEngine.Object dragged in DragAndDrop.objectReferences)
            {
                DialogueAvatar avatar = GetDialogueAvatarFromObject(dragged);
                if (avatar != null && !_avatarSources.Contains(avatar))
                    _avatarSources.Add(avatar);
            }
        }
        evt.Use();
    }

    private static DialogueAvatar GetDialogueAvatarFromObject(UnityEngine.Object obj)
    {
        if (obj is DialogueAvatar avatar)
            return avatar;
        if (obj is GameObject gameObject)
            return gameObject.GetComponent<DialogueAvatar>();
        return null;
    }

    private List<AvatarInfo> BuildAvatarInfos()
    {
        return _avatarSources.Select(ReadAvatarInfo).Where(x => x != null && !string.IsNullOrEmpty(x.Key)).ToList();
    }

    private static AvatarInfo ReadAvatarInfo(DialogueAvatar avatar)
    {
        if (avatar == null)
            return null;

        SerializedObject serialized = new SerializedObject(avatar);
        AvatarInfo info = new AvatarInfo
        {
            Source = avatar,
            Key = serialized.FindProperty("avatarKey").stringValue
        };

        SerializedProperty features = serialized.FindProperty("features");
        for (int i = 0; i < features.arraySize; i++)
        {
            SerializedProperty feature = features.GetArrayElementAtIndex(i);
            string featureKey = feature.FindPropertyRelative("featureKey").stringValue;
            if (string.IsNullOrEmpty(featureKey))
                continue;
            List<string> typeKeys = new List<string>();
            SerializedProperty types = feature.FindPropertyRelative("featureTypes");
            for (int j = 0; j < types.arraySize; j++)
                typeKeys.Add(types.GetArrayElementAtIndex(j).FindPropertyRelative("key").stringValue);
            info.Features[featureKey] = typeKeys;
        }

        SerializedProperty presets = serialized.FindProperty("presets");
        for (int i = 0; i < presets.arraySize; i++)
            info.Presets.Add(presets.GetArrayElementAtIndex(i).FindPropertyRelative("presetKey").stringValue);
        return info;
    }

    private void CreateDialogue()
    {
        EnsureFolder(DefaultFolder);
        string path = EditorUtility.SaveFilePanelInProject(
            "Create DialogueData",
            "NewDialogue",
            "asset",
            "Choose a name for the dialogue asset.",
            DefaultFolder);
        if (string.IsNullOrEmpty(path))
            return;

        DialogueData asset = CreateInstance<DialogueData>();
        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        SetDialogue(asset);
        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
    }

    private static void AddStep(SerializedProperty steps)
    {
        int index = steps.arraySize;
        steps.arraySize++;
        SerializedProperty step = steps.GetArrayElementAtIndex(index);
        ResetArrayItem(step);
        step.FindPropertyRelative("unskippableTime").floatValue = 0f;
        step.FindPropertyRelative("messageData").FindPropertyRelative("printSpeed").floatValue = 24f;
        step.isExpanded = true;
    }

    private static void ResetArrayItem(SerializedProperty property)
    {
        if (property.isArray && property.propertyType != SerializedPropertyType.String)
        {
            property.arraySize = 0;
            return;
        }

        switch (property.propertyType)
        {
            case SerializedPropertyType.String: property.stringValue = string.Empty; return;
            case SerializedPropertyType.Boolean: property.boolValue = false; return;
            case SerializedPropertyType.Integer: property.intValue = 0; return;
            case SerializedPropertyType.Float: property.floatValue = 0f; return;
            case SerializedPropertyType.ObjectReference: property.objectReferenceValue = null; return;
            case SerializedPropertyType.Color: property.colorValue = Color.white; return;
            case SerializedPropertyType.Enum: property.enumValueIndex = 0; return;
        }

        int parentDepth = property.depth;
        SerializedProperty child = property.Copy();
        if (!child.NextVisible(true))
            return;

        while (child.depth > parentDepth)
        {
            if (child.depth == parentDepth + 1)
                ResetArrayItem(child);
            if (!child.NextVisible(false))
                break;
        }
    }

    private static void DeleteArrayElement(SerializedProperty array, int index)
    {
        int size = array.arraySize;
        array.DeleteArrayElementAtIndex(index);
        if (array.arraySize == size)
            array.DeleteArrayElementAtIndex(index);
    }

    private void SetDialogue(DialogueData dialogue)
    {
        _dialogue = dialogue;
        _serializedDialogue = dialogue == null ? null : new SerializedObject(dialogue);
    }

    private void EnsureSerializedDialogue()
    {
        if (_serializedDialogue == null || _serializedDialogue.targetObject != _dialogue)
            _serializedDialogue = new SerializedObject(_dialogue);
    }

    private static void EnsureFolder(string folder)
    {
        string[] parts = folder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
