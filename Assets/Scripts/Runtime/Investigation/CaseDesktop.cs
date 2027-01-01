using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    [DefaultExecutionOrder(-50)]
    public sealed class CaseDesktop : MonoBehaviour
    {
        /// <summary>날마다 골라 켜는 기능 하나와 그 기능을 여는 아이콘</summary>
        [Serializable]
        private sealed class AppIcon
        {
            [SerializeField] private DesktopApps _app;
            [SerializeField] private GameObject _icon;

            /// <summary>오늘 켜는 기능 apps에 이 기능이 있으면 아이콘을 보이고 없으면 숨긴다.</summary>
            internal void Show(DesktopApps apps) => _icon.SetActive((apps & _app) != 0);
        }

        private const string MAIL = "case.mail";

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textNet;
        [SerializeField] private LocalizedString _textPhotos;
        [SerializeField] private LocalizedString _textIdentity;
        [SerializeField] private LocalizedString _textIdentityRecord;
        [SerializeField] private LocalizedString _textPhoneBook;
        [SerializeField] private LocalizedString _textWanted;
        private readonly LocalizedString _textMap = new("Desktop", "evidence.map");

        [Header("바탕 화면")]
        [SerializeField] private GameObject _terminal;
        [SerializeField] private GameObject _menu;
        [SerializeField] private TMP_Text _clock;
        [SerializeField] private TMP_Text _monitorClock;
        [SerializeField] private MessageAlert _alert;
        [SerializeField] private DesktopVolume _volume;
        [Tooltip("하루를 시작할 때 바탕 화면을 덮는 화면 보호기")]
        [SerializeField] private ScreenSaver _saver;
        private DesktopComparison _comparison;
        private DesktopTaskbar _taskbar;

        [Header("창")]
        [SerializeField] private CaseHandover _handover;
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private IdentityWindow _identity;
        [Tooltip("확인 또는 불일치 결과창을 표시하는 시간(초)")]
        [SerializeField, Min(0f)] private float _identityResultSeconds = 1.5f;
        [SerializeField] private DesktopWindow _messengerWindow;
        [SerializeField] private DesktopWindow _photoWindow;
        [SerializeField] private DesktopWindow _mapWindow;
        [SerializeField] private DesktopWindow _identityWindow;
        [SerializeField] private DesktopWindow _documentWindow;
        [SerializeField] private MailWindow _mail;
        [Tooltip("소지품 창. 눈이 여럿인 날에는 사건마다 하나씩 쓴다")]
        [SerializeField] private BelongingsWindow[] _belongings;
        [SerializeField] private PhoneBookWindow _phoneBook;
        [SerializeField] private WantedWindow _wanted;
        [Tooltip("하루 사건의 바탕 화면 추가 기능에서 켠 날, 쓸 때가 되면 나오는 아이콘")]
        [SerializeField] private AppIcon[] _appIcons;

        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private Button _profileButton;
        [SerializeField] private TMP_Text _profileLabel;
        [SerializeField] private OptographerStation _station;
        [SerializeField] private string[] _keys;
        [Header("수신 문서")]
        [SerializeField] private CaseNotepad[] _notepads;
        [SerializeField] private Button[] _receivedButtons;
        [SerializeField] private TMP_Text[] _receivedLabels;
        // 내 문서의 파일 단추와 이름을 위에서 아래 순서로 담는다.
        private Button[] _fileButtons;
        private TMP_Text[] _fileLabels;
        private readonly List<DesktopWindow> _windows = new List<DesktopWindow>();
        // 화면에 보이는 창을 뒤에서 앞 순서로 담는다.
        private readonly List<DesktopWindow> _shown = new List<DesktopWindow>();
        private readonly List<DesktopWindow> _minimizedTogether = new();
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private int _documentIndex;
        private bool _showingShiftLog;
        private int _closedFrame = -1;
        private int _openedFrame = -1;
        private CaseDay _identityDay;
        private MapWindowLayout _mapLayout;

        [Header("사고 기록과 퇴실 신청서")]
        [SerializeField] private Vector2 _recordSize = new Vector2(920f, 640f);
        [SerializeField] private Shader _corridorShader;
        [SerializeField] private FoundationExitTiming _exitTiming = new FoundationExitTiming();
        [SerializeField, Min(340f)] private float _escapeNotesWidth = 398f;
        private FoundationExit _exit;
        private CaseNotepad _escapeNotes;
        private FoundationChart _chart;

        private CaseFile Profile => new CaseFile(Day, CaseFile.PROFILE, false);
        internal MessageAlert Alert => _alert;
        internal CaseDay Day => _reader.Day;
        internal bool AtDesk => !_station.DesktopReady && _closedFrame != Time.frameCount;
        internal bool AwaitingHandover => _handover.Pending;
        internal string MapTitle => _reader.MapCase.Identity.IsFacility
            ? new LocalizedString("Investigation", "foundation.campus.title").GetLocalizedString() : _textMap.GetLocalizedString();
        internal bool CandidatesVisible => MapVisible && _mapLayout.CandidatesShown;
        internal bool MapVisible => _mapWindow.IsShown;

        /// <summary>검색 중인 사진의 범위 설명을 지도 제목 줄에 표시하고 검색이 끝나면 원래 제목을 되살린다.</summary>
        internal void ShowMapHint(string hint) => _mapWindow.SetCaption(hint ?? MapTitle);

        internal bool ViewingPhotos => _station.DesktopReady && !_chart.IsOpen && !_menu.activeSelf && IsEvidence(Front);
        internal bool ViewingMessenger => !_chart.IsOpen && IsFront(_messengerWindow);
        internal bool CanOpenChat => _station.DesktopReady && !_chart.IsOpen && !_menu.activeSelf && !_reader.ShowingGlimpse && !OptionsWindow.BlocksInput;
        private DesktopWindow Front => _shown.Count > 0 ? _shown[^1] : null;

        /// <summary>window가 같은 수사 기록을 공유하는 사진 창이나 지도 창인지 반환한다.</summary>
        private bool IsEvidence(DesktopWindow window) =>
            window == _photoWindow || window == _mapWindow;

        /// <summary>단말에 연결된 창과 단추에서 창 목록, 비교 배치와 입력 동작을 구성한다.</summary>
        private void BindDesktop()
        {
            _chart = _terminal.GetComponentInChildren<FoundationChart>(true);
            _chart.Bind(this, _reader.Today);
            _mapLayout = _mapWindow.GetComponent<MapWindowLayout>();
            // 비교할 때 두 사람의 검안 파일을 같은 줄에서 읽도록 문서 창부터 등록한다.
            foreach (CaseNotepad pad in _notepads) _windows.Add(pad.Window);
            _windows.AddRange(new[] { _photoWindow, _mapWindow, _identityWindow });
            _windows.AddRange(_belongings.Select(belongings => belongings.Window));
            _windows.AddRange(new[] { _messengerWindow, _documentWindow, _mail.Window, _phoneBook.Window, _wanted.Window });
            _fileButtons = _receivedButtons.Prepend(_profileButton).ToArray();
            _fileLabels = _receivedLabels.Prepend(_profileLabel).ToArray();
            for (int i = 0; i < _fileButtons.Length; i++)
            {
                int slot = i;
                _fileButtons[i].onClick.AddListener(() =>
                {
                    if (_exit != null) _exit.Select(slot);
                    else if (_showingShiftLog) StartLocalLens();
                    else OpenReceived(Files()[slot]);
                });
            }
            foreach (DesktopWindow window in _windows)
            {
                window.Bind(this);
                window.TaskPressed += SelectTask;
            }
            _reader.BindPhotoAction();
            RefreshApps();
            _comparison = _terminal.GetComponentInChildren<DesktopComparison>(true);
            _comparison.Bind(_windows, _photoWindow, _mapWindow);
            _comparison.Button.onClick.AddListener(ToggleComparison);
            _taskbar = _terminal.GetComponentInChildren<DesktopTaskbar>(true);
            _taskbar.ShowDesktop.onClick.AddListener(ToggleDesktop);
            _volume.Speaker.onClick.AddListener(ToggleVolume);
        }

        void OnEnable()
        {
            // 재생 중 스크립트를 다시 읽으면 창 오브젝트는 남지만 목록과 런타임 단추 연결은 사라진다.
            if (_windows.Count == 0)
            {
                BindDesktop();
                if (didStart)
                {
                    _shown.Clear();
                    _shown.AddRange(_windows.Where(window => window.IsShown).OrderBy(window => window.transform.GetSiblingIndex()));
                    MarkFront();
                    BindClickSounds();
                }
            }
            Loc.LanguageChanged += RefreshDesktopLabels;
        }

        void OnDestroy() => _exit?.Release();

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshDesktopLabels;
        }

        /// <summary>기존 바탕 화면을 모니터의 월드 캔버스 screen에 연결해 착석 위치에서도 표시한다.</summary>
        internal void AttachScreen(RectTransform screen)
        {
            _terminal.transform.SetParent(screen, false);
            _terminal.SetActive(true);
        }

        /// <summary>오늘 켜는 추가 기능 가운데 전화번호부는 소지품을, 수배 전단은 전단을 받은 뒤에만 아이콘을 보인다. 오늘의 사건과 받은 파일을 읽어 아이콘을 켜거나 끈다.</summary>
        internal void RefreshApps()
        {
            DesktopApps ready = DesktopApps.None;
            if (_messenger.BelongingsReceived) ready |= DesktopApps.PhoneBook;
            if (_messenger.WantedReceived) ready |= DesktopApps.WantedList;
            foreach (AppIcon icon in _appIcons) icon.Show(_reader.Today.Apps & ready);
        }

        /// <summary>단말의 모든 단추에 클릭 효과음 재생 동작을 연결한다.</summary>
        private void BindClickSounds()
        {
            // 컴퓨터 화면의 모든 단추는 눌릴 때 프로그램의 단추 소리를 낸다. 전용 소리가 있는 단추는 소리 설정에서 단추 소리를 끊는다.
            foreach (Button button in _terminal.GetComponentsInChildren<Button>(true)) button.onClick.AddListener(PlayClick);
        }

        void Start()
        {
            BindClickSounds();
            if (Day.Number == "F-04" && CaseCalendar.Departure != CaseCalendar.DepartureState.None)
            {
                StartCoroutine(ResumeDeparture(CaseCalendar.Departure == CaseCalendar.DepartureState.Identified));
                return;
            }
            _messengerWindow.Open(_textNet.GetLocalizedString());
            _handover.Prepare();
            _mail.Receive(_reader.DaysSoFar);
            Raise(_messengerWindow);
            // 메신저는 화면 보호기에 덮인 채 준비하고 깨울 때 닫는다.
            _saver.transform.SetAsLastSibling();
            _saver.WokenUp += ShowDesktop;
            RefreshDesktopLabels();
        }

        /// <summary>저장된 신원 확인 여부 identified로 첫 연락 없이 문 앞에서 이어 하고 퇴실 결과를 본 뒤 제목으로 돌아간다.</summary>
        private IEnumerator ResumeDeparture(bool identified)
        {
            _saver.Wake();
            _handover.RestoreDesktop();
            RefreshClock();
            OpenFoundationRecord(FoundationExit.Text(identified ? "doorTitle" : "guideReady"));
            _body.text = FoundationExit.Text(identified ? "doorReady" : "guideComplete");
            DayTransition transition = _identity.Transition;
            while (transition.Covered || !_station.DesktopReady) yield return null;
            if (identified) yield return _exit.Depart();
            else yield return _exit.Run(_chart, Day, CaseCalendar.DepartureTime ?? Day.StageTime(CaseStage.AutopsyReceived));
            transition.Begin(returnToTitle: true);
        }

        /// <summary>화면 보호기를 깨우면 이전 근무자의 일지를 열거나 다음 사건의 연락을 기다린다.</summary>
        private void ShowDesktop()
        {
            Hide(_messengerWindow, true);
            if (_handover.HasShiftLog)
            {
                _handover.LoadLocalLens();
                _showingShiftLog = true;
                ShowWindow(_documentWindow, Day.Mails[0].Subject.GetLocalizedString());
                RefreshShiftLog();
                _openedFrame = Time.frameCount;
                return;
            }
            _handover.AwaitContact();
        }

        /// <summary>첫 편지의 원문을 일지로 표시하고 마지막 파일 단추에 현재 언어의 판독 동작을 연결한다.</summary>
        private void RefreshShiftLog()
        {
            CaseDay.Mail log = Day.Mails[0];
            _title.text = log.Subject.GetLocalizedString();
            _documentWindow.RefreshTitle(_title.text);
            _body.text = Day.Text(log.Body);
            for (int i = 0; i < _fileButtons.Length; i++)
                _fileButtons[i].gameObject.SetActive(i == _fileButtons.Length - 1);
            _fileLabels[^1].text = FoundationExit.Text("openLocalLens");
        }

        /// <summary>이전 근무자의 기록을 닫고 첫 렌즈를 판독할 수 있도록 장비로 이동한다.</summary>
        private void StartLocalLens()
        {
            Hide(_documentWindow, true);
            _reader.ApplyCue(Day, ClockCue.FINISH);
            Open(-1);
        }

        void Update()
        {
            if (GameInputManager.ToggleJournalPressed && Day.Identity.IsFacility && !_identity.Transition.Covered)
            {
                FoundationJournal.ToggleQuickView(Day);
                return;
            }
            if (OptionsWindow.ReadingDocument) return;
            if (_chart.IsOpen)
            {
                if (!OptionsWindow.BlocksInput) _chart.HandleInput();
                return;
            }
            if (_exit != null)
            {
                if (GameInputManager.EscapePressed) OptionsWindow.ConsumeEscape();
                return;
            }
            // 게임이 켜져 있는 시간만큼 사건 시계를 흐르게 한다. 영상이 나오는 동안에만 멈춘다.
            if (!_messenger.Filming) _reader.FlowClock(Time.deltaTime);
            if (OptionsWindow.BlocksInput) return;
            _handover.TickTransfer();
            _messenger.TickTransfer();
            if (!_station.DesktopReady) return;
            // 화면 보호기가 떠 있으면 깨우기와 책상으로 돌아가기만 받는다.
            if (!_saver.Woken)
            {
                if (_openedFrame == Time.frameCount) return;
                if (GameInputManager.EscapePressed)
                {
                    OptionsWindow.ConsumeEscape();
                    Close();
                }
                else if (Mouse.current?.leftButton.wasPressedThisFrame == true || GameInputManager.AnyKeyPressed)
                {
                    // 마우스로 깨워도 클릭 소리 대신 로그인 소리만 낸다.
                    GameSound.Play(SoundCue.DeskLogin);
                    _saver.Wake();
                }
                return;
            }
            // 기억의 사진이 드러나는 동안에는 새 연락 알림을 멈춰 두고, 끝나면 이어서 올린다.
            if (!_reader.ShowingGlimpse) _alert.Tick();
            RaisePressed();
            if (_volume.IsOpen && GameInputManager.EscapePressed)
            {
                OptionsWindow.ConsumeEscape();
                HideMenu();
                return;
            }
            if (GameInputManager.ToggleComparisonPressed && !_reader.ShowingGlimpse)
            {
                ToggleComparison();
                return;
            }
            if (_messenger.InBriefing) return;
            if (_openedFrame == Time.frameCount) return;
            if (GameInputManager.EscapePressed || (IsEvidence(Front) && GameInputManager.TogglePhotosPressed))
            {
                if (GameInputManager.EscapePressed) OptionsWindow.ConsumeEscape();
                if (_menu.activeSelf) _menu.SetActive(false);
                else if (_notepads.Any(pad => pad.Window == Front)) CloseWindow();
                else Close();
                return;
            }
            if (_menu.activeSelf) return;
            // 인계 전에는 판독기가 꺼져 있어 빈 사진 창의 닫기 입력을 단말에서 받는다.
            if (_showingShiftLog && Front == _documentWindow)
            {
                if (GameInputManager.TryConsumeConfirm()) StartLocalLens();
            }
            else if (Front == _photoWindow && !_reader.isActiveAndEnabled)
            {
                if (GameInputManager.TryConsumeConfirm()) _reader.Confirm();
            }
            else if (Front == _messengerWindow && _handover.Pending) _handover.HandleInput();
            else if (Front == _messengerWindow)
            {
                if (GameInputManager.TryConsumeConfirm())
                    _messenger.Confirm();
            }
            else if (Front == _phoneBook.Window) _phoneBook.HandleInput();
            // 인계 중에는 아이콘이나 알림을 눌러야 메신저가 열린다.
            else if (Front == null && !_handover.Pending && GameInputManager.TryConsumeConfirm()) Open(-1);
        }

        /// <summary>
        /// 현재 언어와 열린 창 정보를 사용해 시계, 작업 단추와 문서를 갱신한다.
        /// Loc.Current를 사용하며, 바탕 화면과 모니터 안의 시계를 갱신한다.
        /// </summary>
        private void RefreshDesktopLabels()
        {
            _chart.Refresh();
            RefreshClock();
            _taskbar.RefreshLabels(_minimizedTogether.Count > 0);
            _alert.RefreshLanguage();
            _messengerWindow.RefreshTitle(_textNet.GetLocalizedString());
            _photoWindow.RefreshTitle(_textPhotos.GetLocalizedString());
            _mapWindow.RefreshTitle(MapTitle);
            _identityWindow.RefreshTitle(_textIdentity.GetLocalizedString());
            _phoneBook.Window.RefreshTitle(_textPhoneBook.GetLocalizedString());
            _wanted.Window.RefreshTitle(_textWanted.GetLocalizedString());
            _mail.Window.RefreshTitle(DocumentFor(MAIL).Title.GetLocalizedString());
            foreach (BelongingsWindow belongings in _belongings)
                if (belongings.Window.IsOpen) belongings.Window.RefreshTitle(belongings.ShortName);
            _mail.Refresh();
            // 화면 보호기의 날짜를 현재 언어로 적는다.
            _saver.ShowDate(_reader.Today.StartTime);
            if (_exit != null)
            {
                if (_escapeNotes != null) ShowEscapeNotes();
                return;
            }
            if (_showingShiftLog) RefreshShiftLog();
            else if (_documentWindow.IsOpen)
            {
                string key = _keys[_documentIndex];
                _documentWindow.RefreshTitle(DocumentFor(key).Title.GetLocalizedString());
                WriteDocument(key);
            }
            foreach (CaseNotepad pad in _notepads)
                if (pad.Window.IsOpen) ReadFile(pad, pad.File);
        }

        /// <summary>
        /// 선택한 사건의 수사 단계에 맞는 시각을 현재 언어로 변환해 작업 표시줄과 모니터에 표시한다.
        /// </summary>
        internal void RefreshClock()
        {
            var time = CaseCalendar.Departure == CaseCalendar.DepartureState.None
                ? _reader.ClockOf(Day)
                : CaseCalendar.DepartureTime ?? Day.StageTime(CaseStage.AutopsyReceived);
            string clock = Day.TimeAt(time).Clock;
            _clock.text = clock;
            _monitorClock.text = clock;
        }

        /// <summary>CRT 앞에 도착하면 화면 입력을 열고 판독 중이면 사진 창을 표시한다. 그 밖에는 열어 둔 창을 그대로 보인다.</summary>
        public void OpenMonitor()
        {
            if (!AtDesk) return;
            _openedFrame = Time.frameCount;
            if (_reader.Reading) OpenPhotos();
            else EnterComputer();
        }

        /// <summary>책상에서 컴퓨터로 들어온다. 열어 둔 창을 그대로 보여 주고 사진 창은 보던 기록으로 되돌린다.</summary>
        private void EnterComputer()
        {
            if (_station.DesktopReady) return;
            _station.UseComputer();
            if (_shown.Any(IsEvidence)) _reader.ShowFiles();
        }

        /// <summary>창 window가 메뉴에 가리지 않고 화면의 맨 앞에 있으면 참을 반환한다.</summary>
        private bool IsFront(DesktopWindow window) => _station.DesktopReady && Front == window && !_menu.activeSelf;

        /// <summary>마우스 왼쪽 단추를 누르면 누른 자리의 맨 위에 있는 창을 앞으로 가져온다.</summary>
        private void RaisePressed()
        {
            if (ClickMouse()) RaiseAt(Mouse.current.position.ReadValue());
        }

        /// <summary>마우스 왼쪽 단추를 이번 프레임에 눌렀는지 반환한다. 입력값은 없으며 눌렀으면 실제 마우스 클릭 소리를 낸다.</summary>
        private static bool ClickMouse()
        {
            if (Mouse.current?.leftButton.wasPressedThisFrame != true) return false;
            GameSound.Play(SoundCue.DeskMouse);
            return true;
        }

        /// <summary>화면 좌표 point에 보이는 창이 있으면 시작 메뉴를 닫고 그 창을 앞으로 가져온다.</summary>
        private void RaiseAt(Vector2 point)
        {
            _hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, _hits);
            DesktopWindow window = _hits.Count > 0 ? _hits[0].gameObject.GetComponentInParent<DesktopWindow>() : null;
            if (window == null) return;
            HideMenu();
            if (window != Front) Raise(window);
        }

        /// <summary>단추나 단축키로 비교 배치를 전환하고 열린 메뉴와 단추 선택을 해제한다.</summary>
        private void ToggleComparison()
        {
            HideMenu();
            EventSystem.current.SetSelectedGameObject(null);
            _comparison.Toggle();
        }

        /// <summary>지금 보이는 창만 뒤에서 앞 순서로 기억해 내리고, 다시 누르면 그 창만 같은 순서로 복원한다.</summary>
        private void ToggleDesktop()
        {
            HideMenu();
            if (_minimizedTogether.Count > 0)
            {
                // 첫 창을 앞으로 가져오면 복원 목록이 비워지므로 먼저 복사한다.
                foreach (DesktopWindow window in _minimizedTogether.ToArray()) SelectTask(window);
                return;
            }

            _minimizedTogether.AddRange(_shown);
            foreach (DesktopWindow window in _shown) window.Minimize();
            _shown.Clear();
            MarkFront();
        }

        /// <summary>창 window를 위치와 크기를 유지한 채 맨 앞으로 옮긴다. 함께 보일 수를 넘으면 가장 오래 앞에 오지 않은 창을 최소화한다. 시작 메뉴와 알림은 창 위에 둔다.</summary>
        private void Raise(DesktopWindow window)
        {
            _minimizedTogether.Clear();
            bool alreadyShown = _shown.Remove(window);
            // 앞에 온 순서대로 쌓여 있어 맨 앞 칸이 가장 오래 쓰지 않은 창이다.
            if (!alreadyShown && _shown.Count >= _comparison.MostWindows)
            {
                _shown[0].Minimize();
                _shown.RemoveAt(0);
            }
            // 새로 보이는 창은 사용자가 바꿔 둔 크기와 자리로 놓는다.
            if (!alreadyShown) _comparison.PlaceKept(window);
            _shown.Add(window);
            window.transform.SetAsLastSibling();
            _taskbar.transform.SetAsLastSibling();
            _menu.transform.SetAsLastSibling();
            _volume.BringToFront();
            _alert.transform.SetAsLastSibling();
            if (_chart.IsOpen) _chart.transform.SetAsLastSibling();
            MarkFront();
        }

        /// <summary>맨 앞 창만 제목 줄과 작업 단추를 강조한다. 누른 단추가 Enter나 Space에 다시 눌리지 않게 선택을 푼다.</summary>
        private void MarkFront()
        {
            _taskbar.UpdateDesktopButton(_minimizedTogether.Count > 0);
            foreach (DesktopWindow window in _windows) window.SetFront(window == Front);
            if (_photoWindow.IsShown) _reader.RefreshPhotoActions();
            EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>작업 표시줄에서 누른 창 window를 앞으로 가져온다. 이미 맨 앞이면 최소화한다.</summary>
        private void SelectTask(DesktopWindow window)
        {
            HideMenu();
            if (window == Front)
            {
                MinimizeWindow();
                return;
            }
            window.Restore();
            Raise(window);
            if (IsEvidence(window) && !_reader.Browsing) _reader.ShowFiles();
        }

        /// <summary>시작 단추를 누르면 소리 조절 칸을 닫고 현재 메뉴의 표시 상태를 뒤집는다.</summary>
        public void ToggleMenu()
        {
            _volume.Close();
            _menu.SetActive(!_menu.activeSelf);
        }

        /// <summary>작업 표시줄의 스피커를 누르면 시작 메뉴를 닫고 소리 조절 칸을 여닫는다.</summary>
        private void ToggleVolume()
        {
            _menu.SetActive(false);
            _volume.Toggle();
        }

        /// <summary>바탕 화면이나 창을 누르면 시작 메뉴와 소리 조절 칸을 감춘다.</summary>
        public void HideMenu()
        {
            _menu.SetActive(false);
            _volume.Close();
        }

        /// <summary>내부망 아이콘을 누르면 마지막 대화를 맨 앞에 보여 준다.</summary>
        public void OpenMessenger()
        {
            ShowWindow(_messengerWindow, _textNet.GetLocalizedString());
        }

        /// <summary>수사로 전환할 때 인계가 끝난 메신저 창과 작업 단추를 함께 닫는다.</summary>
        private void CloseMessengerForInvestigation()
        {
            if (!_handover.Pending && !_messenger.InBriefing && _messengerWindow.IsOpen) Hide(_messengerWindow, true);
        }

        /// <summary>파견을 확정한 구역 district를 게임 속 현장 수사팀 대화에 전달한다.</summary>
        internal void Dispatch(string district)
        {
            OpenMessenger();
            _messenger.BeginReport(district);
        }

        /// <summary>현재 배치를 유지하면서 수사자료를 연다. 화면 보호기를 깨우기 전에는 모니터 앞으로만 간다.</summary>
        public void OpenPhotos()
        {
            if (!_saver.Woken)
            {
                EnterComputer();
                return;
            }
            CloseMessengerForInvestigation();
            if (_reader.PhotoCount > 0 && !_mapWindow.IsShown) ShowWindow(_mapWindow, MapTitle);
            OpenPhotoRecord();
            _reader.ShowFiles();
        }

        /// <summary>show에 따라 수사 지도 안의 후보 목록만 보이거나 접는다. 창의 최소화와 앞뒤 순서는 유지한다.</summary>
        internal void ShowCandidates(bool show) => _mapLayout.ShowCandidates(show);

        /// <summary>사진 일람에서 원본을 볼 수 있도록 수사자료 창만 앞으로 가져온다.</summary>
        internal void OpenPhotoRecord() => ShowWindow(_photoWindow, _textPhotos.GetLocalizedString());

        /// <summary>사진과 후보의 선택을 유지한 채 수사 지도 창을 열고 맨 앞으로 가져온다.</summary>
        internal void OpenSearchWindows() => ShowWindow(_mapWindow, MapTitle);

        /// <summary>인사 조회에서 확인한 사건 day의 인물 번호 index를 조직도에 전달한다.</summary>
        internal void InspectStaff(CaseDay day, int index) => _chart.Inspect(day, index);

        /// <summary>신원 확인 아이콘을 누르면 현재 사건에서 수신한 검안서와 소지품을 함께 열고 명단을 맨 앞에 둔다.</summary>
        public void OpenIdentity()
        {
            foreach (CaseFile file in _messenger.ReceivedDocuments())
                OpenIdentityReference(file);
            ShowIdentity();
        }

        /// <summary>현재 사건을 대조 대상으로 기억하고 기존 검색 상태를 유지한 채 실종자 조회 창을 앞으로 가져온다.</summary>
        private void ShowIdentity()
        {
            _identityDay = Day;
            ShowWindow(_identityWindow, _textIdentity.GetLocalizedString());
        }

        /// <summary>file이 신원 확인 전인 현재 사건의 검안서나 소지품인지 반환한다. 함께 발견한 소지품은 어느 사건에서든 대조한다.</summary>
        private bool CanCompareIdentity(CaseFile file) =>
            (file.Id is CaseFile.AUTOPSY or CaseFile.BELONGINGS) &&
            (!file.OwnedByCase || file.Case == Day) && !_identity.Confirmed;

        /// <summary>단말에서 현재 사건의 신원 단서 file을 받으면 해당 자료를 열고 실종자 조회 창을 앞으로 가져온다.</summary>
        internal void IdentityFileReceived(CaseFile file)
        {
            if (!CanOpenChat || _messenger.InBriefing || !CanCompareIdentity(file)) return;
            OpenIdentityReference(file);
            ShowIdentity();
        }

        /// <summary>file의 대조 창을 처음 한 번 배치한다. 직접 누른 파일이 아니면 다른 자료로 가득 찬 창을 덮어쓰지 않는다.</summary>
        private void OpenIdentityReference(CaseFile file, bool requested = false)
        {
            if (file.Id == CaseFile.AUTOPSY)
            {
                if (!requested && _notepads.All(pad => pad.Window.IsOpen && !pad.File.Same(file))) return;
                _comparison.PlaceReference(OpenNotepad(file), true);
            }
            else if (file.Id == CaseFile.BELONGINGS)
            {
                if (!requested && _belongings.All(item => item.Window.IsOpen && item.Case != file.Case)) return;
                _comparison.PlaceReference(OpenBelongings(file), false);
            }
        }

        /// <summary>전화번호부 아이콘을 누르면 입력하던 번호와 결과를 그대로 둔 채 전화번호부 창을 맨 앞에 연다.</summary>
        public void OpenPhoneBook()
        {
            ShowWindow(_phoneBook.Window, _textPhoneBook.GetLocalizedString());
        }

        /// <summary>수배 전단 아이콘이나 받은 전단 파일을 누르면 몽타주와 도장을 그대로 둔 채 수배 전단 창을 맨 앞에 연다.</summary>
        public void OpenWanted()
        {
            ShowWindow(_wanted.Window, _textWanted.GetLocalizedString());
        }

        /// <summary>내 문서에 놓을 파일을 순서대로 반환한다. 접수기록을 보내는 날이면 인계 뒤부터 맨 앞에 넣는다.</summary>
        private List<CaseFile> Files()
        {
            List<CaseFile> files = _messenger.ReceivedDocuments();
            if (_handover.ProfileReceived && _reader.Today.SendsProfile) files.Insert(0, Profile);
            if (FoundationJournal.Available(Day) > 0) files.Add(new CaseFile(Day, CaseFile.JOURNAL, false));
            return files;
        }

        /// <summary>내 문서가 열려 있으면 이번 플레이에서 수신이 끝난 파일 가운데 함께 쓰는 문서와 지금 보는 눈의 것만 단추에 표시한다.</summary>
        internal void RefreshReceived()
        {
            if (_exit != null || _showingShiftLog) return;
            bool visible = _documentWindow.IsOpen && _keys[_documentIndex] == "case.files";
            List<CaseFile> files = Files();
            for (int i = 0; i < _fileButtons.Length; i++)
            {
                bool show = visible && i < files.Count;
                _fileButtons[i].gameObject.SetActive(show);
                if (show) _fileLabels[i].text = files[i].Name;
            }
        }

        /// <summary>첨부나 사건 기록에서 누른 file을 맨 앞에 연다. 현재 사건의 신원 단서면 실종자 조회 창도 함께 보여 준다.</summary>
        internal void OpenReceived(CaseFile file)
        {
            if (CanCompareIdentity(file))
            {
                ShowIdentity();
                OpenIdentityReference(file, true);
                return;
            }
            if (file.Id == CaseFile.WANTED) OpenWanted();
            else if (file.Id == CaseFile.BELONGINGS) OpenBelongings(file);
            else OpenNotepad(file);
        }

        /// <summary>file을 맡은 소지품 창을 우선 사용하고 표시한 창을 반환한다.</summary>
        private DesktopWindow OpenBelongings(CaseFile file)
        {
            BelongingsWindow belongings = _belongings.FirstOrDefault(item => item.Case == file.Case)
                ?? _belongings.FirstOrDefault(item => item.Case == null) ?? _belongings.OrderBy(item => Depth(item.Window)).First();
            belongings.Show(file);
            ShowWindow(belongings.Window, file.ShortName);
            return belongings.Window;
        }

        /// <summary>수신 문서 file을 표시한 창을 반환한다. 이미 열린 문서는 스크롤 위치를 유지하고 빈 창이 없으면 가장 뒤의 창을 쓴다.</summary>
        private DesktopWindow OpenNotepad(CaseFile file)
        {
            CaseNotepad pad = _notepads.FirstOrDefault(item => item.Window.IsOpen && item.File.Same(file));
            bool reopen = pad != null;
            // 닫은 문서는 바꾼 창 크기가 남도록 열었던 창에서 다시 열고, 새 문서는 아직 쓰지 않은 창부터 쓴다.
            pad ??= _notepads.FirstOrDefault(item => !item.Window.IsOpen && item.File.Same(file))
                ?? _notepads.OrderBy(item => Depth(item.Window)).ThenBy(item => item.File.Id != null).First();
            // 수신 문서 창도 열 때 따로 소리를 내지 않는다. 누르는 소리는 단추 소리가 낸다.
            ShowWindow(pad.Window, file.ShortName);
            if (!reopen) ReadFile(pad, file);
            return pad.Window;
        }

        /// <summary>메모장 pad에 file을 표시하고 확인된 접수기록에만 이름을 덧붙인다.</summary>
        private void ReadFile(CaseNotepad pad, CaseFile file)
        {
            string suffix = "";
            if (file.Id == CaseFile.PROFILE && _identity.Confirmed)
                suffix = "\n\n" + string.Format(_textIdentityRecord.GetLocalizedString(), _identity.OwnerName);
            pad.Read(file, suffix);
        }

        /// <summary>문서 식별자 key로 그날의 공용 문서를 찾아 반환한다.</summary>
        private CaseDay.Document DocumentFor(string key) => _reader.Today.DocumentOf(key);

        /// <summary>창 window가 놓인 순서를 반환한다. 닫힌 창이 가장 작고, 최소화한 창, 뒤에 있는 창, 앞에 있는 창 순서로 커진다.</summary>
        private int Depth(DesktopWindow window) => window.IsOpen ? _shown.IndexOf(window) : -2;

        /// <summary>컴퓨터에서 window를 맨 앞에 열고 작업 표시줄에 title을 적는다. 먼저 연 창은 뒤에 남긴다.</summary>
        private void ShowWindow(DesktopWindow window, string title)
        {
            EnterComputer();
            HideMenu();
            if (window == _mapWindow && Day.Identity.IsFacility) _alert.Hide();
            window.Open(title);
            Raise(window);
        }

        /// <summary>오늘 맡은 눈 가운데 번호 index의 수정체 파일을 연다. 보던 눈과 다르면 그 눈으로 바꾸고, 바꿀 수 없을 때는 열지 않는다. 인계 중이면 인계를 마치고 연다.</summary>
        internal void OpenLens(int index)
        {
            if (!_reader.ChooseCase(index)) return;
            if (_handover.Pending) OpenScope();
            else Open(-1);
        }

        /// <summary>번호 index의 문서를 표시한다. 음수이면 수정체 파일을 여는 것이라 판독할 판이 남았으면 렌즈로, 다 풀었으면 사진 창으로 간다.</summary>
        public void Open(int index)
        {
            if (index < 0)
            {
                if (_handover.Pending) OpenMessenger();
                else if (_reader.Reading || !_reader.HasPlates) OpenPhotos();
                else OpenScope();
                return;
            }
            string key = _keys[index];
            if (key == MAIL)
            {
                ShowWindow(_mail.Window, DocumentFor(key).Title.GetLocalizedString());
                _mail.Read();
                return;
            }
            _showingShiftLog = false;
            _documentIndex = index;
            ShowWindow(_documentWindow, DocumentFor(key).Title.GetLocalizedString());
            WriteDocument(key);
        }

        /// <summary>강연수가 보낸 현재 사건의 접수기록을 독립된 메모장으로 연다.</summary>
        internal void OpenProfile() => OpenNotepad(Profile);

        /// <summary>인계, 눈 전환, 신원 확정에 맞춰 열린 파일 목록과 접수기록을 갱신한다.</summary>
        internal void UpdateDocument()
        {
            RefreshClock();
            if (IsFront(_identityWindow) && _identityDay != null && _identityDay != Day)
            {
                // 검안서를 닫거나 최소화했다면 눈을 바꿔도 다시 꺼내지 않는다.
                bool following = _notepads.Any(pad => pad.Window.IsShown && pad.File.Id == CaseFile.AUTOPSY && pad.File.Case == _identityDay);
                _identityDay = following ? Day : null;
                if (following && _messenger.AutopsyReceived)
                    IdentityFileReceived(_messenger.ReceivedDocuments().First(file => file.Id == CaseFile.AUTOPSY));
            }
            if (_exit == null && !_showingShiftLog && _documentWindow.IsOpen && _keys[_documentIndex] == "case.files") WriteDocument("case.files");
            foreach (CaseNotepad pad in _notepads)
                if (pad.Window.IsOpen && pad.File.Id == CaseFile.PROFILE) ReadFile(pad, Profile);
        }

        /// <summary>문서 key의 제목과 본문을 표시하고 접수기록이 들어온 내 문서에는 파일 목록을 표시한다.</summary>
        private void WriteDocument(string key)
        {
            if (_exit != null) return;
            RefreshReceived();
            CaseDay.Document document = DocumentFor(key);
            _title.text = document.Title.GetLocalizedString();
            bool hasFiles = _handover.ProfileReceived || FoundationJournal.Available(Day) > 0;
            _body.text = key == "case.files" && hasFiles ? "" : _reader.Today.Text(document.Body);
        }

        /// <summary>맨 앞 창을 진행 상태 그대로 작업 표시줄로 내린다.</summary>
        public void MinimizeWindow() => Hide(Front, false);

        /// <summary>맨 앞 창과 그 작업 단추만 닫고 다른 창과 바탕 화면은 유지한다.</summary>
        public void CloseWindow()
        {
            // 창을 열고 닫을 때는 따로 소리를 내지 않는다. 누르는 소리는 단추마다 붙은 단추 소리가 낸다.
            Hide(Front, true);
        }

        /// <summary>시신을 찾아 대조가 끝난 수사 사진 창과 수사 지도 창을 작업 단추까지 소리 없이 닫는다. 최소화한 창도 닫고 보던 자리는 남긴다.</summary>
        internal void CloseEvidence()
        {
            _reader.HideFiles(true);
            if (_photoWindow.IsOpen) Hide(_photoWindow, true);
            if (_mapWindow.IsOpen) Hide(_mapWindow, true);
        }

        /// <summary>전환 화면 transition으로 제출 결과 result를 보여 주고 판정에 맞는 후속 처리를 시작한다.</summary>
        internal void CompleteIdentity(DayTransition transition, IdentityWindow.Result result)
        {
            StartCoroutine(CloseIdentityAfterResult(transition, result));
        }

        /// <summary>transition이 result를 보여 준 뒤 불일치이면 조회로 돌아가고, 일치하면 확인이 끝난 사건의 대조 자료를 닫는다.</summary>
        private IEnumerator CloseIdentityAfterResult(DayTransition transition, IdentityWindow.Result result)
        {
            _identityWindow.SetFront(false);
            yield return transition.Confirm(result, _identityResultSeconds);
            MarkFront();
            if (!result.Matched)
            {
                _identity.FinishRejection();
                yield break;
            }

            CaseDay day = result.Day;
            bool allConfirmed = result.AllConfirmed;
            foreach (CaseNotepad pad in _notepads)
                if (pad.Window.IsOpen && pad.File.Id == CaseFile.AUTOPSY && (allConfirmed || pad.File.Case == day))
                    Hide(pad.Window, true);

            foreach (BelongingsWindow items in _belongings)
                if (items.Window.IsOpen && (allConfirmed || (!_reader.SharedMap && items.Case == day)))
                    Hide(items.Window, true);

            if (!allConfirmed) yield break;
            if (_identityWindow.IsOpen) Hide(_identityWindow, true);
            if (day.Identity.IsFacility)
            {
                _messenger.ReceiveDutyLog(day);
                OpenFoundationRecord(day.Number);
                yield return _exit.ReconstructIncident(day);
                if (day.Number == "F-04")
                {
                    yield return _exit.Run(_chart, day, _reader.ClockOf(day));
                    transition.Begin(returnToTitle: true);
                    yield break;
                }
                Hide(_documentWindow, true);
                yield return _chart.Reveal(day);
            }
            _messenger.OfferWanted();
            _identity.TryFinishDay();
        }

        /// <summary>title 제목의 기록 창을 작업 영역 가운데 열고 조사와 퇴실에 쓰는 창에만 입력을 허용한다.</summary>
        private void OpenFoundationRecord(string title)
        {
            foreach (DesktopWindow window in _shown.ToArray())
                if (window != _documentWindow) Hide(window, true);
            var view = new FoundationJournalView(_body, _belongings[0].Picture, _notepads[0].Document, _corridorShader,
                _terminal.GetComponentInChildren<FacilityAtlas>(true));
            _exit = new FoundationExit(_title, _body, _fileButtons, _fileLabels, view, _reader.DaysSoFar.ToArray(), _exitTiming, ShowEscapeNotes);
            _alert.Hide();
            _title.GetComponent<LocalizeStringEvent>().enabled = false;
            ShowWindow(_documentWindow, title);
            _documentWindow.RestoreSize();
            DesktopResizer resizer = _documentWindow.GetComponentInChildren<DesktopResizer>(true);
            resizer.PlaceDialog(_recordSize);
            resizer.gameObject.SetActive(false);
            _documentWindow.GetComponentInChildren<DesktopTitleBar>(true).enabled = false;
            foreach (Button button in _documentWindow.GetComponentsInChildren<Button>(true)) button.gameObject.SetActive(false);
            // 다음 장면으로 넘어갈 때까지 창 바깥에 드러나는 아이콘과 기존 창이 클릭을 받지 않게 한다.
            foreach (Graphic graphic in _terminal.GetComponentsInChildren<Graphic>(true))
                if (!graphic.transform.IsChildOf(_documentWindow.transform) && !graphic.transform.IsChildOf(_chart.transform)
                    && !graphic.transform.IsChildOf(_notepads[1].Window.transform))
                    graphic.raycastTarget = false;
        }

        /// <summary>탈출 시작 시 기록 창 왼쪽에 별도 수첩을 열고, 메모나 언어가 바뀌면 현재 사건의 자료를 갱신한다.</summary>
        private void ShowEscapeNotes()
        {
            var file = new CaseFile(Day, CaseFile.JOURNAL, false);
            if (_escapeNotes == null)
            {
                // 첫 메모장의 본문은 오른쪽 창에서 사진과 함께 사용한다.
                _escapeNotes = _notepads[1];
                DesktopWindow notes = _escapeNotes.Window;
                ShowWindow(notes, file.ShortName);
                notes.RestoreSize();
                DesktopTitleBar bar = notes.GetComponentInChildren<DesktopTitleBar>(true);
                bar.enabled = false;
                foreach (Button button in bar.GetComponentsInChildren<Button>(true)) button.gameObject.SetActive(false);
                DesktopResizer left = notes.GetComponentInChildren<DesktopResizer>(true);
                DesktopResizer right = _documentWindow.GetComponentInChildren<DesktopResizer>(true);
                left.PlaceBeside(right, _escapeNotesWidth, _recordSize);
                left.gameObject.SetActive(false);
                Raise(_documentWindow);
            }
            _escapeNotes.Read(file, "", _exit.NoteIndex);
        }

        /// <summary>창 window를 화면에서 내리고 그다음 창을 맨 앞으로 삼는다. close가 참이면 작업 단추도 없앤다.</summary>
        private void Hide(DesktopWindow window, bool close)
        {
            HideMenu();
            if (close)
            {
                if (window == _documentWindow) _showingShiftLog = false;
                _minimizedTogether.Remove(window);
                window.Close();
                if (IsEvidence(window) && !_photoWindow.IsOpen && !_mapWindow.IsOpen)
                    _reader.HideFiles();
            }
            else window.Minimize();
            _shown.Remove(window);
            MarkFront();
        }

        /// <summary>열어 둔 창을 그대로 둔 채 책상으로 돌아간다.</summary>
        public void Close()
        {
            LeaveFiles();
            _station.Resume();
        }

        /// <summary>인계가 남아 있으면 메신저를 앞으로 가져오고 수정체 파일을 받은 뒤라면 인계를 마치며 연다. 아니면 열람을 멈추고 판독 렌즈로 간다. 입력값은 없다.</summary>
        internal void OpenScope()
        {
            if (_showingShiftLog) Hide(_documentWindow, true);
            if (_handover.Pending)
            {
                // 인계는 메신저 창이 열려 있어야 진행된다. 인계를 마치면 이 메서드가 다시 불려 렌즈로 간다.
                OpenMessenger();
                if (_handover.LensReady) _handover.Advance();
                return;
            }
            CloseMessengerForInvestigation();
            LeaveFiles();
            _station.Resume(openScope: true);
        }

        /// <summary>책상의 조작이 막히지 않게 메뉴를 닫고 사진 창의 열람을 멈춘다. 보던 자리는 사진 창이 기억한다.</summary>
        private void LeaveFiles()
        {
            _closedFrame = Time.frameCount;
            HideMenu();
            _reader.HideFiles();
        }

        /// <summary>컴퓨터 화면의 단추가 눌릴 때 프로그램이 내는 단추 소리를 낸다. 입력값은 없으며 소리만 낸다.</summary>
        private void PlayClick()
        {
            if (_exit == null) GameSound.Play(SoundCue.DeskClick);
        }
    }
}
