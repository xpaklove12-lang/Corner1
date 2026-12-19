using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 음성 기록의 눈들을 모두 찾은 뒤 동료가 면담 기록과 새 눈들을 가져오는 장면. 시간이 지난 것이 보이도록 화면을 어둡게 했다가 밝힌 뒤 동료가 들어온다.
    /// 대화 줄에 맞춰 판독기의 눈을 바꾼다. 눈이 나가고 들어오는 모습은 판독기가 한다.
    /// </summary>
    public class RecordsVisit : ReaderVisit
    {
        /// <summary>시간이 지나는 어둠이 어디까지 왔는지</summary>
        private enum Pass { Waiting, Darkening, Dark, Brightening, Passed }

        [Tooltip("그 말의 몇 번째 줄이 뜰 때 판독기의 눈들을 새 눈들로 바꿀지. 첫 줄이 0이다")]
        [SerializeField, Min(0)] private int _swapLine = 4;

        [Header("시간이 지남")]
        [Tooltip("방을 모두 가리는 검은 그림. 방과 판독기의 어떤 그림보다 앞에 그려야 한다")]
        [SerializeField] private SpriteRenderer _dark;
        [Tooltip("다 어두워지거나 다시 밝아지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.05f)] private float _darkSeconds = 1.2f;
        [Tooltip("다 어두워진 채로 있는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 1f;

        private Pass _pass = Pass.Waiting;
        private float _held;

        protected override bool IsDue => _pass == Pass.Passed;
        protected override bool IsFinished => Reader.IsSwapDone;

        protected override void Update()
        {
            TickPass(Time.deltaTime);
            base.Update();
        }

        /// <summary>
        /// 정한 줄이 뜨면 판독기의 눈들을 새 눈들로 바꾼다.
        /// line을 사용하며, 판독기의 눈을 바꾼다.
        /// </summary>
        protected override void FollowLine(int line)
        {
            if (line >= _swapLine) Reader.ReceiveRecordEyes();
        }

        /// <summary>
        /// 면담 기록을 가져올 때가 되면 판독기를 쓰지 못하게 하고, 화면을 어둡게 했다가 다시 밝힌다.
        /// dt와 _darkSeconds, _holdSeconds를 사용하며, _pass, _held, _dark의 투명도, 판독기를 쓸 수 있는지를 바꾼다.
        /// </summary>
        private void TickPass(float dt)
        {
            switch (_pass)
            {
                case Pass.Waiting:
                    if (!Reader.NeedsRecords) return;
                    Reader.SetHeld(true);
                    _pass = Pass.Darkening;
                    break;
                case Pass.Darkening:
                    if (FadeTo(1f, dt)) _pass = Pass.Dark;
                    break;
                case Pass.Dark:
                    _held += dt;
                    if (_held >= _holdSeconds) _pass = Pass.Brightening;
                    break;
                case Pass.Brightening:
                    if (FadeTo(0f, dt)) _pass = Pass.Passed;
                    break;
            }
        }

        /// <summary>
        /// 어둠을 목표 진하기로 조금 옮긴다.
        /// goal, dt, _darkSeconds를 사용하며, _dark의 투명도를 바꾸고 목표에 닿았으면 true를 반환한다.
        /// </summary>
        private bool FadeTo(float goal, float dt)
        {
            Color color = _dark.color;
            color.a = Mathf.MoveTowards(color.a, goal, dt / _darkSeconds);
            _dark.color = color;
            return Mathf.Approximately(color.a, goal);
        }
    }
}
