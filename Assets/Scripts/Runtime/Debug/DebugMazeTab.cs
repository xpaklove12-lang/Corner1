#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 디버그 창의 "미로 & 눈" 탭.
    /// 링 미로(RingMaze, RingMazePlayer)의 상태 조회 및 제어를 제공한다.
    /// </summary>
    public class DebugMazeTab
    {
        /// <summary>
        /// 현재 씬에 링 미로가 있으면 제어 UI를 그린다.
        /// ringMaze, ringPlayer, sectionStyle을 사용한다.
        /// </summary>
        public void Draw(RingMaze ringMaze, RingMazePlayer ringPlayer, GUIStyle sectionStyle)
        {
            if (ringMaze == null)
            {
                GUILayout.BeginVertical(sectionStyle);
                GUILayout.Label("이 씬에는 링 미로(RingMaze)가 없습니다.");
                GUILayout.EndVertical();
                return;
            }
            DrawRingMaze(ringMaze, ringPlayer, sectionStyle);
        }

        /// <summary>
        /// 링 미로(RingMaze, RingMazePlayer)의 스테이지 점프와 즉시 클리어 UI를 그린다.
        /// ringMaze, ringPlayer, sectionStyle을 사용하며, 버튼 클릭 시 스테이지와 플레이어 상태를 바꾼다.
        /// </summary>
        private void DrawRingMaze(RingMaze ringMaze, RingMazePlayer ringPlayer, GUIStyle sectionStyle)
        {
            GUILayout.BeginVertical(sectionStyle);
            GUILayout.Label($"<b>링 미로 (EyePeek)</b>  |  스테이지: {ringMaze.Stage + 1} / {ringMaze.StageCount}");

            if (ringPlayer == null)
            {
                GUILayout.Label("RingMazePlayer를 찾지 못했습니다.");
                GUILayout.EndVertical();
                return;
            }

            GUILayout.BeginHorizontal();
            GUI.enabled = ringMaze.Stage > 0;
            if (GUILayout.Button("◀ 이전 스테이지")) ringPlayer.JumpToStage(ringMaze.Stage - 1);
            GUI.enabled = ringMaze.Stage < ringMaze.StageCount - 1;
            if (GUILayout.Button("다음 스테이지 ▶")) ringPlayer.JumpToStage(ringMaze.Stage + 1);
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("현재 스테이지 재시작")) ringPlayer.JumpToStage(ringMaze.Stage);
            if (GUILayout.Button("현재 스테이지 즉시 클리어")) ringPlayer.ClearCurrentStage();
            GUILayout.EndHorizontal();

            if (ringMaze.StageCount > 0)
            {
                GUILayout.Space(4f);
                GUILayout.Label("스테이지 바로 이동:");
                const int perRow = 5;
                for (int i = 0; i < ringMaze.StageCount; i += perRow)
                {
                    GUILayout.BeginHorizontal();
                    for (int j = i; j < Mathf.Min(i + perRow, ringMaze.StageCount); j++)
                    {
                        string label = j == ringMaze.Stage ? $"[{j + 1}]" : $"{j + 1}";
                        if (GUILayout.Button(label)) ringPlayer.JumpToStage(j);
                    }
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.EndVertical();
        }
    }
}
#endif
