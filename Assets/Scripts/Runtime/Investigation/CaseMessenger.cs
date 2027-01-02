using System.Collections.Generic;

using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>게임 안의 연락처마다 독립된 대화와 사건 첨부 파일을 관리한다.</summary>
    public sealed class CaseMessenger : MonoBehaviour, IDropHandler
    {
        private const string FIELD = "case.field";
        private const string LAB = "case.lab";
        private const string READING = "case.reading";
        // 대화 속 망막 파일의 번호. 이 번호부터 눈의 순서대로 매겨 받은 문서의 번호와 구분한다.
        private const int PRACTICE_LINK = 998;
        private const int PROFILE_LINK = 999;
        private const int LENS_LINK = 1000;
        // 대화 속 프로그램의 번호. 망막 파일의 번호보다 뒤에 둔다.
        private const int ARCHIVE_LINK = 2000;
        private const int SUBMISSION_LINK = 2001;
        private const int IDENTITY_LINK = 2002;
        private const int WANTED_LINK = 2003;

        private sealed class Conversation
        {
            internal List<System.Func<string>> Messages { get; } = new();
            internal int Unread { get; set; }
            internal bool FirstMessageUnread { get; set; }
            /// <summary>아직 주고받은 글이 없어도 열 수 있는 대화인지</summary>
            internal bool Opened { get; set; }
            internal Color NameColor { get; set; }
            internal int Pending { get; set; }
            /// <summary>내가 마지막으로 보낸 글이나 사진</summary>
            internal System.Func<string> Sent { get; set; }
            private readonly Dictionary<System.Func<string>, System.DateTime> _times = new();

            // 글마다 주고받은 시각을 함께 남기는 메서드 추가
            /// <summary>시각 time에 주고받은 글 message를 대화 끝에 더한다.</summary>
            internal void Add(System.Func<string> message, System.DateTime time)
            {
                Messages.Add(message);
                _times[message] = time;
            }

            /// <summary>대화에 남아 있는 마지막 글과 시각 time의 간격이 minutes분을 넘거나 앞선 글이 없는지 반환한다.</summary>
            internal bool Resumes(System.DateTime time, float minutes)
            {
                // 되돌아간 시각에도 적도록 앞뒤를 가리지 않고 벌어진 정도만 본다. 파일 카드에는 시각이 없어 건너뛴다.
                for (int i = Messages.Count - 1; i >= 0; i--)
                    if (_times.TryGetValue(Messages[i], out System.DateTime last)) return System.Math.Abs((time - last).TotalMinutes) > minutes;
                return true;
            }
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
        [SerializeField] private LocalizedString _textBriefNext;
        [SerializeField] private LocalizedString _textBriefSend;
        [SerializeField] private LocalizedString _textBriefTarget;
        [SerializeField] private LocalizedString _textView;
        [SerializeField] private LocalizedString _textReceiving;
        [SerializeField] private LocalizedString _textChatCount;
        [SerializeField] private LocalizedString _textContacts0;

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
        [SerializeField] private MessengerLayout _layout;

        // 대화 위에 시각을 적을 간격을 정하는 설정 추가
        [Header("대화 시각")]
        [SerializeField, Min(0f), Tooltip("앞 글에서 이만큼(분) 넘게 지나 다시 시작된 대화 위에 시각을 적는다")] private float _stampMinutes = 5f;

        [Header("첫 연락 알림")]
        [SerializeField, Min(.25f)] private float _blinkInterval = .55f;
        [SerializeField] private Color _blinkColor = new Color32(196, 55, 14, 255);

        [Header("강연수 인계")]
        [SerializeField] private CaseHandover _handover;
        [SerializeField] private Button[] _contactButtons;
        [Tooltip("강연수가 없는 날 연락처에 남은 강연수의 이름 색")]
        [SerializeField] private Color _absentColor = new Color32(135, 135, 135, 255);
        [SerializeField] private Button _sendText;
        [SerializeField] private TMP_Text _sendLabel;
        [SerializeField] private Color _replyColor = new Color32(0, 96, 100, 255);
        private Color _nextColor;
        private Conversation[] _threads;
        private int _contact;
        private bool _opened;
        private int _revealFrame = -1;
        // 파일을 받는 동안 알림을 누르면 끝난 뒤에 열 대화를 기억한다.
        private int _requested = -1;
        // 지도마다 출동 보고가 대화에 남긴 글. 다시 하기를 누르면 이 글만 지운다.
        private readonly CaseStates<List<System.Func<string>>> _reportLines = new CaseStates<List<System.Func<string>>>();

        [Header("소지품 연락")]
        [Tooltip("조건을 갖춘 명단 검색이 끝난 뒤 다음 연락이 오기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _searchDelay = 2.5f;
        [Tooltip("강연수가 증거가 있는지 묻고 대화가 끝난 뒤 한서진이 연락하기까지의 시간(초). 대화가 끝날 때 쉬는 1초가 앞에 더해진다")]
        [SerializeField, Min(0f)] private float _proofDelay = 2f;
        private readonly CaseStates<BelongingsNotice> _notices = new CaseStates<BelongingsNotice>();

        [Header("수배 전단 대화")]
        [SerializeField] private WantedTalk _wantedTalk;
        private bool _archiveSent;
        /// <summary>사진 분석을 설명하는 오세림의 말을 다 받았는지</summary>
        internal bool AnalysisTaught { get; private set; }

        [Header("받은 파일")]
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private IdentityWindow _identity;
        private readonly List<CaseFile> _documents = new List<CaseFile>();

        internal bool AutopsyReceived => _documents.Exists(file => file.Same(FileOf(_reader.Day, CaseFile.AUTOPSY)));
        /// <summary>오늘의 첫 사건에 딸린 소지품을 받았는지</summary>
        internal bool BelongingsReceived => _documents.Exists(file => file.Same(FileOf(_reader.Today, CaseFile.BELONGINGS)));
        /// <summary>경찰 자료에서 사람을 찾거나 종결 기록을 저장한 뒤의 마지막 대화를 마쳤는지</summary>
        internal bool ClosingDone { get; private set; }
        internal bool Transferring => _handover.ReceivingLens;
        internal bool InFront => _desktop.ViewingMessenger;
        internal bool InBriefing => _report.gameObject.activeSelf;
        // 영상이 나오는 동안 사건 시계를 멈추는 데 쓰는 프로퍼티 추가
        /// <summary>출동 영상이나 수사 제외 영상이 나오고 있는지 알려 준다.</summary>
        internal bool Filming => _report.Filming;
        private Conversation Current => _threads[_contact];
        private int Partner => System.Array.IndexOf(_contacts, CaseHandover.CONTACT);
        private int Lab => System.Array.IndexOf(_contacts, LAB);
        private int ReadingRoom => System.Array.IndexOf(_contacts, READING);
        /// <summary>지금 인계 대화를 하는 연락처의 번호</summary>
        private int Caller => _handover.WithReadingRoom ? ReadingRoom : Partner;
        /// <summary>인계 중에 인계 상대가 아닌 동료의 대화를 보고 있는지. 새 연락은 대화 상대 목록에서 직접 선택한다</summary>
        internal bool AwayFromHandover => _handover.Pending && _handover.Started && !_handover.Called && _contact != Caller;
        /// <summary>판독하는 동안이라 알림을 띄우지 않는지</summary>
        internal bool Quiet => _feed.Quiet;
        private bool TalkingWanted => _wantedTalk.Active && _contact == _wantedTalk.Contact;
        private string Contact => _contacts[_contact];

        void Awake()
        {
            _nextColor = _sendLabel.color;
            EnsureConversations();
        }

        /// <summary>보고 있는 대화에서 상대가 소지품을 내기를 기다리는지</summary>
        internal bool AsksProof => TalkingWanted && _wantedTalk.AsksProof;

        /// <summary>메신저를 맨 앞에 두고 연락처 번호 index의 대화를 보고 있는지 반환한다.</summary>
        internal bool Viewing(int index) => InFront && _contact == index;

        /// <summary>연락처 번호 index가 판독실인지 반환한다.</summary>
        internal bool IsReadingRoom(int index) => index == ReadingRoom;

        /// <summary>연락처 번호 index가 한서진인지 반환한다.</summary>
        internal bool IsLab(int index) => index == Lab;

        /// <summary>연락처와 이름 색으로 대화 목록을 만들고 스크립트 재로드로 사라진 파일 클릭 연결을 복구한다.</summary>
        private void EnsureConversations()
        {
            if (_threads != null) return;

            _threads = new Conversation[_contacts.Length];
            for (int i = 0; i < _threads.Length; i++)
            {
                _threads[i] = new Conversation { NameColor = _names[i].color };
            }
            if (_reader.Today.PartnerAbsent && !_reader.Today.Practice)
            {
                DimPartner();
                _contactButtons[Partner].interactable = false;
            }
            if (!_opened) _contact = _reader.Today.PartnerAbsent ? ReadingRoom : Partner;
            _threads[_contact].Opened = true;
            _log.FileClicked += OpenLinked;
        }

        void OnEnable()
        {
            EnsureConversations();
            Loc.LanguageChanged += RefreshLanguage;
            if (!_opened) SelectContact(_contact);
            RefreshLanguage();
        }

        void OnDisable() => Loc.LanguageChanged -= RefreshLanguage;

        void OnDestroy()
        {
            _reader.PhotoReceived -= ReceiveFirstContact;
            _reader.PhotoReceived -= FinishArticle;
            _reader.PhotoReceived -= OfferPracticeEnd;
            _reader.PhotoReceived -= OfferAnalysis;
        }

        /// <summary>강연수의 이름을 흐리게 하고 깜박임과 쌓인 알림을 거둔다. 이미 받은 글은 그대로 열어 볼 수 있다.</summary>
        internal void DimPartner()
        {
            _threads[Partner].FirstMessageUnread = false;
            _threads[Partner].NameColor = _names[Partner].color = _absentColor;
            _desktop.Alert.Piling = false;
        }

        /// <summary>보던 창과 대화를 그대로 둔 채 강연수의 말 key를 바로 받고 알림을 쌓는다. 답장은 준비하지 않는다.</summary>
        internal void Press(LocalizedString key)
        {
            _desktop.Alert.Piling = true;
            ReceiveLines(Partner, key, _reader.Today);
        }

        /// <summary>사건 day의 파일 id를 가리킨다. 눈이 여럿인 날에만 이름에 사건 번호가 붙는다.</summary>
        private CaseFile FileOf(CaseDay day, string id) => new CaseFile(day, id, _reader.CaseCount > 1);

        /// <summary>그날의 눈이 함께 쓰는 문서와 지금 보는 눈의 문서를 받은 순서대로 반환한다.</summary>
        internal List<CaseFile> ReceivedDocuments() =>
            _documents.FindAll(file => !file.OwnedByCase || file.Case == _reader.Day);

        /// <summary>현재 연락처와 인계 상태에 맞춰 연락처와 전송 단추를 현재 언어로 표시한다.</summary>
        private void RefreshLanguage()
        {
            _log.RefreshLanguage(Current.Messages);
            RefreshContacts();
            if (_handover.Pending) _handover.RefreshLanguage();
            else RefreshReplyBox();
        }

        /// <summary>인계를 시작하기 전에 답장 칸을 꺼내고, 자리를 비운 강연수를 뺀 동료의 이름을 누를 수 있게 한다.</summary>
        internal void PrepareHandover()
        {
            _sendLabel.text = _textSend.GetLocalizedString();
            EnableContacts();
            // 답장은 준비된 글을 보내기만 하고 직접 쓰지 않는다.
            _input.interactable = false;
            _sendText.interactable = false;
            ShowReplyBox(true);
        }

        /// <summary>오늘 자리를 비운 강연수를 뺀 모든 동료의 이름 단추를 누를 수 있게 한다.</summary>
        private void EnableContacts()
        {
            for (int i = 0; i < _contactButtons.Length; i++) _contactButtons[i].interactable = i != Partner || !_reader.Today.PartnerAbsent;
        }

        /// <summary>답장 칸과 보내기 단추를 shown에 맞춰 켜거나 치우고, 치운 자리까지 대화 칸의 아랫변을 옮긴다.</summary>
        private void ShowReplyBox(bool shown)
        {
            if (_sendText.gameObject.activeSelf == shown) return;
            _input.gameObject.SetActive(shown);
            _sendText.gameObject.SetActive(shown);
            _layout.InvalidateLayout();
        }

        /// <summary>답장 draft와 대기 여부 waiting에 맞춰 입력란과 전송 단추를 갱신한다. ready가 거짓이면 단추를 누를 수 없게 한다.</summary>
        internal void ShowReply(string draft, bool waiting, bool ready = true)
        {
            _input.SetTextWithoutNotify(draft);
            _sendText.interactable = ready;
            _sendLabel.color = ready && !waiting ? _replyColor : _nextColor;
            _sendLabel.alpha = ready ? 1f : .55f;
            _sendLabel.text = (waiting ? _textBriefNext : _textBriefSend).GetLocalizedString();
            _layout.InvalidateLayout();
        }

        /// <summary>보낼 답장이 없으면 빈 입력란과 비활성 보내기 단추를 유지한다. 출동 보고 중에는 보고 조작부에 자리를 내준다.</summary>
        private void ShowIdleReply()
        {
            ShowReplyBox(!InBriefing);
            ShowReply("", false, false);
        }

        /// <summary>마지막 연락 뒤 망막 수신을 시작하고 입력란을 대기 상태로 바꾼다.</summary>
        internal void ShowLens()
        {
            UpdateLensTransfer(0f);
        }

        /// <summary>수신 중에는 망막 파일 이름과 수신 상태를 표시하고 ready이면 첨부에서 열도록 답장 칸을 비운다.</summary>
        internal void RefreshLens(bool ready)
        {
            if (ready || AwayFromHandover)
            {
                ShowIdleReply();
                return;
            }
            LocalizedString file = _reader.Day.DocumentOf(CaseHandover.CONTACT).File;
            _sendLabel.color = _nextColor;
            _input.SetTextWithoutNotify(string.Format(_textBriefTarget.GetLocalizedString(), file.GetLocalizedString()));
            _sendLabel.text = _textReceiving.GetLocalizedString();
        }

        /// <summary>망막 수신 비율 progress를 확인하고 수신이 끝나면 받은 파일과 열기 동작을 등록한다.</summary>
        internal void UpdateLensTransfer(float progress)
        {
            bool ready = progress >= 1f;
            if (progress > 0f && !ready) return;
            _sendText.interactable = false;
            RefreshLens(ready);
            if (!ready) return;
            AppendCaseFiles(day => day.DocumentOf(CaseHandover.CONTACT).File, true);
        }

        /// <summary>인계 기록을 유지하고 답장 칸을 비운 뒤 새 사진 수신에 맞춰 동료의 첫 연락을 받도록 연결한다.</summary>
        internal void FinishHandover()
        {
            EnableContacts();
            ShowIdleReply();
            if (_reader.Today.SendsFieldReport) _reader.PhotoReceived += ReceiveFirstContact;
            if (_reader.Today.Practice) _reader.PhotoReceived += OfferPracticeEnd;
            if (_reader.Today.TeachesAnalysis) _reader.PhotoReceived += OfferAnalysis;
        }

        /// <summary>시범 사진을 다 받으면 오세림과의 대화를 한 번만 예약하고, 마지막 말까지 다 읽으면 시범을 마친다.</summary>
        private void OfferPracticeEnd()
        {
            if (!_reader.HasAllPhotos(_reader.Today)) return;
            _reader.PhotoReceived -= OfferPracticeEnd;
            _wantedTalk.Begin(ReadingRoom, _reader, _reader.Today.PracticeTalk, _reader.Today.PracticeEnd, _desktop.FinishPractice);
        }

        /// <summary>사진을 다 받으면 사진 분석을 알려 주는 오세림과의 대화를 한 번만 예약하고, 다 읽으면 AnalysisTaught를 켠다.</summary>
        private void OfferAnalysis()
        {
            if (!_reader.HasAllPhotos(_reader.Today)) return;
            _reader.PhotoReceived -= OfferAnalysis;
            _wantedTalk.Begin(ReadingRoom, _reader, _reader.Today.AnalysisTalk, _reader.Today.AnalysisLine, () =>
            {
                AnalysisTaught = true;
                _reader.RefreshAnalysis();
            });
        }

        /// <summary>메신저를 맨 앞에 열고 오세림의 대화를 보인다.</summary>
        internal void OpenReadingRoom()
        {
            BringToFront();
            SelectContact(ReadingRoom);
        }

        /// <summary>첫 사진 수신 시 현장팀의 연락을 한 번만 예약하고 사진 수신 구독을 해제한다.</summary>
        private void ReceiveFirstContact()
        {
            _reader.PhotoReceived -= ReceiveFirstContact;
            int index = System.Array.IndexOf(_contacts, FIELD);
            ReceiveLines(index, _reader.Today.DocumentOf(FIELD).Message, _reader.Day,
                () => CompleteTransfer(_threads[index], FileOf(_reader.Today, FIELD)),
                canStart: CanReceiveFirstContact, cue: ClockCue.Offer(FIELD));
        }

        /// <summary>단말 입력과 파일 수신 상태를 확인해 첫 연락을 바로 열 수 있는지 반환한다.</summary>
        private bool CanReceiveFirstContact() => _desktop.CanOpenChat && !InBriefing;

        /// <summary>단말이 동작하는 동안 메신저를 접어도 연락과 출동 진행을 갱신한다.</summary>
        internal void TickTransfer()
        {
            EnsureConversations();
            if (InBriefing) _report.Tick();
            if (_requested >= 0 && !InBriefing) SelectContact(_requested);
            if (InFront) MarkRead();
            if (_opened && isActiveAndEnabled) BlinkFirstContacts();
            TickBelongings();
            _wantedTalk.Tick();
        }

        /// <summary>메신저를 맨 앞에서 보는 동안 열린 대화를 읽은 것으로 바꾸고 알림을 감춘다.</summary>
        private void MarkRead()
        {
            _desktop.Alert.Hide();
            // 보고 있는 대화는 이름을 누르지 않아도 새 연락 표시를 끈다.
            if (Current.FirstMessageUnread)
            {
                Current.FirstMessageUnread = false;
                _names[_contact].color = Current.NameColor;
            }
            if (Current.Unread == 0) return;
            Current.Unread = 0;
            RefreshContacts();
        }

        /// <summary>메신저를 맨 앞에 열고 연락처 번호 index의 대화로 바꾼다.</summary>
        internal void OpenThread(int index)
        {
            _desktop.OpenMessenger();
            _requested = index == _contact ? -1 : index;
            if (index != _contact) return;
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

        /// <summary>발신자 thread에 도착한 file을 저장하고 관련 사건 시각과 대화 기록를 갱신한다.</summary>
        private void CompleteTransfer(Conversation thread, CaseFile file)
        {
            if (_documents.Exists(saved => saved.Same(file))) return;
            if (file.Id == CaseFile.AUTOPSY) ExpectBelongings(BelongingsCase(file.Case));
            else if (!file.OwnedByCase)
                _reader.ApplyCue(file.Case, ClockCue.Saved(file.Id));
            SaveDocument(thread, file);
            _desktop.RefreshReceived();
            _desktop.RefreshApps();
            _desktop.IdentityFileReceived(file);
            if (Current == thread) _log.Show(thread.Messages);
        }

        /// <summary>파일 file을 사건 기록에 추가하고 발신자 thread의 대화에 다시 열 수 있는 카드를 남긴다.</summary>
        private void SaveDocument(Conversation thread, CaseFile file)
        {
            int number = _documents.Count;
            _documents.Add(file);
            thread.Messages.Add(() => _log.FileCard(number, file.Name, _textView.GetLocalizedString()));
        }

        /// <summary>index의 동료에게 대화 요청이나 메시지를 받았는지 반환한다. 강연수는 시범을 하는 동안에만 아직 연락하지 않은 것으로 본다.</summary>
        private bool HasContact(int index) =>
            (_contacts[index] == CaseHandover.CONTACT && !_reader.Today.Practice) || _threads[index].Opened || _threads[index].Messages.Count > 0 ||
            (_contacts[index] is LAB or READING && _threads[index].Pending > 0) || (_handover.Called && index == Caller);

        /// <summary>연락처 번호 index를 선택하고 그 동료의 대화와 파일 상태를 복원한다. 인계가 시작되기 전에는 고를 수 없고, 인계 중에 새로 연락이 온 상대를 고르면 그 대화를 시작한다.</summary>
        public void SelectContact(int index)
        {
            if (!HasContact(index)) return;
            bool meeting = _handover.Called && index == Caller;
            if (_opened && _handover.Pending && !_handover.Started) return;
            _contact = index;
            _requested = -1;
            _opened = true;
            Current.Unread = 0;
            Current.FirstMessageUnread = false;
            _names[index].color = Current.NameColor;
            RefreshContacts();
            for (int i = 0; i < _selection.Length; i++) _selection[i].enabled = i == index;
            RefreshReplyBox();
            _log.Show(Current.Messages, true);
            if (meeting) _handover.MeetCaller();
        }

        /// <summary>새로 연락이 온 인계 상대의 대화를 연다.</summary>
        internal void OpenCaller() => SelectContact(Caller);

        /// <summary>인계 대화의 말 key와 시각 지점 cue를 받아, reading이 참이면 판독실의, 아니면 강연수의 대화에 예약한다. 첫 줄은 바로 오고 나머지는 그 대화를 보는 동안 온다. 다 받으면 complete를 실행한다.</summary>
        internal void ReceiveHandover(LocalizedString key, bool reading, string cue, System.Action complete)
        {
            ReceiveLines(reading ? ReadingRoom : Partner, key, _reader.Day, complete, cue: cue, waits: true);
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
            _layout.InvalidateLayout();
        }

        /// <summary>수색 범위의 중심 구역 district를 강연수에게, 강연수가 없는 날이면 한서진에게 보고하고, 대화 칸을 안내 띠 위까지 줄여 파견 전 대화를 연다.</summary>
        internal void BeginReport(string district)
        {
            int reporter = _reader.Today.PartnerAbsent ? Lab : Partner;
            _threads[reporter].Opened = true;
            SelectContact(reporter);
            _desktop.Alert.Hide();
            ShowReplyBox(false);
            _report.Begin(district);
            RefreshContacts();
        }

        /// <summary>파견 보고의 입력 가림막을 내리고 일반 답장 칸과 각 대화에 쌓인 안 읽은 수를 다시 표시한다.</summary>
        internal void EndReport()
        {
            _report.gameObject.SetActive(false);
            RefreshReplyBox();
            RefreshContacts();
        }

        // 출동 보고가 남긴 글만 대화에서 지우는 메서드 추가
        /// <summary>지금 지도의 출동 보고로 주고받은 글을 모두 지우고 그 앞의 대화를 마지막 줄까지 다시 표시한다.</summary>
        internal void EraseReport()
        {
            List<System.Func<string>> lines = _reportLines.Of(_reader.MapCase);
            foreach (Conversation thread in _threads) thread.Messages.RemoveAll(lines.Contains);
            lines.Clear();
            _log.Show(Current.Messages, true);
        }

        /// <summary>최소화했거나 다른 창에 가린 내부망 창을 맨 앞에 연다.</summary>
        internal void BringToFront() => _desktop.OpenMessenger();

        /// <summary>감식반 대화를 열고 수신이 끝나면 현재 지도에서 발견한 사람마다 외표 소견을 포함한 검안 파일을 저장한다. 실종자 조회를 받는 날이면 답장을 주고받은 뒤 프로그램까지 받는다.</summary>
        internal void OfferAutopsy()
        {
            if (_reader.Today.SendsIdentityProgram)
            {
                OfferIdentityProgram();
                return;
            }
            int lab = System.Array.IndexOf(_contacts, LAB);
            CaseDay day = _reader.Day;
            ReceiveLines(lab, _reader.MapCase.DocumentOf(CaseFile.AUTOPSY).Message, day, () =>
            {
                if (_reader.SharedMap)
                {
                    for (int i = 0; i < _reader.CaseCount; i++)
                        CompleteTransfer(_threads[lab], FileOf(_reader.CaseAt(i), CaseFile.AUTOPSY));
                }
                else CompleteTransfer(_threads[lab], FileOf(day, CaseFile.AUTOPSY));
            }, cue: ClockCue.Offer(CaseFile.AUTOPSY));
            SelectContact(lab);
        }

        /// <summary>감식반 대화를 열고 오늘의 사건에 적힌 말을 주고받은 뒤, 검안 파일을 저장하고 실종자 조회 프로그램을 남긴다. 사건 시각을 검안 정보를 받는 때로 옮긴다.</summary>
        private void OfferIdentityProgram()
        {
            CaseDay today = _reader.Today;
            _reader.ApplyCue(today, ClockCue.Offer(CaseFile.AUTOPSY));
            _wantedTalk.Begin(Lab, _reader, today.IdentityTalk, today.DocumentOf(CaseFile.AUTOPSY).Message, () =>
            {
                CompleteTransfer(_threads[Lab], FileOf(today, CaseFile.AUTOPSY));
                SendProgram(Lab, IDENTITY_LINK, () => _desktop.IdentityProgram);
            }, 0f);
            SelectContact(Lab);
        }

        /// <summary>맞는 곳의 현장 보고를 받은 뒤, 기사를 먼저 찾는 날이면 오세림의 연락을 예약하고 아니면 바로 검안 정보를 받는다.</summary>
        internal void ContinueAfterReport()
        {
            CaseDay today = _reader.MapCase;
            if (today.NamedByArticle) CallArchive(today.OwnerSearch);
            else if (today.SiteSearch) CallArchive(today.SiteSearch);
            else OfferAutopsy();
        }

        /// <summary>기사에서 눈에 찍힌 물건을 찾은 뒤, 보던 창을 그대로 둔 채 감식반의 검안 정보를 받는다.</summary>
        internal void FinishSiteSearch() => OfferFound(_reader.MapCase, CaseFile.AUTOPSY);

        /// <summary>강연수가 증거가 있는지 물은 뒤 한서진과의 대화를 예약한다. 끝나면 눈 주인의 검안 정보와 소지품을 함께 받고, 강연수가 소지품을 기다리게 한다. 반박을 마치면 오세림의 연락으로 잇는다.</summary>
        private void OfferOwnerFiles()
        {
            CaseDay today = _reader.Today;
            ArchiveCase archive = today.Archive;
            _wantedTalk.Begin(Lab, _reader, today.OwnerTalk, today.DocumentOf(CaseFile.AUTOPSY).Message, () =>
            {
                CompleteTransfer(_threads[Lab], FileOf(today, CaseFile.AUTOPSY));
                CompleteTransfer(_threads[Lab], FileOf(today, CaseFile.BELONGINGS));
                _wantedTalk.Begin(Partner, _reader, archive.ProofTalk, archive.ProofLine, () => CallArchive(archive), 0f);
            }, _proofDelay);
        }

        /// <summary>상대가 소지품을 기다리는 중이면 그 대화로 돌아가고 참을 반환한다.</summary>
        internal bool ReturnToProof()
        {
            if (!_wantedTalk.AsksProof) return false;
            BringToFront();
            SelectContact(_wantedTalk.Contact);
            return true;
        }

        /// <summary>눈 searched의 값을 하나라도 고른 명단 검색을 시작했음을 받는다. 검안 정보를 받은 뒤면 소지품 연락을 예약한다.</summary>
        internal void NoteSearched(CaseDay searched)
        {
            CaseDay day = BelongingsCase(searched);
            if (day.Belongings.Length == 0 || !HasReceived(searched, CaseFile.AUTOPSY)) return;
            Expect(_notices.Of(day), _searchDelay);
        }

        /// <summary>검안 정보를 받은 사건 day가 시간이 지나면 소지품이 오는 날이면 그 시간 뒤에 오게 연락을 예약한다.</summary>
        private void ExpectBelongings(CaseDay day)
        {
            if (day.Belongings.Length > 0 && day.BelongingsDelay > 0f) Expect(_notices.Of(day), day.BelongingsDelay);
        }

        /// <summary>눈 day의 소지품을 가진 사건을 반환한다. 지도를 함께 쓰는 날에는 어느 눈이든 같은 사건이다.</summary>
        private CaseDay BelongingsCase(CaseDay day) => _reader.SharedMap ? _reader.MapCase : day;

        /// <summary>사건 day의 파일 id를 이미 받아 저장했으면 참을 반환한다.</summary>
        private bool HasReceived(CaseDay day, string id) => _documents.Exists(file => file.Same(FileOf(day, id)));

        /// <summary>아직 보내지 않은 연락 notice가 wait초 뒤에 오게 예약한다. 이미 예약했으면 더 이른 쪽을 따른다.</summary>
        private static void Expect(BelongingsNotice notice, float wait)
        {
            if (notice.Sent) return;
            notice.Wait = notice.Expected ? Mathf.Min(notice.Wait, wait) : wait;
            notice.Expected = true;
        }

        /// <summary>사건마다 예약한 소지품 연락을 정한 시간이 지나면 한 번씩 보낸다.</summary>
        private void TickBelongings()
        {
            for (int i = 0; i < _reader.CaseCount; i++)
            {
                CaseDay day = _reader.CaseAt(i);
                if (Due(_notices.Of(day), day)) OfferFound(day, CaseFile.BELONGINGS);
            }
        }

        /// <summary>연락 notice의 남은 시간을 줄이고 지금 보낼 차례이면 참을 반환한다. 명단을 검색하는 동안에는 시간을 세지 않는다. 사건 day의 신원을 이미 확정했으면 보내지 않지만, 두 눈이 함께 쓰는 물건은 그대로 보낸다.</summary>
        private bool Due(BelongingsNotice notice, CaseDay day)
        {
            if (!notice.Expected || notice.Sent || _identity.Busy || (!day.SharedMap && _identity.IsConfirmed(day))) return false;
            notice.Wait -= Time.unscaledDeltaTime;
            if (notice.Wait > 0f) return false;
            notice.Sent = true;
            return true;
        }

        /// <summary>보던 대화와 창을 그대로 둔 채 감식반 대화에 사건 day의 파일 id를 자동 저장할 연락을 넣고 이름을 깜박여 알린다.</summary>
        private void OfferFound(CaseDay day, string id)
        {
            int lab = System.Array.IndexOf(_contacts, LAB);
            Conversation thread = _threads[lab];
            thread.FirstMessageUnread = Current != thread || !InFront;
            ReceiveLines(lab, day.DocumentOf(id).Message, day, () =>
            {
                CompleteTransfer(thread, FileOf(day, id));
                if (id == CaseFile.BELONGINGS && day.DocumentOf(CaseFile.MESSAGES) != null)
                    CompleteTransfer(thread, FileOf(day, CaseFile.MESSAGES));
            }, cue: ClockCue.Offer(id));
        }

        /// <summary>신원을 모두 확정하면 보던 창을 그대로 둔 채, 수배자 조회를 쓰거나 까마귀를 찾거나 강연수와의 대화로 마치는 날에만 그 대화를 예약한다. 수배자 조회 프로그램은 그 대화의 끝에 받고, 까마귀를 찾는 날에는 이어서 한서진이 증거를 보낸다. 몽타주로 검색해 보는 날에는 오세림의 연락이 먼저 온다.</summary>
        internal void ContinueAfterIdentity()
        {
            CaseDay today = _reader.Today;
            if (today.UsesWanted) OfferWanted();
            else if (today.FindsCrow) _wantedTalk.Begin(Partner, _reader, today.Archive.PartnerTalk, today.Archive.PartnerLine, OfferOwnerFiles);
            else if (today.FaceSearch) CallArchive(today.FaceSearch);
            else if (today.EndsWithPartner) EndWithPartner();
        }

        /// <summary>하루를 마치는 강연수와의 대화를 예약하고, 끝나면 안구 기록을 쓰게 한다.</summary>
        private void EndWithPartner() =>
            _wantedTalk.Begin(Partner, _reader, _reader.Today.WantedTalk, _reader.Today.PartnerLine, FinishWithRecord);

        /// <summary>몽타주로 검색한 결과가 나온 뒤 archive에 적힌 오세림과의 대화를 예약하고, 이어서 강연수와의 마지막 대화로 잇는다.</summary>
        internal void FinishFaceSearch(ArchiveCase archive) =>
            _wantedTalk.Begin(ReadingRoom, _reader, archive.FoundTalk, archive.FoundLine, EndWithPartner);

        /// <summary>강연수와의 대화를 예약하고 그 끝에 수배자 조회 프로그램을 받게 한다.</summary>
        private void OfferWanted() =>
            _wantedTalk.Begin(Partner, _reader, _reader.Today.WantedTalk, _reader.Today.DocumentOf(CaseFile.WANTED).Message, FinishWanted);

        /// <summary>마지막 대화를 마친 것으로 남기고 하루를 마칠 수 있는지 확인한다.</summary>
        private void FinishClosing()
        {
            ClosingDone = true;
            _identity.TryFinishDay();
        }

        /// <summary>오늘의 안구 기록을 쓰게 하고, 저장하면 하루를 마치게 한다.</summary>
        internal void FinishWithRecord() => _desktop.WriteLastRecord(FinishClosing);

        /// <summary>경찰 자료 검색을 알려 주는 오세림과의 대화를 archive에서 읽어 예약하고, 끝나면 검색 창에 archive를 넘긴다. 까마귀를 찾는 자료인데 모으지 못한 단서가 있으면 지난 사진을 보라는 말을 더 받는다. 프로그램을 처음 받는 날이면 대화에 한 번 남기고 _archiveSent를 바꾼다.</summary>
        private void CallArchive(ArchiveCase archive) =>
            _wantedTalk.Begin(ReadingRoom, _reader, archive.CallTalk, archive.CallLine, () =>
            {
                if (!archive.OnePhoto && !archive.MissingLine.IsEmpty && _desktop.MissesClues)
                    ReceiveWantedLine(ReadingRoom, archive.MissingLine, () => SendArchive(archive));
                else SendArchive(archive);
            });

        /// <summary>까마귀의 단서로 맞는 사람을 찾지 못했을 때 archive에 적힌 오세림의 말을 예약한다.</summary>
        internal void HintArchive(ArchiveCase archive) =>
            _wantedTalk.Begin(ReadingRoom, _reader, System.Array.Empty<CaseDay.Exchange>(), archive.NoneLine, () => { });

        /// <summary>검색 창에 자료 archive를 넘기고, 프로그램을 처음 받는 날이면 대화에 한 번만 남긴 뒤 _archiveSent를 켠다.</summary>
        private void SendArchive(ArchiveCase archive)
        {
            _desktop.PrepareArchive(archive);
            if (_archiveSent || !_reader.Today.SiteSearch) return;
            _archiveSent = true;
            SendProgram(ReadingRoom, ARCHIVE_LINK, () => _desktop.ArchiveProgram);
        }

        /// <summary>연락처 번호 index의 대화에 누르면 실행되는 프로그램 카드를 남긴다. 카드 번호 link와 현재 언어의 파일 이름을 주는 name을 사용한다.</summary>
        private void SendProgram(int index, int link, System.Func<string> name)
        {
            Conversation thread = _threads[index];
            thread.Messages.Add(() => _log.FileCard(link, name(), _textView.GetLocalizedString()));
            if (Current == thread) _log.Show(thread.Messages);
        }

        /// <summary>맞는 수배자가 없다고 나온 뒤 강연수와 주고받을 말을 list에서 읽어 예약하고, 다 읽으면 안구 기록을 쓰고 하루를 마치게 한다.</summary>
        internal void FinishWithoutMatch(WantedList list) =>
            _wantedTalk.Begin(Partner, _reader, list.MissingTalk, list.MissingLine, FinishWithRecord);

        /// <summary>오늘의 눈으로 찾은 기사를 마지막까지 보면 판독 동안 깔리던 음악을 줄여 끄고, 새 눈의 진실을 털어놓는 오세림과의 대화를 예약한다. 대화가 끝나면 종결 기록을 받는다. 아직 받지 않은 눈 사진이 있으면 모두 받을 때까지 미룬다.</summary>
        internal void FinishArticle()
        {
            _reader.PhotoReceived -= FinishArticle;
            if (!_reader.HasAllPhotos(_reader.Today))
            {
                _reader.PhotoReceived += FinishArticle;
                return;
            }
            InvestigationAmbience.EndMusic();
            ClosingCase closing = _reader.Today.Closing;
            _wantedTalk.Begin(ReadingRoom, _reader, closing.Confession, closing.ConfessionLine, OfferClosing);
        }

        /// <summary>경찰 자료에서 맞는 사람을 찾은 뒤 archive에 적힌 오세림과의 대화를 예약하고, 이어서 대화에 남긴 프로그램으로 증거를 제출하고 한서진의 체포 소식을 받은 뒤 안구 기록을 쓰고 하루를 마치게 한다.</summary>
        internal void FinishArchive(ArchiveCase archive) =>
            _wantedTalk.Begin(ReadingRoom, _reader, archive.FoundTalk, archive.FoundLine, () =>
            {
                _desktop.BeginSubmission(archive, () => _wantedTalk.Begin(Lab, _reader, archive.ArrestTalk, archive.ArrestLine, FinishWithRecord));
                SendProgram(ReadingRoom, SUBMISSION_LINK, () => _desktop.SubmissionProgram);
            });

        /// <summary>오세림의 대화에 종결 기록을 남기고 오늘의 안구 기록을 연다. 안구 기록을 다 채우면 종결 기록을 고칠 수 있게 한다.</summary>
        private void OfferClosing()
        {
            CompleteTransfer(_threads[ReadingRoom], FileOf(_reader.Today, CaseFile.CLOSING));
            _desktop.WriteLastRecord(_desktop.UnlockClosing);
        }

        /// <summary>고친 종결 기록을 저장하면 오늘의 카드를 게시판에 걸고, 오세림의 마지막 말을 받은 뒤 하루를 마치게 한다.</summary>
        internal void FinishRecord()
        {
            _identity.PinToday();
            _wantedTalk.Begin(ReadingRoom, _reader, System.Array.Empty<CaseDay.Exchange>(), _reader.Today.Closing.LastLine, FinishClosing);
        }

        /// <summary>보던 창을 그대로 둔 채 연락처 번호 index의 말 key를 예약한다. 첫 줄은 바로 오고 나머지는 그 대화를 보는 동안 온다. 수신이 끝나면 complete를 실행한다.</summary>
        internal void ReceiveWantedLine(int index, LocalizedString key, System.Action complete) =>
            ReceiveLines(index, key, _reader.Today, complete, canStart: () => Viewing(index) || (!Quiet && !InBriefing), waits: true);

        /// <summary>강연수의 대화에 수배자 조회 프로그램을 남긴다.</summary>
        private void FinishWanted() => SendProgram(Partner, WANTED_LINK, () => _desktop.WantedProgram);

        /// <summary>출동 보고, 인계와 수배 대화 상태에 따라 답장 칸을 갱신하고 대화가 끝나면 보내기를 비활성화한다.</summary>
        internal void RefreshReplyBox()
        {
            if (InBriefing)
            {
                ShowReplyBox(false);
                return;
            }
            if (_handover.Pending)
            {
                ShowReplyBox(true);
                if (_handover.Called || AwayFromHandover || _handover.LensReady) ShowIdleReply();
                else if (_handover.Started) _handover.RestoreReply();
                return;
            }
            if (TalkingWanted && _wantedTalk.HasReplies)
            {
                ShowReplyBox(true);
                _wantedTalk.ShowDraft();
            }
            else ShowIdleReply();
        }

        /// <summary>메신저에서 누른 확인 키를 받아, 수배 전단 대화 중이면 답장을 진행하고 아니면 수신 중인 글을 모두 표시한다.</summary>
        internal void Confirm()
        {
            if (TalkingWanted) _wantedTalk.Advance();
            else RevealIncoming();
        }

        /// <summary>강연수의 대화를 맨 앞에 열어 용의자 보고 reply를 남기고, 고른 사람 name을 빈칸에 넣은 답 answer를 모두 받으면 complete를 실행한다.</summary>
        internal void ReportWanted(System.Func<string> reply, LocalizedString answer, System.Func<string> name, System.Action complete)
        {
            int index = System.Array.IndexOf(_contacts, CaseHandover.CONTACT);
            BringToFront();
            SelectContact(index);
            AppendOutgoing(_reader.Today, _reader.ClockOf(_reader.Today), reply);
            _log.Latest();
            GameSound.Play(SoundCue.ChatSend);
            ReceiveLines(index, answer, _reader.Today, complete, name);
        }

        /// <summary>신원 확정 기회를 소진한 사건 number의 수사 제외 장면 뒤 다시 하기에 restart를 연결한다.</summary>
        internal void DismissIdentity(string number, System.Action restart) => _report.Dismiss(number, restart);

        /// <summary>오늘 수사에서 제외되는 장면과 게임오버 창을 이어 보이고, 다시 하기를 누르면 restart를 실행한 뒤 수배 전단 창을 맨 앞에 연다.</summary>
        internal void Dismiss(System.Action restart) => _report.Dismiss(_reader.Today.Number, () =>
        {
            restart();
            _desktop.OpenWanted();
        });

        /// <summary>열린 대화에서 수신 중인 글을 모두 표시하고 이번 입력을 전체 보기에 썼는지 반환한다.</summary>
        internal bool RevealIncoming()
        {
            if (_revealFrame == Time.frameCount) return true;
            if (Current.Pending == 0) return false;
            _revealFrame = Time.frameCount;
            _feed.Reveal(Contact, _log);
            return true;
        }

        /// <summary>오늘의 소지품 창을 메신저 옆에 연다.</summary>
        internal void OpenProof() => _desktop.OpenProof(FileOf(_reader.Today, CaseFile.BELONGINGS));

        /// <summary>메신저 위에 놓은 소지품을 포인터 data에서 찾아, 상대가 기다리는 중이면 메신저를 맨 앞으로 꺼내고 낸다.</summary>
        public void OnDrop(PointerEventData data)
        {
            if (!AsksProof || !data.pointerDrag.TryGetComponent(out BelongingItem item) || !item.Dragging) return;
            BringToFront();
            _wantedTalk.Offer(item.Index);
        }

        /// <summary>보내기 단추를 누르면 인계나 수배 전단 대화에서 준비된 답장을 보내거나 다음 단계로 넘긴다.</summary>
        public void SendMessageText()
        {
            if (!_sendText.interactable || AwayFromHandover) return;
            if (_handover.Pending) _handover.Advance();
            else Confirm();
        }

        /// <summary>대화에서 누른 파일 번호 file의 문서를 연다. 망막 파일이면 그 눈의 판독이나 사진으로 가고, 프로그램이면 그 창을 연다.</summary>
        private void OpenLinked(int file)
        {
            if (file == PRACTICE_LINK)
            {
                // 시범을 마친 뒤에는 남은 카드를 눌러도 그날의 눈이 열리지 않게 한다.
                if (_reader.Today.Practice) _desktop.OpenLens(0);
            }
            else if (file == PROFILE_LINK) _desktop.OpenProfile();
            else if (file == ARCHIVE_LINK) _desktop.OpenArchive();
            else if (file == SUBMISSION_LINK) _desktop.OpenSubmission();
            else if (file == IDENTITY_LINK) _desktop.LaunchIdentity();
            else if (file == WANTED_LINK) _desktop.OpenWanted();
            else if (file >= LENS_LINK) _desktop.OpenLens(file - LENS_LINK);
            else _desktop.OpenReceived(_documents[file]);
        }

        /// <summary>오늘 맡은 눈마다 file이 고른 파일 이름으로 첨부 카드를 표시한다. 두 눈이 같은 파일을 쓰면 한 번만 적는다. lens에 따라 망막 파일 또는 접수 기록 링크를 인계 상대의 대화에 남긴다.</summary>
        internal void AppendCaseFiles(System.Func<CaseDay, LocalizedString> file, bool lens = false)
        {
            Conversation thread = _threads[Caller];
            for (int i = 0; i < _reader.CaseCount; i++)
            {
                CaseDay day = _reader.CaseAt(i);
                LocalizedString name = file(day);
                if (i > 0 && name.TableEntryReference.Equals(file(_reader.CaseAt(i - 1)).TableEntryReference)) continue;
                int link = !lens ? PROFILE_LINK : day.Practice ? PRACTICE_LINK : LENS_LINK + i;
                thread.Messages.Add(() => _log.FileCard(link, name.GetLocalizedString(), _textView.GetLocalizedString()));
            }
            if (Current == thread)
            {
                _log.Show(thread.Messages);
                return;
            }
            // 파일이 오는 사이 다른 동료의 대화로 옮겼으면 이름 옆의 안 읽은 수로 알린다.
            thread.Unread++;
            RefreshContacts();
        }

        /// <summary>발신 지점 cue의 시각과 답장 key, 시설명 facility, 대조한 사진 수 photos를 보관해 현재 언어로 발신 기록을 표시한다.</summary>
        internal void AppendReply(LocalizedString key, LocalizedString facility = null, string cue = null, int photos = 0)
        {
            CaseDay day = _reader.Day;
            System.DateTime time = _reader.ApplyCue(day, cue);
            System.Func<string> message = AppendOutgoing(day, time, () => facility == null ? day.Text(key, time) : string.Format(day.Text(key, time), facility.GetLocalizedString(), photos));
            if (InBriefing) _reportLines.Of(_reader.MapCase).Add(message);
        }

        /// <summary>현재 상대의 대사 key와 시설명 facility, 시각 지점 cue를 예약하고 수신을 마치면 complete를 실행한다.</summary>
        internal void ReceiveLines(LocalizedString key, System.Action complete = null, LocalizedString facility = null, string cue = null) =>
            ReceiveLines(_contact, key, _reader.Day, complete,
                facility == null ? null : () => facility.GetLocalizedString(), cue: cue, report: InBriefing ? _reportLines.Of(_reader.MapCase) : null);

        /// <summary>canStart가 허용하면 사건 day의 지점 cue를 첫 줄에 적용해 index 대화에 key와 빈칸에 넣을 말 filler를 기록하고 complete를 호출한다. 출동 보고의 글이면 report에도 담는다. waits가 참이면 첫 줄만 바로 보내 대화를 열 때까지 알림을 띄워 두고, 나머지는 그 대화를 보는 동안 보낸다.</summary>
        private void ReceiveLines(int index, LocalizedString key, CaseDay day, System.Action complete = null, System.Func<string> filler = null,
            System.Func<bool> canStart = null, string cue = null, List<System.Func<string>> report = null, bool waits = false)
        {
            Conversation thread = _threads[index];
            string contact = _contacts[index];
            LocalizedString sender = day.DocumentOf(contact).Title;
            System.DateTime time = day.ClockAt(cue, _reader.ClockOf(day));
            string text = day.Text(key, time);
            if (filler != null) text = string.Format(text, filler());
            int last = text.Split('\n').Length - 1;
            int delivered = 0;
            bool alerted = false;
            bool stamped = false;
            thread.Pending++;
            _feed.Enqueue(contact, text, (_, duration) =>
            {
                int row = delivered++;
                if (row == 0)
                {
                    time = _reader.ApplyCue(day, cue);
                    stamped = thread.Resumes(time, _stampMinutes);
                }
                bool stamp = stamped && row == 0;
                System.Func<string> message = () =>
                {
                    string body = RenderIncoming(day, time, key, filler, row, row == last);
                    return _log.Incoming(sender.GetLocalizedString(), body, stamp ? day.TimeAt(time).Clock : null);
                };
                thread.Add(message, time);
                report?.Add(message);
                if (Current == thread) _log.Show(thread.Messages, duration: duration);
                else if (thread.Messages.Count == 1) thread.FirstMessageUnread = true;
                if (Current == thread && InFront) return;
                thread.FirstMessageUnread |= waits;
                thread.Unread++;
                RefreshContacts();
                // 판독하는 동안 받은 글은 안 읽은 수만 늘리고, 떠 있던 알림도 내린다.
                if (_feed.Quiet)
                {
                    _desktop.Alert.Hide();
                    return;
                }
                // 앞 줄을 모두 읽고 메신저를 벗어났으면 이어서 온 줄을 다시 알린다.
                if (thread.Unread == 1) alerted = false;
                // 여러 줄로 온 연락도 알림은 한 번만 띄운다.
                if (InFront || alerted || (InBriefing && Current != thread)) return;
                alerted = true;
                _desktop.Alert.Show(index, sender, () =>
                {
                    string[] lines = LinesOf(day, time, key, filler);
                    return lines[Mathf.Min(row, lines.Length - 1)];
                }, waits);
            }, () =>
            {
                thread.Pending--;
                complete?.Invoke();
            }, canStart, waits ? () => Viewing(index) : null);
        }

        /// <summary>수신 당시 사건 day와 시각 time, 현재 언어로 읽은 filler를 대사 key에 넣은 글을 줄마다 나눠 반환한다.</summary>
        private static string[] LinesOf(CaseDay day, System.DateTime time, LocalizedString key, System.Func<string> filler)
        {
            string text = day.Text(key, time);
            if (filler != null) text = string.Format(text, filler());
            return text.Split('\n');
        }

        /// <summary>수신 당시 사건 day와 시각 time, 현재 언어로 읽은 filler를 대사 key에 넣어 row를 번역하고 마지막 줄이면 남은 번역도 포함한다.</summary>
        private static string RenderIncoming(CaseDay day, System.DateTime time, LocalizedString key, System.Func<string> filler, int row, bool last)
        {
            string[] lines = LinesOf(day, time, key, filler);
            if (row >= lines.Length) return null;
            return last ? string.Join("\n", lines, row, lines.Length - row) : lines[row];
        }

        // 보낸 글에도 시각 줄을 넣는 메서드 추가
        /// <summary>사건 day의 시각 time에 보낸 글 reply를 현재 대화에 남긴다. 바로 앞도 내가 보낸 것이면 사이를 띄우고, 앞 글과 시간이 벌어졌으면 위에 시각을 적는다. 남긴 표시 함수를 반환한다.</summary>
        private System.Func<string> AppendOutgoing(CaseDay day, System.DateTime time, System.Func<string> reply)
        {
            bool stamp = Current.Resumes(time, _stampMinutes);
            bool follows = Current.Messages.Count > 0 && Current.Messages[^1] == Current.Sent;
            System.Func<string> message = () =>
            {
                string shown = _log.Outgoing(reply());
                if (follows) shown = _log.Spaced(shown);
                return stamp ? _log.Stamped(shown, day.TimeAt(time).Clock) : shown;
            };
            Current.Add(message, time);
            Current.Sent = message;
            _log.Show(Current.Messages);
            return message;
        }

        /// <summary>오늘의 소지품 가운데 번호 index의 사진을 지금 보는 대화에 내가 보낸 것으로 남긴다. back이 참이면 뒷면을 보인다.</summary>
        internal void AppendPhoto(int index, bool back)
        {
            Texture2D picture = _reader.Today.Belongings[index].Picture(back);
            System.Func<string> message = () => _log.Photo(index, PicturePrinter.Of(picture));
            Current.Sent = message;
            Append(message);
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
