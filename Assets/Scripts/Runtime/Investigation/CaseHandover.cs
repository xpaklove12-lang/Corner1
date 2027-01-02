using UnityEngine;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>강연수의 인계 대화와 판독실의 연락, 망막 파일 수신을 마친 뒤 옵토그래퍼의 첫 판독을 허용한다.</summary>
    public sealed class CaseHandover : MonoBehaviour
    {
        internal const string CONTACT = "case.brief";

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textInvite;
        [SerializeField] private LocalizedString _textTyping;
        [Tooltip("판독실에서 연락이 온 뒤 그 대화를 열 때까지 답장 칸에 나오는 글")]
        [SerializeField] private LocalizedString _textCalled;
        [Tooltip("판독실에서 글을 쓰는 동안 답장 칸에 나오는 글")]
        [SerializeField] private LocalizedString _textReadingTyping;

        [Header("장비")]
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private CanvasGroup _controls;
        [SerializeField] private GameObject _display;
        [SerializeField] private GameObject _preview;
        [SerializeField] private GameObject _previewTask;
        [SerializeField] private TMP_Text _previewMessage;

        [Header("인계 대화")]
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField, Min(.1f)] private float _receiveSeconds = 1.2f;
        [Tooltip("바탕 화면이 나온 뒤 첫 연락을 예약하기까지의 시간(초). 메시지 수신의 첫 대기 시간이 더해진다")]
        [SerializeField, Min(0f)] private float _contactDelay = 1.45f;
        private float _untilContact = float.PositiveInfinity;
        // 지금 대화에서 보낸 답장의 수
        private int _sent;
        // 강연수의 말이 끝나 판독실과 대화하는 중인지
        private bool _reading;
        private int _handledFrame = -1;
        private bool _started;
        // 시범을 마쳐 강연수가 판독실보다 나중에 연락하는지
        private bool _afterPractice;
        private bool _typing;
        private float _elapsed;
        private System.DateTime _messageTime;

        // 인계 대화는 눈이 여럿이어도 그날의 첫 사건 글을 쓴다.
        private CaseDay Day => _reader.Today;
        internal bool ProfileReceived { get; private set; }
        /// <summary>판독실이나, 시범을 마친 뒤 강연수의 연락이 왔고 아직 그 대화를 열지 않았는지</summary>
        internal bool Called { get; private set; }
        /// <summary>오늘의 첫 연락을 예약해 인계 대화가 시작됐는지</summary>
        internal bool Started => _started;
        /// <summary>망막 파일을 모두 받아 눈을 고를 수 있는지</summary>
        internal bool LensReady => ProfileReceived && !ReceivingLens;
        internal bool ReceivingLens => ProfileReceived && _elapsed < _receiveSeconds;
        internal bool Pending => !_display.activeSelf;
        /// <summary>지금 대화에서 받을 차례인 말</summary>
        private LocalizedString Line => !_reading ? Day.Messages[_sent] : Answering ? Day.ReadingTalk[_sent].Message : Day.ReadingLine;
        /// <summary>지금 대화에서 보낼 차례인 답장</summary>
        private LocalizedString Reply => _reading ? Day.ReadingTalk[_sent].Answer : Day.Answers[_sent];
        /// <summary>지금 대화에 보낼 답장이 남았는지</summary>
        private bool Answering => _sent < (_reading ? Day.ReadingTalk.Length : Day.Replies);
        /// <summary>지금 인계 대화의 상대가 판독실인지</summary>
        internal bool WithReadingRoom => _reading;
        /// <summary>지금 상대가 글을 쓰는 동안 나오는 글</summary>
        private string TypingText => (_reading ? _textReadingTyping : _textTyping).GetLocalizedString();
        // 시각 지점은 강연수의 대화에만 있다.
        private string LineCue => _reading ? null : ClockCue.Message(_sent);
        private string ReplyCue => _reading ? null : ClockCue.Answer(_sent);

        /// <summary>첫 접속 전에 강연수의 대화 요청이나, 강연수가 없는 날이면 판독실의 연락을 책상과 메신저에 표시한다.</summary>
        internal void Prepare()
        {
            _previewMessage.text = Day.Text(Day.PartnerAbsent ? _textCalled : _textInvite);
            _messenger.PrepareHandover();
        }

        /// <summary>인계 단계와 보낸 답장 수를 사용해 진행 상태를 유지하며 안내와 답장을 번역한다.</summary>
        internal void RefreshLanguage()
        {
            if (!_started)
            {
                Prepare();
                return;
            }
            if (Called)
            {
                ShowCall();
                return;
            }
            _previewMessage.text = _typing ? TypingText : Day.Text(Line, _messageTime);
            if (!ProfileReceived)
                _messenger.ShowReply(_typing ? _previewMessage.text : ReplyText(),
                    _typing);
            else _messenger.RefreshLens(!ReceivingLens);
        }

        /// <summary>바탕 화면이 나온 때부터 첫 연락까지의 시간을 재기 시작한다.</summary>
        internal void AwaitContact() => _untilContact = _contactDelay;

        /// <summary>첫 접속에서만 첫 연락을 예약하고 다시 열면 진행 중인 대화를 유지한다.</summary>
        internal void Connect()
        {
            if (_started) return;
            _started = true;
            _reading = Day.PartnerAbsent;
            // 판독실의 대화를 보고 있으므로 강연수의 대화도 직접 열게 한다.
            Called = _afterPractice;
            ReceivePage();
        }

        /// <summary>시범을 마치고 바뀐 오늘의 인계를 처음부터 다시 시작한다. 판독기를 다시 잠그고 강연수의 첫 연락까지의 시간을 재기 시작한다.</summary>
        internal void Restart()
        {
            _afterPractice = true;
            _started = _reading = _typing = ProfileReceived = false;
            _sent = 0;
            _elapsed = 0f;
            _display.SetActive(false);
            _controls.blocksRaycasts = false;
            _preview.SetActive(true);
            _previewTask.SetActive(true);
            // 앞 대화가 남긴 글을 비우고 첫 연락을 기다린다.
            _messenger.ShowReply("", true, false);
            Prepare();
            AwaitContact();
        }

        /// <summary>현재 답장 순번에 연결된 발신 시각을 미리 적용한 문구를 반환한다.</summary>
        private string ReplyText() => Day.Text(Reply, Day.ClockAt(ReplyCue, _reader.ClockOf(Day)));

        /// <summary>판독실이나 강연수의 연락이 왔다는 글을 책상의 미리보기와 답장 칸에 현재 언어로 적는다.</summary>
        private void ShowCall()
        {
            _previewMessage.text = (_reading ? _textCalled : _textInvite).GetLocalizedString();
            _messenger.ShowReply(_previewMessage.text, true);
        }

        /// <summary>연락한 상대의 대화를 처음 열면 연락이 왔다는 글을 지우고 남은 말을 기다리는 글을 적는다.</summary>
        internal void MeetCaller()
        {
            Called = false;
            ShowTyping();
        }

        /// <summary>상대가 글을 쓰는 중이라는 글을 책상의 미리보기와 답장 칸에 현재 언어로 적는다.</summary>
        private void ShowTyping()
        {
            _previewMessage.text = TypingText;
            _messenger.ShowReply(_previewMessage.text, true);
        }

        /// <summary>보낸 답장 수에 맞는 연락을 지금 대화에 추가하고 수신 뒤 답장, 판독실의 연락, 망막 파일 가운데 다음 동작을 준비한다.</summary>
        private void ReceivePage()
        {
            _typing = true;
            if (Called) ShowCall();
            else ShowTyping();
            LocalizedString message = Line;
            _messenger.ReceiveHandover(message, _reading, LineCue, () =>
            {
                _typing = false;
                _messageTime = _reader.ClockOf(Day);
                _previewMessage.text = Day.Text(message, _messageTime);
                if (Answering)
                {
                    _messenger.ShowReply(ReplyText(), false);
                    return;
                }
                if (!_reading && !Day.ReadingLine.IsEmpty)
                {
                    // 판독실의 첫 줄은 대화를 열기 전에 도착한다.
                    Called = true;
                    _reading = true;
                    _sent = 0;
                    ReceivePage();
                    return;
                }
                ProfileReceived = true;
                _desktop.UpdateDocument();
                if (Day.SendsProfile) _messenger.AppendCaseFiles(day => day.DocumentOf("case.profile").Title);
                _reader.ApplyCue(Day, ClockCue.LENS);
                _messenger.ShowLens();
            });
        }

        /// <summary>창 표시와 무관하게 첫 연락까지 남은 시간을 줄여 때가 되면 예약하고, 망막 파일 수신 시간을 누적해 완료되면 열기를 허용한다.</summary>
        internal void TickTransfer()
        {
            if (!_started)
            {
                _untilContact -= Time.unscaledDeltaTime;
                if (_untilContact <= 0f) Connect();
                return;
            }
            if (!ReceivingLens) return;
            _elapsed += Time.unscaledDeltaTime;
            _messenger.UpdateLensTransfer(Mathf.Clamp01(_elapsed / _receiveSeconds));
        }

        /// <summary>메신저가 맨 앞일 때 확인 키로 답장을 진행하되, 다른 동료의 대화를 보고 있으면 그 대화에 오던 글만 마저 보인다. 이전 대화 키로 기록을 올린다.</summary>
        internal void HandleInput()
        {
            if (GameInputManager.TryConsumeConfirm())
            {
                if (_messenger.AwayFromHandover) _messenger.RevealIncoming();
                else Advance();
            }
            else if (GameInputManager.PreviousChatPressed) _messenger.Previous();
        }

        /// <summary>현재 수신을 마저 표시하거나 준비된 답장을 보낸다. 새 상대의 연락이 왔으면 그 대화를 열고, 받은 망막 파일을 열면 장비를 해제한다.</summary>
        internal void Advance()
        {
            if (!_started || !Pending || !isActiveAndEnabled || Time.frameCount == _handledFrame) return;
            _handledFrame = Time.frameCount;
            if (Called)
            {
                _messenger.OpenCaller();
                return;
            }
            if (_typing)
            {
                _messenger.RevealIncoming();
                return;
            }
            if (ProfileReceived)
            {
                if (_elapsed < _receiveSeconds) return;
                FinishHandover();
                _desktop.Open(-1);
                return;
            }
            _messenger.AppendReply(Reply, cue: ReplyCue);
            _sent++;
            GameSound.Play(SoundCue.ChatSend);
            ReceivePage();
        }

        /// <summary>현재 사건의 인계를 닫고 단말 조작과 사진 수신을 시작한다.</summary>
        private void FinishHandover()
        {
            _reader.ApplyCue(Day, ClockCue.FINISH);
            _preview.SetActive(false);
            _previewTask.SetActive(false);
            _display.SetActive(true);
            _controls.blocksRaycasts = true;
            _desktop.UpdateDocument();
            _messenger.FinishHandover();
        }

#if UNITY_EDITOR
        /// <summary>현재 인계 대화를 한 단계 진행하고 망막 파일을 받으면 전송을 끝내 단말을 연다.</summary>
        internal void SkipHandoverStep()
        {
            Connect();
            if (!ProfileReceived)
            {
                if (Called || _messenger.AwayFromHandover) _messenger.OpenCaller();
                Advance();
                return;
            }
            if (ReceivingLens)
            {
                _elapsed = _receiveSeconds;
                _messenger.UpdateLensTransfer(1f);
            }
            FinishHandover();
        }
#endif
    }
}
