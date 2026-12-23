using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 터미널에 다가가서 보는 창. 대화, 지도, 명단, 기록 네 쪽이 있고, 새 대화가 없을 때 위의 탭이나 숫자 키로 바꿔 본다. 명단과 기록 쪽에는 판독기로 보낼 이름 칸이 함께 나온다. 짧은 암전 뒤에 지난 대화를 펼치고, 새 대화가 있으면 한 마디씩 이어 간다.
    /// 나디아의 말은 입력 중 표시 뒤에 말풍선으로 오고, 대답은 입력 줄에 적힌 글을 보내면 올라간다. 누르면 기다림을 건너뛴다.
    /// 새 대화를 다 읽기 전에는 닫을 수 없고, 접속이 끊기는 대화는 화면이 꺼진 채 닫히지 않는다. 휠이나 위아래 키로 지난 대화를 올려 본다.
    /// 게임 흐름이 입력을 읽기 전에 창이 열려 있다고 알리도록 먼저 돈다.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class TerminalScreen : MonoBehaviour
    {
        /// <summary>창이 지금 하는 일</summary>
        private enum Step { Closed, Opening, Waiting, Holding, Choosing, Finished, Closing, Severed, Dark }

        [Header("연결")]
        [Tooltip("창 전체. 열려 있는 동안 뒤의 화면을 누르지 못하게 막는다")]
        [SerializeField] private CanvasGroup _root;
        [Tooltip("다가가서 본 터미널. 암전이 가장 어두울 때 켜고 끈다")]
        [SerializeField] private CanvasGroup _panel;
        [Tooltip("창을 바꾸는 순간을 가리는 검은 그림. 터미널보다 앞에 둔다")]
        [SerializeField] private Image _cover;
        [Tooltip("대화 쪽에 쌓이는 말풍선들")]
        [SerializeField] private TerminalChat _chat;
        [Tooltip("대화 쪽 아래에서 대답을 보내는 줄")]
        [SerializeField] private TerminalInputBar _input;
        [Tooltip("닫을 수 있을 때 나오는 안내")]
        [SerializeField] private TMP_Text _closeHint;

        [Header("쪽")]
        [Tooltip("대화 쪽 전체")]
        [SerializeField] private CanvasGroup _talkPage;
        [Tooltip("탭들의 묶음. 새 대화를 읽거나 보고를 기다리는 동안은 흐려지고 누를 수 없다")]
        [SerializeField] private CanvasGroup _tabGroup;
        [Tooltip("대화, 지도, 명단, 기록 순서의 탭")]
        [SerializeField] private TerminalTab[] _tabs = new TerminalTab[0];
        [Tooltip("명단과 기록 쪽 아래의 이름 칸")]
        [SerializeField] private TerminalNameBar _nameBar;
        [Tooltip("지금 쪽에서 할 수 있는 조작 안내")]
        [SerializeField] private TMP_Text _hint;
        [Tooltip("판독기와 이어져 있다고 알리는 글")]
        [SerializeField] private TMP_Text _linkText;

        [Header("문구")]
        [Tooltip("닫을 수 있을 때의 안내")]
        [SerializeField, SceneText] private string _closeLabel;
        [SerializeField, SceneText] private string _linkLabel;

        [Header("시간 (초)")]
        [Tooltip("어두워졌다 밝아지는 시간")]
        [SerializeField, Min(0.05f)] private float _coverSeconds = 0.4f;
        [Tooltip("나디아가 말을 쓰는 데 글자 하나마다 더 걸리는 시간")]
        [SerializeField, Min(0f)] private float _letterSeconds = 0.045f;
        [Tooltip("앞의 말이 뜬 뒤 입력 중 표시가 나오기까지의 시간")]
        [SerializeField, Min(0f)] private float _typingDelay = 0.5f;
        [Tooltip("지울 말이 지워지기 전에 머무는 시간")]
        [SerializeField, Min(0f)] private float _eraseDelay = 1.6f;
        [Tooltip("접속이 끊겼다는 알림이 뜬 뒤 화면이 꺼지기까지의 시간")]
        [SerializeField, Min(0f)] private float _cutoffSeconds = 2.2f;
        [Tooltip("화면이 꺼진 뒤 대화가 끝났다고 알리기까지의 시간")]
        [SerializeField, Min(0f)] private float _darkSeconds = 1.6f;

        [Header("화면")]
        [Tooltip("보이지 않는 쪽의 탭 글자색")]
        [SerializeField] private Color _dimTabInk = new Color(0.55f, 0.55f, 0.55f);
        [Tooltip("탭을 누를 수 없을 때의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _lockedTabAlpha = 0.4f;

        [Header("소리")]
        [Tooltip("나디아의 말이 올 때")]
        [SerializeField] private SoundCue _messageSound = SoundCue.TextBlip;
        [Tooltip("접속이 끊겨 화면이 꺼질 때")]
        [SerializeField] private SoundCue _cutoffSound = SoundCue.DeadSwitch;

        private Step _step = Step.Closed;
        private float _time;
        private TerminalTalk _talk;
        private Action _onEvent;
        private int _line;
        private int _openFrame;
        private TerminalView _shownView;

        /// <summary>창이 열려 있거나 열리고 닫히는 중인지</summary>
        public bool IsOpen => _step != Step.Closed;

        /// <summary>창이 열려 있고 오가는 말이 없어 새 대화를 바로 이어 받을 수 있는지</summary>
        public bool CanReceive => _step == Step.Finished;

        /// <summary>지금 보이는 쪽</summary>
        public TerminalView View => _shownView;

        /// <summary>쪽을 바꾸거나 창을 닫을 수 있는지</summary>
        private bool IsFree => _step == Step.Finished && !_tabs[(int)_shownView].IsBusy;

        private TerminalLine Line => _talk.Lines[_line];

        /// <summary>지금 줄이 나디아가 입력해서 보내는 말인지</summary>
        private bool IsWritten => Line.Kind == TerminalLineKind.Message || Line.Kind == TerminalLineKind.Erased;

        /// <summary>지금 줄이 나오기까지 기다리는 시간. 나디아의 말은 길수록 오래 걸린다</summary>
        private float WaitSeconds => Line.WaitSeconds + (IsWritten ? Line.Text.Length * _letterSeconds / TextSpeed.Multiplier : 0f);

        void Awake()
        {
            _input.Sent += SendReply;
            _closeHint.text = Strings.Scene(_closeLabel);
            _closeHint.enabled = false;
            _linkText.text = Strings.Scene(_linkLabel);
            for (int i = 0; i < _tabs.Length; i++)
            {
                TerminalView view = (TerminalView)i;
                _tabs[i].Write();
                _tabs[i].Button.onClick.AddListener(() => PressTab(view));
            }
            SetShown(_root, false);
            SetShown(_panel, false);
        }

        void Start()
        {
            // 쪽들이 판독기의 눈을 읽으므로 판독기가 자리를 정한 뒤에 처음 쪽을 정한다.
            foreach (TerminalTab tab in _tabs)
                if (tab.Page != null) tab.Page.SetShown(false);
            _nameBar.SetShown(false);
        }

        void OnDisable() => ModalInput.Clear(Modal.Call);

        void Update()
        {
            foreach (TerminalTab tab in _tabs)
                if (tab.Page != null) tab.Page.AcceptsInput = tab == _tabs[(int)_shownView] && IsFree;
            _nameBar.AcceptsInput = IsFree;
            if (_step == Step.Closed) return;
            _time += Time.deltaTime;
            bool advance = AdvancePressed();
            switch (_step)
            {
                case Step.Opening:
                    if (!TickCover(true)) break;
                    if (_talk != null) BeginLine(0);
                    else Finish();
                    break;
                case Step.Waiting:
                    if (_time >= WaitSeconds || advance) EndWait();
                    else if (IsWritten && _time >= _typingDelay) _chat.SetTyping(true);
                    break;
                case Step.Holding:
                    if (_time < _eraseDelay) break;
                    _chat.EraseLast();
                    NextLine();
                    break;
                case Step.Choosing:
                    if (KeyPressed()) SendReply();
                    break;
                case Step.Finished:
                    if (!IsFree) break;
                    ReadTabKeys();
                    if (BackPressed() && (_tabs[(int)_shownView].Page == null || !_tabs[(int)_shownView].Page.TryBack())) BeginClosing();
                    break;
                case Step.Closing:
                    if (TickCover(false)) EndClosing();
                    break;
                case Step.Severed:
                    if (_time < _cutoffSeconds) break;
                    GameSound.Play(_cutoffSound);
                    SetShown(_talkPage, false);
                    _tabGroup.gameObject.SetActive(false);
                    _linkText.gameObject.SetActive(false);
                    Enter(Step.Dark);
                    break;
                case Step.Dark:
                    if (_onEvent == null || _time < _darkSeconds) break;
                    Action ended = _onEvent;
                    _onEvent = null;
                    ended();
                    break;
            }
            if (_step == Step.Closed) return;
            _closeHint.enabled = IsFree;
            _hint.enabled = IsFree;
            _tabGroup.interactable = IsFree;
            _tabGroup.alpha = IsFree ? 1f : _lockedTabAlpha;
            for (int i = 0; i < _tabs.Length; i++) _tabs[i].Paint(i == (int)_shownView, Color.white, _dimTabInk);
            // 기록 쪽은 읽는 곳이라 이름을 눌러 적었을 때만 이름 칸이 나온다.
            _nameBar.SetShown(_shownView == TerminalView.Roster || (_shownView == TerminalView.Ledger && _nameBar.Name != null));
            if (_shownView == TerminalView.Talk) _chat.ReadScroll();
        }

        /// <summary>
        /// 창을 연다. 지난 대화를 모두 쌓아 두고, 새 대화가 있으면 이어서 시작한다.
        /// past(읽은 대화들), talk(새 대화, 없으면 null), onEvent(접속이 끊긴 뒤에 부를 일, 없으면 null), view(처음 보일 쪽)를 사용하며, 보이는 쪽과 쌓인 말풍선, 창의 상태, 입력을 막는 창 목록을 바꾼다.
        /// </summary>
        public void Open(List<TerminalTalk> past, TerminalTalk talk, Action onEvent, TerminalView view)
        {
            _chat.Clear();
            foreach (TerminalTalk read in past)
            {
                _chat.BeginPart(false);
                foreach (TerminalLine line in read.Lines) AddPast(line);
            }
            SetTalk(talk, onEvent);
            ShowPage(view);
            _openFrame = Time.frameCount;
            _closeHint.enabled = false;
            SetShown(_root, true);
            ModalInput.Open(Modal.Call);
            Enter(Step.Opening);
        }

        /// <summary>
        /// 열려 있는 창에 새 대화를 이어 받는다. 다른 쪽을 보고 있었으면 대화로 바꾼다.
        /// talk(새 대화)와 onEvent(접속이 끊긴 뒤에 부를 일, 없으면 null)를 사용하며, 보이는 쪽과 창의 상태를 바꾼다.
        /// </summary>
        public void Receive(TerminalTalk talk, Action onEvent)
        {
            SetTalk(talk, onEvent);
            ShowPage(TerminalView.Talk);
            BeginLine(0);
        }

        /// <summary>
        /// 이어 갈 대화를 정하고 지난 대화와 나눈다.
        /// talk(없으면 null)와 onEvent를 사용하며, _talk, _onEvent와 쌓인 말풍선을 바꾼다.
        /// </summary>
        private void SetTalk(TerminalTalk talk, Action onEvent)
        {
            if (talk != null) _chat.BeginPart(true);
            _talk = talk;
            _onEvent = onEvent;
        }

        /// <summary>
        /// 이름을 판독기로 보내는 것처럼 다른 곳의 일로 창을 닫는다. 새 대화를 읽거나 보고를 기다리는 동안은 닫지 않는다.
        /// IsFree를 사용하며, 창의 상태를 바꾼다.
        /// </summary>
        public void Close()
        {
            if (IsFree) BeginClosing();
        }

        /// <summary>
        /// 숫자 키로 쪽을 바꾼다. 다른 창이 열려 있는 동안은 무시한다.
        /// 키보드 입력과 탭의 순서를 사용하며, 보이는 쪽을 바꾼다.
        /// </summary>
        private void ReadTabKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || ModalInput.Blocks(Modal.Encounter)) return;
            for (int i = 0; i < _tabs.Length; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame) PressTab((TerminalView)i);
        }

        /// <summary>
        /// 탭을 골라 쪽을 바꾼다. 이미 보이는 쪽이면 그대로 둔다.
        /// view(볼 쪽)를 사용하며, 보이는 쪽을 바꾼다.
        /// </summary>
        private void PressTab(TerminalView view)
        {
            if (!IsFree || view == _shownView) return;
            GameSound.Play(SoundCue.Select);
            ShowPage(view);
        }

        /// <summary>
        /// 한 쪽만 보이고, 그 쪽의 조작 안내를 쓴다.
        /// view를 사용하며, _shownView와 쪽들이 보이는지, 조작 안내 글을 바꾼다.
        /// </summary>
        private void ShowPage(TerminalView view)
        {
            _shownView = view;
            SetShown(_talkPage, view == TerminalView.Talk);
            for (int i = 0; i < _tabs.Length; i++)
                if (_tabs[i].Page != null) _tabs[i].Page.SetShown(i == (int)view);
            _hint.text = _tabs[(int)view].Hint;
        }

        /// <summary>
        /// 암전을 한 프레임 진행하고, 가장 어두울 때 터미널을 켜거나 끈다.
        /// show(켤지)와 _time, _coverSeconds를 사용하며, 암전의 진하기와 터미널이 보이는지를 바꾸고 다 밝아졌으면 true를 반환한다.
        /// </summary>
        private bool TickCover(bool show)
        {
            float part = Mathf.Clamp01(_time / _coverSeconds);
            Color color = _cover.color;
            color.a = 1f - Mathf.Abs(part * 2f - 1f);
            if (part >= 0.5f && _panel.blocksRaycasts != show)
            {
                SetShown(_panel, show);
                // 바꾸는 프레임은 완전히 검게 둔다.
                color.a = 1f;
            }
            _cover.color = color;
            return part >= 1f;
        }

        /// <summary>
        /// 대화의 한 줄을 시작한다. 줄이 남지 않았으면 대화를 끝낸다.
        /// index를 사용하며, _line과 창의 상태를 바꾼다.
        /// </summary>
        private void BeginLine(int index)
        {
            _line = index;
            if (index >= _talk.Lines.Length)
            {
                Finish();
                return;
            }
            Enter(Step.Waiting);
        }

        /// <summary>
        /// 줄 앞의 기다림을 끝내고 그 줄이 할 일을 한다. 말은 말풍선으로 띄우고, 대답은 입력 줄에 적어 두고, 접속 끊김은 알림 줄을 띄운다.
        /// 지금 줄의 종류를 사용하며, 창의 상태와 말풍선, 입력 줄을 바꾼다.
        /// </summary>
        private void EndWait()
        {
            _chat.SetTyping(false);
            switch (Line.Kind)
            {
                case TerminalLineKind.Reply:
                    _input.Write(Line.Text);
                    Enter(Step.Choosing);
                    break;
                case TerminalLineKind.Cutoff:
                    _chat.AddNotice(Line.Text);
                    _chat.SetContact(TerminalContact.Offline);
                    Enter(Step.Severed);
                    break;
                default:
                    GameSound.Play(_messageSound);
                    _chat.AddMessage(Line.Text);
                    if (Line.Kind == TerminalLineKind.Erased) Enter(Step.Holding);
                    else NextLine();
                    break;
            }
        }

        /// <summary>
        /// 입력 줄에 적힌 대답을 보낸다.
        /// 입력값은 없으며, 입력 줄과 말풍선, 창의 상태를 바꾼다.
        /// </summary>
        private void SendReply()
        {
            if (_step != Step.Choosing) return;
            GameSound.Play(SoundCue.Select);
            _input.Clear();
            _chat.AddReply(Line.Text);
            NextLine();
        }

        /// <summary>
        /// 이미 읽은 대화의 한 줄을 기다림 없이 쌓는다. 지운 말은 지운 흔적으로 남긴다.
        /// line을 사용하며, 쌓인 말풍선을 바꾼다.
        /// </summary>
        private void AddPast(TerminalLine line)
        {
            if (line.Kind == TerminalLineKind.Reply) _chat.AddReply(line.Text);
            if (line.Kind != TerminalLineKind.Message && line.Kind != TerminalLineKind.Erased) return;
            _chat.AddMessage(line.Text);
            if (line.Kind == TerminalLineKind.Erased) _chat.EraseLast();
        }

        /// <summary>
        /// 다음 줄로 넘어간다.
        /// _line을 사용하며, _line과 창의 상태를 바꾼다.
        /// </summary>
        private void NextLine() => BeginLine(_line + 1);

        /// <summary>
        /// 더 오갈 말이 없는 상태로 둔다. 이때부터 쪽을 바꾸거나 닫을 수 있다.
        /// 입력값은 없으며, 창의 상태를 바꾼다.
        /// </summary>
        private void Finish() => Enter(Step.Finished);

        /// <summary>
        /// 창을 닫기 시작한다.
        /// 입력값은 없으며, 창의 상태를 바꾼다.
        /// </summary>
        private void BeginClosing()
        {
            GameSound.Play(SoundCue.PanelClose);
            Enter(Step.Closing);
        }

        /// <summary>
        /// 창을 다 닫고 게임 입력을 돌려준다.
        /// 입력값은 없으며, 창의 상태와 입력을 막는 창 목록을 바꾼다.
        /// </summary>
        private void EndClosing()
        {
            SetShown(_root, false);
            ModalInput.Close(Modal.Call);
            Enter(Step.Closed);
        }

        /// <summary>
        /// 창의 다음 상태로 넘어가고 그 상태의 시간을 처음부터 센다.
        /// step을 사용하며, _step과 _time을 바꾼다.
        /// </summary>
        private void Enter(Step step)
        {
            _step = step;
            _time = 0f;
        }

        /// <summary>
        /// 이번 프레임에 글을 넘기는 입력이 들어왔는지 구한다. 창을 연 프레임은 무시한다.
        /// 키보드, 패드, 클릭 입력을 사용하며, 눌렸으면 true를 반환한다.
        /// </summary>
        private bool AdvancePressed() => KeyPressed() || (Time.frameCount != _openFrame && !ModalInput.Blocks(Modal.Encounter) && AdvanceClick.PressedThisFrame());

        /// <summary>
        /// 이번 프레임에 고르기 키를 눌렀는지 구한다. 창을 연 프레임과 다른 창이 열려 있는 동안은 무시한다.
        /// 키보드와 패드 입력을 사용하며, 눌렸으면 true를 반환한다.
        /// </summary>
        private bool KeyPressed()
        {
            if (Time.frameCount == _openFrame || ModalInput.Blocks(Modal.Encounter)) return false;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                   || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        }

        /// <summary>
        /// 이번 프레임에 물러나기 입력이 들어왔는지 구한다. 다른 창이 열려 있는 동안은 무시한다.
        /// 마우스, 키보드, 패드 입력을 사용하며, 눌렸으면 true를 반환한다.
        /// </summary>
        private static bool BackPressed()
        {
            if (ModalInput.Blocks(Modal.Encounter)) return false;
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (mouse != null && mouse.rightButton.wasPressedThisFrame)
                   || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                   || (pad != null && pad.buttonEast.wasPressedThisFrame);
        }

        /// <summary>
        /// 묶음을 보이거나 숨기고, 보일 때만 누르기를 받게 한다.
        /// group과 on을 사용하며, 묶음의 진하기와 입력을 받는지를 바꾼다.
        /// </summary>
        private static void SetShown(CanvasGroup group, bool on)
        {
            group.alpha = on ? 1f : 0f;
            group.interactable = on;
            group.blocksRaycasts = on;
        }
    }
}
