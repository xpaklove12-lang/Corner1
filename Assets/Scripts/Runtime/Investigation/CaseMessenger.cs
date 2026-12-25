using System.Collections.Generic;

using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>게임 안의 연락처마다 독립된 대화와 사건 첨부 파일을 관리한다.</summary>
    public sealed class CaseMessenger : MonoBehaviour
    {
        private const string FIELD = "case.field";
        private const string LAB = "case.lab";
        // 대화 속 수정체 파일의 번호. 이 번호부터 눈의 순서대로 매겨 받은 문서의 번호와 구분한다.
        private const int LENS_LINK = 1000;

        private enum Receipt { Offered, Saved }

        private sealed class Conversation
        {
            internal List<System.Func<string>> Messages { get; } = new();
            internal Receipt Receipt { get; set; }
            internal string Draft { get; set; } = "";
            internal int Unread { get; set; }
            internal bool FirstMessageUnread { get; set; }
            internal Color NameColor { get; set; }
            internal int Pending { get; set; }
            internal CaseFile File { get; set; }
            // 앞서 온 검안서나 소지품을 아직 받지 않았을 때 그 뒤에 제안할 파일.
            internal Queue<CaseFile> Waiting { get; } = new();
        }

        /// <summary>눈 하나의 소지품 연락 진행</summary>
        private sealed class BelongingsNotice
        {
            internal bool Expected { get; set; }
            internal bool Sent { get; set; }
            internal float Wait { get; set; }
        }

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textSend;
        [SerializeField] private LocalizedString _textReady;
        [SerializeField] private LocalizedString _textChatWaiting;
        [SerializeField] private LocalizedString _textBriefEnter;
        [SerializeField] private LocalizedString _textBriefNext;
        [SerializeField] private LocalizedString _textBriefSend;
        [SerializeField] private LocalizedString _textFiles;
        [SerializeField] private LocalizedString _textBriefTarget;
        [SerializeField] private LocalizedString _textView;
        [SerializeField] private LocalizedString _textReceiving;
        [SerializeField] private LocalizedString _textBriefOpen;
        [SerializeField] private LocalizedString _textSaved;
        [SerializeField] private LocalizedString _textDone;
        [SerializeField] private LocalizedString _textChatCount;
        [SerializeField] private LocalizedString _textContacts0;
        [SerializeField] private LocalizedString _textOrder;
        [SerializeField] private LocalizedString _textField;
        [SerializeField] private LocalizedString _textAcknowledge;
        [SerializeField] private LocalizedString _textAccept;
        [Tooltip("뒤에 기다리는 파일이 있을 때의 첨부 이름. {0}은 파일 이름, {1}은 기다리는 수")]
        [SerializeField] private LocalizedString _textMoreFiles;

        [Header("내부망 대화")]
        [SerializeField] private CaseMessageFeed _feed;
        [SerializeField] private CaseDesktop _desktop;
        [SerializeField] private DispatchReport _report;
        [SerializeField] private string[] _contacts;
        [SerializeField] private TMP_Text _contactCount;
        [SerializeField] private Image[] _selection;
        [SerializeField] private TMP_Text[] _names;
        [SerializeField] private CaseChatLog _log;
        [SerializeField] private TMP_InputField _input;

        [Header("첫 연락 알림")]
        [SerializeField, Min(.25f)] private float _blinkInterval = .55f;
        [SerializeField] private Color _blinkColor = new Color32(196, 55, 14, 255);
        private int _newPhotoCount;

        [Header("강연수 인계")]
        [SerializeField] private CaseHandover _handover;
        [SerializeField] private Button[] _contactButtons;
        [SerializeField] private Button _sendText;
        [SerializeField] private TMP_Text _sendLabel;
        [SerializeField] private GameObject _attachmentPanel;
        [SerializeField] private Button _accept;
        [SerializeField] private TMP_Text _recordLabel;
        [Tooltip("답장을 보내지 않고 있으면 보내기 단추의 글이 깜박이기 시작할 때까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _replyReminder = 4f;
        private float _replyReadyAt = float.PositiveInfinity;
        private Color _sendColor;
        private Conversation[] _threads;
        private int _contact;
        private bool _opened;
        private int _revealFrame = -1;
        // 파일을 받는 동안 알림을 누르면 끝난 뒤에 열 대화를 기억한다.
        private int _requested = -1;

        [Header("소지품 연락")]
        [Tooltip("검안서를 처음 연 뒤 소지품 연락이, 보낸 문자함을 처음 연 뒤 받은 문자함 연락이 오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _belongingsDelay = 12f;
        private readonly CaseStates<BelongingsNotice> _notices = new CaseStates<BelongingsNotice>();
        private readonly CaseStates<BelongingsNotice> _inboxNotices = new CaseStates<BelongingsNotice>();

        [Header("받은 파일")]
        [SerializeField] private TMP_Text _attachment;
        [SerializeField] private TMP_Text _action;
        [Tooltip("인계 중에 접수 기록을 여는 단추")]
        [SerializeField] private GameObject _record;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private IdentityWindow _identity;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Image _progress;
        [SerializeField, Min(0.1f)] private float _duration = 1.2f;
        private bool _receiving;
        private string _pending;
        private float _elapsed;
        private readonly List<CaseFile> _documents = new List<CaseFile>();

        internal bool AutopsyReceived => _documents.Exists(file => file.Same(FileOf(_reader.Day, CaseFile.AUTOPSY)));
        internal bool Transferring => _handover.ReceivingLens || _receiving;
        internal bool InFront => _desktop.ViewingMessenger;
        internal bool InBriefing => _report.gameObject.activeSelf;
        private Conversation Current => _threads[_contact];
        private string Contact => _contacts[_contact];

        void Awake()
        {
            _sendColor = _sendLabel.color;
            _threads = new Conversation[_contacts.Length];
            for (int i = 0; i < _threads.Length; i++)
            {
                _threads[i] = new Conversation { File = FileOf(_reader.Today, _contacts[i]), NameColor = _names[i].color };
                if (_contacts[i] == CaseHandover.CONTACT) _contact = i;
            }
            _log.FileClicked += OpenLinked;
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

        void OnDestroy() => _reader.PhotoReceived -= ReceiveFirstContact;

        /// <summary>사건 day의 파일 id를 가리킨다. 눈이 여럿인 날에만 이름에 사건 번호가 붙는다.</summary>
        private CaseFile FileOf(CaseDay day, string id) => new CaseFile(day, id, _reader.CaseCount > 1);

        /// <summary>그날의 눈이 함께 쓰는 문서와 지금 보는 눈의 문서를 받은 순서대로 반환한다.</summary>
        internal List<CaseFile> ReceivedDocuments() =>
            _documents.FindAll(file => !file.OwnedByCase || file.Case == _reader.Day);

        /// <summary>강연수의 대화에 보이는 수정체 파일을 바꾼 눈의 것으로 바꾼다.</summary>
        internal void ShowCase()
        {
            if (_handover.Pending) RefreshLens(true);
            else if (Contact == CaseHandover.CONTACT && !_receiving) ShowOffer();
        }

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
            _sendLabel.text = _textSend.GetLocalizedString();
            if (_receiving) return;
            _status.text = _textReady.GetLocalizedString();
            ShowOffer();
        }

        /// <summary>첫 접속 안내 invite를 표시하고 강연수 인계를 마칠 때까지 답장과 수신만 허용한다.</summary>
        internal void PrepareHandover(string invite)
        {
            _sendLabel.text = _textSend.GetLocalizedString();
            foreach (Button button in _contactButtons) button.interactable = false;
            _input.interactable = false;
            _attachmentPanel.SetActive(false);
            _sendText.interactable = false;
            _status.text = invite;
        }

        /// <summary>준비한 답장이나 입력 안내 draft와 현재 진행 안내 status를 대화 아래에 표시한다.</summary>
        internal void ShowReply(string draft, bool waiting)
        {
            _input.SetTextWithoutNotify(draft);
            _replyReadyAt = waiting ? float.PositiveInfinity : Time.unscaledTime;
            _status.text = (waiting ? _textChatWaiting : _textBriefEnter).GetLocalizedString();
            _sendText.interactable = true;
            _sendLabel.text = (waiting ? _textBriefNext : _textBriefSend).GetLocalizedString();
        }

        /// <summary>마지막 연락에 첨부된 수정체 파일과 그날 보내는 접수 기록을 표시하고 수정체 수신을 시작한다.</summary>
        internal void ShowLens()
        {
            _attachmentPanel.SetActive(true);
            _record.SetActive(_reader.Today.SendsProfile);
            UpdateLensTransfer(0f);
        }

        /// <summary>지금 보는 눈의 파일 이름과 수신 완료 여부 ready에 맞춰 수정체 안내와 단추 문구만 바꾼다.</summary>
        internal void RefreshLens(bool ready)
        {
            _attachment.text = _reader.Day.DocumentOf(CaseHandover.CONTACT).File.GetLocalizedString();
            _recordLabel.text = _textFiles.GetLocalizedString();
            _input.SetTextWithoutNotify(_textBriefTarget.GetLocalizedString());
            _action.text = _sendLabel.text = (ready ? _textView : _textReceiving).GetLocalizedString();
            _status.text = (ready ? _textBriefOpen : _textReceiving).GetLocalizedString();
        }

        /// <summary>수정체 수신 비율 progress를 표시하고 수신이 끝나면 받은 파일과 열기 동작을 등록한다.</summary>
        internal void UpdateLensTransfer(float progress)
        {
            _progress.fillAmount = progress;
            bool ready = progress >= 1f;
            if (progress > 0f && !ready) return;
            _accept.interactable = ready;
            _sendText.interactable = ready;
            RefreshLens(ready);
            if (!ready) return;
            Current.Receipt = Receipt.Saved;
            AppendCaseFiles(_textSaved, day => day.DocumentOf(CaseHandover.CONTACT).File, true);
        }

        /// <summary>인계 기록을 유지하고 자유 입력을 복원한 뒤 새 사진 수신에 맞춰 동료의 첫 연락을 받도록 연결한다.</summary>
        internal void FinishHandover()
        {
            foreach (Button button in _contactButtons) button.interactable = true;
            _input.SetTextWithoutNotify("");
            _input.interactable = true;
            _sendLabel.text = _textSend.GetLocalizedString();
            _status.text = _textReady.GetLocalizedString();
            _progress.fillAmount = 0f;
            ShowOffer();
            _reader.PhotoReceived += ReceiveFirstContact;
        }

        /// <summary>오늘 새로 받은 사진 수를 늘리고 첫 사진이면 현장팀, 두 번째면 감식반의 첫 연락을 예약한다. 소포 조사기록을 보내지 않는 날에는 현장팀의 연락을 건너뛴다.</summary>
        private void ReceiveFirstContact()
        {
            _newPhotoCount++;
            if (_newPhotoCount > 2) return;
            string contact = _newPhotoCount == 1 ? FIELD : LAB;
            if (contact == FIELD && !_reader.Today.SendsFieldReport) return;
            int index = System.Array.IndexOf(_contacts, contact);
            ReceiveLines(index, _reader.Today.DocumentOf(contact).Message, _reader.Day,
                canStart: CanReceiveFirstContact, cue: ClockCue.Offer(contact));
        }

        /// <summary>단말 입력과 파일 수신 상태를 확인해 첫 연락을 바로 열 수 있는지 반환한다.</summary>
        private bool CanReceiveFirstContact() => _desktop.CanOpenChat && !_receiving && !InBriefing;

        /// <summary>첫 연락을 강조하고 최소화 중에도 파일 수신 시간을 갱신한다.</summary>
        internal void TickTransfer()
        {
            if (_requested >= 0 && !_receiving && !InBriefing) SelectContact(_requested);
            if (InFront) MarkRead();
            if (_opened && isActiveAndEnabled)
            {
                BlinkFirstContacts();
                BlinkReply();
            }
            if (!_receiving)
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

        /// <summary>메신저를 맨 앞에 열고 연락처 번호 index의 대화로 바꾼다. 파일을 받는 중이면 끝난 뒤에 바꾼다.</summary>
        internal void OpenThread(int index)
        {
            _desktop.OpenMessenger();
            _requested = index == _contact ? -1 : index;
            if (index != _contact || _receiving) return;
            Current.FirstMessageUnread = false;
            _names[index].color = Current.NameColor;
        }

        /// <summary>첫 연락을 아직 읽지 않은 동료의 이름과 안 읽은 수를 설정한 간격에 따라 강조색과 원래 색으로 번갈아 표시한다.</summary>
        private void BlinkFirstContacts()
        {
            bool highlighted = !InBriefing && Mathf.Repeat(Time.unscaledTime, _blinkInterval * 2f) < _blinkInterval;
            for (int i = 0; i < _threads.Length; i++)
            {
                if (!_threads[i].FirstMessageUnread) continue;
                _names[i].color = highlighted ? _blinkColor : _threads[i].NameColor;
            }
        }

        /// <summary>준비된 답장을 정한 시간 동안 보내지 않으면 보내기 단추의 글을 강조색과 원래 색으로 번갈아 표시한다.</summary>
        private void BlinkReply()
        {
            float waited = Time.unscaledTime - _replyReadyAt - _replyReminder;
            _sendLabel.color = waited >= 0f && Mathf.Repeat(waited, _blinkInterval * 2f) < _blinkInterval ? _blinkColor : _sendColor;
        }

        /// <summary>현재 첨부 수신을 마치고 검안서라면 같은 사건의 외표 소견서도 저장한 뒤 목록과 첨부 상태를 갱신한다.</summary>
        private void CompleteTransfer()
        {
            _progress.fillAmount = 1f;
            Current.Receipt = Receipt.Saved;
            if (Current.File.Id == CaseFile.AUTOPSY)
                _reader.AdvanceClock(Current.File.Case, CaseStage.AutopsyReceived);
            else if (!Current.File.OwnedByCase)
                _reader.ApplyCue(_reader.Day, ClockCue.Saved(Current.File.Id));
            SaveDocument(Current.File);
            if (Current.File.Id == CaseFile.AUTOPSY)
                SaveDocument(FileOf(Current.File.Case, CaseFile.EXTERNAL));
            _desktop.RefreshReceived();
            if (Current.Waiting.Count > 0)
            {
                Current.File = Current.Waiting.Dequeue();
                Current.Receipt = Receipt.Offered;
            }
            _receiving = false;
            _status.text = _textDone.GetLocalizedString() + "   " + _pending;
            ShowOffer();
        }

        /// <summary>받은 file을 내 문서에 추가하고 현재 대화에 해당 파일의 저장 내역을 남긴다.</summary>
        private void SaveDocument(CaseFile file)
        {
            _documents.Add(file);
            AppendFile(_textSaved, file, _documents.Count - 1);
        }

        /// <summary>index의 동료에게 대화 요청이나 메시지를 받았는지 반환한다.</summary>
        private bool HasContact(int index) =>
            _contacts[index] == CaseHandover.CONTACT || _threads[index].Messages.Count > 0;

        /// <summary>연락처 번호 index를 선택하고 그 동료의 대화, 입력 중인 글과 파일 상태를 복원한다.</summary>
        public void SelectContact(int index)
        {
            if (_receiving || !HasContact(index)) return;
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
            _status.text = _textReady.GetLocalizedString();
            _progress.fillAmount = 0f;
            _log.Show(Current.Messages, true);
            ShowOffer();
        }

        /// <summary>연락이 온 동료와 인원수를 표시하고 파견 보고 중에는 열 수 없는 대화의 안 읽은 수만 숨긴다.</summary>
        private void RefreshContacts()
        {
            int count = 0;
            int unread = 0;
            for (int i = 0; i < _contacts.Length; i++)
            {
                int pending = InBriefing && i != _contact ? 0 : _threads[i].Unread;
                unread += pending;
                bool visible = HasContact(i);
                _contactButtons[i].gameObject.SetActive(visible);
                if (!visible) continue;
                count++;
                string sender = _reader.Day.DocumentOf(_contacts[i]).Title.GetLocalizedString();
                _names[i].text = pending == 0 ? sender : string.Format(_textChatCount.GetLocalizedString(), sender, pending);
            }
            _contactCount.text = string.Format(_textContacts0.GetLocalizedString(), count);
            _desktop.Alert.ShowUnread(unread);
        }

        /// <summary>수색 범위의 중심 구역 district를 강연수에게 보고하고 파견 전 대화를 연다.</summary>
        internal void BeginReport(string district)
        {
            if (_receiving) CompleteTransfer();
            SelectContact(System.Array.IndexOf(_contacts, CaseHandover.CONTACT));
            _input.DeactivateInputField();
            _desktop.Alert.Hide();
            _report.Begin(district);
            RefreshContacts();
        }

        /// <summary>파견 보고의 입력 가림막을 내리고 각 대화에 쌓인 안 읽은 수를 다시 표시한다.</summary>
        internal void EndReport()
        {
            _report.gameObject.SetActive(false);
            RefreshContacts();
        }

        /// <summary>최소화했거나 다른 창에 가린 내부망 창을 맨 앞에 연다.</summary>
        internal void BringToFront() => _desktop.OpenMessenger();

        /// <summary>수사관이 확정한 district와 현장팀의 출동 확인을 해당 대화에 기록한다.</summary>
        internal void Dispatch(string district)
        {
            int field = System.Array.IndexOf(_contacts, FIELD);
            Conversation thread = _threads[field];
            CaseDay day = _reader.Day;
            System.DateTime order = _reader.ApplyCue(day, ClockCue.ORDER);
            thread.Messages.Add(() => CaseChatLog.Outgoing(string.Format(day.Text(_textOrder, order), district)));
            System.DateTime response = _reader.ApplyCue(day, ClockCue.ACKNOWLEDGE);
            thread.Messages.Add(() => CaseChatLog.Incoming(_textField.GetLocalizedString(), string.Format(day.Text(_textAcknowledge, response), district)));
            thread.Unread++;
            RefreshContacts();
        }

        /// <summary>감식반 대화로 전환해 검안서와 외표 소견서를 함께 제안한다. 지도를 함께 쓰는 날에는 모든 눈의 것을 차례로 제안한다.</summary>
        internal void OfferAutopsy()
        {
            SelectContact(System.Array.IndexOf(_contacts, LAB));
            if (_reader.SharedMap)
                for (int i = 0; i < _reader.CaseCount; i++) Offer(Current, FileOf(_reader.CaseAt(i), CaseFile.AUTOPSY));
            else Offer(Current, FileOf(_reader.Day, CaseFile.AUTOPSY));
            ReceiveLines(_reader.MapCase.DocumentOf(CaseFile.AUTOPSY).Message, cue: ClockCue.Offer(CaseFile.AUTOPSY));
        }

        /// <summary>대화 thread에 파일 file을 제안한다. 앞 파일을 아직 받지 않았으면 그 뒤로 미룬다.</summary>
        private void Offer(Conversation thread, CaseFile file)
        {
            if (thread.Receipt == Receipt.Offered)
            {
                thread.Waiting.Enqueue(file);
                if (Current == thread && !_receiving) ShowOffer();
                return;
            }
            thread.File = file;
            thread.Receipt = Receipt.Offered;
            if (Current == thread) ShowOffer();
        }

        /// <summary>문서 file을 열었음을 받아, 소지품이 있는 사건의 검안서를 처음 열었으면 소지품 연락을, 보낸 문자함을 처음 열었으면 받은 문자함 연락을 기다리기 시작한다.</summary>
        internal void NoteOpened(CaseFile file)
        {
            // 지도를 함께 쓰는 날에는 어느 검안서를 열어도 같은 물건의 연락이 온다.
            CaseDay day = _reader.SharedMap ? _reader.MapCase : file.Case;
            bool belongings = file.Id == CaseFile.AUTOPSY && day.Belongings.Length > 0;
            if (!belongings && file.Id != CaseFile.SENT) return;
            BelongingsNotice notice = (belongings ? _notices : _inboxNotices).Of(day);
            if (notice.Expected) return;
            notice.Expected = true;
            notice.Wait = _belongingsDelay;
        }

        /// <summary>사건마다 검안서나 보낸 문자함을 읽은 뒤 정한 시간이 지나면 다음 연락을 한 번 보낸다.</summary>
        private void TickBelongings()
        {
            for (int i = 0; i < _reader.CaseCount; i++)
            {
                CaseDay day = _reader.CaseAt(i);
                if (Due(_notices.Of(day), day))
                {
                    OfferFound(day, CaseFile.BELONGINGS);
                    if (day.DocumentOf(CaseFile.SENT) != null) Offer(_threads[System.Array.IndexOf(_contacts, LAB)], FileOf(day, CaseFile.SENT));
                }
                if (Due(_inboxNotices.Of(day), day)) OfferFound(day, CaseFile.INBOX);
            }
        }

        /// <summary>연락 notice의 남은 시간을 줄이고 지금 보낼 차례이면 참을 반환한다. 사건 day의 신원을 이미 확정했으면 보내지 않지만, 두 눈이 함께 쓰는 물건이면 보낸다.</summary>
        private bool Due(BelongingsNotice notice, CaseDay day)
        {
            if (!notice.Expected || notice.Sent || (!day.SharedMap && _identity.IsConfirmed(day))) return false;
            notice.Wait -= Time.unscaledDeltaTime;
            if (notice.Wait > 0f) return false;
            notice.Sent = true;
            return true;
        }

        /// <summary>보던 대화와 창을 그대로 둔 채 감식반 대화에 사건 day의 파일 id를 제안하고 이름을 깜박여 알린다.</summary>
        private void OfferFound(CaseDay day, string id)
        {
            int lab = System.Array.IndexOf(_contacts, LAB);
            Conversation thread = _threads[lab];
            Offer(thread, FileOf(day, id));
            thread.FirstMessageUnread = Current != thread || !InFront;
            ReceiveLines(lab, day.DocumentOf(id).Message, day, cue: ClockCue.Offer(id));
        }

        /// <summary>현재 동료가 제안한 파일을 받았는지에 따라 파일 이름과 선택 가능한 동작을 바꾼다. 보낼 파일이 없는 현장팀 대화에서는 첨부 칸을 감춘다.</summary>
        private void ShowOffer()
        {
            _attachmentPanel.SetActive(Contact != FIELD || _reader.Today.SendsFieldReport);
            // 강연수의 대화에는 지금 보는 눈의 수정체 파일이 보인다.
            _attachment.text = Contact == CaseHandover.CONTACT ? _reader.Day.DocumentOf(Contact).File.GetLocalizedString()
                : Current.Waiting.Count == 0 ? Current.File.AttachmentName
                : string.Format(_textMoreFiles.GetLocalizedString(), Current.File.AttachmentName, Current.Waiting.Count);
            _record.SetActive(false);
            _action.text = (Current.Receipt == Receipt.Saved ? _textView : _textAccept).GetLocalizedString();
        }

        /// <summary>인계 중에 접수 기록 단추를 누르면 접수 기록을 연다.</summary>
        public void OpenRecord() => _desktop.OpenProfile();

        /// <summary>현재 제안에 응답해 수신을 시작하거나 보관된 본문을 연다.</summary>
        public void Receive()
        {
            if (_handover.Pending)
            {
                _handover.Advance();
                return;
            }
            if (_receiving) return;
            switch (Current.Receipt)
            {
                case Receipt.Offered:
                    StartTransfer(Current.File.AttachmentName);
                    break;
                case Receipt.Saved:
                    if (Contact == CaseHandover.CONTACT) _desktop.Open(-1);
                    else
                    {
                        if (Current.File.Id == CaseFile.AUTOPSY)
                            _desktop.OpenReceived(FileOf(Current.File.Case, CaseFile.EXTERNAL));
                        _desktop.OpenReceived(Current.File);
                    }
                    break;
            }
        }

        /// <summary>수신할 파일명 file을 보관하고 수신 진행 막대를 처음으로 돌린다.</summary>
        private void StartTransfer(string file)
        {
            _receiving = true;
            Current.FirstMessageUnread = false;
            _names[_contact].color = Current.NameColor;
            _pending = file;
            _elapsed = 0f;
            _progress.fillAmount = 0f;
            _status.text = _textReceiving.GetLocalizedString() + "   " + file;
        }

        /// <summary>열린 대화에서 수신 중인 글을 모두 표시하고 이번 입력을 전체 보기에 썼는지 반환한다.</summary>
        internal bool RevealIncoming()
        {
            if (_revealFrame == Time.frameCount) return true;
            if (Current.Pending == 0) return false;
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

        /// <summary>상태 key와 파일 file을 기록해 현재 언어로 수신 내역을 표시한다. 파일 이름을 누르면 받은 순서 number의 파일이 열린다.</summary>
        private void AppendFile(LocalizedString key, CaseFile file, int number)
        {
            CaseDay day = file.OwnedByCase ? file.Case : _reader.Day;
            System.DateTime time = _reader.ClockOf(day);
            Append(() => day.Text(key, time) + "   " + CaseChatLog.FileLink(number, file.Name));
        }

        /// <summary>대화에서 누른 파일 번호 file의 문서를 연다. 수정체 파일이면 그 눈의 판독이나 사진으로 간다.</summary>
        private void OpenLinked(int file)
        {
            if (file < LENS_LINK) _desktop.OpenReceived(_documents[file]);
            else _desktop.OpenLens(file - LENS_LINK);
        }

        /// <summary>오늘 맡은 눈마다 상태 key와 file이 고른 파일 이름으로 수신 내역을 한 줄씩 표시한다. 두 눈이 같은 파일을 쓰면 한 번만 적는다. lens가 참이면 이름을 눌러 그 눈의 수정체를 열 수 있다.</summary>
        internal void AppendCaseFiles(LocalizedString key, System.Func<CaseDay, LocalizedString> file, bool lens = false)
        {
            for (int i = 0; i < _reader.CaseCount; i++)
            {
                CaseDay day = _reader.CaseAt(i);
                LocalizedString name = file(day);
                if (i > 0 && name.TableEntryReference.Equals(file(_reader.CaseAt(i - 1)).TableEntryReference)) continue;
                System.DateTime time = _reader.ClockOf(day);
                int link = LENS_LINK + i;
                Append(() => day.Text(key, time) + "   " + (lens ? CaseChatLog.FileLink(link, name.GetLocalizedString()) : name.GetLocalizedString()));
            }
        }

        /// <summary>발신 지점 cue의 시각과 답장 key, 구역 district, 대조한 사진 수 photos를 보관해 현재 언어로 발신 기록을 표시한다.</summary>
        internal void AppendReply(LocalizedString key, string district = null, string cue = null, int photos = 0)
        {
            CaseDay day = _reader.Day;
            System.DateTime time = _reader.ApplyCue(day, cue);
            Append(() => CaseChatLog.Outgoing(district == null ? day.Text(key, time) : string.Format(day.Text(key, time), district, photos)));
        }

        /// <summary>현재 상대의 대사 key와 구역 district, 시각 지점 cue를 예약하고 수신을 마치면 complete를 실행한다.</summary>
        internal void ReceiveLines(LocalizedString key, System.Action complete = null, string district = null, string cue = null) =>
            ReceiveLines(_contact, key, _reader.Day, complete, district, cue: cue);

        /// <summary>canStart가 허용하면 사건 day의 지점 cue를 첫 줄에 적용해 index 대화에 key와 district를 기록하고 complete를 호출한다.</summary>
        private void ReceiveLines(int index, LocalizedString key, CaseDay day, System.Action complete = null, string district = null,
            System.Func<bool> canStart = null, string cue = null)
        {
            Conversation thread = _threads[index];
            string contact = _contacts[index];
            LocalizedString sender = day.DocumentOf(contact).Title;
            System.DateTime time = day.ClockAt(cue, _reader.ClockOf(day));
            string text = day.Text(key, time);
            if (district != null) text = string.Format(text, district);
            int last = text.Split('\n').Length - 1;
            int delivered = 0;
            bool alerted = false;
            thread.Pending++;
            _feed.Enqueue(contact, text, (line, duration) =>
            {
                int row = delivered++;
                if (row == 0) time = _reader.ApplyCue(day, cue);
                thread.Messages.Add(() => RenderIncoming(day, time, sender, key, district, row, row == last));
                if (Current == thread) _log.Show(thread.Messages, incoming: line.Length, duration: duration);
                else if (thread.Messages.Count == 1) thread.FirstMessageUnread = true;
                if (Current == thread && InFront) return;
                thread.Unread++;
                RefreshContacts();
                // 판독하는 동안 받은 글은 안 읽은 수만 늘리고, 떠 있던 알림도 내린다.
                if (_feed.Quiet)
                {
                    _desktop.Alert.Hide();
                    return;
                }
                // 여러 줄로 온 연락도 알림은 한 번만 띄운다.
                if (InFront || alerted || (InBriefing && Current != thread)) return;
                alerted = true;
                _desktop.Alert.Show(index, sender.GetLocalizedString());
            }, () =>
            {
                thread.Pending--;
                complete?.Invoke();
            }, canStart);
        }

        /// <summary>수신 당시 사건 day와 시각 time, 구역 district를 대사 key에 넣어 row를 번역하고 마지막 줄이면 남은 번역도 포함한다.</summary>
        private static string RenderIncoming(CaseDay day, System.DateTime time, LocalizedString contact, LocalizedString key, string district, int row, bool last)
        {
            string text = day.Text(key, time);
            if (district != null) text = string.Format(text, district);
            string[] lines = text.Split('\n');
            if (row >= lines.Length) return "";
            string sender = contact.GetLocalizedString();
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
