#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 디버그 창의 "기계눈" 탭.
    /// 기계눈을 조사하는 씬을 원하는 파트의 직전 상태로 다시 열고, 보이는 눈의 퍼즐을 건너뛰거나 이름을 바로 맞힌다.
    /// </summary>
    public class DebugEyeTab
    {
        /// <summary>이야기 순서대로의 시작 지점. 뒤의 것은 앞의 일을 모두 마친 상태다</summary>
        private enum Part { None, Opening, FirstEyes, NewEyes, VoiceModule, VoiceRecord, VoicesFound, RecordsFound }

        private const string SCENE_NAME = "EyeDelivery";

        private static readonly string[] PART_NAMES =
        {
            "",
            "1. 처음 (나디아의 첫 장면)",
            "2. 세 눈 조사",
            "3. 새 눈 네 개 (나디아가 오기 직전)",
            "4. 음성 장치 (나디아가 오기 직전)",
            "5. 음성 기록으로 네 이름 찾기",
            "6. 네 이름을 찾은 뒤 (나디아의 말, 면담 기록)",
            "7. 마지막 장면 (면담 기록의 세 이름을 찾은 뒤)"
        };

        // 씬을 다시 여는 동안 기억하는 시작 지점
        private Part _starting;

        /// <summary>
        /// 시작 지점과 보이는 눈을 다루는 버튼을 그린다.
        /// sectionStyle을 사용하며, 버튼을 눌러 씬을 옮기거나 연출을 시작했으면 true를 반환한다.
        /// </summary>
        public bool Draw(GUIStyle sectionStyle) => DrawParts(sectionStyle) | DrawEye(sectionStyle);

        /// <summary>
        /// 시작 지점으로 옮기느라 다시 연 씬에서, 씬에 놓인 눈의 정보로 나머지 진행을 채운다. 씬이 열린 뒤 Start가 돌기 전에 부른다.
        /// scene(열린 씬 이름)과 _starting을 사용하며, 조사한 눈과 찾은 이름, 기록부의 기억, 판독기의 상태를 바꾼다.
        /// </summary>
        public void FinishStart(string scene)
        {
            Part part = _starting;
            _starting = Part.None;
            if (part <= Part.Opening || scene != SCENE_NAME) return;
            EyeReader reader = Object.FindFirstObjectByType<EyeReader>();
            VoiceRecordScreen voices = Object.FindFirstObjectByType<VoiceRecordScreen>();
            int later = reader.SocketCount - reader.RecordEyeCount - reader.LaterEyeCount;
            int records = reader.SocketCount - reader.RecordEyeCount;
            for (int i = 0; i < reader.SocketCount; i++)
            {
                EyeSocket socket = reader.SocketAt(i);
                bool voiced = i >= later && i < records;
                bool seen = i < later ? part >= Part.NewEyes : voiced ? part >= Part.VoiceModule : part >= Part.RecordsFound;
                bool named = i < later ? part >= Part.NewEyes : voiced ? part >= Part.VoicesFound : part >= Part.RecordsFound;
                if (!seen) continue;
                EyeReaderProgress.Enter(i);
                // 돌아온 것까지 마쳐 두어, 눈에서 물러나는 장면으로 시작하지 않게 한다.
                EyeReaderProgress.TakeReturned(out _);
                EyeLedgerProgress.MarkReading(socket.LedgerId);
                if (!named) continue;
                if (voiced) voices.RememberLines(i - later);
                EyeReaderProgress.SetOwner(i, voiced ? voices.PickOwner(i - later) : socket.Owner);
            }
            reader.StartLoaded();
        }

        /// <summary>
        /// 시작 지점 버튼들을 그린다.
        /// sectionStyle을 사용하며, 버튼을 눌렀으면 그 지점으로 옮기고 true를 반환한다.
        /// </summary>
        private bool DrawParts(GUIStyle sectionStyle)
        {
            bool moved = false;
            GUILayout.BeginVertical(sectionStyle);
            GUILayout.Label("<b>시작 지점</b>  |  지금까지의 진행은 지워집니다");
            for (int i = 1; i < PART_NAMES.Length; i++)
            {
                if (!GUILayout.Button(PART_NAMES[i])) continue;
                Begin((Part)i);
                moved = true;
            }
            GUILayout.EndVertical();
            return moved;
        }

        /// <summary>
        /// 진행을 지우고 그 지점까지의 장면을 마친 것으로 해 둔 뒤 씬을 다시 연다. 눈마다의 진행은 씬이 열린 뒤에 채운다.
        /// part를 사용하며, 모든 진행 상태와 _starting, 활성 씬을 바꾼다.
        /// </summary>
        private void Begin(Part part)
        {
            // 씬이 바뀌기 전 마지막 프레임에 앞 씬이 새 진행을 읽거나 덮어쓰지 않게 먼저 끈다.
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) root.SetActive(false);
            TitleScreen.ResetProgress();
            if (part >= Part.FirstEyes) EyeReaderProgress.Briefing = EyeReaderProgress.BriefingStage.Done;
            EyeReaderProgress.ReceivedNewEye = part >= Part.VoiceModule;
            EyeReaderProgress.FoundUnlisted = part >= Part.VoiceModule;
            EyeReaderProgress.HasVoiceModule = part >= Part.VoiceRecord;
            EyeReaderProgress.VisitedAfterVoices = part >= Part.RecordsFound;
            EyeReaderProgress.ReceivedRecords = part >= Part.RecordsFound;
            _starting = part;
            DebugSceneTab.LoadSceneClean(SCENE_NAME, -1);
        }

        /// <summary>
        /// 보이는 눈의 퍼즐을 건너뛰는 버튼과 이름을 맞히는 버튼을 그린다. 판독기가 없거나 지금 할 수 없으면 누를 수 없다.
        /// sectionStyle과 씬의 판독기를 사용하며, 버튼을 눌렀으면 true를 반환한다.
        /// </summary>
        private static bool DrawEye(GUIStyle sectionStyle)
        {
            GUILayout.BeginVertical(sectionStyle);
            GUILayout.Label("<b>보이는 눈</b>");
            EyeReader reader = Object.FindFirstObjectByType<EyeReader>();
            bool usable = reader != null && reader.CanBrowse && reader.HasEye && !reader.ShowsVerdict;
            if (!usable) GUILayout.Label("판독기에 다가가 눈이 보일 때 누를 수 있습니다.");
            bool byVoice = EyeReaderProgress.NamesByVoice;

            GUI.enabled = usable && !reader.SelectedSeen;
            bool skipped = GUILayout.Button("퍼즐 건너뛰기 (조각과 단서를 얻음)");
            // 음성으로 이름을 찾는 눈은 음성 장치를 받은 뒤에만 맞힐 수 있다.
            GUI.enabled = usable && !reader.SelectedApproved && (byVoice || !reader.SelectedUnlisted);
            bool named = GUILayout.Button("이름 맞히기 (이름을 찾은 순간의 연출)");
            GUI.enabled = true;
            GUILayout.EndVertical();

            if (skipped) SkipPuzzle(reader);
            else if (named) reader.ShowVerdict(true, byVoice
                ? Object.FindFirstObjectByType<VoiceRecordScreen>().PickOwner(reader.Selected - reader.FirstEye)
                : reader.SocketAt(reader.Selected).Owner);
            return skipped || named;
        }

        /// <summary>
        /// 보이는 눈의 퍼즐을 풀고 돌아온 것으로 하고 씬을 다시 연다. 실제로 돌아올 때처럼 그 눈에서 물러나며 시작한다.
        /// reader를 사용하며, 들어간 눈의 기억과 활성 씬을 바꾼다.
        /// </summary>
        private static void SkipPuzzle(EyeReader reader)
        {
            EyeReaderProgress.Enter(reader.Selected);
            Scene scene = SceneManager.GetActiveScene();
            DebugSceneTab.LoadSceneClean(scene.name, scene.buildIndex);
        }
    }
}
#endif
