using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 눈 실험의 대화를 공통 대화 화면(DialogueUI)에 넘기는 IDialogueHost. 지금 보일 글, 말하는 사람, 선택지를 대화 화면에 주고, 글 넘기기와 숫자 키를 받는다.
    /// 조각 설명은 플래그를 받아 플래그 정의의 글을 문장마다 한 장씩 파편 조사 글로 보이고, 마지막 장을 넘기면 대화 칸을 내린다.
    /// 내담자와의 대화는 Say로 한 줄씩, Ask로 글과 선택지를 함께 보이며, 넘겨도 대화 칸을 올린 채 다음 줄을 기다린다. 보인 줄과 고른 말은 대화 기록에 남긴다.
    /// </summary>
    public class FragmentDialogue : MonoBehaviour, IDialogueHost
    {
        [Header("연결")]
        [Tooltip("조각의 설명을 읽는 Game 공통 표")]
        [SerializeField, InspectorName("플래그 공통 표")] private UnityEngine.Localization.Tables.SharedTableData _flagsCsv;
        [Tooltip("공통 UI의 대화 판. 다 올라오기 전의 누름은 넘기기로 치지 않고, 다른 화면 글이 비켜 설 자리를 잴 때 쓴다")]
        [SerializeField] private RisingPanel _panel;
        [Tooltip("공통 UI의 대화 판 글. 한 글자씩 찍히는 중인지 볼 때 쓴다")]
        [SerializeField] private Text _message;
        [Tooltip("공통 UI의 이름 칸. 다른 화면 글이 비켜 설 자리를 잴 때 쓴다")]
        [SerializeField] private GameObject _nameBox;

        private Typewriter _messageTyper;
        private Canvas _canvas;
        // 지금 보일 글의 장들과 보이는 장, 말하는 사람, 파편 조사 글인지
        private readonly List<string> _pages = new List<string>();
        private int _page;
        private string _speaker = "";
        private bool _investigation;
        // 넘기기를 받는지, 넘겨도 글을 남긴 채 다음 줄을 기다리는지
        private bool _awaitSubmit;
        private bool _holdPanel;
        // 지금 보이는 선택지와 고르면 부를 곳, 선택지 목록을 가르는 번호, 선택지가 모두 다 나타났는지
        private readonly List<DialogueRunner.ChoiceView> _choices = new List<DialogueRunner.ChoiceView>();
        private Action<int> _onChoose;
        private int _choiceSet;
        private bool _choicesReady;
        // 글을 쓴 프레임. 글을 쓰게 한 누름(선택지 고르기 등)이 바로 글을 넘기지 않게 그 프레임의 누름은 무시한다.
        private int _writtenFrame = -1;

        /// <summary>대화 칸에 글이 떠 있어 넘기기나 고르기를 기다리는지</summary>
        public bool IsOpen { get; private set; }
        // 연출 편집기의 장면 바로 가기가 선택지를 고를 수 있는지 보도록 공개 프로퍼티 추가
        /// <summary>선택지가 다 나타나 고를 수 있는지</summary>
        public bool ChoicesReady => _choicesReady;
        // 장면 바로 가기가 판이 다 올라온 뒤에만 줄을 넘기도록 넘길 수 있는지 프로퍼티 추가
        // 장면 바로 가기가 읽는 창 뒤에서 선택지를 고르지 않도록 고를 수 있는지 프로퍼티 추가
        /// <summary>선택지가 다 나타났고 다른 창이 입력을 막지 않아 지금 고를 수 있는지</summary>
        public bool CanChoose => _choicesReady && !ModalInput.Blocks(Modal.Encounter | Modal.Clues);
        /// <summary>대화 판이 다 올라와 지금 줄을 넘길 수 있는지. 직접 넘기기와 같은 조건이다</summary>
        public bool CanAdvance => IsOpen && _choices.Count == 0 && _awaitSubmit && _panel.IsRaised && Time.frameCount != _writtenFrame
                                  && !ModalInput.Blocks(Modal.Encounter | Modal.Clues);

        void Awake()
        {
            _messageTyper = _message.GetComponent<Typewriter>();
            _canvas = _panel.GetComponentInParent<Canvas>().rootCanvas;
            Flags.LoadSharedDefinitions(_flagsCsv);
        }

        void LateUpdate()
        {
            if (!IsOpen || Time.frameCount == _writtenFrame || ModalInput.Blocks(Modal.Encounter | Modal.Clues) || !_panel.IsRaised) return;
            if (_choices.Count > 0)
            {
                // 선택지를 기다리는 동안의 누름은 글을 끝까지 보이는 데만 쓴다. 고르기는 대화 화면의 버튼과 숫자 키가 한다.
                if (SubmitPressed() && _messageTyper.IsTyping) Typewriter.SkipAll();
                ReadNumberKeys();
                return;
            }
            if (!_awaitSubmit || !SubmitPressed()) return;
            // 글이 다 나오기 전에 누르면 끝까지 보이고, 다 나온 뒤에 누르면 다음 장을 쓰거나 닫는다. Say로 쓴 줄은 대화 칸을 올린 채 다음 줄을 기다린다.
            if (_messageTyper.IsTyping)
            {
                Typewriter.SkipAll();
                return;
            }
            GameSound.Play(SoundCue.Advance);
            if (_page + 1 < _pages.Count) WritePage(_page + 1);
            else if (_holdPanel) IsOpen = false;
            else Close();
        }

        /// <summary>
        /// 조각 설명을 대화 칸에 문장마다 한 장씩 파편 조사 글로 보인다. 누가 하는 말이 아니므로 이름 칸은 뜨지 않는다.
        /// flag와 Flags의 글을 사용하며, IsOpen, 보일 글의 장들, 선택지, 대화 기록을 바꾼다.
        /// </summary>
        public void Open(string flag)
        {
            Begin("", true, true, false);
            _pages.AddRange(SplitPages(Flags.TextOf(flag)));
            WritePage(0);
        }

        /// <summary>
        /// 조각 설명을 원래 상담의 파편 글처럼 문장 끝과 줄바꿈마다 장으로 나눈다. 문장 끝 뒤에 닫는 따옴표가 붙어도 그 뒤에서 나눈다.
        /// text(없으면 null)를 사용하며, 한 장 이상의 목록을 반환한다.
        /// </summary>
        public static List<string> SplitPages(string text)
        {
            var pages = new List<string>();
            foreach (string line in Regex.Split((text ?? "").Trim(), @"(?<=[.!?…][""”]?)\s+|\n+"))
                if (line.Trim().Length > 0) pages.Add(line.Trim());
            if (pages.Count == 0) pages.Add("");
            return pages;
        }

        /// <summary>
        /// 대화 칸에 한 줄을 보이고 넘기기를 기다린다. 큰따옴표로 시작하는 줄은 대화 화면이 speaker의 말로 보인다. 넘겨도 대화 칸은 내리지 않고 IsOpen만 끄므로, 다음 줄을 이어 쓰거나 Close로 내린다.
        /// speaker(말하는 사람의 이름), text를 사용하며, IsOpen, 보일 글, 말하는 사람, 선택지, 대화 기록을 바꾼다.
        /// </summary>
        public void Say(string speaker, string text)
        {
            Begin(speaker, false, true, true);
            _pages.Add(text ?? "");
            WritePage(0);
        }

        /// <summary>
        /// 대화 칸에 글을 보이고, 글이 다 나오면 대화 화면이 선택지를 보인다. 고르면 그 화면 번호로 onChoose를 부른다.
        /// speaker, text, choices(선택지 글들), onChoose를 사용하며, IsOpen, 보일 글, 선택지, _choiceSet, 대화 기록을 바꾼다.
        /// </summary>
        public void Ask(string speaker, string text, IReadOnlyList<string> choices, Action<int> onChoose)
        {
            Begin(speaker, false, false, true);
            foreach (string choice in choices) _choices.Add(new DialogueRunner.ChoiceView { Text = choice, Available = true });
            _onChoose = onChoose;
            _choiceSet++;
            _pages.Add(text ?? "");
            WritePage(0);
        }

        /// <summary>
        /// 대화 칸을 내린다. 보일 글과 선택지를 비우면 대화 화면이 판을 내린다.
        /// 입력값은 없으며, IsOpen, 보일 글, 선택지를 바꾼다.
        /// </summary>
        public void Close() => Clear();

        // 연출 편집기의 장면 바로 가기가 앞 줄을 넘기도록 넘기기 동작 추가
        /// <summary>
        /// 넘기기를 누른 것처럼 지금 줄을 넘긴다. 남은 장이 있으면 다음 장을 쓰고, 없으면 대화 칸을 남긴 채 다음 줄을 기다리거나 내린다. 선택지를 기다리는 중이면 아무것도 하지 않는다.
        /// 보일 글의 장들과 넘기기 방식을 사용하며, 보일 글의 장과 IsOpen을 바꾼다.
        /// </summary>
        public void Advance()
        {
            if (!CanAdvance) return;
            if (_page + 1 < _pages.Count) WritePage(_page + 1);
            else if (_holdPanel) IsOpen = false;
            else Close();
        }

        /// <summary>
        /// 장면을 건너뛸 때 대화를 바로 멈춘다. 보일 글과 선택지를 비워 대화 화면이 판을 내리게 한다.
        /// 입력값은 없으며, IsOpen, 보일 글, 선택지를 바꾼다.
        /// </summary>
        public void HideNow() => Clear();

        /// <summary>
        /// 대화 판이 다 올라왔을 때의 위쪽 끝(이름 칸 포함)을 화면 좌표로 찾는다. 판이 내려가 있거나 이름 칸이 꺼져 있어도 같은 값을 내, 다른 화면 글이 처음부터 그 위에만 놓이게 한다.
        /// _panel의 올라온 자리, _nameBox의 자리, 대화 판 캔버스의 카메라를 사용하며, 화면 y를 반환한다.
        /// </summary>
        public float RaisedScreenTop()
        {
            Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            // 이름 칸은 판의 자식이라 판과 같은 거리만큼 올린다.
            Vector3 offset = _panel.RaisedWorldOffset;
            float top = ScreenTopOf((RectTransform)_panel.transform, cam, offset);
            return Mathf.Max(top, ScreenTopOf((RectTransform)_nameBox.transform, cam, offset));
        }

        /// <summary>눈 실험의 대화 화면은 모은 단서를 읽는 동안이 아니면 입력을 받는다.</summary>
        bool IDialogueHost.AcceptInput => !ModalInput.Blocks(Modal.Clues);

        /// <summary>
        /// 지금 보일 장, 말하는 사람, 선택지를 대화 화면에 넘긴다. 상황 글은 쓰지 않는다.
        /// view, _pages, _speaker, _investigation, _choices를 사용하며, view의 칸들을 바꾼다.
        /// </summary>
        void IDialogueHost.FillView(DialogueView view)
        {
            view.Message = _pages.Count > 0 ? _pages[_page] : "";
            view.InvestigationLine = _investigation;
            view.ReadingResponse = IsOpen && _awaitSubmit;
            view.Choices = _choices;
            view.SpeakerName = _speaker;
            view.ChoiceKey = _choiceSet.ToString();
            view.SpaceChooses = _choices.Count > 0;
        }

        /// <summary>
        /// 눈 실험에는 손님 케이스가 없어 글을 그대로 돌려준다.
        /// text를 사용하며, text를 반환한다.
        /// </summary>
        string IDialogueHost.Personalize(string text) => text;

        /// <summary>
        /// 눈 실험의 선택지에는 구슬 아이콘이 없어 아무것도 하지 않는다.
        /// orb, flag를 받으며, 바꾸는 상태는 없다.
        /// </summary>
        void IDialogueHost.PaintOrb(KeyGraphic orb, string flag) { }

        /// <summary>
        /// 눈 실험의 대화에는 공통 선택지가 없어 아무것도 하지 않는다.
        /// 입력값과 바꾸는 상태는 없다.
        /// </summary>
        void IDialogueHost.ChooseCommonChoice() { }

        /// <summary>
        /// 대화 화면의 버튼으로 고른 선택지를 받는다.
        /// index를 사용하며, Choose가 바꾸는 상태를 바꾼다.
        /// </summary>
        void IDialogueHost.ChooseOption(int index) => Choose(index);

        /// <summary>
        /// 선택지가 모두 다 나타났는지를 기억한다. 그 전에는 숫자 키와 버튼 고르기를 받지 않는다.
        /// choicesReady를 사용하며, _choicesReady를 바꾼다. boxRaised는 쓰지 않는다.
        /// </summary>
        void IDialogueHost.ReportView(bool boxRaised, bool choicesReady) => _choicesReady = choicesReady;

        /// <summary>
        /// 새 글을 보이기 전에 지난 글과 선택지를 비우고 보일 방식을 정한다.
        /// speaker, investigation(파편 조사 글인지), awaitSubmit(넘기기를 받는지), holdPanel(넘겨도 글을 남길지)을 사용하며, 보일 글의 장들, 선택지, 말하는 사람, 넘기기 방식, IsOpen을 바꾼다.
        /// </summary>
        private void Begin(string speaker, bool investigation, bool awaitSubmit, bool holdPanel)
        {
            Clear();
            _speaker = speaker ?? "";
            _investigation = investigation;
            _awaitSubmit = awaitSubmit;
            _holdPanel = holdPanel;
            IsOpen = true;
        }

        /// <summary>
        /// 보일 글과 선택지를 모두 비운다.
        /// 입력값은 없으며, IsOpen, 보일 글의 장들, 선택지, 말하는 사람, 넘기기 방식을 바꾼다.
        /// </summary>
        private void Clear()
        {
            IsOpen = false;
            _pages.Clear();
            _page = 0;
            _speaker = "";
            _investigation = false;
            _awaitSubmit = false;
            _holdPanel = false;
            _choices.Clear();
            _onChoose = null;
            _choicesReady = false;
        }

        /// <summary>
        /// 보일 글의 한 장을 고르고 대화 기록에 남긴다. 파편 조사 글이 아니고 큰따옴표로 시작하면 말하는 사람의 말로 남긴다.
        /// page, _pages, _speaker를 사용하며, _page, _writtenFrame, 대화 기록을 바꾼다.
        /// </summary>
        private void WritePage(int page)
        {
            _page = page;
            _writtenFrame = Time.frameCount;
            string text = _pages[page];
            if (text.Trim().Length == 0) return;
            if (!_investigation && ClientSession.IsSpokenLine(text)) DialogueLog.Add(_speaker, text, false, Client.PortraitOf(_speaker));
            else DialogueLog.Add("", text);
        }

        /// <summary>
        /// 화면 번호 index의 선택지를 골라 대화 기록에 남기고 고르면 부를 곳에 넘긴다. 선택지가 모두 다 나타나기 전이나 없는 번호면 받지 않는다.
        /// index, _choices, _choicesReady, _onChoose를 사용하며, 선택지와 IsOpen을 비우고 onChoose가 바꾸는 상태를 바꾼다.
        /// </summary>
        private void Choose(int index)
        {
            if (!_choicesReady || index < 0 || index >= _choices.Count) return;
            GameSound.Play(SoundCue.Select);
            PlayMetrics.ChoiceMade("fragment", index, _choices.Count);
            DialogueLog.Add("", _choices[index].Text, true);
            Action<int> onChoose = _onChoose;
            _choices.Clear();
            _onChoose = null;
            _choicesReady = false;
            IsOpen = false;
            onChoose?.Invoke(index);
        }

        /// <summary>
        /// 숫자 키 1~4로 그 번호의 선택지를 고른다.
        /// Keyboard.current와 _choices를 사용하며, 눌린 번호가 있으면 그 선택지를 고른다.
        /// </summary>
        private void ReadNumberKeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
            for (int i = 0; i < keys.Length && i < _choices.Count; i++)
            {
                if (kb[keys[i]].wasPressedThisFrame)
                {
                    Choose(i);
                    return;
                }
            }
        }

        /// <summary>
        /// 칸을 월드 거리 offset만큼 옮겼을 때 네 모서리 중 가장 높은 화면 y를 찾는다.
        /// rect, 캔버스 카메라 cam, offset을 사용하며, 화면 y를 반환한다.
        /// </summary>
        private static float ScreenTopOf(RectTransform rect, Camera cam, Vector3 offset)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            float top = float.MinValue;
            foreach (Vector3 corner in corners) top = Mathf.Max(top, RectTransformUtility.WorldToScreenPoint(cam, corner + offset).y);
            return top;
        }

        /// <summary>
        /// 넘기기 입력이 이번 프레임에 들어왔는지 본다. 원래 상담처럼 스페이스, Enter, 패드 A, 버튼이 아닌 곳의 마우스 왼쪽 누름을 받는다.
        /// Keyboard.current, Gamepad.current, AdvanceClick을 사용하며, 눌렸으면 true를 반환한다.
        /// </summary>
        public static bool SubmitPressed()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool key = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            return key || (pad != null && pad.buttonSouth.wasPressedThisFrame) || AdvanceClick.PressedThisFrame();
        }
    }
}
