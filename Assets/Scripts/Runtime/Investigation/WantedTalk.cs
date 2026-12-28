using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>신원을 모두 확정한 뒤 강연수와 답장을 주고받고, 마지막 연락에서 수배 전단을 받는 대화를 진행한다. 메신저를 닫아 두면 읽을 때까지 멈춰 기다린다.</summary>
    public sealed class WantedTalk : MonoBehaviour
    {
        [Header("현지화 문구")]
        [Tooltip("강연수가 글을 쓰는 동안 답장 칸에 나오는 글")]
        [SerializeField] private LocalizedString _textTyping;

        [Header("대화")]
        [SerializeField] private CaseMessenger _messenger;
        [Tooltip("신원을 확정한 뒤 첫 연락을 예약하기까지의 시간(초). 메시지 수신의 첫 대기 시간이 더해진다")]
        [SerializeField, Min(0f)] private float _startDelay = 1.2f;

        private EvidenceReader _reader;
        private float _untilStart = float.PositiveInfinity;
        // 보낸 답장의 수
        private int _sent;
        private int _handledFrame = -1;
        private bool _typing;

        private CaseDay.Exchange[] Exchanges => _reader.Today.WantedTalk;

        /// <summary>첫 연락부터 전단을 받을 때까지 답장 칸을 쓰는 중인지</summary>
        internal bool Active { get; private set; }

        /// <summary>오늘의 말과 사건 시각을 읽을 reader를 받고, 신원을 확정한 때부터 첫 연락까지의 시간을 재기 시작한다.</summary>
        internal void Begin(EvidenceReader reader)
        {
            _reader = reader;
            _untilStart = _startDelay;
        }

        /// <summary>창 표시와 무관하게 첫 연락까지 남은 시간을 줄이고, 때가 되면 대화를 시작한다.</summary>
        internal void Tick()
        {
            if (float.IsPositiveInfinity(_untilStart)) return;
            _untilStart -= Time.unscaledDeltaTime;
            if (_untilStart > 0f) return;
            _untilStart = float.PositiveInfinity;
            Active = true;
            Receive();
        }

        /// <summary>강연수가 쓰는 중이면 그 글을 모두 보이고, 답장이 준비됐으면 보낸 뒤 다음 연락을 받는다. 한 프레임에 한 번만 처리한다.</summary>
        internal void Advance()
        {
            if (Time.frameCount == _handledFrame) return;
            _handledFrame = Time.frameCount;
            if (_typing)
            {
                _messenger.RevealIncoming();
                return;
            }
            _messenger.AppendReply(Exchanges[_sent].Answer);
            _sent++;
            GameSound.Play(SoundCue.ChatSend);
            Receive();
        }

        /// <summary>대화 단계에 맞는 글을 현재 언어로 답장 칸에 적는다.</summary>
        internal void ShowDraft() => _messenger.ShowReply(
            _typing ? _textTyping.GetLocalizedString() : _reader.Today.Text(Exchanges[_sent].Answer, _reader.ClockOf(_reader.Today)), _typing);

        /// <summary>보낸 답장 수에 맞는 연락을 받고 답장을 준비한다. 답장을 모두 보냈으면 마지막 연락에 이어 전단을 받고 대화를 마친다.</summary>
        private void Receive()
        {
            _typing = true;
            if (_sent < Exchanges.Length) _messenger.ReceiveWantedLine(Exchanges[_sent].Message, () =>
            {
                _typing = false;
                _messenger.RefreshReplyBox();
            });
            else _messenger.ReceiveWanted(() => Active = false);
            _messenger.RefreshReplyBox();
        }
    }
}
