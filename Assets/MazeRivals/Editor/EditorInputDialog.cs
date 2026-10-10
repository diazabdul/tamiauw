using UnityEditor;
using UnityEngine;

public class EditorInputDialog : EditorWindow
{
    string _input;
    string _message;
    string _result;
    bool _confirmed;
    bool _closed;

    public static string Show(string title, string message, string defaultValue = "")
    {
        var window = CreateInstance<EditorInputDialog>();
        window.titleContent = new GUIContent(title);
        window._message = message;
        window._input = defaultValue;
        window._confirmed = false;
        window._closed = false;
        window.minSize = new Vector2(350, 120);
        window.maxSize = new Vector2(350, 120);
        window.ShowModal();

        return window._confirmed ? window._result : null;
    }

    void OnGUI()
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField(_message, EditorStyles.wordWrappedLabel);
        EditorGUILayout.Space(5);
        _input = EditorGUILayout.TextField(_input);
        EditorGUILayout.Space(10);

        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Batal", GUILayout.Width(80)))
        {
            _confirmed = false;
            _closed = true;
            Close();
        }

        if (GUILayout.Button("OK", GUILayout.Width(80)))
        {
            _result = _input;
            _confirmed = true;
            _closed = true;
            Close();
        }

        EditorGUILayout.EndHorizontal();
    }
}
