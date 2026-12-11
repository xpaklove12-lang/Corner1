#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 디버그 창의 "대화 & 엔딩" 탭.
    /// 현재 손님의 대화 장면(노드) 검색·즉시 점프와 엔딩 목록 즉시 재생을 제공한다.
    /// </summary>
    public class DebugDialogueTab
    {
        private string _nodeSearch = "";

        /// <summary>
        /// 대화 노드 점프와 엔딩 즉시 재생 UI를 그린다.
        /// director(현재 씬의 EyeMazeDirector, 없으면 null)와 sectionStyle을 사용한다.
        /// </summary>
        public void Draw(EyeMazeDirector director, GUIStyle sectionStyle)
        {
            if (director == null)
            {
                GUILayout.BeginVertical(sectionStyle);
                GUILayout.Label("이 씬에는 EyeMazeDirector가 없습니다.");
                GUILayout.EndVertical();
                return;
            }

            DrawEndings(director, sectionStyle);
            DrawDialogueNodes(director, sectionStyle);
        }

        /// <summary>
        /// 현재 손님의 엔딩 목록과 즉시 재생 버튼을 그린다.
        /// director와 sectionStyle을 사용하며, 버튼 클릭 시 Ending.StartEnding을 호출한다.
        /// </summary>
        private void DrawEndings(EyeMazeDirector director, GUIStyle sectionStyle)
        {
            GUILayout.BeginVertical(sectionStyle);
            List<EndingDef> endings = director.Client.Endings;
            int count = endings != null ? endings.Count : 0;
            GUILayout.Label($"<b>엔딩 즉시 재생</b> ({count}개)");

            if (count == 0)
            {
                GUILayout.Label("등록된 엔딩이 없습니다.");
            }
            else
            {
                foreach (EndingDef ending in endings)
                {
                    if (ending == null || string.IsNullOrEmpty(ending.Id)) continue;
                    GUILayout.BeginHorizontal();
                    string preview = ending.Lines != null && ending.Lines.Count > 0 ? Truncate(ending.Lines[0], 24) : "";
                    GUILayout.Label($"{ending.Id}  {preview}");
                    if (GUILayout.Button("재생", GUILayout.Width(54f)))
                    {
                        director.Ending.StartEnding(ending.Id, null);
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndVertical();
        }

        /// <summary>
        /// 현재 대화 노드 정보와 전체 노드 검색·즉시 이동 버튼을 그린다.
        /// director와 sectionStyle을 사용하며, 버튼 클릭 시 Dialogue.JumpToNode를 호출한다.
        /// </summary>
        private void DrawDialogueNodes(EyeMazeDirector director, GUIStyle sectionStyle)
        {
            GUILayout.BeginVertical(sectionStyle);
            DialogueScript script = director.Client.Script;
            DialogueScript.Node current = director.Dialogue.CurrentNode;
            string currentId = current != null ? current.Id : "(없음)";
            GUILayout.Label($"<b>대화 노드 점프</b>  |  현재: {currentId}");

            if (script == null || script.Nodes.Count == 0)
            {
                GUILayout.Label("불러온 대화 스크립트가 없습니다.");
                GUILayout.EndVertical();
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("검색", GUILayout.Width(34f));
            _nodeSearch = GUILayout.TextField(_nodeSearch ?? "");
            GUILayout.EndHorizontal();

            string query = (_nodeSearch ?? "").Trim();
            int shown = 0;

            foreach (DialogueScript.Node node in script.Nodes)
            {
                if (node == null) continue;
                if (query.Length > 0
                    && node.Id.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && (node.Trigger == null || node.Trigger.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                    && (node.Situation == null || node.Situation.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0))
                {
                    continue;
                }

                shown++;
                bool isCurrent = current != null && current.Id == node.Id;
                GUILayout.BeginHorizontal();
                string triggerTag = string.IsNullOrEmpty(node.Trigger) ? "" : $" [{node.Trigger}]";
                string preview = Truncate(node.Situation, 22);
                string prefix = isCurrent ? "▶ " : "";
                GUILayout.Label($"{prefix}{node.Id}{triggerTag}  {preview}");
                if (GUILayout.Button("이동", GUILayout.Width(54f)))
                {
                    director.Dialogue.JumpToNode(node.Id);
                }
                GUILayout.EndHorizontal();
            }

            if (shown == 0) GUILayout.Label("일치하는 대화 노드가 없습니다.");
            GUILayout.EndVertical();
        }

        /// <summary>
        /// 긴 줄을 한 줄 미리보기 길이로 잘라 말줄임표를 붙인다.
        /// text와 maxLength를 사용하며, 정리된 문자열을 반환한다.
        /// </summary>
        private static string Truncate(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string single = text.Replace("\r", "").Replace("\n", " ").Trim();
            if (single.Length <= maxLength) return single;
            return single.Substring(0, maxLength) + "…";
        }
    }
}
#endif
