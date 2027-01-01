using System;

using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>인계를 마친 뒤 강연수나 오세림, 한서진과 답장을 주고받는 대화를 진행한다. 수배 전단을 받기 전과 신원을 확정한 뒤, 경찰 자료를 검색하기 앞뒤, 살아 있는 눈 주인을 찾은 뒤의 대화가 함께 쓴다. 상대의 말은 첫 줄만 바로 도착해 알림에 나오고, 나머지는 메신저에서 그 대화를 보는 동안 도착한다.</summary>
    public sealed class WantedTalk : MonoBehaviour
    {
        [Header("현지화 문구")]
        [Tooltip("강연수가 글을 쓰는 동안 답장 칸에 나오는 글")]
        [SerializeField] private LocalizedString _textTyping;
        [Tooltip("오세림이 글을 쓰는 동안 답장 칸에 나오는 글")]
        [SerializeField] private LocalizedString _textReadingTyping;
        [Tooltip("한서진이 글을 쓰는 동안 답장 칸에 나오는 글")]
        [SerializeField] private LocalizedString _textLabTyping;
        [Tooltip("소지품을 내야 답장할 수 있을 때 답장 칸에 나오는 글")]
        [SerializeField] private LocalizedString _textProof;

        [Header("대화")]
        [SerializeField] private CaseMessenger _messenger;
        [Tooltip("대화를 예약한 뒤 연락이 왔다고 알리기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _startDelay = 1.2f;
        [Tooltip("마지막 말이 다 나온 뒤 전단 파일이 오거나 하루를 마치기까지 쉬는 시간(초)")]
        [SerializeField, Min(0f)] private float _fileDelay = 1f;

        private EvidenceReader _reader;
        private float _untilStart = float.PositiveInfinity;
        private float _untilFile = float.PositiveInfinity;
        private CaseDay.Exchange[] _exchanges;
        private LocalizedString _lastLine;
        private Action _complete;
        // 보낸 답장의 수
        private int _sent;
        private int _handledFrame = -1;
        private bool _typing;
        // 기다리던 소지품을 내서 이어 보낼 글만 남았는지
        private bool _proven;

        /// <summary>첫 연락부터 대화가 끝날 때까지 답장 칸을 쓰는 중인지</summary>
        internal bool Active { get; private set; }
        /// <summary>지금 대화하는 연락처의 번호</summary>
        internal int Contact { get; private set; }
        /// <summary>지금 상대가 글을 쓰는 동안 나오는 글</summary>
        private LocalizedString TypingText => _messenger.IsReadingRoom(Contact) ? _textReadingTyping : _messenger.IsLab(Contact) ? _textLabTyping : _textTyping;
        /// <summary>내가 보낼 답장이 있는 대화인지</summary>
        internal bool HasReplies => _exchanges.Length > 0;
        /// <summary>상대의 질문을 다 받고 소지품을 내기를 기다리는 중인지</summary>
        internal bool AsksProof => Active && !_typing && !_proven && _exchanges[_sent].Proof > 0;

        /// <summary>대화할 연락처 번호 contact, 사건 시각을 읽을 reader와 주고받을 말 exchanges, 마지막 말 lastLine을 받아 첫 연락까지의 시간을 재기 시작한다. 그 시간은 delay이고, 음수이면 _startDelay를 쓴다. 대화가 끝나면 complete를 실행한다.</summary>
        internal void Begin(int contact, EvidenceReader reader, CaseDay.Exchange[] exchanges, LocalizedString lastLine, Action complete, float delay = -1f)
        {
            Contact = contact;
            _reader = reader;
            _exchanges = exchanges;
            _lastLine = lastLine;
            _complete = complete;
            _sent = 0;
            _proven = false;
            _untilStart = delay < 0f ? _startDelay : delay;
        }

        /// <summary>창 표시와 무관하게 연락을 알릴 때까지와 마지막 말 뒤에 쉬는 시간을 줄인다.</summary>
        internal void Tick()
        {
            // 판독하는 동안에는 알림이 보이지 않으므로 끝날 때까지 미룬다.
            if (!_messenger.Quiet && Passed(ref _untilStart)) Call();
            if (!Passed(ref _untilFile)) return;
            Active = false;
            _messenger.RefreshReplyBox();
            _complete();
        }

        /// <summary>남은 시간 left를 줄이고, 다 지났으면 재기를 멈춘 뒤 참을 반환한다.</summary>
        private static bool Passed(ref float left)
        {
            left -= Time.unscaledDeltaTime;
            if (left > 0f) return false;
            left = float.PositiveInfinity;
            return true;
        }

        /// <summary>대화를 시작한 것으로 남기고 첫 연락을 예약한다.</summary>
        private void Call()
        {
            Active = true;
            Receive();
        }

        /// <summary>상대가 쓰는 중이면 그 글을 모두 보이고, 답장이 준비됐으면 보낸 뒤 다음 연락을 받는다. 소지품을 기다리는 중이면 아무것도 하지 않는다. 한 프레임에 한 번만 처리한다.</summary>
        internal void Advance()
        {
            if (Time.frameCount == _handledFrame) return;
            _handledFrame = Time.frameCount;
            if (_typing)
            {
                _messenger.RevealIncoming();
                return;
            }
            if (!AsksProof) Reply();
        }

        /// <summary>번호 index의 소지품 사진을 대화에 붙인다. 물은 것에 맞으면 _proven을 켜고 준비된 답장을 답장 칸에 적어 따로 보내게 하고, 아니면 상대의 말을 받고 다시 기다린다.</summary>
        internal void Offer(int index)
        {
            CaseDay.Exchange exchange = _exchanges[_sent];
            bool right = index + 1 == exchange.Proof;
            // 맞는 물건은 근거가 적힌 뒷면을 보낸다.
            _messenger.AppendPhoto(index, right);
            GameSound.Play(SoundCue.ChatSend);
            if (right)
            {
                _proven = true;
                _messenger.RefreshReplyBox();
                return;
            }
            ReceiveQuestion(exchange.WrongProof);
        }

        /// <summary>준비된 답장을 대화에 남기고 보낸 답장의 수를 늘린 뒤 다음 연락을 받는다.</summary>
        private void Reply()
        {
            _messenger.AppendReply(_exchanges[_sent].Answer);
            _sent++;
            _proven = false;
            GameSound.Play(SoundCue.ChatSend);
            Receive();
        }

        /// <summary>대화 단계에 맞는 글을 현재 언어로 답장 칸에 적는다.</summary>
        internal void ShowDraft() => _messenger.ShowReply(
            _typing ? TypingText.GetLocalizedString() : AsksProof ? _textProof.GetLocalizedString() : _reader.Today.Text(_exchanges[_sent].Answer, _reader.ClockOf(_reader.Today)), _typing, !AsksProof);

        /// <summary>보낸 답장 수에 맞는 연락을 받고 답장을 준비한다. 답장을 모두 보냈으면 마지막 말을 받고, 마지막 말이 없으면 바로 잠깐 쉰 뒤 대화를 끝낸다.</summary>
        private void Receive()
        {
            if (_sent < _exchanges.Length)
            {
                ReceiveQuestion(_exchanges[_sent].Message);
                return;
            }
            _typing = true;
            if (_lastLine.IsEmpty) _untilFile = _fileDelay;
            else _messenger.ReceiveWantedLine(Contact, _lastLine, () => _untilFile = _fileDelay);
            _messenger.RefreshReplyBox();
        }

        /// <summary>상대의 말 key를 받고, 다 받으면 답장을 준비한다. 소지품을 내야 하면 소지품 창도 연다. key가 비어 있으면 받을 말 없이 바로 답장을 준비한다.</summary>
        private void ReceiveQuestion(LocalizedString key)
        {
            _typing = !key.IsEmpty;
            if (!_typing)
            {
                _messenger.RefreshReplyBox();
                return;
            }
            _messenger.ReceiveWantedLine(Contact, key, () =>
            {
                _typing = false;
                _messenger.RefreshReplyBox();
                if (AsksProof) _messenger.OpenProof();
            });
            _messenger.RefreshReplyBox();
        }
    }
}
