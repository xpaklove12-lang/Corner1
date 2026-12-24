using System.Collections.Generic;
using System.Linq;
using System;

using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    [DefaultExecutionOrder(-50)]
    public sealed class CaseDesktop : MonoBehaviour
    {
        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _clockFormat;
        [SerializeField] private LocalizedString _textNet;
        [SerializeField] private LocalizedString _textPhotos;
        [SerializeField] private LocalizedString _textIdentity;
        [SerializeField] private LocalizedString _textIdentityRecord;
        [SerializeField] private LocalizedString _textOpen;

        [Header("바탕 화면")]
        [SerializeField] private GameObject _terminal;
        [SerializeField] private GameObject _menu;
        [SerializeField] private TMP_Text _clock;
        [SerializeField] private TMP_Text _monitorClock;
        [SerializeField] private MessageAlert _alert;

        [Header("창")]
        [SerializeField] private CaseHandover _handover;
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private IdentityWindow _identity;
        [SerializeField] private DesktopWindow _messengerWindow;
        [SerializeField] private DesktopWindow _photoWindow;
        [SerializeField] private DesktopWindow _identityWindow;
        [SerializeField] private DesktopWindow _documentWindow;
        [Tooltip("소지품 창. 눈이 여럿인 날에는 사건마다 하나씩 쓴다")]
        [SerializeField] private BelongingsWindow[] _belongings;

        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private GameObject _openEvidence;
        [SerializeField] private TMP_Text _openLabel;
        [SerializeField] private OptographerStation _station;
        [SerializeField] private string[] _keys;
        [Header("수신 문서")]
        [SerializeField] private CaseNotepad[] _notepads;
        [SerializeField] private Button[] _receivedButtons;
        [SerializeField] private TMP_Text[] _receivedLabels;
        private readonly List<DesktopWindow> _windows = new List<DesktopWindow>();
        // 화면에 보이는 창을 뒤에서 앞 순서로 담는다.
        private readonly List<DesktopWindow> _shown = new List<DesktopWindow>();
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private int _documentIndex;
        private int _minute = -1;
        private int _closedFrame = -1;
        private int _openedFrame = -1;

        internal MessageAlert Alert => _alert;
        internal CaseDay Day => _reader.Day;
        internal bool AtDesk => !_station.DesktopReady && _closedFrame != Time.frameCount;
        internal bool AwaitingHandover => _handover.Pending;
        internal bool ViewingPhotos => IsFront(_photoWindow);
        internal bool ViewingMessenger => IsFront(_messengerWindow);
        private DesktopWindow Front => _shown.Count > 0 ? _shown[^1] : null;

        void Awake()
        {
            _windows.AddRange(new[] { _messengerWindow, _photoWindow, _identityWindow, _documentWindow });
            _windows.AddRange(_belongings.Select(belongings => belongings.Window));
            foreach (CaseNotepad pad in _notepads)
            {
                pad.Bind(this);
                _windows.Add(pad.Window);
            }
            for (int i = 0; i < _receivedButtons.Length; i++)
            {
                int slot = i;
                _receivedButtons[i].onClick.AddListener(() => OpenReceived(_messenger.ReceivedDocuments()[slot]));
            }
            foreach (DesktopWindow window in _windows) window.TaskPressed += SelectTask;
        }

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshDesktopLabels;
        }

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

        void Start()
        {
            // 컴퓨터 화면의 모든 단추는 눌릴 때 프로그램의 단추 소리를 낸다. 전용 소리가 있는 단추는 소리 설정에서 단추 소리를 끊는다.
            foreach (Button button in _terminal.GetComponentsInChildren<Button>(true)) button.onClick.AddListener(PlayClick);
            _messengerWindow.Open(_textNet.GetLocalizedString());
            _handover.Prepare();
            Raise(_messengerWindow);
            RefreshDesktopLabels();
        }

        void Update()
        {
            if (OptionsWindow.BlocksInput) return;
            _handover.TickTransfer();
            _messenger.TickTransfer();
            if (_minute != DateTime.Now.Minute) RefreshClock();
            if (!_station.DesktopReady) return;
            _alert.Tick();
            RaisePressed();
            if (_messenger.InBriefing) return;
            if (_openedFrame == Time.frameCount) return;
            if (GameInputManager.EscapePressed || (Front == _photoWindow && GameInputManager.TogglePhotosPressed))
            {
                if (GameInputManager.EscapePressed) OptionsWindow.ConsumeEscape();
                if (_menu.activeSelf) _menu.SetActive(false);
                else if (_notepads.Any(pad => pad.Window == Front)) CloseWindow();
                else Close();
                return;
            }
            if (_menu.activeSelf) return;
            if (Front == _messengerWindow && _handover.Pending) _handover.HandleInput();
            else if (Front == _messengerWindow)
            {
                if (GameInputManager.TryConsumeConfirm())
                    _messenger.RevealIncoming();
            }
            else if ((Front == null || Front == _documentWindow) && GameInputManager.TryConsumeConfirm()) Open(-1);
        }

        /// <summary>
        /// 현재 언어와 열린 창 정보를 사용해 시계, 작업 단추와 문서를 갱신한다.
        /// Loc.Current를 사용하며, 바탕 화면과 모니터 안의 시계를 갱신한다.
        /// </summary>
        private void RefreshDesktopLabels()
        {
            RefreshClock();
            _messengerWindow.RefreshTitle(_textNet.GetLocalizedString());
            _photoWindow.RefreshTitle(_textPhotos.GetLocalizedString());
            _identityWindow.RefreshTitle(_textIdentity.GetLocalizedString());
            if (_documentWindow.IsOpen)
            {
                string key = _keys[_documentIndex];
                _documentWindow.RefreshTitle(DocumentFor(key).Title.GetLocalizedString());
                WriteDocument(key == "case.files" && _handover.ProfileReceived ? "case.profile" : key);
            }
            foreach (CaseNotepad pad in _notepads)
                if (pad.Window.IsOpen) pad.RefreshLanguage();
        }

        /// <summary>
        /// 컴퓨터 시계를 현재 Locale의 시간 표기로 갱신한다.
        /// OS 시간을 사용하며, 바탕 화면과 모니터 안의 시계 글을 바꾼다.
        /// </summary>
        private void RefreshClock()
        {
            DateTime time = DateTime.Now;
            _minute = time.Minute;
            string clock = time.ToString(_clockFormat.GetLocalizedString(), System.Globalization.CultureInfo.GetCultureInfo(Loc.Current));
            _clock.text = clock;
            _monitorClock.text = clock;
        }

        /// <summary>CRT 앞에 도착하면 바탕 화면 입력을 열고 진행 중인 인계 또는 판독 창을 표시한다.</summary>
        public void OpenMonitor()
        {
            if (!AtDesk) return;
            _openedFrame = Time.frameCount;
            if (_handover.Pending) OpenMessenger();
            else if (_reader.Reading) OpenPhotos();
            else EnterComputer();
        }

        /// <summary>책상에서 컴퓨터로 들어온다. 열어 둔 창을 그대로 보여 주고 사진 창은 보던 기록으로 되돌린다.</summary>
        private void EnterComputer()
        {
            if (_station.DesktopReady) return;
            _station.UseComputer();
            if (_photoWindow.IsShown) _reader.ShowFiles();
        }

        /// <summary>창 window가 메뉴에 가리지 않고 화면의 맨 앞에 있으면 참을 반환한다.</summary>
        private bool IsFront(DesktopWindow window) => _station.DesktopReady && Front == window && !_menu.activeSelf;

        /// <summary>마우스 왼쪽 단추를 누르면 클릭 소리를 내고 누른 자리의 맨 위에 있는 창을 앞으로 가져온다.</summary>
        private void RaisePressed()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            // 컴퓨터 화면을 보는 동안 마우스 왼쪽 단추를 누를 때마다 실제 마우스 클릭 소리를 낸다.
            GameSound.Play(SoundCue.DeskMouse);
            RaiseAt(mouse.position.ReadValue());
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

        /// <summary>창 window를 다른 창 위로 옮긴다. 시작 메뉴와 새 연락 알림은 언제나 창보다 위에 둔다.</summary>
        private void Raise(DesktopWindow window)
        {
            _shown.Remove(window);
            _shown.Add(window);
            window.transform.SetAsLastSibling();
            _menu.transform.SetAsLastSibling();
            _alert.transform.SetAsLastSibling();
            MarkFront();
        }

        /// <summary>맨 앞 창만 제목 줄과 작업 단추를 강조한다. 누른 단추가 Enter나 Space에 다시 눌리지 않게 선택을 푼다.</summary>
        private void MarkFront()
        {
            foreach (DesktopWindow window in _windows) window.SetFront(window == Front);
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
            if (window == _photoWindow) _reader.ShowFiles();
        }

        /// <summary>시작 단추를 누르면 현재 메뉴의 표시 상태를 뒤집는다.</summary>
        public void ToggleMenu() => _menu.SetActive(!_menu.activeSelf);

        /// <summary>바탕 화면을 누르면 시작 메뉴를 감춘다.</summary>
        public void HideMenu() => _menu.SetActive(false);

        /// <summary>내부망 아이콘을 누르면 마지막 대화를 맨 앞에 보여 준다.</summary>
        public void OpenMessenger()
        {
            if (_handover.Pending) _handover.Connect();
            // 메신저 창이 뜨는 소리를 낸다.
            GameSound.Play(SoundCue.DeskWindowOpen);
            ShowWindow(_messengerWindow, _textNet.GetLocalizedString());
        }

        /// <summary>파견을 확정한 구역 district를 게임 속 현장 수사팀 대화에 전달한다.</summary>
        internal void Dispatch(string district)
        {
            OpenMessenger();
            _messenger.BeginReport(district);
        }

        /// <summary>수신 사진과 보관한 사진을 같은 열람 창으로 열고 파일 목록을 준비한다.</summary>
        public void OpenPhotos()
        {
            // 수사 사진 창이 뜨는 소리를 낸다.
            GameSound.Play(SoundCue.DeskWindowOpen);
            ShowWindow(_photoWindow, _textPhotos.GetLocalizedString());
            _reader.ShowFiles();
        }

        /// <summary>신원 확인 아이콘을 누르면 인계 진행 여부와 관계없이 신원 확인 창을 맨 앞에 연다.</summary>
        public void OpenIdentity()
        {
            // 신원 확인 창이 뜨는 소리를 낸다.
            GameSound.Play(SoundCue.DeskWindowOpen);
            ShowWindow(_identityWindow, _textIdentity.GetLocalizedString());
        }

        /// <summary>내 문서가 열려 있으면 이번 플레이에서 수신이 끝난 파일 가운데 함께 쓰는 문서와 지금 보는 눈의 것만 단추에 표시한다.</summary>
        internal void RefreshReceived()
        {
            bool visible = _documentWindow.IsOpen && _keys[_documentIndex] == "case.files";
            List<CaseFile> files = _messenger.ReceivedDocuments();
            for (int i = 0; i < _receivedButtons.Length; i++)
            {
                bool show = visible && i < files.Count;
                _receivedButtons[i].gameObject.SetActive(show);
                if (show) _receivedLabels[i].text = files[i].Name;
            }
        }

        /// <summary>받은 파일 file이 소지품이면 그 사건의 소지품 창을, 문서이면 메모장을 연다.</summary>
        internal void OpenReceived(CaseFile file)
        {
            if (file.Id != CaseFile.BELONGINGS)
            {
                OpenNotepad(file);
                return;
            }
            GameSound.Play(SoundCue.DeskDocOpen);
            BelongingsWindow belongings = _belongings.FirstOrDefault(item => item.Case == file.Case)
                ?? _belongings.FirstOrDefault(item => item.Case == null) ?? _belongings.OrderBy(item => Depth(item.Window)).First();
            belongings.Show(file);
            ShowWindow(belongings.Window, file.ShortName);
        }

        /// <summary>수신 문서 file을 별도 창에 열고 이미 열린 문서는 읽던 쪽을 유지한 채 앞으로 가져온다. 빈 창이 없으면 가장 뒤의 창을 쓴다.</summary>
        private void OpenNotepad(CaseFile file)
        {
            CaseNotepad pad = _notepads.FirstOrDefault(item => item.Window.IsOpen && item.File.Same(file));
            bool reopen = pad != null;
            pad ??= _notepads.OrderBy(item => Depth(item.Window)).First();
            GameSound.Play(SoundCue.DeskDocOpen);
            ShowWindow(pad.Window, file.ShortName);
            if (!reopen) pad.Read(file);
            _messenger.NoteOpened(file);
        }

        /// <summary>문서 식별자 key의 글을 반환한다. 접수 기록은 지금 보는 눈의 것을, 우편과 컴퓨터 정보는 그날의 눈이 함께 쓰는 것을 고른다.</summary>
        private CaseDay.Document DocumentFor(string key) => (key == "case.profile" ? Day : _reader.Today).DocumentOf(key);

        /// <summary>창 window가 놓인 순서를 반환한다. 닫힌 창이 가장 작고, 최소화한 창, 뒤에 있는 창, 앞에 있는 창 순서로 커진다.</summary>
        private int Depth(DesktopWindow window) => window.IsOpen ? _shown.IndexOf(window) : -2;

        /// <summary>컴퓨터에서 window를 맨 앞에 열고 작업 표시줄에 title을 적는다. 먼저 연 창은 뒤에 남긴다.</summary>
        private void ShowWindow(DesktopWindow window, string title)
        {
            EnterComputer();
            HideMenu();
            window.Open(title);
            Raise(window);
        }

        /// <summary>번호 index의 문서를 표시하며 음수이면 증거 분석 창을 열고 작업 표시줄을 갱신한다.</summary>
        public void Open(int index)
        {
            if (index < 0)
            {
                if (_handover.Pending) OpenMessenger();
                else if (_reader.Reading) OpenPhotos();
                else
                {
                    LeaveFiles();
                    _station.Resume(openScope: true);
                }
                return;
            }
            _documentIndex = index;
            string key = _keys[index];
            if (key == "case.files" && _handover.ProfileReceived) key = "case.profile";
            // 여는 것에 맞는 소리를 낸다. 휴지통, 편지함, 문서, 드라이브가 서로 다르다.
            GameSound.Play(OpenCue(key));
            ShowWindow(_documentWindow, DocumentFor(_keys[index]).Title.GetLocalizedString());
            WriteDocument(key);
        }

        /// <summary>내 문서의 등록 위치를 찾아 강연수가 보낸 사건 기록을 연다.</summary>
        internal void OpenProfile() => Open(Array.IndexOf(_keys, "case.files"));

        /// <summary>신원을 확정했을 때 이미 열려 있는 문서에 그 결과를 바로 적는다.</summary>
        internal void UpdateDocument()
        {
            if (_documentWindow.IsOpen && _keys[_documentIndex] == "case.files") WriteDocument("case.profile");
        }

        /// <summary>문서 key의 제목과 본문을 기록 열람 창에 적는다. 피해자 기록에는 확정한 신원을 덧붙인다.</summary>
        private void WriteDocument(string key)
        {
            RefreshReceived();
            CaseDay.Document document = DocumentFor(key);
            _title.text = document.Title.GetLocalizedString();
            _body.text = document.Body.GetLocalizedString();
            if (key == "case.profile" && _identity.Confirmed)
                _body.text += "\n\n" + string.Format(_textIdentityRecord.GetLocalizedString(), _identity.OwnerName);
            _openLabel.text = (_handover.Pending ? _textNet : _textOpen).GetLocalizedString();
            _openEvidence.SetActive(key == "case.mail" || key == "case.profile" || key == "case.computer");
        }

        /// <summary>맨 앞 창을 진행 상태 그대로 작업 표시줄로 내린다.</summary>
        public void MinimizeWindow() => Hide(Front, false);

        /// <summary>맨 앞 창과 그 작업 단추만 닫고 다른 창과 바탕 화면은 유지한다.</summary>
        public void CloseWindow()
        {
            // 창이 닫히는 소리를 낸다.
            GameSound.Play(SoundCue.DeskWindowClose);
            Hide(Front, true);
        }

        /// <summary>창 window를 화면에서 내리고 그다음 창을 맨 앞으로 삼는다. close가 참이면 작업 단추도 없앤다.</summary>
        private void Hide(DesktopWindow window, bool close)
        {
            HideMenu();
            if (close && window == _photoWindow) _reader.HideFiles();
            if (close) window.Close();
            else window.Minimize();
            _shown.Remove(window);
            MarkFront();
        }

        /// <summary>열어 둔 창을 그대로 둔 채 책상으로 돌아간다.</summary>
        public void Close()
        {
            LeaveFiles();
            _closedFrame = Time.frameCount;
            _station.Resume();
        }

        /// <summary>책상의 조작이 막히지 않게 메뉴를 닫고 사진 창의 열람을 멈춘다. 보던 자리는 사진 창이 기억한다.</summary>
        private void LeaveFiles()
        {
            HideMenu();
            _reader.HideFiles();
        }

        /// <summary>컴퓨터 화면의 단추가 눌릴 때 프로그램이 내는 단추 소리를 낸다. 입력값은 없으며 소리만 낸다.</summary>
        private void PlayClick() => GameSound.Play(SoundCue.DeskClick);

        /// <summary>바탕 화면에서 여는 항목에 맞는 소리 신호를 고른다. 항목의 글 키 key를 사용하며, 낼 신호를 반환한다.</summary>
        private static SoundCue OpenCue(string key)
        {
            if (key == "case.bin") return SoundCue.DeskBinOpen;
            if (key == "case.mail") return SoundCue.DeskMailOpen;
            if (key == "case.files" || key == "case.profile") return SoundCue.DeskDocOpen;
            return SoundCue.DeskDriveOpen;
        }
    }
}
