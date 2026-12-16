using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 처음 온 눈들의 주인을 모두 찾은 뒤 동료가 새 눈을 가져오는 장면의 순서를 맡는다. 판독기에서 물러나게 하고, 동료를 들여보내고, 대화 줄에 맞춰 눈을 바꾸고, 동료가 나가면 판독기를 다시 쓰게 한다.
    /// 대화와 문은 게임 흐름이, 눈이 나가고 들어오는 모습은 판독기가 한다.
    /// 게임 흐름이 만남을 연 프레임에 바로 말을 시작하도록 그보다 늦게 돈다.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class NewEyeVisit : MonoBehaviour
    {
        /// <summary>장면이 어디까지 왔는지</summary>
        private enum Step { Waiting, SteppingBack, Arriving, Talking, Done }

        [Header("연결")]
        [Tooltip("책상 화면의 게임 흐름")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("새 눈을 가져오는 동료")]
        [SerializeField] private Client _visitor;
        [Tooltip("동료와의 대화")]
        [SerializeField] private ClientCase _case;
        [Tooltip("새 눈을 받을 판독기")]
        [SerializeField] private EyeReader _reader;

        [Header("대화")]
        [Tooltip("새 눈을 주며 하는 말의 엔딩 id. 다 넘기면 동료가 나간다")]
        [SerializeField] private string _ending = "new_eye";
        [Tooltip("그 말의 몇 번째 줄이 뜰 때 판독기의 눈들을 꺼낼지. 첫 줄이 0이다")]
        [SerializeField, Min(0)] private int _removeLine = 2;
        [Tooltip("그 말의 몇 번째 줄이 뜰 때 판독기에 새 눈을 넣을지. 첫 줄이 0이다")]
        [SerializeField, Min(0)] private int _insertLine = 10;

        private Step _step = Step.Waiting;

        void Update()
        {
            switch (_step)
            {
                case Step.Waiting:
                    if (!_reader.NeedsNewEye || _flow.Fade > 0f) return;
                    _reader.SetHeld(true);
                    _step = Step.SteppingBack;
                    break;
                case Step.SteppingBack:
                    if (!_reader.IsAtDesk) return;
                    // 첫 만남의 인사와 연습 이야기를 되풀이하지 않게 한다.
                    _case.SkipGreet();
                    _flow.BeginArrival(_visitor);
                    _step = Step.Arriving;
                    break;
                case Step.Arriving:
                    if (_flow.CurrentState != GameFlow.State.Encounter) return;
                    _flow.Director.Ending.StartEnding(_ending, null);
                    _step = Step.Talking;
                    break;
                case Step.Talking:
                    TickTalking();
                    break;
            }
        }

        /// <summary>
        /// 정한 줄이 뜨면 판독기의 눈들을 꺼내고 새 눈을 넣으며, 동료가 나가고 새 눈이 다 들어오면 판독기를 다시 쓰게 한다.
        /// 엔딩의 줄 번호와 동료가 나갔는지를 사용하며, 판독기의 눈과 쓸 수 있는지, _step을 바꾼다.
        /// </summary>
        private void TickTalking()
        {
            int line = _flow.Director.Ending.LineIndex;
            if (line >= _removeLine) _reader.RemoveEyes();
            // 줄 번호가 대화보다 커도 동료가 나간 뒤에는 새 눈이 들어와 있게 한다.
            if (_flow.GuestGone || line >= _insertLine) _reader.ReceiveNewEye();
            if (!_flow.GuestGone || !_reader.IsSwapDone) return;
            _reader.SetHeld(false);
            _step = Step.Done;
        }
    }
}
