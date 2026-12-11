using System.Collections.Generic;

using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 다른 곳에서 바뀐 대사 CSV를 덮어쓰기 전에 달라지는 줄을 보여 주고 확인을 받는 창.
    /// </summary>
    public class DialogueCsvDiffWindow : EditorWindow
    {
        private static readonly Color REMOVED = new Color(0.55f, 0.2f, 0.2f, 0.35f);
        private static readonly Color ADDED = new Color(0.2f, 0.5f, 0.25f, 0.35f);

        private string _reason = "";
        private List<string> _lines = new List<string>();
        private Vector2 _scroll;
        private bool _onlyChanges = true;
        private bool _accepted;

        /// <summary>
        /// 차이 창을 띄우고 닫힐 때까지 기다린다.
        /// csvPath, reason, lines(차이 줄)를 사용하며, 덮어쓰기를 누르면 true를 반환한다.
        /// </summary>
        public static bool Confirm(string csvPath, string reason, List<string> lines)
        {
            var window = CreateInstance<DialogueCsvDiffWindow>();
            window.titleContent = new GUIContent("CSV 덮어쓰기 확인: " + csvPath);
            window._reason = reason;
            window._lines = lines;
            window.minSize = new Vector2(640f, 420f);
            window.ShowModalUtility();
            return window._accepted;
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox(_reason, MessageType.Warning);
            int removed = _lines.FindAll(l => l.StartsWith("- ")).Count, added = _lines.FindAll(l => l.StartsWith("+ ")).Count;
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"빠지는 줄 {removed} · 들어가는 줄 {added}", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            _onlyChanges = GUILayout.Toggle(_onlyChanges, "바뀐 줄만 보기");
            EditorGUILayout.EndHorizontal();

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (string line in _lines)
            {
                bool changed = line.StartsWith("- ") || line.StartsWith("+ ");
                if (_onlyChanges && !changed) continue;
                Rect r = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
                if (line.StartsWith("- ")) EditorGUI.DrawRect(r, REMOVED);
                else if (line.StartsWith("+ ")) EditorGUI.DrawRect(r, ADDED);
                EditorGUI.LabelField(r, line);
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("취소", GUILayout.Width(100f))) Close();
            if (GUILayout.Button("덮어쓰기", GUILayout.Width(100f)))
            {
                _accepted = true;
                Close();
            }
            EditorGUILayout.EndHorizontal();
        }
    }
}
