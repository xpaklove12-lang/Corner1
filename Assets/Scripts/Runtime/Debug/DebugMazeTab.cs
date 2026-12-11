#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 디버그 창의 "미로 & 눈" 탭.
    /// 기존 눈 미로(EyeMazeDirector)와 새 링 미로(RingMaze, RingMazePlayer)의 상태 조회 및 제어를 제공한다.
    /// </summary>
    public class DebugMazeTab
    {
        private static readonly ClientEmotion[] EMOTIONS = (ClientEmotion[])Enum.GetValues(typeof(ClientEmotion));

        /// <summary>
        /// 현재 씬에 있는 미로 시스템에 맞춰 제어 UI를 그린다.
        /// director, ringMaze, ringPlayer, sectionStyle을 사용한다.
        /// </summary>
        public void Draw(EyeMazeDirector director, RingMaze ringMaze, RingMazePlayer ringPlayer, GUIStyle sectionStyle)
        {
            if (director == null && ringMaze == null)
            {
                GUILayout.BeginVertical(sectionStyle);
                GUILayout.Label("이 씬에는 미로 컴포넌트(EyeMazeDirector / RingMaze)가 없습니다.");
                GUILayout.EndVertical();
                return;
            }

            if (director != null) DrawEyeMaze(director, sectionStyle);
            if (ringMaze != null) DrawRingMaze(ringMaze, ringPlayer, sectionStyle);
        }

        /// <summary>
        /// 기존 눈 미로(EyeMazeDirector)의 상태 표시와 모드·깜빡임·감정·문·리셋 제어를 그린다.
        /// director와 sectionStyle을 사용하며, 버튼 클릭 시 만남과 미로 상태를 바꾼다.
        /// </summary>
        private void DrawEyeMaze(EyeMazeDirector director, GUIStyle sectionStyle)
        {
            GUILayout.BeginVertical(sectionStyle);
            GUILayout.Label("<b>눈 미로 (EyeMazeDirector)</b>");

            int depth = director.Maze != null ? director.Maze.Depth : 0;
            float dilation = director.Person != null ? director.Person.Dilation : 0f;
            GUILayout.Label($"모드: {director.CurrentMode}  |  미로 스테이지: {director.MazeStage}  |  깊이: {depth}");
            GUILayout.Label($"동공 크기: {dilation:0.00}  |  깜빡임 멈춤: {director.BlinkPaused}");

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("들여다보기 토글")) director.ToggleGaze();
            if (GUILayout.Button("심연 즉시 진입")) director.Ending.EnterAbyss();
            if (GUILayout.Button("상담 처음부터")) director.ResetAll();
            GUILayout.EndHorizontal();

            // 깜빡임 제어
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            bool paused = director.BlinkPaused;
            if (GUILayout.Button(paused ? "깜빡임 재개" : "깜빡임 일시정지"))
            {
                director.SetBlinkPaused(!paused);
            }
            GUI.enabled = director.Blink != null;
            if (GUILayout.Button("즉시 깜빡임")) director.Blink.Begin();
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            // 감정 변경
            if (director.EyeEmotion != null)
            {
                GUILayout.Space(4f);
                GUILayout.Label("감정 즉시 변경:");
                GUILayout.BeginHorizontal();
                foreach (ClientEmotion emotion in EMOTIONS)
                {
                    if (GUILayout.Button(emotion.ToString()))
                    {
                        director.EyeEmotion.Change(emotion, director.Client.ActiveCase);
                    }
                }
                GUILayout.EndHorizontal();
            }

            // 잠긴 문 플래그 일괄 해제
            if (director.Maze != null)
            {
                MazeGate[] gates = director.Maze.GetComponentsInChildren<MazeGate>(true);
                if (gates.Length > 0)
                {
                    GUILayout.Space(4f);
                    if (GUILayout.Button($"모든 문 플래그 켜기 ({gates.Length}개 문)"))
                    {
                        foreach (MazeGate gate in gates)
                        {
                            if (gate != null && !string.IsNullOrEmpty(gate.RequiredFlag))
                            {
                                Flags.Set(gate.RequiredFlag, true);
                            }
                        }
                    }
                }
            }

            GUILayout.EndVertical();
        }

        /// <summary>
        /// 새 링 미로(RingMaze, RingMazePlayer)의 스테이지 점프와 즉시 클리어 UI를 그린다.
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
