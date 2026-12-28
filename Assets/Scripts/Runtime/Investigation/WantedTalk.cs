using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>신원을 모두 확정한 뒤 강연수와 답장을 주고받고, 마지막 연락에서 수배 전단을 받는 대화를 진행한다. 첫 연락은 알림만 먼저 보내고, 글은 메신저에서 그 대화를 볼 때 도착한다.</summary>
    public sealed class WantedTalk : MonoBehaviour
    {
        [Header("현지화 문구")]
        [Tooltip("강연수가 글을 쓰는 동안 답장 칸에 나오는 글")]
        [SerializeField] private LocalizedString _textTyping;

        [Header("대화")]
        [SerializeField] private CaseMessenger _messenger;
        [Tooltip("신원을 확정한 뒤 연락이 왔다고 알리기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _startDelay = 1.2f;
        [Tooltip("마지막 말이 다 나온 뒤 전단 파일이 도착하기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _fileDelay = 1f;

        private EvidenceReader _reader;
        private float _untilStart = float.PositiveInfinity;
        private float _untilFile = float.PositiveInfinity;
        // 보낸 답장의 수
        private int _sent;
        private int _handledFrame = -1;
        private bool _typing;

        private CaseDay.Exchange[] Exchanges => _reader.Today.WantedTalk;

        /// <summary>첫 연락부터 전단을 받을 때까지 답장 칸을 쓰는 중인지</summary>
        internal bool Active { get; private set; }

        /// <summary>연락이 왔다고 알린 뒤 아직 메신저에서 대화를 보지 않았는지</summary>
        internal bool Calling { get; private set; }

        /// <summary>오늘의 말과 사건 시각을 읽을 reader를 받고, 신원을 확정한 때부터 첫 연락까지의 시간을 재기 시작한다.</summary>
        internal void Begin(EvidenceReader reader)
        {
            _reader = reader;
            _untilStart = _startDelay;
        }

        /// <summary>창 표시와 무관하게 연락을 알릴 때까지와 전단이 도착할 때까지의 시간을 줄이고, 알린 대화를 보기 시작했는지 확인한다.</summary>
        internal void Tick()
        {
            // 판독하는 동안에는 알림이 보이지 않으므로 끝날 때까지 미룬다.
            if (!_messenger.Quiet && Passed(ref _untilStart)) Call();
            if (Calling && _messenger.ViewingPartner) SetCalling(false);
            if (!Passed(ref _untilFile)) return;
            Active = false;
            _messenger.FinishWanted();
        }

        /// <summary>남은 시간 left를 줄이고, 다 지났으면 재기를 멈춘 뒤 참을 반환한다.</summary>
        private static bool Passed(ref float left)
        {
            left -= Time.unscaledDeltaTime;
            if (left > 0f) return false;
            left = float.PositiveInfinity;
            return true;
        }

        /// <summary>첫 연락을 예약하고, 그 대화를 보고 있지 않으면 연락이 왔다고 알린다.</summary>
        private void Call()
        {
            Active = true;
            Receive();
            if (_messenger.ViewingPartner) return;
            _messenger.AnnouncePartner();
            SetCalling(true);
        }

        /// <summary>대화를 기다리는 중인지를 value로 바꾸고 신원 확인 창의 안내를 맞춘다.</summary>
        private void SetCalling(bool value)
        {
            Calling = value;
            _messenger.RefreshIdentity();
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

        /// <summary>보낸 답장 수에 맞는 연락을 받고 답장을 준비한다. 답장을 모두 보냈으면 마지막 연락을 받고 잠깐 쉰 뒤 전단이 오게 한다.</summary>
        private void Receive()
        {
            _typing = true;
            if (_sent < Exchanges.Length) _messenger.ReceiveWantedLine(Exchanges[_sent].Message, () =>
            {
                _typing = false;
                _messenger.RefreshReplyBox();
            });
            else _messenger.ReceiveWantedLine(_reader.Today.DocumentOf(CaseFile.WANTED).Message, () => _untilFile = _fileDelay);
            _messenger.RefreshReplyBox();
        }
    }
}
