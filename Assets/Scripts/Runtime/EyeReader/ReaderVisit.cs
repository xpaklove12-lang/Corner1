using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 판독기를 쓰는 도중에 동료가 다시 찾아오는 장면의 순서를 맡는다. 판독기에서 물러나게 하고, 동료를 들여보내고, 정한 엔딩을 말하게 하고, 동료가 나가면 판독기를 다시 쓰게 하거나 이어받은 장면이 정한 일을 한다.
    /// 언제 찾아오고 어느 줄에서 무엇을 할지는 이어받은 장면이 정한다. 대화와 문은 게임 흐름이 한다.
    /// 게임 흐름이 만남을 연 프레임에 바로 말을 시작하도록 그보다 늦게 돈다.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public abstract class ReaderVisit : MonoBehaviour
    {
        /// <summary>장면이 어디까지 왔는지</summary>
        private enum Step { Waiting, SteppingBack, Arriving, Talking, Done }

        [Header("연결")]
        [Tooltip("책상 화면의 게임 흐름")]
        [SerializeField] private GameFlow _flow;
        [Tooltip("찾아오는 동료")]
        [SerializeField] private Client _visitor;
        [Tooltip("동료와의 대화")]
        [SerializeField] private ClientCase _case;
        [Tooltip("책상 위의 판독기")]
        [SerializeField] private EyeReader _reader;

        [Header("대화")]
        [Tooltip("찾아와서 하는 말의 엔딩 id. 다 넘기면 동료가 나간다")]
        [SerializeField] private string _ending;

        private Step _step = Step.Waiting;

        protected GameFlow Flow => _flow;
        protected EyeReader Reader => _reader;
        /// <summary>동료가 찾아올 때가 됐는지</summary>
        protected abstract bool IsDue { get; }
        /// <summary>동료가 나간 뒤 판독기를 다시 써도 되는지</summary>
        protected abstract bool IsFinished { get; }

        protected virtual void Update()
        {
            switch (_step)
            {
                case Step.Waiting:
                    if (!IsDue || _flow.Fade > 0f) return;
                    _reader.SetHeld(true);
                    _step = Step.SteppingBack;
                    break;
                case Step.SteppingBack:
                    if (!_reader.IsAtDesk) return;
                    BeforeArrival();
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
                    // 줄 번호가 대화보다 커도 동료가 나간 뒤에는 할 일을 모두 마치게 한다.
                    FollowLine(_flow.GuestGone ? int.MaxValue : _flow.Director.Ending.LineIndex);
                    if (!_flow.GuestGone || !IsFinished) return;
                    AfterLeave();
                    _step = Step.Done;
                    break;
            }
        }

        /// <summary>
        /// 지금 뜬 줄까지 해 두어야 할 일을 한다. 말하는 동안 매 프레임 부른다.
        /// line(지금 줄 번호, 동료가 나갔으면 가장 큰 수)을 사용하며, 장면마다의 상태를 바꾼다.
        /// </summary>
        protected abstract void FollowLine(int line);

        /// <summary>
        /// 판독기에서 물러나 동료가 들어오기 직전에 한 번 부른다. 따로 정하지 않으면 아무것도 하지 않는다.
        /// 입력값은 없으며, 장면마다의 상태를 바꾼다.
        /// </summary>
        protected virtual void BeforeArrival() { }

        /// <summary>
        /// 동료가 나가고 할 일을 모두 마친 뒤 한 번 부른다. 따로 정하지 않으면 판독기를 다시 쓰게 한다.
        /// _reader를 사용하며, 판독기를 잡아 둔 상태를 바꾼다.
        /// </summary>
        protected virtual void AfterLeave() => _reader.SetHeld(false);
    }
}
