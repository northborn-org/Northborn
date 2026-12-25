using System;
using UnityEditor;
using UnityEngine;

namespace TheNorth.Assets.Editor
{
    internal class InputWindow : EditorWindow
    {
        private string _inputValue;
        private Action<string> _onConfirm;

        public static void ShowWindow(string title, string defaultValue, Action<string> onConfirm)
        {
            var window = GetWindow<InputWindow>(true, title, true);
            window._onConfirm = onConfirm;
            window._inputValue = defaultValue;
            window.minSize = new Vector2(300, 80);
            window.maxSize = window.minSize;
            window.CenterOnMainWin();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            _inputValue = EditorGUILayout.TextField("Название:", _inputValue);

            EditorGUILayout.Space(10);
            if (GUILayout.Button("Подтвердить") || (Event.current.isKey && Event.current.keyCode == KeyCode.Return))
            {
                if (!string.IsNullOrEmpty(_inputValue))
                {
                    _onConfirm?.Invoke(_inputValue);
                    Close();
                }
            }
        }
    }

    public static class EditorWindowExtensions
    {
        public static void CenterOnMainWin(this EditorWindow window)
        {
            var main = EditorGUIUtility.GetMainWindowPosition();
            var pos = window.position;
            var w = (main.width - pos.width) * 0.5f;
            var h = (main.height - pos.height) * 0.5f;
            pos.x = main.x + w;
            pos.y = main.y + h;
            window.position = pos;
        }
    }
}
