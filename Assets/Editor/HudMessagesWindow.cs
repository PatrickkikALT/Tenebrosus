using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public class HudMessagesWindow : EditorWindow
{
    private const string EnumPath = "Assets/Scripts/UI/HudMessageId.cs";
    private const string NewLibraryPath = "Assets/HUD Messages.asset";

    private static readonly Regex IdentifierPattern = new("^[A-Za-z_][A-Za-z0-9_]*$");
    private static readonly Regex PlaceholderPattern = new(@"\{(\d+)");

    private HudMessageLibrary _library;
    private SerializedObject _libraryObject;
    private SerializedProperty _messages;
    private int _selected = -1;
    private string _search = "";
    private Vector2 _listScroll;
    private Vector2 _detailScroll;
    private readonly List<string> _previewArgs = new();
    private GUIStyle _wrappedTextArea;

    [MenuItem("Tenebrosus/HUD Messages")]
    private static void Open()
    {
        GetWindow<HudMessagesWindow>("HUD Messages");
    }

    private void OnEnable()
    {
        Load();
    }

    private void OnProjectChange()
    {
        if (_library == null) Load();
        Repaint();
    }

    private void Load()
    {
        string guid = AssetDatabase.FindAssets($"t:{nameof(HudMessageLibrary)}").FirstOrDefault();
        _library = guid == null
            ? null
            : AssetDatabase.LoadAssetAtPath<HudMessageLibrary>(AssetDatabase.GUIDToAssetPath(guid));
        _libraryObject = _library != null ? new SerializedObject(_library) : null;
        _messages = _libraryObject?.FindProperty("messages");
        _selected = _messages != null && _messages.arraySize > 0 ? 0 : -1;
    }

    private void OnGUI()
    {
        if (_library == null)
        {
            DrawMissingLibrary();
            return;
        }

        _libraryObject.Update();
        List<string> errors = Validate();
        DrawToolbar(errors);
        EditorGUILayout.BeginHorizontal();
        DrawList();
        DrawDetails();
        EditorGUILayout.EndHorizontal();
        _libraryObject.ApplyModifiedProperties();
    }

    private void DrawMissingLibrary()
    {
        EditorGUILayout.HelpBox("No HUD message library found.", MessageType.Info);
        if (!GUILayout.Button("Create HUD Messages asset")) return;
        AssetDatabase.CreateAsset(CreateInstance<HudMessageLibrary>(), NewLibraryPath);
        AssetDatabase.SaveAssets();
        Load();
        GUIUtility.ExitGUI();
    }

    private void DrawToolbar(List<string> errors)
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("Select asset", EditorStyles.toolbarButton, GUILayout.Width(90f)))
            Ping(_library);
        GUILayout.FlexibleSpace();
        bool outOfDate = IsOutOfDate();
        GUILayout.Label(outOfDate ? "Code out of date" : "Code up to date", EditorStyles.miniLabel);
        using (new EditorGUI.DisabledScope(errors.Count > 0 || !outOfDate))
            if (GUILayout.Button("Apply to code", EditorStyles.toolbarButton, GUILayout.Width(100f)))
            {
                Apply();
                GUIUtility.ExitGUI();
            }

        EditorGUILayout.EndHorizontal();
        foreach (string error in errors)
            EditorGUILayout.HelpBox(error, MessageType.Error);
        if (outOfDate && errors.Count == 0)
            EditorGUILayout.HelpBox(
                "Ids changed since the last apply. Apply to regenerate HudMessageId so code can use them.",
                MessageType.Warning);
    }

    private void DrawList()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(230f));
        _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
        _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
        for (int i = 0; i < _messages.arraySize; i++)
        {
            SerializedProperty message = _messages.GetArrayElementAtIndex(i);
            string id = message.FindPropertyRelative("id").stringValue;
            string text = message.FindPropertyRelative("text").stringValue;
            if (_search.Length > 0 && !Matches(id, _search) && !Matches(text, _search)) continue;
            string label = string.IsNullOrEmpty(id) ? "(no id)" : id;
            bool selected = i == _selected;
            if (!GUILayout.Toggle(selected, label, "Button") || selected) continue;
            Select(i);
            GUIUtility.ExitGUI();
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.Space();
        if (GUILayout.Button("Add message"))
        {
            AddMessage();
            GUIUtility.ExitGUI();
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawDetails()
    {
        EditorGUILayout.BeginVertical();
        _detailScroll = EditorGUILayout.BeginScrollView(_detailScroll);
        if (_selected < 0 || _selected >= _messages.arraySize)
        {
            EditorGUILayout.HelpBox("Select a message on the left, or add one.", MessageType.Info);
        }
        else
        {
            DrawMessage(_messages.GetArrayElementAtIndex(_selected));
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private void DrawMessage(SerializedProperty message)
    {
        SerializedProperty id = message.FindPropertyRelative("id");
        SerializedProperty text = message.FindPropertyRelative("text");
        SerializedProperty duration = message.FindPropertyRelative("duration");

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Message", EditorStyles.largeLabel);
        if (GUILayout.Button("Duplicate", GUILayout.Width(80f)))
        {
            Duplicate(_selected);
            GUIUtility.ExitGUI();
        }

        if (GUILayout.Button("Delete", GUILayout.Width(80f)) && ConfirmDelete(id.stringValue))
        {
            Delete(_selected);
            GUIUtility.ExitGUI();
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.PropertyField(id);
        EditorGUILayout.PropertyField(duration, new GUIContent("Duration (s)"));
        EditorGUILayout.LabelField("Text");
        _wrappedTextArea ??= new GUIStyle(EditorStyles.textArea) { wordWrap = true };
        text.stringValue = EditorGUILayout.TextArea(text.stringValue, _wrappedTextArea, GUILayout.MinHeight(70f));

        int argCount = ArgumentCount(text.stringValue);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Usage in code", EditorStyles.boldLabel);
        EditorGUILayout.SelectableLabel(UsageSnippet(id.stringValue, argCount), EditorStyles.textField,
            GUILayout.Height(EditorGUIUtility.singleLineHeight));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
        while (_previewArgs.Count < argCount) _previewArgs.Add("");
        for (int i = 0; i < argCount; i++)
            _previewArgs[i] = EditorGUILayout.TextField($"{{{i}}}", _previewArgs[i]);
        bool valid = IsValidFormat(text.stringValue);
        string preview = valid ? Preview(text.stringValue, argCount) : "The text has a stray { or }.";
        EditorGUILayout.HelpBox(preview, valid ? MessageType.None : MessageType.Error);

        using (new EditorGUI.DisabledScope(!valid || !Application.isPlaying))
            if (GUILayout.Button(Application.isPlaying ? "Show in game" : "Show in game (enter play mode)"))
                ShowInGame(_library.Messages[_selected], argCount);
    }

    private List<string> Validate()
    {
        List<string> errors = new();
        HashSet<string> seen = new();
        for (int i = 0; i < _messages.arraySize; i++)
        {
            SerializedProperty message = _messages.GetArrayElementAtIndex(i);
            string id = message.FindPropertyRelative("id").stringValue;
            if (!IdentifierPattern.IsMatch(id))
                errors.Add($"Message {i + 1} has an invalid id \"{id}\". Use letters, digits and underscores.");
            else if (!seen.Add(id))
                errors.Add($"Id \"{id}\" is used more than once.");
            if (!IsValidFormat(message.FindPropertyRelative("text").stringValue))
                errors.Add($"\"{id}\" has broken braces in its text. Use {{{{ and }}}} for literal braces.");
        }

        return errors;
    }

    private bool IsOutOfDate()
    {
        IEnumerable<string> ids = _library.Messages.Select(message => message.Id).OrderBy(id => id);
        IEnumerable<string> names = Enum.GetNames(typeof(HudMessageId)).OrderBy(name => name);
        return !ids.SequenceEqual(names);
    }

    private void Apply()
    {
        string[] removed = Enum.GetNames(typeof(HudMessageId))
            .Except(_library.Messages.Select(message => message.Id)).ToArray();
        if (removed.Length > 0 && !EditorUtility.DisplayDialog("Apply HUD messages",
                $"These ids will be removed from code and anything still using them will stop compiling:\n\n{string.Join("\n", removed)}",
                "Apply", "Cancel"))
            return;

        StringBuilder builder = new();
        builder.Append("public enum HudMessageId\n{\n");
        for (int i = 0; i < _library.Messages.Count; i++)
        {
            builder.Append("    ").Append(_library.Messages[i].Id);
            if (i < _library.Messages.Count - 1) builder.Append(',');
            builder.Append('\n');
        }

        builder.Append("}\n");
        File.WriteAllText(EnumPath, builder.ToString());
        EditorUtility.SetDirty(_library);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(EnumPath);
    }

    private void Select(int index)
    {
        _selected = index;
        _previewArgs.Clear();
        GUI.FocusControl(null);
    }

    private void AddMessage()
    {
        int index = _messages.arraySize;
        _messages.InsertArrayElementAtIndex(index);
        SerializedProperty message = _messages.GetArrayElementAtIndex(index);
        message.FindPropertyRelative("id").stringValue = UniqueId("NewMessage");
        message.FindPropertyRelative("text").stringValue = "";
        message.FindPropertyRelative("duration").floatValue = 3f;
        _libraryObject.ApplyModifiedProperties();
        Select(index);
    }

    private void Duplicate(int index)
    {
        string id = _messages.GetArrayElementAtIndex(index).FindPropertyRelative("id").stringValue;
        _messages.InsertArrayElementAtIndex(index);
        _messages.GetArrayElementAtIndex(index + 1).FindPropertyRelative("id").stringValue = UniqueId(id);
        _libraryObject.ApplyModifiedProperties();
        Select(index + 1);
    }

    private void Delete(int index)
    {
        _messages.DeleteArrayElementAtIndex(index);
        _libraryObject.ApplyModifiedProperties();
        Select(Mathf.Min(index, _messages.arraySize - 1));
    }

    private static bool ConfirmDelete(string id)
    {
        return EditorUtility.DisplayDialog("Delete message", $"Delete \"{id}\"?", "Delete", "Cancel");
    }

    private string UniqueId(string baseId)
    {
        HashSet<string> ids = new();
        for (int i = 0; i < _messages.arraySize; i++)
            ids.Add(_messages.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue);
        string id = baseId;
        for (int suffix = 2; ids.Contains(id); suffix++)
            id = baseId + suffix;
        return id;
    }

    private string Preview(string text, int argCount)
    {
        object[] args = new object[argCount];
        for (int i = 0; i < argCount; i++)
            args[i] = _previewArgs[i].Length > 0 ? _previewArgs[i] : $"{{{i}}}";
        return string.Format(text, args);
    }

    private static bool IsValidFormat(string text)
    {
        try
        {
            string.Format(text, new object[ArgumentCount(text)]);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private void ShowInGame(HudMessage message, int argCount)
    {
        Hud hud = FindFirstObjectByType<Hud>();
        if (hud == null) return;
        object[] args = new object[argCount];
        for (int i = 0; i < argCount; i++)
            args[i] = _previewArgs[i];
        hud.ShowMessage(message, args);
    }

    private static int ArgumentCount(string text)
    {
        int count = 0;
        foreach (Match match in PlaceholderPattern.Matches(text))
            count = Mathf.Max(count, int.Parse(match.Groups[1].Value) + 1);
        return count;
    }

    private static string UsageSnippet(string id, int argCount)
    {
        string args = string.Concat(Enumerable.Range(0, argCount).Select(i => $", arg{i}"));
        return $"hud.ShowMessage(HudMessageId.{id}{args});";
    }

    private static bool Matches(string value, string search)
    {
        return value != null && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void Ping(UnityEngine.Object asset)
    {
        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
    }
}
