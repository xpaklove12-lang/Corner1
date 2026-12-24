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
        internal const string BELONGINGS = "case.belongings";

        private enum Receipt { Offered, Rejected, Saved }
        private enum Transfer { Idle, Receiving, Sending }

        private sealed class Conversation
        {
            internal List<System.Func<string>> Messages { get; } = new();
            internal Receipt Receipt { get; set; }
            internal string Draft { get; set; } = "";
            internal int Unread { get; set; }
            internal bool FirstMessageUnread { get; set; }
            internal Color NameColor { get; set; }
            internal int Pending { get; set; }
            internal string File { get; set; }
        }

        [Header("내부망 대화")]
        [SerializeField] private CaseMessageFeed _feed;
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private DispatchReport _report;
        [SerializeField] private string[] _contacts;
        [SerializeField] private TMP_Text _contactCount;
        [SerializeField] private Image[] _selection;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text[] _names;
        [SerializeField] private CaseChatLog _log;
        [SerializeField] private TMP_InputField _input;

        [Header("첫 연락 알림")]
        [SerializeField, Min(.25f)] private float _blinkInterval = .55f;
        [SerializeField] private Color _blinkColor = new Color32(196, 55, 14, 255);

        [Header("강연수 인계")]
        [SerializeField] private CaseHandover _handover;
        [SerializeField] private Button[] _contactButtons;
        [SerializeField] private Button _sendFile;
        [SerializeField] private Button _sendText;
        [SerializeField] private TMP_Text _sendLabel;
        [SerializeField] private GameObject _attachmentPanel;
        [SerializeField] private Button _accept;
        [SerializeField] private TMP_Text _declineLabel;
        private Conversation[] _threads;
        private int _contact;
        private bool _opened;
        private int _revealFrame = -1;
        // 파일을 주고받는 동안 알림을 누르면 끝난 뒤에 열 대화를 기억한다.
        private int _requested = -1;

        [Header("소지품 연락")]
        [Tooltip("검안서를 처음 연 뒤 소지품 연락이 오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _belongingsDelay = 12f;
        private bool _belongingsExpected;
        private bool _belongingsSent;
        private float _belongingsWait;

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
        [SerializeField] private IdentityWindow _identity;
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

        private readonly List<string> _documents = new List<string>();

        internal IReadOnlyList<string> ReceivedDocuments => _documents;
        internal bool AutopsyReceived => _received.Contains(AUTOPSY);
        internal bool Transferring => _handover.ReceivingLens || _transfer != Transfer.Idle;
        internal bool InFront => _desktop.ViewingMessenger;
        internal bool InBriefing => _report.gameObject.activeSelf;
        private Conversation Current => _threads[_contact];
        private string Contact => _contacts[_contact];
        private string Name => Strings.Get(Contact);

        void Awake()
        {
            _threads = new Conversation[_contacts.Length];
            for (int i = 0; i < _threads.Length; i++)
            {
                _threads[i] = new Conversation { File = _contacts[i], NameColor = _names[i].color };
                if (_contacts[i] == CaseHandover.CONTACT) _contact = i;
            }
            _input.onSubmit.AddListener(_ =>
            {
                if (!RevealIncoming()) SendMessageText();
            });
        }

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshLanguage;
            if (!_opened) SelectContact(_contact);
            RefreshLanguage();
        }

        void OnDisable() => Loc.LanguageChanged -= RefreshLanguage;

        /// <summary>현재 연락처와 인계 상태에 맞춰 연락처, 전송 단추, 첨부 파일을 현재 언어로 표시한다.</summary>
        private void RefreshLanguage()
        {
            _log.RefreshLanguage(Current.Messages);
            RefreshContacts();
            if (_handover.Pending)
            {
                _handover.RefreshLanguage();
                return;
            }
            _sendLabel.text = Strings.Get("scene.screen.Send");
            _declineLabel.text = Strings.Get("scene.screen.Decline");
            if (_transfer != Transfer.Idle) return;
            _status.text = Strings.Get("case.ready");
            ShowOffer();
        }

        /// <summary>첫 접속 안내 invite를 표시하고 강연수 인계를 마칠 때까지 답장과 수신만 허용한다.</summary>
        internal void PrepareHandover(string invite)
        {
            _declineLabel.text = Strings.Get("scene.screen.Decline");
            _sendLabel.text = Strings.Get("scene.screen.Send");
            foreach (Button button in _contactButtons) button.interactable = false;
            _sendFile.interactable = false;
            _input.interactable = false;
            _attachmentPanel.SetActive(false);
            _sendText.interactable = false;
            _status.text = invite;
        }

        /// <summary>준비한 답장이나 입력 안내 draft와 현재 진행 안내 status를 대화 아래에 표시한다.</summary>
        internal void ShowReply(string draft, string status)
        {
            _input.SetTextWithoutNotify(draft);
            _status.text = Strings.Get(status);
            _sendText.interactable = true;
            _sendLabel.text = Strings.Get(status == "case.chatWaiting" ? "case.brief.next" : "case.brief.send");
        }

        /// <summary>마지막 연락에 첨부된 file과 접수 기록을 표시하고 수정체 수신을 시작한다.</summary>
        internal void ShowLens(string file)
        {
            _attachmentPanel.SetActive(true);
            _decline.SetActive(true);
            _attachment.text = file;
            UpdateLensTransfer(0f);
        }

        /// <summary>파일명 file과 수신 완료 여부 ready에 맞춰 수정체 안내와 단추 문구만 바꾼다.</summary>
        internal void RefreshLens(string file, bool ready)
        {
            _attachment.text = file;
            _declineLabel.text = Strings.Get("case.files");
            _input.SetTextWithoutNotify(_reader.Day.Text("case.brief.target"));
            _action.text = _sendLabel.text = Strings.Get(ready ? "case.view" : "case.receiving");
            _status.text = Strings.Get(ready ? "case.brief.open" : "case.receiving");
        }

        /// <summary>수정체 수신 비율 progress를 표시하고 수신이 끝나면 받은 파일과 열기 동작을 등록한다.</summary>
        internal void UpdateLensTransfer(float progress)
        {
            _progress.fillAmount = progress;
            bool ready = progress >= 1f;
            if (progress > 0f && !ready) return;
            _accept.interactable = ready;
            _sendText.interactable = ready;
            RefreshLens(_attachment.text, ready);
            if (!ready) return;
            Current.Receipt = Receipt.Saved;
            _received.Add(Current.File);
            AppendFile("case.saved", CaseHandover.CONTACT + ".file");
        }

        /// <summary>인계 기록을 유지하고 자유 입력을 복원한 뒤 다른 동료의 첫 연락을 차례로 예약한다.</summary>
        internal void FinishHandover()
        {
            foreach (Button button in _contactButtons) button.interactable = true;
            _sendFile.interactable = true;
            _input.SetTextWithoutNotify("");
            _input.interactable = true;
            _declineLabel.text = Strings.Get("scene.screen.Decline");
            _sendLabel.text = Strings.Get("scene.screen.Send");
            _status.text = Strings.Get("case.ready");
            _progress.fillAmount = 0f;
            ShowOffer();
            for (int i = 0; i < _contacts.Length; i++)
            {
                if (_contacts[i] == CaseHandover.CONTACT) continue;
                ReceiveLines(i, _contacts[i] + ".hello");
            }
        }

        /// <summary>열린 대화의 입력 표시를 움직이고 최소화 중에도 완료된 파일과 답장을 기록한다.</summary>
        internal void TickTransfer()
        {
            if (_requested >= 0 && _transfer == Transfer.Idle && !InBriefing) SelectContact(_requested);
            if (InFront) MarkRead();
            if (_opened && isActiveAndEnabled)
            {
                if (Current.Pending > 0) _feed.AnimateDots(_heading);
                BlinkFirstContacts();
            }
            if (_transfer == Transfer.Idle)
            {
                TickBelongings();
                return;
            }
            _elapsed += Time.unscaledDeltaTime;
            _progress.fillAmount = _elapsed / _duration;
            if (_elapsed < _duration) return;
            CompleteTransfer();
        }

        /// <summary>메신저를 맨 앞에서 보는 동안 열린 대화를 읽은 것으로 바꾸고 알림을 감춘다.</summary>
        private void MarkRead()
        {
            _desktop.Alert.Hide();
            if (Current.Unread == 0) return;
            Current.Unread = 0;
            RefreshContacts();
        }

        /// <summary>메신저를 맨 앞에 열고 연락처 번호 index의 대화로 바꾼다. 파일을 주고받는 중이면 끝난 뒤에 바꾼다.</summary>
        internal void OpenThread(int index)
        {
            _desktop.OpenMessenger();
            _requested = index == _contact ? -1 : index;
            if (index != _contact || _transfer != Transfer.Idle) return;
            Current.FirstMessageUnread = false;
            _names[index].color = Current.NameColor;
        }

        /// <summary>첫 연락을 아직 읽지 않은 동료의 이름과 안 읽은 수를 설정한 간격에 따라 강조색과 원래 색으로 번갈아 표시한다.</summary>
        private void BlinkFirstContacts()
        {
            bool highlighted = Mathf.Repeat(Time.unscaledTime, _blinkInterval * 2f) < _blinkInterval;
            for (int i = 0; i < _threads.Length; i++)
            {
                if (!_threads[i].FirstMessageUnread) continue;
                _names[i].color = highlighted ? _blinkColor : _threads[i].NameColor;
            }
        }

        /// <summary>진행하던 자료 전송을 원래 연락처에서 마치고 첨부 상태와 대화 기록을 갱신한다.</summary>
        private void CompleteTransfer()
        {
            _progress.fillAmount = 1f;
            if (_transfer == Transfer.Receiving)
            {
                Current.Receipt = Receipt.Saved;
                _received.Add(Current.File);
                _documents.Add(Current.File);
                _desktop.RefreshReceived();
                AppendFile("case.saved", Current.File + ".file");
            }
            else
            {
                bool clue = !_received.Contains(_preview);
                AppendFile("case.sent", clue ? _preview : _preview + ".file", clue);
                string reply = _preview == "case_site" ? ".site" : ".ok";
                ReceiveLines(Contact + reply);
            }
            _transfer = Transfer.Idle;
            _status.text = Strings.Get("case.done") + "   " + _pending;
            ShowOffer();
        }

        /// <summary>index의 동료에게 대화 요청이나 메시지를 받았는지 반환한다.</summary>
        private bool HasContact(int index) =>
            _contacts[index] == CaseHandover.CONTACT || _threads[index].Messages.Count > 0;

        /// <summary>연락처 번호 index를 선택하고 그 동료의 대화, 입력 중인 글과 파일 상태를 복원한다.</summary>
        public void SelectContact(int index)
        {
            if (_transfer != Transfer.Idle || !HasContact(index)) return;
            if (_opened && _handover.Pending) return;
            Current.Draft = _input.text;
            _contact = index;
            _requested = -1;
            _opened = true;
            Current.Unread = 0;
            Current.FirstMessageUnread = false;
            _names[index].color = Current.NameColor;
            _input.SetTextWithoutNotify(Current.Draft);
            RefreshContacts();
            for (int i = 0; i < _selection.Length; i++) _selection[i].enabled = i == index;
            _viewer.SetActive(false);
            _picker.SetActive(false);
            _status.text = Strings.Get("case.ready");
            _progress.fillAmount = 0f;
            _log.Show(Current.Messages, true);
            ShowOffer();
        }

        /// <summary>연락이 온 동료만 목록에 표시하고 인원수와 입력 상태, 읽지 않은 메시지 수를 갱신한다.</summary>
        private void RefreshContacts()
        {
            _heading.maxVisibleCharacters = int.MaxValue;
            _heading.text = Current.Pending > 0 ? string.Format(Strings.Get("case.chatTyping"), Name) :
                Name + Strings.Get("case.online");
            int count = 0;
            int unread = 0;
            for (int i = 0; i < _contacts.Length; i++)
            {
                unread += _threads[i].Unread;
                bool visible = HasContact(i);
                _contactButtons[i].gameObject.SetActive(visible);
                if (!visible) continue;
                count++;
                string sender = Strings.Get(_contacts[i]);
                _names[i].text = _threads[i].Unread == 0 ? sender :
                    string.Format(Strings.Get("case.chatCount"), sender, _threads[i].Unread);
            }
            _contactCount.text = string.Format(Strings.Get("scene.screen.Contacts0"), count);
            _desktop.Alert.ShowUnread(unread);
        }

        /// <summary>수색 범위의 중심 구역 district를 강연수에게 보고하고 파견 전 대화를 연다.</summary>
        internal void BeginReport(string district)
        {
            if (_transfer != Transfer.Idle) CompleteTransfer();
            SelectContact(System.Array.IndexOf(_contacts, CaseHandover.CONTACT));
            _input.DeactivateInputField();
            _report.Begin(district);
        }

        /// <summary>최소화했거나 다른 창에 가린 내부망 창을 맨 앞에 연다.</summary>
        internal void BringToFront() => _desktop.OpenMessenger();

        /// <summary>수사관이 확정한 district와 현장팀의 출동 확인을 해당 대화에 기록한다.</summary>
        internal void Dispatch(string district)
        {
            int field = System.Array.IndexOf(_contacts, "case.field");
            Conversation thread = _threads[field];
            thread.Messages.Add(() => CaseChatLog.Outgoing(string.Format(Strings.Get("case.order"), district)));
            thread.Messages.Add(() => CaseChatLog.Incoming(Strings.Get("case.field"), string.Format(Strings.Get("case.acknowledge"), district)));
            thread.Unread++;
            RefreshContacts();
        }

        /// <summary>감식반 대화로 전환해 검안서의 도착을 알리고 받을 수 있는 파일로 제안한다.</summary>
        internal void OfferAutopsy()
        {
            SelectContact(System.Array.IndexOf(_contacts, LAB));
            Current.File = AUTOPSY;
            Current.Receipt = Receipt.Offered;
            ShowOffer();
            ReceiveLines(AUTOPSY + ".hello");
        }

        /// <summary>문서 id를 열었음을 받아, 소지품이 있는 날에 검안서를 처음 열었으면 소지품 연락을 기다리기 시작한다.</summary>
        internal void NoteOpened(string id)
        {
            if (id != AUTOPSY || _belongingsExpected || _reader.Day.Belongings.Length == 0) return;
            _belongingsExpected = true;
            _belongingsWait = _belongingsDelay;
        }

        /// <summary>검안서를 읽은 뒤 정한 시간이 지나면 소지품 연락을 한 번 보낸다. 이미 신원을 확정했으면 보내지 않는다.</summary>
        private void TickBelongings()
        {
            if (!_belongingsExpected || _belongingsSent || _identity.Confirmed) return;
            _belongingsWait -= Time.unscaledDeltaTime;
            if (_belongingsWait > 0f) return;
            _belongingsSent = true;
            OfferBelongings();
        }

        /// <summary>보던 대화와 창을 그대로 둔 채 감식반 대화에 소지품 파일을 제안하고 이름을 깜박여 알린다.</summary>
        private void OfferBelongings()
        {
            int lab = System.Array.IndexOf(_contacts, LAB);
            Conversation thread = _threads[lab];
            thread.File = BELONGINGS;
            thread.Receipt = Receipt.Offered;
            if (Current == thread) ShowOffer();
            thread.FirstMessageUnread = Current != thread || !InFront;
            ReceiveLines(lab, BELONGINGS + ".hello");
        }

        /// <summary>현재 동료가 제안한 파일의 수락 여부에 따라 파일 이름과 선택 가능한 동작을 바꾼다.</summary>
        private void ShowOffer()
        {
            _attachment.text = _reader.Day.Text(Current.File + ".file");
            // 검안서와 소지품은 신원을 찾는 데 꼭 필요하므로 거절할 수 없다.
            _decline.SetActive(Current.Receipt == Receipt.Offered && Current.File != AUTOPSY && Current.File != BELONGINGS);
            _action.text = Strings.Get(Current.Receipt == Receipt.Saved ? "case.view" :
                Current.Receipt == Receipt.Rejected ? "case.retry" : "case.accept");
        }

        /// <summary>인계 중에는 접수 기록을 열고 그 외에는 현재 제안을 거절하고 다시 요청할 수 있도록 첨부 영역을 전환한다.</summary>
        public void Reject()
        {
            if (_handover.Pending)
            {
                _desktop.OpenProfile();
                return;
            }
            if (_transfer != Transfer.Idle) return;
            Current.Receipt = Receipt.Rejected;
            AppendFile("case.refused", Current.File + ".file");
            ShowOffer();
        }

        /// <summary>현재 제안에 응답해 수신을 시작하거나 거절한 제안을 복원하거나 보관된 본문을 연다.</summary>
        public void Receive()
        {
            if (_handover.Pending)
            {
                _handover.Advance();
                return;
            }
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
                    else _desktop.OpenReceived(Current.File);
                    break;
            }
        }

        /// <summary>전송 미리보기와 전송 목록을 닫아 현재 대화로 돌아가며 창을 닫아도 되면 false를 반환한다.</summary>
        internal bool Dismiss()
        {
            if (!_viewer.activeSelf && !_picker.activeSelf) return false;
            Back();
            return true;
        }

        /// <summary>열려 있는 전송 미리보기나 파일 선택 창을 닫는다.</summary>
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
                _labels[i].text = i < _received.Count ? _reader.Day.Text(_received[i] + ".file") :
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
            Preview(index < _received.Count ? _received[index] : _reader.FileAt(index - _received.Count));
        }

        /// <summary>전송할 자료 id의 본문과 현재 수신인을 확인 창에 표시한다.</summary>
        private void Preview(string id)
        {
            _preview = id;
            bool report = _received.Contains(id);
            _caption.text = Strings.Get("case.to") + "   " + Name;
            _fileTitle.text = report ? _reader.Day.Text(id + ".file") : Flags.TitleOf(id) + ".txt";
            _fileBody.text = report ? _reader.Day.Text(id + ".body") : _reader.TextOf(id);
            _confirm.SetActive(true);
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
            // 파일을 보내는 소리를 낸다.
            GameSound.Play(SoundCue.ChatSend);
            StartTransfer(Transfer.Sending, _fileTitle.text);
        }

        /// <summary>전송 방향 direction과 파일명 file을 보관하고 전송 진행 막대를 처음으로 돌린다.</summary>
        private void StartTransfer(Transfer direction, string file)
        {
            _transfer = direction;
            // 이름을 다시 누르지 않고 바로 파일을 받아도 새 연락 표시를 끝낸다.
            Current.FirstMessageUnread = false;
            _names[_contact].color = Current.NameColor;
            _pending = file;
            _elapsed = 0f;
            _progress.fillAmount = 0f;
            _status.text = Strings.Get(direction == Transfer.Receiving ? "case.receiving" : "case.sending") + "   " + file;
        }

        /// <summary>열린 대화에서 수신 중인 글을 모두 표시하고 이번 입력을 전체 보기에 썼는지 반환한다.</summary>
        internal bool RevealIncoming()
        {
            if (_revealFrame == Time.frameCount) return true;
            if (Current.Pending == 0 || _viewer.activeSelf || _picker.activeSelf) return false;
            _revealFrame = Time.frameCount;
            _feed.Reveal(Contact, _log);
            return true;
        }

        /// <summary>입력란의 글을 현재 동료의 대화에 남기고 작성 칸을 비운다.</summary>
        public void SendMessageText()
        {
            if (_handover.Pending)
            {
                _handover.Advance();
                return;
            }
            if (_revealFrame == Time.frameCount) return;
            string message = _input.text.Trim();
            if (message.Length == 0) return;
            Append(() => CaseChatLog.Outgoing(message));
            _log.Latest();
            // 글을 보내는 소리를 낸다.
            GameSound.Play(SoundCue.ChatSend);
            _input.text = "";
        }

        /// <summary>상태 key와 파일 식별자 id를 기록해 언어별 문서명이나 단서명으로 전송 내역을 표시한다.</summary>
        internal void AppendFile(string key, string id, bool clue = false)
        {
            CaseDay day = _reader.Day;
            Append(() => Strings.Get(key) + "   " + (clue ? Flags.TitleOf(id) + ".txt" : day.Text(id)));
        }

        /// <summary>답장 key와 당시 구역 district를 보관해 현재 언어로 발신 기록을 표시한다.</summary>
        internal void AppendReply(string key, string district = null)
        {
            CaseDay day = _reader.Day;
            Append(() => CaseChatLog.Outgoing(district == null ? day.Text(key) : string.Format(day.Text(key), district)));
        }

        /// <summary>현재 상대의 대사 key와 구역 district를 예약하고 수신을 마치면 complete를 실행한다.</summary>
        internal void ReceiveLines(string key, System.Action complete = null, string district = null) =>
            ReceiveLines(_contact, key, complete, district);

        /// <summary>index의 대화방에 key와 district로 만든 메시지를 줄별로 남기고 수신 뒤 complete를 호출한다.</summary>
        private void ReceiveLines(int index, string key, System.Action complete = null, string district = null)
        {
            Conversation thread = _threads[index];
            string contact = _contacts[index];
            CaseDay day = _reader.Day;
            string text = district == null ? day.Text(key) : string.Format(day.Text(key), district);
            int last = text.Split('\n').Length - 1;
            int delivered = 0;
            bool alerted = false;
            thread.Pending++;
            RefreshContacts();
            _feed.Enqueue(contact, text, (line, duration) =>
            {
                int row = delivered++;
                thread.Messages.Add(() => RenderIncoming(day, contact, key, district, row, row == last));
                if (Current == thread) _log.Show(thread.Messages, incoming: line.Length, duration: duration);
                else if (thread.Messages.Count == 1) thread.FirstMessageUnread = true;
                if (Current == thread && InFront) return;
                thread.Unread++;
                RefreshContacts();
                // 여러 줄로 온 연락도 알림은 한 번만 띄운다.
                if (InFront || alerted) return;
                alerted = true;
                _desktop.Alert.Show(index, Strings.Get(contact));
            }, () =>
            {
                thread.Pending--;
                RefreshContacts();
                complete?.Invoke();
            });
        }

        /// <summary>사건 day의 대사 key와 구역 district로 수신한 row를 번역하고 마지막 줄이면 남은 번역도 포함한다.</summary>
        private static string RenderIncoming(CaseDay day, string contact, string key, string district, int row, bool last)
        {
            string text = day.Text(key);
            if (district != null) text = string.Format(text, district);
            string[] lines = text.Split('\n');
            if (row >= lines.Length) return "";
            string sender = Strings.Get(contact);
            string result = CaseChatLog.Incoming(sender, lines[row]);
            if (last)
                for (int i = row + 1; i < lines.Length; i++)
                    result += "\n" + CaseChatLog.Incoming(sender, lines[i]);
            return result;
        }

        /// <summary>현재 동료의 대화에 message 표시 함수를 추가하고 읽던 위치에 맞춰 기록을 갱신한다.</summary>
        private void Append(System.Func<string> message)
        {
            Current.Messages.Add(message);
            _log.Show(Current.Messages);
        }

        /// <summary>현재 연락처의 대화에서 한 화면 앞의 글을 표시한다.</summary>
        public void Previous() => _log.Previous();
    }
}
