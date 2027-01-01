using UnityEngine;
using UnityEngine.Localization;

using TMPro;

namespace EyeMaze
{
    /// <summary>판독실에 남은 기록이나 인계 대화를 열고 렌즈 파일을 준비한다.</summary>
    public sealed class CaseHandover : MonoBehaviour
    {
        internal const string CONTACT = "case.brief";

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textInvite;
        [SerializeField] private LocalizedString _textTyping;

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
        private int _sent;
        private int _handledFrame = -1;
        private bool _started;
        private bool _typing;
        private float _elapsed;
        private System.DateTime _messageTime;

        // 인계 대화는 눈이 여럿이어도 그날의 첫 사건 글을 쓴다.
        private CaseDay Day => _reader.Today;
        private bool Scanning => Day.Identity.IsFacility;
        internal bool HasShiftLog => Scanning && Day.Number == "F-01";
        private int ReplyCount => Scanning ? 0 : Day.Replies;
        private string ReceivingText => Scanning ? FoundationExit.Text("loadingMessage") : _textTyping.GetLocalizedString();
        private LocalizedString Message => Scanning ? ScanText("signal" + Day.Number) : Day.Messages[_sent];
        private LocalizedString Reply => Day.Answers[_sent];

        /// <summary>탐지 단계 key에 맞는 단말 문구를 현재 언어의 게임 표에서 가져온다.</summary>
        private static LocalizedString ScanText(string key) => new("Game", "foundation.exit." + key);

        internal bool ProfileReceived { get; private set; }
        /// <summary>수정체 파일을 모두 받아 눈을 고를 수 있는지</summary>
        internal bool LensReady => ProfileReceived && !ReceivingLens;
        internal bool ReceivingLens => ProfileReceived && _elapsed < _receiveSeconds;
        internal bool Pending => !_display.activeSelf;

        /// <summary>첫 접속 전 기존 일지가 있는 경우 알림을 숨기고 다른 사건은 수신을 준비한다.</summary>
        internal void Prepare()
        {
            if (HasShiftLog)
            {
                _preview.SetActive(false);
                _previewTask.SetActive(false);
                return;
            }
            _previewMessage.text = Scanning ? ReceivingText : Day.Text(_textInvite);
            _messenger.PrepareHandover();
        }

        /// <summary>첫 일지와 함께 저장된 기록 렌즈를 즉시 사용 가능하게 하고 사진 수신을 연결한다.</summary>
        internal void LoadLocalLens()
        {
            _started = ProfileReceived = true;
            _elapsed = _receiveSeconds;
            _reader.ApplyCue(Day, ClockCue.LENS);
            RestoreDesktop();
            _messenger.FinishHandover();
        }

        /// <summary>인계 단계와 보낸 답장 수를 사용해 진행 상태를 유지하며 안내와 답장을 번역한다.</summary>
        internal void RefreshLanguage()
        {
            if (!_started)
            {
                Prepare();
                return;
            }
            _previewMessage.text = _typing ? ReceivingText : Day.Text(Message, _messageTime);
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
            ReceivePage();
        }

        /// <summary>현재 답장 순번에 연결된 발신 시각을 미리 적용한 문구를 반환한다.</summary>
        private string ReplyText() => Day.Text(Reply, Day.ClockAt(ClockCue.Answer(_sent), _reader.ClockOf(Day)));

        /// <summary>답장 순서에 맞는 기록을 메신저에 표시하고 다음 답장이나 렌즈 수신을 준비한다.</summary>
        private void ReceivePage()
        {
            _typing = true;
            _previewMessage.text = ReceivingText;
            _messenger.ShowReply(_previewMessage.text, true);
            LocalizedString message = Message;
            _messenger.ReceiveLines(message, () =>
            {
                _typing = false;
                _messageTime = _reader.ClockOf(Day);
                _previewMessage.text = Day.Text(message, _messageTime);
                if (_sent < ReplyCount)
                {
                    _messenger.ShowReply(ReplyText(), false);
                    return;
                }
                ProfileReceived = true;
                _desktop.UpdateDocument();
                if (Day.SendsProfile) _messenger.AppendCaseFiles(day => day.DocumentOf("case.profile").Title);
                _reader.ApplyCue(Day, ClockCue.LENS);
                _messenger.ShowLens();
            }, cue: ClockCue.Message(_sent));
        }

        /// <summary>창 표시와 무관하게 첫 연락까지 남은 시간을 줄여 때가 되면 예약하고, 수정체 수신 시간을 누적해 완료되면 열기를 허용한다.</summary>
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

        /// <summary>메신저가 맨 앞일 때 확인 키로 답장을 진행하고 이전 대화 키로 기록을 올린다.</summary>
        internal void HandleInput()
        {
            if (GameInputManager.TryConsumeConfirm()) Advance();
            else if (GameInputManager.PreviousChatPressed) _messenger.Previous();
        }

        /// <summary>현재 수신을 마저 표시하거나 준비된 답장을 보내고 수신한 수정체를 열면 장비를 해제한다.</summary>
        internal void Advance()
        {
            if (!_started || !Pending || !isActiveAndEnabled || Time.frameCount == _handledFrame) return;
            _handledFrame = Time.frameCount;
            if (_typing)
            {
                _messenger.RevealIncoming();
                return;
            }
            if (ProfileReceived)
            {
                if (_elapsed < _receiveSeconds) return;
                _reader.ApplyCue(Day, ClockCue.FINISH);
                RestoreDesktop();
                _desktop.UpdateDocument();
                _messenger.FinishHandover();
                _desktop.Open(-1);
                return;
            }
            _messenger.AppendReply(Reply, cue: ClockCue.Answer(_sent));
            _sent++;
            GameSound.Play(SoundCue.ChatSend);
            ReceivePage();
        }

        /// <summary>인계를 마치거나 퇴실을 이어 할 때 연락 미리보기를 닫고 단말 화면과 마우스 입력을 켠다.</summary>
        internal void RestoreDesktop()
        {
            _preview.SetActive(false);
            _previewTask.SetActive(false);
            _display.SetActive(true);
            _controls.blocksRaycasts = true;
        }
    }
}
