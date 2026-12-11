#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.IO;

using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 디버그 창의 "씬 & 흐름" 탭.
    /// 빌드 설정 씬 이동, 현재 씬 재시작, 시간 배속, 독백·타이핑 스킵, GameFlow와 ModalInput 상태 제어를 제공한다.
    /// </summary>
    public class DebugSceneTab
    {
        private static readonly float[] TIME_SCALES = { 0f, 0.5f, 1f, 2f, 4f };

        /// <summary>
        /// 씬과 흐름 제어 UI를 그린다.
        /// flow(현재 씬의 GameFlow, 없으면 null), blockInput(디버그 창 입력 차단 여부), sectionStyle을 사용한다.
        /// </summary>
        public void Draw(GameFlow flow, bool blockInput, GUIStyle sectionStyle)
        {
            DrawFlowStatus(flow, blockInput, sectionStyle);
            DrawTimeAndSkip(sectionStyle);
            DrawSceneList(sectionStyle);
        }

        /// <summary>
        /// GameFlow 상태와 ModalInput 상태를 보여 주고 모달 강제 초기화 버튼을 제공한다.
        /// flow, blockInput, sectionStyle을 사용하며, 버튼 클릭 시 ModalInput을 초기화한다.
        /// </summary>
        private void DrawFlowStatus(GameFlow flow, bool blockInput, GUIStyle sectionStyle)
        {
            GUILayout.BeginVertical(sectionStyle);
            GUILayout.Label("<b>흐름 및 입력 상태</b>");

            if (flow != null)
            {
                string npcName = flow.CurrentNpc != null ? flow.CurrentNpc.name : "없음";
                GUILayout.Label($"GameFlow 상태: {flow.CurrentState}  |  상대: {npcName}");
            }
            else
            {
                GUILayout.Label("GameFlow: 이 씬에 없음");
            }

            GUILayout.Label($"열린 모달: {ModalInput.CurrentOpen}");
            if (GUILayout.Button("열린 모달 강제 초기화"))
            {
                ModalInput.ClearAll();
                if (blockInput) ModalInput.Open(Modal.Debug);
            }
            GUILayout.EndVertical();
        }

        /// <summary>
        /// 시간 배속 프리셋과 독백·타이핑 즉시 스킵 버튼을 그린다.
        /// sectionStyle을 사용하며, 버튼 클릭 시 Time.timeScale, OpeningMonologue, Typewriter 상태를 바꾼다.
        /// </summary>
        private void DrawTimeAndSkip(GUIStyle sectionStyle)
        {
            GUILayout.BeginVertical(sectionStyle);
            GUILayout.Label($"<b>시간 배속</b> (현재: {Time.timeScale:0.##}x)");

            GUILayout.BeginHorizontal();
            foreach (float scale in TIME_SCALES)
            {
                string label = scale <= 0f ? "0x (정지)" : $"{scale:0.#}x";
                if (GUILayout.Button(label)) Time.timeScale = scale;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUI.enabled = OpeningMonologue.IsPlaying;
            if (GUILayout.Button("독백 즉시 스킵")) OpeningMonologue.SkipImmediate();
            GUI.enabled = true;

            if (GUILayout.Button("타이핑 즉시 완료")) Typewriter.SkipAll();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        /// <summary>
        /// 현재 씬 재시작 버튼과 Build Settings에 등록된 모든 씬의 이동 버튼을 그린다.
        /// sectionStyle을 사용하며, 버튼 클릭 시 시간 배속과 모달을 정리한 뒤 씬을 로드한다.
        /// </summary>
        private void DrawSceneList(GUIStyle sectionStyle)
        {
            GUILayout.BeginVertical(sectionStyle);
            GUILayout.Label("<b>씬 이동</b>");

            Scene active = SceneManager.GetActiveScene();
            if (GUILayout.Button($"현재 씬 재시작 ({active.name})"))
            {
                LoadSceneClean(active.buildIndex >= 0 ? active.name : active.path, active.buildIndex);
            }

            GUILayout.Space(4f);
            int count = SceneManager.sceneCountInBuildSettings;
            if (count == 0)
            {
                GUILayout.Label("Build Settings에 등록된 씬이 없습니다.");
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    string path = SceneUtility.GetScenePathByBuildIndex(i);
                    string name = Path.GetFileNameWithoutExtension(path);
                    bool isCurrent = active.buildIndex == i;
                    string label = isCurrent ? $"[{i}] {name} (현재)" : $"[{i}] {name}";
                    if (GUILayout.Button(label)) LoadSceneClean(name, i);
                }
            }
            GUILayout.EndVertical();
        }

        /// <summary>
        /// 시간 배속을 1로 복원하고 게임 모달을 정리한 뒤 지정 씬을 로드한다.
        /// sceneName과 buildIndex를 사용하며, Time.timeScale, ModalInput, 활성 씬을 바꾼다.
        /// </summary>
        private static void LoadSceneClean(string sceneName, int buildIndex)
        {
            Time.timeScale = 1f;
            bool debugOpen = ModalInput.IsOpen(Modal.Debug);
            ModalInput.ClearAll();
            if (debugOpen) ModalInput.Open(Modal.Debug);
            if (buildIndex >= 0) SceneManager.LoadScene(buildIndex);
            else if (!string.IsNullOrEmpty(sceneName)) SceneManager.LoadScene(sceneName);
        }
    }
}
#endif
