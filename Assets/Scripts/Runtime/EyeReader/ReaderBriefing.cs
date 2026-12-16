using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 기계눈이 도착하기 전 동료가 찾아오는 장면의 순서를 맡는다. 처음이면 동료를 들여보내고, 연습하고 돌아왔으면 앉아 있는 동료와 남은 대화부터 잇는다.
    /// 동료가 나가면 판독기에 기계눈이 들어올 수 있다고 알린다. 대화와 문, 씬 넘기기는 게임 흐름이 한다.
    /// 손님이 자기 등장 상태를 정한 뒤에 이어받도록 늦게 돈다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class ReaderBriefing : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("책상 화면의 게임 흐름")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("찾아오는 동료. '나중에 등장'을 켜 둔다")]
        [SerializeField] private Client _visitor;
        [Tooltip("동료와의 대화")]
        [SerializeField] private ClientCase _case;

        [Header("연습한 뒤")]
        [Tooltip("연습하고 돌아왔을 때만 앞에 붙는 말의 엔딩 id")]
        [SerializeField] private string _practicedEnding = "practiced";
        [Tooltip("연습을 했든 안 했든 나오는 마지막 말의 엔딩 id. 다 넘기면 동료가 나간다")]
        [SerializeField] private string _lastEnding = "arrived";
        [Tooltip("연습하러 갈 때 방의 엔진 소리가 잦아드는 시간(초)")]
        [SerializeField, Min(0f)] private float _roomSoundFadeSeconds = 1.5f;

        private bool _started;

        /// <summary>동료가 이미 다녀가 기계눈이 들어와도 되는지</summary>
        public bool Finished => EyeReaderProgress.Briefing == EyeReaderProgress.BriefingStage.Done;

        void Start()
        {
            if (EyeReaderProgress.Briefing != EyeReaderProgress.BriefingStage.Practicing) return;
            _visitor.Present = true;
            // 화면이 밝아지는 동안 눌러서 처음 대화를 다시 시작하지 못하게 잠시 끝난 손님으로 둔다.
            _visitor.Resolved = true;
            _case.SkipGreet();
        }

        void Update()
        {
            if (Finished) return;
            if (_flow.GuestGone)
            {
                EyeReaderProgress.Briefing = EyeReaderProgress.BriefingStage.Done;
                return;
            }
            if (_started)
            {
                WatchPractice();
                return;
            }
            if (_flow.Fade > 0f) return;
            _started = true;
            if (EyeReaderProgress.Briefing == EyeReaderProgress.BriefingStage.Practicing) ResumeAfterPractice();
            else _flow.BeginArrival(_visitor);
        }

        /// <summary>
        /// 대화에서 연습을 골라 다음 씬으로 넘어가기 시작하면 연습하러 갔다고 기억한다.
        /// 디렉터의 다음 씬 요청을 사용하며, 장면이 어디까지 왔는지의 기억과 방의 엔진 소리를 바꾼다.
        /// </summary>
        private void WatchPractice()
        {
            if (EyeReaderProgress.Briefing != EyeReaderProgress.BriefingStage.NotStarted || !_flow.Director.NextSceneRequested) return;
            EyeReaderProgress.Briefing = EyeReaderProgress.BriefingStage.Practicing;
            GameSound.StopLoop(SoundLoop.RoomEngine, _roomSoundFadeSeconds);
        }

        /// <summary>
        /// 연습하고 돌아온 자리에서 첫 대화 없이 마지막 말을 시작한다. 연습한 뒤에만 하는 말을 그 앞에 붙인다.
        /// _case의 두 엔딩을 사용하며, 흐름 상태와 디렉터의 엔딩을 바꾼다.
        /// </summary>
        private void ResumeAfterPractice()
        {
            _visitor.Resolved = false;
            _flow.BeginEncounter(_visitor);
            EyeMazeDirector director = _flow.Director;
            string practiced = string.Join("\n", director.Client.FindEnding(_practicedEnding).Lines);
            director.Ending.StartEnding(_lastEnding, practiced);
        }
    }
}
