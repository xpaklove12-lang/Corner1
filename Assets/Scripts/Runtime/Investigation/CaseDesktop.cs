using System;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    [DefaultExecutionOrder(-50)]
    public sealed class CaseDesktop : MonoBehaviour
    {
        [Header("바탕 화면")]
        [SerializeField] private GameObject _terminal;
        [SerializeField] private GameObject _menu;
        [SerializeField] private GameObject _task;
        [SerializeField] private TMP_Text _taskName;
        [SerializeField] private Image _taskIcon;
        [SerializeField] private Sprite _photoIcon;
        [SerializeField] private Sprite _messageIcon;
        [SerializeField] private Sprite _documentIcon;
        [SerializeField] private Sprite _identityIcon;
        [SerializeField] private TMP_Text _clock;
        [SerializeField] private TMP_Text _monitorClock;

        [Header("창")]
        [SerializeField] private CaseHandover _handover;
        [SerializeField] private CaseMessenger _messenger;
        [SerializeField] private EvidenceReader _reader;
        [SerializeField] private GameObject _photos;
        [SerializeField] private IdentityWindow _identity;
        [SerializeField] private GameObject _document;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private GameObject _openEvidence;
        [SerializeField] private TMP_Text _openLabel;
        [SerializeField] private OptographerStation _station;
        [SerializeField] private string[] _keys;
        private GameObject _current;
        private int _minute = -1;
        private int _closedFrame = -1;
        private int _openedFrame = -1;

        internal bool AtDesk => !_terminal.activeSelf && _closedFrame != Time.frameCount;
        internal bool AwaitingHandover => _handover.Pending;
        internal bool ViewingPhotos => _photos.activeInHierarchy && !_menu.activeSelf;

        void Start()
        {
            _handover.Prepare();
        }

        void Update()
        {
            if (OptionsWindow.BlocksInput) return;
            _handover.TickTransfer();
            _messenger.TickTransfer();
            DateTime time = DateTime.Now;
            if (_minute != time.Minute)
            {
                _clock.text = time.ToString("tt h:mm", System.Globalization.CultureInfo.GetCultureInfo("ko-KR"));
                _monitorClock.text = _clock.text;
                _minute = time.Minute;
            }
            if (!_terminal.activeSelf || _messenger.InBriefing) return;
            Keyboard kb = Keyboard.current;
            if (kb == null || _openedFrame == Time.frameCount) return;
            if (kb.escapeKey.wasPressedThisFrame || (_current == _photos && kb.tabKey.wasPressedThisFrame))
            {
                if (kb.escapeKey.wasPressedThisFrame) OptionsWindow.ConsumeEscape();
                if (_menu.activeSelf) _menu.SetActive(false);
                else if (_messenger.gameObject.activeSelf && _messenger.Dismiss()) return;
                else Close();
                return;
            }
            if (_menu.activeSelf) return;
            if (_handover.isActiveAndEnabled) _handover.HandleInput(kb);
            else if (_messenger.isActiveAndEnabled)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                    _messenger.RevealIncoming();
            }
            else if (kb.enterKey.wasPressedThisFrame && _current != _photos && _current != _identity.gameObject) Open(-1);
        }

        /// <summary>모니터를 누르면 전체 화면 바탕을 열고 진행 중인 인계 또는 판독이 있으면 해당 창을 표시한다.</summary>
        public void OpenMonitor()
        {
            if (!AtDesk) return;
            _openedFrame = Time.frameCount;
            if (_handover.Pending) OpenMessenger();
            else if (_reader.Reading) OpenPhotos();
            else _station.UseComputer();
        }

        /// <summary>시작 단추를 누르면 현재 메뉴의 표시 상태를 뒤집는다.</summary>
        public void ToggleMenu() => _menu.SetActive(!_menu.activeSelf);

        /// <summary>바탕 화면을 누르면 시작 메뉴를 감춘다.</summary>
        public void HideMenu() => _menu.SetActive(false);

        /// <summary>내부망 아이콘을 누르면 기존 창을 닫고 마지막 대화와 작업 표시줄을 복원한다.</summary>
        public void OpenMessenger()
        {
            GameObject chat = _handover.Pending ? _handover.gameObject : _messenger.gameObject;
            if (_handover.Pending) _handover.Connect();
            ShowWindow(chat, Strings.Get("case.net"), _messageIcon);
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
            if (_handover.Pending)
            {
                OpenMessenger();
                return;
            }
            ShowWindow(_photos, Strings.Get("case.photos"), _photoIcon);
            _reader.ShowFiles();
        }

        /// <summary>신원 확인 아이콘을 누르면 실종자 명단과 단서를 대조하는 창을 연다. 인계 중이면 메신저를 연다.</summary>
        public void OpenIdentity()
        {
            if (_handover.Pending)
            {
                OpenMessenger();
                return;
            }
            ShowWindow(_identity.gameObject, Strings.Get("case.identity"), _identityIcon);
        }

        /// <summary>컴퓨터에서 window를 활성화하고 title과 icon을 공통 작업 표시줄에 표시한다.</summary>
        private void ShowWindow(GameObject window, string title, Sprite icon)
        {
            _station.UseComputer();
            HideWindows();
            _current = window;
            _taskName.text = title;
            _taskIcon.sprite = icon;
            _task.SetActive(true);
            _current.SetActive(true);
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
                    HideWindows();
                    _station.Resume(openScope: true);
                }
                return;
            }
            string key = _keys[index];
            if (key == "case.files" && _handover.ProfileReceived) key = "case.profile";
            ShowWindow(_document, Strings.Get(key), _documentIcon);
            _title.text = _taskName.text;
            if (key == "case.profile") _taskName.text = Strings.Get("case.files");
            _body.text = Strings.Get(key + ".body");
            if (key == "case.profile" && _identity.Confirmed)
                _body.text += "\n\n" + string.Format(Strings.Get("case.identity.record"), _identity.OwnerName);
            _openLabel.text = Strings.Get(_handover.Pending ? "case.net" : "case.open");
            _openEvidence.SetActive(key == "case.mail" || key == "case.profile" || key == "case.computer");
        }

        /// <summary>작업 단추나 최소화 단추로 현재 창을 숨기거나 진행 상태 그대로 복원한다.</summary>
        public void ToggleWindow()
        {
            HideMenu();
            _current.SetActive(!_current.activeSelf);
        }

        /// <summary>현재 창과 작업 단추만 닫고 컴퓨터 바탕 화면은 유지한다.</summary>
        public void CloseWindow() => HideWindows();

        /// <summary>통신을 마치면 단말 창을 닫고 옵토그래퍼로 복귀한다.</summary>
        public void Close()
        {
            HideWindows();
            _closedFrame = Time.frameCount;
            _station.Resume();
        }

        /// <summary>현재 단말 창과 작업 단추를 숨기고 열려 있던 창 참조를 비운다.</summary>
        private void HideWindows()
        {
            HideMenu();
            _task.SetActive(false);
            if (_current == null) return;
            if (_current == _photos) _reader.HideFiles();
            _current.SetActive(false);
            _current = null;
        }
    }
}
