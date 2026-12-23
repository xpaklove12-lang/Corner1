using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>게임 안의 연락처마다 독립된 대화와 사건 첨부 파일을 관리한다.</summary>
    public sealed class CaseMessenger : MonoBehaviour
    {
        private const string AUTOPSY = "case.autopsy";
        private const string LAB = "case.lab";

        private enum Receipt { Offered, Rejected, Saved }
        private enum Transfer { Idle, Receiving, Sending }

        private sealed class Conversation
        {
            internal readonly List<string> Messages = new List<string>();
            internal Receipt Receipt { get; set; }
            internal string Draft { get; set; } = "";
            internal string File { get; set; }
        }

        [Header("내부망 대화")]
        [SerializeField] private CaseMessageFeed _feed;
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private DispatchReport _report;
        [SerializeField] private string[] _contacts;
        [SerializeField] private Image[] _selection;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _log;
        [SerializeField] private TMP_InputField _input;
        [SerializeField] private Button _older;
        [SerializeField] private Button _newer;
        [SerializeField, Min(1)] private int _visibleLines = 5;
        private Conversation[] _threads;
        private int _contact;
        private int _offset;

        [Header("받은 파일")]
        [SerializeField] private TMP_Text _attachment;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private GameObject _decline;
        [SerializeField] private GameObject _viewer;
        [SerializeField] private TMP_Text _caption;
        [SerializeField] private TMP_Text _fileTitle;
        [SerializeField] private TMP_Text _fileBody;
        [SerializeField] private GameObject _confirm;
        [Tooltip("여러 쪽인 문서에서만 보이는 쪽 넘김 단추 묶음")]
        [SerializeField] private GameObject _pager;
        [SerializeField] private Button _previousPage;
        [SerializeField] private Button _nextPage;
        [SerializeField] private TMP_Text _pageNumber;
        private string _preview;

        [Header("사건 자료 전송")]
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private GameObject _picker;
        [SerializeField] private Button[] _files;
        [SerializeField] private TMP_Text[] _labels;
        [SerializeField] private TMP_Text _empty;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Image _progress;
        [SerializeField, Min(0.1f)] private float _duration = 1.2f;
        private readonly List<string> _received = new List<string>();
        private Transfer _transfer;
        private string _pending;
        private float _elapsed;

        internal bool AutopsyReceived => _received.Contains(AUTOPSY);
        internal bool InBriefing => _report.gameObject.activeSelf;
        private Conversation Current => _threads[_contact];
        private string Contact => _contacts[_contact];
        private string Name => Strings.Get(Contact);

        void Awake()
        {
            _threads = new Conversation[_contacts.Length];
            for (int i = 0; i < _threads.Length; i++)
            {
                _threads[i] = new Conversation { File = _contacts[i] };
                if (_contacts[i] == CaseHandover.CONTACT)
                {
                    _threads[i].Messages.AddRange(CaseHandover.CompletedMessages());
                    _threads[i].Receipt = Receipt.Saved;
                    _received.Add(_contacts[i]);
                    continue;
                }
                _threads[i].Messages.Add(Strings.Get(_contacts[i]) + " > " + Strings.Get(_contacts[i] + ".hello"));
            }
            _input.onSubmit.AddListener(_ => SendMessageText());
        }

        void OnEnable()
        {
            if (_transfer == Transfer.Idle) SelectContact(_contact);
        }

        /// <summary>창을 최소화해도 전송 시간을 누적하고 완료된 파일과 답장을 대화에 기록한다.</summary>
        internal void TickTransfer()
        {
            if (_transfer == Transfer.Idle) return;
            _elapsed += Time.unscaledDeltaTime;
            _progress.fillAmount = _elapsed / _duration;
            if (_elapsed < _duration) return;
            CompleteTransfer();
        }

        /// <summary>진행하던 자료 전송을 원래 연락처에서 마치고 첨부 상태와 대화 기록을 갱신한다.</summary>
        private void CompleteTransfer()
        {
            _progress.fillAmount = 1f;
            if (_transfer == Transfer.Receiving)
            {
                Current.Receipt = Receipt.Saved;
                _received.Add(Current.File);
                Append(Strings.Get("case.saved") + "   " + _pending);
            }
            else
            {
                Append(Strings.Get("case.sent") + "   " + _pending);
                string reply = _preview == "case_site" ? ".site" : ".ok";
                ReceiveLines(Strings.Get(Contact + reply));
            }
            _transfer = Transfer.Idle;
            _status.text = Strings.Get("case.done") + "   " + _pending;
            ShowOffer();
        }

        /// <summary>연락처 번호 index를 선택하고 그 동료의 대화, 입력 중인 글과 파일 상태를 복원한다.</summary>
        public void SelectContact(int index)
        {
            if (_transfer != Transfer.Idle) return;
            Current.Draft = _input.text;
            _contact = index;
            _input.SetTextWithoutNotify(Current.Draft);
            _heading.text = Name + " " + Strings.Get("case.online");
            for (int i = 0; i < _selection.Length; i++) _selection[i].enabled = i == index;
            _viewer.SetActive(false);
            _picker.SetActive(false);
            _status.text = Strings.Get("case.ready");
            _progress.fillAmount = 0f;
            _offset = 0;
            Scroll(0);
            ShowOffer();
        }

        /// <summary>수색 범위의 중심 구역 district를 강연수에게 보고하고 파견 전 대화를 연다.</summary>
        internal void BeginReport(string district)
        {
            if (_transfer != Transfer.Idle) CompleteTransfer();
            SelectContact(System.Array.IndexOf(_contacts, CaseHandover.CONTACT));
            _input.DeactivateInputField();
            _report.Begin(district);
        }

        /// <summary>수사관이 확정한 district와 현장팀의 출동 확인을 해당 대화에 기록한다.</summary>
        internal void Dispatch(string district)
        {
            int field = System.Array.IndexOf(_contacts, "case.field");
            List<string> messages = _threads[field].Messages;
            messages.Add(Strings.Get("case.me") + " " + string.Format(Strings.Get("case.order"), district));
            messages.Add(Strings.Get("case.field") + " > " + string.Format(Strings.Get("case.acknowledge"), district));
        }

        /// <summary>감식반 대화로 전환해 검안서의 도착을 알리고 받을 수 있는 파일로 제안한다.</summary>
        internal void OfferAutopsy()
        {
            SelectContact(System.Array.IndexOf(_contacts, LAB));
            Current.File = AUTOPSY;
            Current.Receipt = Receipt.Offered;
            ShowOffer();
            ReceiveLines(Strings.Get(AUTOPSY + ".hello"));
        }

        /// <summary>현재 동료가 제안한 파일의 수락 여부에 따라 파일 이름과 선택 가능한 동작을 바꾼다.</summary>
        private void ShowOffer()
        {
            _attachment.text = Strings.Get(Current.File + ".file");
            // 검안서는 신원 확정에 꼭 필요하므로 거절할 수 없다.
            _decline.SetActive(Current.Receipt == Receipt.Offered && Current.File != AUTOPSY);
            _action.text = Strings.Get(Current.Receipt == Receipt.Saved ? "case.view" :
                Current.Receipt == Receipt.Rejected ? "case.retry" : "case.accept");
        }

        /// <summary>현재 제안을 거절하고 다시 요청할 수 있도록 첨부 영역을 전환한다.</summary>
        public void Reject()
        {
            if (_transfer != Transfer.Idle) return;
            Current.Receipt = Receipt.Rejected;
            Append(Strings.Get("case.refused") + "   " + _attachment.text);
            ShowOffer();
        }

        /// <summary>현재 제안에 응답해 수신을 시작하거나 거절한 제안을 복원하거나 보관된 본문을 연다.</summary>
        public void Receive()
        {
            if (_transfer != Transfer.Idle) return;
            switch (Current.Receipt)
            {
                case Receipt.Rejected:
                    Current.Receipt = Receipt.Offered;
                    ShowOffer();
                    break;
                case Receipt.Offered:
                    StartTransfer(Transfer.Receiving, _attachment.text);
                    break;
                case Receipt.Saved:
                    if (Contact == CaseHandover.CONTACT) _desktop.Open(-1);
                    else Preview(Current.File, false);
                    break;
            }
        }

        /// <summary>수신 문서와 전송 목록을 닫아 현재 대화로 돌아가며 창을 닫아도 되면 false를 반환한다.</summary>
        internal bool Dismiss()
        {
            if (!_viewer.activeSelf && !_picker.activeSelf) return false;
            Back();
            return true;
        }

        /// <summary>열려 있는 수신 문서나 파일 선택 창을 닫는다.</summary>
        public void Back()
        {
            _viewer.SetActive(false);
            _picker.SetActive(false);
        }

        /// <summary>현재 플레이에서 수신한 문서와 획득한 단서로 전송 가능한 파일 목록을 채운다.</summary>
        public void ChooseFile()
        {
            if (_transfer != Transfer.Idle) return;
            int count = _received.Count + _reader.FileCount;
            for (int i = 0; i < _files.Length; i++)
            {
                _files[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                _labels[i].text = i < _received.Count ? Strings.Get(_received[i] + ".file") :
                    Flags.TitleOf(_reader.FileAt(i - _received.Count)) + ".txt";
            }
            _empty.gameObject.SetActive(count == 0);
            _picker.SetActive(true);
        }

        /// <summary>선택 칸 index의 수신 문서 또는 판독 자료를 찾아 전송 전에 내용을 표시한다.</summary>
        public void SendFile(int index)
        {
            if (_transfer != Transfer.Idle) return;
            _picker.SetActive(false);
            Preview(index < _received.Count ? _received[index] : _reader.FileAt(index - _received.Count), true);
        }

        /// <summary>자료 식별자 id의 본문을 열고 outgoing에 따라 수신인과 보내기 버튼을 표시한다.</summary>
        private void Preview(string id, bool outgoing)
        {
            _preview = id;
            bool report = _received.Contains(id);
            _caption.text = outgoing ? Strings.Get("case.to") + "   " + Name : Strings.Get("case.notepad");
            _fileTitle.text = report ? Strings.Get(id + ".file") : Flags.TitleOf(id) + ".txt";
            _fileBody.text = report ? Strings.Get(id + ".body") : Flags.TextOf(id);
            _confirm.SetActive(outgoing);
            _viewer.SetActive(true);
            _fileBody.ForceMeshUpdate();
            _pager.SetActive(_fileBody.textInfo.pageCount > 1);
            ShowPage(1);
        }

        /// <summary>열어 둔 문서에서 direction만큼 떨어진 쪽으로 넘긴다.</summary>
        public void TurnPage(int direction) => ShowPage(_fileBody.pageToDisplay + direction);

        /// <summary>문서의 page쪽을 표시하고 쪽 번호와 앞뒤 단추를 갱신한다.</summary>
        private void ShowPage(int page)
        {
            int count = _fileBody.textInfo.pageCount;
            _fileBody.pageToDisplay = page;
            _pageNumber.text = $"{page} / {count}";
            _previousPage.interactable = page > 1;
            _nextPage.interactable = page < count;
        }

        /// <summary>내용과 수신인을 확인한 파일로 현재 동료에게 전송을 시작한다.</summary>
        public void ConfirmSend()
        {
            Back();
            StartTransfer(Transfer.Sending, _fileTitle.text);
        }

        /// <summary>전송 방향 direction과 파일명 file을 보관하고 전송 진행 막대를 처음으로 돌린다.</summary>
        private void StartTransfer(Transfer direction, string file)
        {
            _transfer = direction;
            _pending = file;
            _elapsed = 0f;
            _progress.fillAmount = 0f;
            _status.text = Strings.Get(direction == Transfer.Receiving ? "case.receiving" : "case.sending") + "   " + file;
        }

        /// <summary>입력란의 글을 현재 동료의 대화에 남기고 작성 칸을 비운다.</summary>
        public void SendMessageText()
        {
            string message = _input.text.Trim();
            if (message.Length == 0) return;
            Append(Strings.Get("case.me") + " " + message);
            _input.text = "";
        }

        /// <summary>발신자와 대화방을 고정해 text를 순차 수신하고 마지막 줄이 도착하면 complete를 실행한다.</summary>
        internal void ReceiveLines(string text, System.Action complete = null)
        {
            Conversation thread = Current;
            string prefix = Name + " > ";
            _feed.Enqueue(text, line =>
            {
                if (Current == thread) Append(prefix + line);
                else thread.Messages.Add(prefix + line);
            }, complete);
        }

        /// <summary>현재 동료의 대화에 message를 추가하고 가장 최근 메시지로 이동한다.</summary>
        internal void Append(string message)
        {
            Current.Messages.Add(message);
            _offset = 0;
            Scroll(0);
        }

        /// <summary>최근 대화에서 delta줄만큼 과거 또는 현재로 이동하고 표시할 글과 이동 버튼을 갱신한다.</summary>
        public void Scroll(int delta)
        {
            List<string> history = Current.Messages;
            int max = Mathf.Max(0, history.Count - _visibleLines);
            _offset = Mathf.Clamp(_offset + delta, 0, max);
            int start = max - _offset;
            _log.text = string.Join("\n", history.GetRange(start, Mathf.Min(_visibleLines, history.Count)));
            _older.interactable = _offset < max;
            _newer.interactable = _offset > 0;
        }
    }
}
