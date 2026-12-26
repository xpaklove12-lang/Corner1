using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 빌드를 뽑기 전에 점검을 돌리고 찾은 문제를 목록으로 보여 주는 창. 줄을 누르면 문제가 있는 파일이 골라진다.
    /// </summary>
    internal sealed class BuildCheckWindow : EditorWindow
    {
        private List<BuildIssue> _issues;
        private Vector2 _scroll;
        private string _compileResult = "";

        /// <summary>메뉴에서 창을 열고 바로 점검한다. 입력값은 없으며, 창과 문제 목록을 바꾼다.</summary>
        [MenuItem("EyeMaze/빌드 점검")]
        private static void Open()
        {
            var window = GetWindow<BuildCheckWindow>("빌드 점검");
            window.minSize = new Vector2(620f, 320f);
            window.Check();
        }

        void OnGUI()
        {
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("다시 점검", GUILayout.Height(28f))) Check();
                if (GUILayout.Button("빌드용 컴파일", GUILayout.Height(28f))) Compile();
            }
            if (_compileResult.Length > 0) EditorGUILayout.LabelField(_compileResult);
            if (_issues == null) return;

            int errors = _issues.Count(issue => issue.IsError);
            EditorGUILayout.LabelField(_issues.Count == 0 ? "찾은 문제가 없습니다." : "오류 " + errors + "개, 경고 " + (_issues.Count - errors) + "개", EditorStyles.boldLabel);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (BuildIssue issue in _issues) DrawIssue(issue);
            EditorGUILayout.EndScrollView();
        }

        /// <summary>문제 issue 한 줄을 그리고, 누르면 문제가 있는 파일을 고른다.</summary>
        private static void DrawIssue(BuildIssue issue)
        {
            EditorGUILayout.HelpBox(issue.Message, issue.IsError ? MessageType.Error : MessageType.Warning);
            if (issue.AssetPath.Length == 0) return;
            Rect line = GUILayoutUtility.GetLastRect();
            EditorGUIUtility.AddCursorRect(line, MouseCursor.Link);
            if (!GUI.Button(line, GUIContent.none, GUIStyle.none)) return;
            Object file = AssetDatabase.LoadMainAssetAtPath(issue.AssetPath);
            Selection.activeObject = file;
            EditorGUIUtility.PingObject(file);
        }

        /// <summary>점검을 돌리고 목록을 새로 채운다. 지금 Build Settings의 개발용 빌드 선택을 사용하며, _issues를 바꾼다.</summary>
        private void Check()
        {
            _issues = BuildChecker.Run(EditorUserBuildSettings.development);
            Repaint();
        }

        /// <summary>스크립트를 빌드용으로 컴파일해 보고 결과를 적는다. 입력값은 없으며, _compileResult를 바꾼다.</summary>
        private void Compile()
        {
            _compileResult = BuildChecker.CompileForPlayer() ? "빌드용 컴파일: 통과" : "빌드용 컴파일: 실패. 까닭은 Console에 있습니다.";
        }
    }
}
