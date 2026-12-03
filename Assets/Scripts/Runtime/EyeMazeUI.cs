using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>디렉터 상태를 UI에 보여준다. 에디트 모드에서는 미리보기를 켰을 때만 갱신된다.</summary>
    [ExecuteAlways]
    public class EyeMazeUI : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField, FormerlySerializedAs("director")] private EyeMazeDirector _director;
        [Tooltip("상황 글이 바뀌면 화면 가운데에 띄우는 창")]
        [SerializeField] private SituationPopupUI _situationPopup;
        [Tooltip("대화 칸을 화면 아래에서 올리고 내리는 움직임")]
        [SerializeField] private RisingPanel _dialoguePanel;
        [Tooltip("잠긴 문에 막혔을 때 내담자에 대한 의문을 띄우는 화면 가운데 자막")]
        [SerializeField] private CenterCaption _gateQuestion;
        [Tooltip("의문 문장 창의 구슬 홈. 그 문을 여는 구슬의 색으로 칠한다")]
        [SerializeField] private LockGraphic _gateLock;

        [Header("에디트 모드")]
        [Tooltip("켜면 에디트 모드에서도 디렉터 상태를 UI에 보여 준다. 켜 둔 채 저장하면 대화 칸과 선택지의 글, 배치가 씬에 함께 저장된다")]
        [SerializeField] private bool _previewInEditor;

        [Header("글")]
        [SerializeField, FormerlySerializedAs("message")] private Text _message;
        [SerializeField, FormerlySerializedAs("memories")] private Text _memories;
        [Tooltip("대화(반응) 앞에 붙는 표시")]
        [SerializeField, FormerlySerializedAs("messagePrefix")] private string _messagePrefix = "* ";

        [Header("말과 독백 구분")]
        [Tooltip("켜면 책상 시작 대화에서 손님의 말 줄에 이름 칸을 띄우고 따옴표를 떼며, 독백 줄은 독백 색 기울임으로 보인다. 줄 앞 표시는 붙이지 않는다")]
        [SerializeField] private bool _markSpeech;
        [Tooltip("손님이 말하는 줄에서만 켜는 이름 칸. Play 중에만 켜고 끈다")]
        [SerializeField] private GameObject _nameBox;
        [Tooltip("이름 칸 안에 말하는 사람의 이름을 쓰는 글")]
        [SerializeField] private TMP_Text _nameLabel;
        [Tooltip("독백 줄의 글자색")]
        [SerializeField] private Color _thoughtColor = new Color(0.68f, 0.68f, 0.68f, 1f);

        [Header("내담자 얼굴")]
        [Tooltip("지금 상담 중인 내담자의 초상화를 보여 주는 Image. 초상화가 없으면 숨긴다")]
        [SerializeField] private Image _clientFace;
        [Tooltip("초상화를 담은 얼굴 칸 전체. 책상 화면에서는 손님이 눈앞에 있으므로 미로에 들어가기 전까지 숨긴다")]
        [SerializeField] private GameObject _clientFacePanel;

        [Header("선택지")]
        [SerializeField, FormerlySerializedAs("optionButtons")] private Button[] _optionButtons = new Button[3];
        [SerializeField, FormerlySerializedAs("optionLabels")] private Text[] _optionLabels = new Text[3];
        // 빨간 문 질문의 답 끝에 보일 구슬 아이콘 추가
        [Tooltip("선택지마다 글 끝에 보일 구슬 아이콘. 선택지 글(Text)의 자식으로 두고 앵커를 왼쪽 가운데에 둔다. 빨간 문 질문의 답에만 보인다")]
        [SerializeField] private KeyGraphic[] _optionOrbs = new KeyGraphic[3];
        [Tooltip("선택지 글 끝과 구슬 아이콘 사이 간격(캔버스 단위)")]
        [SerializeField] private float _optionOrbGap = 12f;
        [Tooltip("공통 선택지 버튼. 시작 대화에서는 '처음 이야기로', 미로 스테이지의 대화에서는 '다시 미로로'가 된다")]
        [SerializeField] private Button _returnButton;
        [SerializeField] private Text _returnLabel;
        [Tooltip("선택지 버튼만 따로 담는 창. 지정하면 고를 선택지가 있을 때만 켠다. 비우면 대화 칸 안의 선택지를 그대로 쓴다")]
        [SerializeField] private GameObject _choiceWindow;
        [Tooltip("선택지 글 앞에 번호(1. 2. ...)를 붙일지. 꺼도 숫자키로 고르는 것은 그대로 된다")]
        [SerializeField] private bool _showChoiceNumbers = true;
        [Tooltip("Play 중 위아래로 고른 선택지의 글자색. 고르지 않은 선택지는 씬에 저장된 라벨 색을 쓴다")]
        [SerializeField] private Color _selectedLabelColor = new Color(1f, 0.82f, 0.3f, 1f);
        // 위아래로 고를 수 있는 지금 보이는 버튼과 그 라벨, 그 목록이 바뀌었는지 알기 위한 장면 표시, 라벨의 원래 색
        [NonSerialized] private readonly List<Button> _cursorButtons = new List<Button>();
        [NonSerialized] private readonly List<Text> _cursorLabels = new List<Text>();
        [NonSerialized] private string _cursorKey;
        [NonSerialized] private readonly Dictionary<Text, Color> _labelBaseColors = new Dictionary<Text, Color>();

        // 신뢰와 부담감을 없애며 부담감 막대와 신뢰도 막대 설정을 지움

        // 기억 목록 줄 강조 시간과 현재 강조 상태 추가
        [Header("기억 목록 강조")]
        [Tooltip("새로 얻은 파편 줄이 원래 색으로 돌아오는 시간(초)")]
        [SerializeField] private float _highlightSeconds = 0.6f;

        [NonSerialized] private float _highlightT;
        [NonSerialized] private string _highlightFlag;
        [NonSerialized] private Color _highlightColor;

        // 기억 목록을 줄마다 누를 수 있는 버튼으로 표시
        [Header("기억 목록 줄")]
        [Tooltip("주운 파편을 한 줄씩 보여 주는 버튼. 비우면 기억 목록 글 하나로 보여 준다")]
        [SerializeField] private Button[] _memoryRows = new Button[0];
        [SerializeField] private Text[] _memoryRowLabels = new Text[0];
        [Tooltip("줄마다 글 왼쪽에 붙는 구슬 모양. 파편마다 속 무늬가 다르고, 색은 미로 속 그 파편의 색이다")]
        [SerializeField] private KeyGraphic[] _memoryRowKeys = new KeyGraphic[0];
        [Tooltip("새로 얻은 파편 줄의 구슬이 들어올 때 처음 크기 배율")]
        [SerializeField] private float _keyPopScale = 1.8f;
        [Tooltip("줄을 눌렀을 때 단서 칸 왼쪽에 여는 사용하기, 조사하기, 조합하기 버튼 칸")]
        [SerializeField] private ClueActionMenu _clueActions;
        [Tooltip("조합하기로 여는 조합 화면. 여는 동안 줄을 누르면 두 번째 단서로 고른다")]
        [SerializeField] private ClueCombiner _combiner;
        [Tooltip("조합 화면에서 처음 고른 단서 줄의 흐린 색")]
        [SerializeField] private Color _pickedRowColor = new Color(1f, 1f, 1f, 0.35f);
        [Tooltip("Tab으로 꺼내고 넣는 파편 목록 칸. 처음에는 숨겨 둔다")]
        [SerializeField] private SidePanel _memoryPanel;
        [Tooltip("새 파편을 얻은 뒤 파편 목록 칸이 잠깐 나와 있는 시간(초). 회상이나 파편 글 읽기가 끝난 뒤부터 센다")]
        [SerializeField] private float _peekSeconds = 2.5f;
        // 열쇠 줄이 많을 때 단서 칸을 아래로 늘리는 옵션과 여백 추가
        [Tooltip("켜면 열쇠 줄이 칸 아래로 넘칠 때 단서 칸을 마지막 줄 아래까지 늘린다. 줄이 적으면 씬에 저장된 높이로 둔다")]
        [SerializeField] private bool _fitMemoryPanel;
        [Tooltip("단서 칸을 늘릴 때 마지막 열쇠 줄 아래에 남기는 여백(캔버스 단위)")]
        [SerializeField] private float _memoryPanelBottomPadding = 26f;

        [NonSerialized] private readonly List<string> _rowClues = new List<string>();
        // 새 파편으로 목록을 잠깐 꺼낼 차례를 기다리는지, 잠깐 꺼내 둔 중인지, 남은 시간
        [NonSerialized] private bool _peekPending;
        [NonSerialized] private bool _peeking;
        [NonSerialized] private float _peekT;
        // 단서 칸의 씬에 저장된 높이와 줄 모서리를 재는 배열 추가
        [NonSerialized] private float _memoryPanelMinHeight;
        [NonSerialized] private readonly Vector3[] _rowCorners = new Vector3[4];

        // 깜빡임 전체 화면 페이드 필드 제거

        void Awake()
        {
            // 줄 버튼 클릭은 Play를 시작할 때 한 번만 연결한다.
            if (!Application.isPlaying) return;
            for (int i = 0; i < _memoryRows.Length; i++)
            {
                int row = i;
                _memoryRows[i].onClick.AddListener(() => OpenClueActions(row));
            }
            // 선택지 버튼은 프리팹이 씬의 디렉터를 몰라도 되도록 여기서 디렉터에 연결한다.
            for (int i = 0; i < _optionButtons.Length; i++)
            {
                int idx = i;
                _optionButtons[i].onClick.AddListener(() => { if (_director.AcceptInput) _director.ChooseOption(idx); });
            }
            _returnButton.onClick.AddListener(_director.ChooseCommonChoice);
            // 단서 칸을 늘렸다 줄일 때 돌아올 씬 저장 높이를 기억함
            _memoryPanelMinHeight = _memoryPanel.Panel.rect.height;
        }

        // 파편 획득과 연출 정리 이벤트 구독
        void OnEnable()
        {
            if (_director != null) _director.ClueAdded += OnClueAdded;
            MemoryFragment.FeedbackCleared += OnFeedbackCleared;
        }

        void OnDisable()
        {
            if (_director != null) _director.ClueAdded -= OnClueAdded;
            MemoryFragment.FeedbackCleared -= OnFeedbackCleared;
        }

        void Update()
        {
            // 에디트 모드에서 씬을 열기만 해도 UI 값이 바뀌어 저장되지 않도록, 미리보기를 켰을 때만 갱신한다.
            if (!Application.isPlaying && !_previewInEditor) return;
            EyeMazeDirector d = _director;
            if (d == null) return;
            Person p = d.Person;
            // 눈 화면용 인물이 없는 책상 씬에서는 상담 케이스의 이름을 쓴다.
            string personName = p != null ? p.DisplayName : d.ActiveCase != null ? d.ActiveCase.PersonName : "";

            // 신뢰를 없애며 신뢰도 막대 갱신을 지움
            UpdateClientFace(d);
            UpdateMemoryPanel(d);
            // 단서 칸이 들어가면 버튼 칸도 닫는다.
            if (!_memoryPanel.IsShown && _clueActions.IsOpen) _clueActions.Close();
            // 잠긴 문 옆에 있는 동안 그 문의 의문 문장을 화면 가운데에 띄운다.
            string question = d.ActiveGateQuestion;
            // 문 여는 장면이 나오는 동안에는 의문 창을 내림
            bool showQuestion = question != null && !d.KeyTalkPending;
            _gateQuestion.SetShown(showQuestion, showQuestion ? d.Personalize(question) : null);
            // 자물쇠는 그 문을 여는 열쇠의 색이다.
            Color? lockColor = question != null ? d.ActiveGateKeyColor() : null;
            if (lockColor.HasValue && _gateLock.color != lockColor.Value) _gateLock.color = lockColor.Value;

            DialogueScript.Node node = d.CurrentNode;
            string sit;
            // 미로를 움직이는 동안에는 창을 띄우지 않는다.
            bool gazing = false;
            if (d.CurrentMode == EyeMazeDirector.Mode.Ending)
            {
                EndingDef e = d.CurrentEnding;
                sit = e != null && !string.IsNullOrEmpty(e.Situation) ? e.Situation : Strings.Get("ui.ending_situation", ("name", Strings.Name(personName)));
            }
            else if (d.InAbyss) sit = Strings.Get("ui.abyss");
            else if (d.CurrentMode == EyeMazeDirector.Mode.Gaze)
            {
                MazeLayer layer = d.CursorLayer;
                string name = Strings.Name(personName);
                // 부담감을 없애며 휴식 신호 안내 줄을 붙이던 것을 지움
                sit = Strings.Get("ui.gaze_situation", ("name", name), ("layer", layer != null ? layer.DisplayName : ""));
                if (d.IsReading) sit = Strings.Get("ui.reading");
                gazing = true;
            }
            // 부담감을 없애며 휴식 신호 중 쉬자는 대사를 보이던 것을 지움
            else sit = node != null ? node.Situation : d.IdleSituation;
            // 공용 문구 속 이름과 대명사를 지금 손님에 맞춘다.
            sit = d.Personalize(sit);
            // 열쇠로 연 문 앞 대화는 장면 설명을 대화 칸에 보이므로 가운데 창을 띄우지 않는다.
            // 조합 대화는 질문을 대화 칸에 보이므로 가운데 창을 띄우지 않는다.
            // 미로를 걷다 시작한 대화는 장면 글을 대화 칸에만 보이도록 가운데 창을 띄우지 않음
            bool mazeTalk = d.MazeStage && d.CurrentMode == EyeMazeDirector.Mode.Talk;
            // 책상 화면의 시작 대화는 장면 글을 대화 칸에 보이므로 가운데 창을 띄우지 않는다.
            bool deskTalk = d.SituationInDialogue && d.CurrentMode == EyeMazeDirector.Mode.Talk;
            _situationPopup.Present(sit, gazing || mazeTalk || deskTalk || d.IsAutoTalk || d.IsCombining ? null : sit);
            // 새로 얻은 파편 줄을 강조해 표시
            // 줄 버튼이 있으면 머리글만 글로 쓰고 파편은 줄 버튼으로 보인다
            if (_memoryRows.Length == 0) Set(_memories, HighlightedSummary(d.CollectedSummary()));
            else UpdateMemoryRows(d);

            // 선택지 결과를 한 줄씩 넘기는 동안에는 선택지를 숨긴다.
            IReadOnlyList<EyeMazeDirector.ChoiceView> choices = d.CurrentMode == EyeMazeDirector.Mode.Talk && !d.IsReadingResponse
                ? d.CurrentChoices() : System.Array.Empty<EyeMazeDirector.ChoiceView>();
            EnsureButtons(choices.Count);
            LayoutButtons(choices.Count);
            bool showReturn = d.CanReturnToStart || d.CanResumeMaze;
            bool anyChoice = choices.Count > 0 || showReturn;
            if (_choiceWindow != null && _choiceWindow.activeSelf != anyChoice) _choiceWindow.SetActive(anyChoice);
            for (int i = 0; i < _optionButtons.Length; i++)
            {
                bool show = i < choices.Count;
                if (_optionButtons[i] != null && _optionButtons[i].gameObject.activeSelf != show)
                    _optionButtons[i].gameObject.SetActive(show);
                if (!show || i >= _optionLabels.Length) continue;
                EyeMazeDirector.ChoiceView c = choices[i];
                // 번호와 글을 잇는 순서도 언어별 글(ui.choice)이 정한다.
                Set(_optionLabels[i], ChoiceText(i + 1, c.Available ? c.Text : Strings.Get("ui.locked_choice")));
                // 빨간 문 질문의 답이면 글 끝에 그 답이 쓰는 구슬을 보임
                if (i < _optionOrbs.Length && _optionOrbs[i] != null) PlaceOptionOrb(_optionOrbs[i], _optionLabels[i], c.OrbFlag);

            }

            // 부담감을 없애며 부담감 막대 채움과 깜빡일 때 막대를 가리던 것을 지움

            if (_returnButton != null && _returnButton.gameObject.activeSelf != showReturn)
                _returnButton.gameObject.SetActive(showReturn);
            if (showReturn)
            {
                // 보이는 선택지 바로 다음 번호와 자리에 표시
                string common = d.CanResumeMaze ? d.ResumeText : d.ReturnText;
                Set(_returnLabel, ChoiceText(choices.Count + 1, common));
                PlaceReturnButton(choices.Count);
            }

            // 보일 글이나 선택지가 있을 때만 대화 칸을 올리고, 다 올라온 뒤에 글을 찍는다.
            // 대화 칸이 올라와 있는 동안은 미로에서 움직일 수 없으므로 언제나 뒤의 눈을 어둡게 한다.
            string raw = d.Message;
            // 미로 안 대화에서 대화 칸 글이 비어 있으면 장면 글을 선택지 위에 보임
            // 결론 구슬 연출 중에는 질문 글을 보이지 않아 대화 칸이 내려가게 함
            if (mazeTalk && string.IsNullOrEmpty(raw) && !d.IsReadingResponse && !d.IsConcluding && node != null) raw = node.Situation;
            bool marking = _markSpeech && d.SituationInDialogue && d.CurrentMode == EyeMazeDirector.Mode.Talk;
            string message = marking
                ? MarkSpeech(d.Personalize(raw), d.ShowingThought)
                : Prefixed(d.Personalize(raw), _messagePrefix);
            _dialoguePanel.SetShown(message.Length > 0 || choices.Count > 0 || showReturn);
            Set(_message, _dialoguePanel.IsRaised ? message : "");
            if (_markSpeech && Application.isPlaying)
                UpdateNameBox(marking && _dialoguePanel.IsRaised && message.Length > 0 && !d.ShowingThought, d.SpeakerName);
            UpdateChoiceCursor(d, node, choices.Count, showReturn);
        }

        /// <summary>
        /// Play 중 보이는 선택지 버튼을 위아래로 고를 수 있게 잇고, 고른 버튼을 EventSystem의 선택으로 유지한다.
        /// 옮기기와 Enter, 패드 A는 EventSystem의 UI 액션이 처리하고, Space는 여기서 고른 버튼의 클릭을 부른다.
        /// 고른 선택지의 라벨은 _selectedLabelColor로 칠한다.
        /// d, node, count(보이는 선택지 수), showReturn(공통 선택지 표시)을 사용하며, 버튼 내비게이션, EventSystem 선택, 라벨 색, _cursorButtons, _cursorKey를 바꾼다.
        /// </summary>
        private void UpdateChoiceCursor(EyeMazeDirector d, DialogueScript.Node node, int count, bool showReturn)
        {
            EventSystem es = EventSystem.current;
            if (!Application.isPlaying || es == null) return;
            _cursorButtons.Clear();
            _cursorLabels.Clear();
            for (int i = 0; i < count && i < _optionButtons.Length; i++)
            {
                if (_optionButtons[i] == null) continue;
                _cursorButtons.Add(_optionButtons[i]);
                _cursorLabels.Add(i < _optionLabels.Length ? _optionLabels[i] : null);
            }
            if (showReturn && _returnButton != null)
            {
                _cursorButtons.Add(_returnButton);
                _cursorLabels.Add(_returnLabel);
            }
            if (_cursorButtons.Count == 0)
            {
                _cursorKey = null;
                return;
            }
            GameObject selected = es.currentSelectedGameObject;
            Button current = _cursorButtons.Find(b => b.gameObject == selected);
            // 다른 창이 입력을 막거나 만남 화면이 입력을 받지 않는 동안에는 선택을 비워 Space와 Enter가 선택지를 고르지 않게 한다.
            // 상담 기록 홀로그램 큰 창이 열려 있을 때도 막도록 조건 추가
            if (!d.AcceptInput || DialogueLog.BlocksInput || FragmentRecapUI.BlocksInput || SituationPopupUI.BlocksInput || HologramUI.BlocksInput)
            {
                if (current != null) es.SetSelectedGameObject(null);
                PaintCursorLabels(null);
                return;
            }
            string key = (node != null ? node.Id : "") + ":" + _cursorButtons.Count + ":" + d.MazeStage;
            if (key != _cursorKey || current == null)
            {
                if (key != _cursorKey) LinkCursorNavigation();
                _cursorKey = key;
                current = _cursorButtons[0];
                es.SetSelectedGameObject(current.gameObject);
            }
            PaintCursorLabels(current);
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame && d.CurrentMode == EyeMazeDirector.Mode.Talk && !d.TalkKeysBlocked)
                current.onClick.Invoke();
        }

        /// <summary>
        /// 보이는 선택지 버튼끼리 위아래 내비게이션을 잇는다. 맨 위에서 위로 가면 맨 아래로, 맨 아래에서 아래로 가면 맨 위로 돈다.
        /// _cursorButtons를 사용하며, 각 버튼의 navigation을 바꾼다.
        /// </summary>
        private void LinkCursorNavigation()
        {
            int n = _cursorButtons.Count;
            for (int i = 0; i < n; i++)
            {
                Navigation nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = _cursorButtons[(i - 1 + n) % n],
                    selectOnDown = _cursorButtons[(i + 1) % n],
                };
                _cursorButtons[i].navigation = nav;
            }
        }

        /// <summary>
        /// 선택지 버튼에 쓸 글을 만든다. 번호를 붙이면 언어별 글(ui.choice)이 번호와 글을 잇는 순서를 정한다.
        /// n(화면 번호), text, _showChoiceNumbers를 사용하며, 라벨에 쓸 글을 반환한다.
        /// </summary>
        private string ChoiceText(int n, string text)
        {
            return _showChoiceNumbers ? Strings.Get("ui.choice", ("n", n), ("text", text)) : text;
        }

        /// <summary>
        /// 보이는 선택지 라벨을 칠한다. 고른 버튼의 라벨은 _selectedLabelColor, 나머지는 처음 칠하기 전의 원래 색이다.
        /// selected(고른 버튼, 없으면 null), _cursorButtons, _cursorLabels를 사용하며, 라벨 색과 _labelBaseColors를 바꾼다.
        /// </summary>
        private void PaintCursorLabels(Button selected)
        {
            for (int i = 0; i < _cursorButtons.Count; i++)
            {
                Text label = _cursorLabels[i];
                if (label == null) continue;
                if (!_labelBaseColors.TryGetValue(label, out Color baseColor))
                {
                    baseColor = label.color;
                    _labelBaseColors[label] = baseColor;
                }
                Color c = _cursorButtons[i] == selected ? _selectedLabelColor : baseColor;
                if (label.color != c) label.color = c;
            }
        }

        /// <summary>
        /// 만남 화면에서 Tab을 누르면 파편 목록 칸을 꺼내거나 넣는다. 새 파편을 얻으면 조사 글과 대화가 끝나 대화 칸이 내려간 뒤 _peekSeconds초 동안 꺼내 둔다. 만남 화면이 아니면 넣어 둔다.
        /// 대화 기록 창, 파편 요약 창, 상황 창이 열려 있으면 Tab을 받지 않는다.
        /// d의 입력 상태와 읽기 상태, Tab 입력을 사용하며, _memoryPanel의 표시 상태와 잠깐 꺼내기 상태, _highlightT를 바꾼다.
        /// </summary>
        private void UpdateMemoryPanel(EyeMazeDirector d)
        {
            if (!Application.isPlaying) return;
            if (!d.AcceptInput)
            {
                _peekPending = false;
                _peeking = false;
                if (_memoryPanel.IsShown) _memoryPanel.SetShown(false);
                return;
            }
            // 문 여는 장면이 나오는 동안에는 단서 칸을 넣어 두고 Tab을 받지 않음
            // 심연으로 빨려 들어가는 동안에도 단서 칸을 넣어 두고 Tab을 받지 않음
            // 결론 구슬 연출 동안에도 단서 칸과 조사하기를 열지 않음
            if (d.KeyTalkPending || d.IsAbyssPulling || d.IsConcluding)
            {
                if (_memoryPanel.IsShown) _memoryPanel.SetShown(false);
                return;
            }
            // 조합 화면이 열려 있는 동안에는 단서 칸을 그대로 열어 둔다.
            if (d.IsCombining) return;
            // 문이 열리는 연출 동안에는 단서 칸을 넣어 두고 Tab을 받지 않는다.
            if (d.IsRevealingGate)
            {
                _peeking = false;
                if (_memoryPanel.IsShown) _memoryPanel.SetShown(false);
                return;
            }
            // 새 파편을 얻었으면 조사 글과 그 파편의 대화가 끝나 대화 칸이 내려간 뒤 목록을 잠깐 꺼내고 그 줄을 강조한다.
            // 회상 방을 없애며 회상 재생 중 조건을 지움
            if (_peekPending && !d.IsReading && !d.ClueRevealHeld && _dialoguePanel.IsLowered)
            {
                _peekPending = false;
                _highlightT = _highlightSeconds;
                if (!_memoryPanel.IsShown)
                {
                    _peeking = true;
                    _peekT = _peekSeconds;
                    _memoryPanel.SetShown(true);
                }
            }
            if (_peeking)
            {
                _peekT -= Time.deltaTime;
                if (_peekT <= 0f)
                {
                    _peeking = false;
                    _memoryPanel.SetShown(false);
                }
            }
            // 상담 기록 홀로그램 큰 창이 열려 있을 때 Tab을 막도록 조건 추가
            if (DialogueLog.BlocksInput || FragmentRecapUI.BlocksInput || SituationPopupUI.BlocksInput || HologramUI.BlocksInput) return;
            Keyboard kb = Keyboard.current;
            if (kb == null || !kb.tabKey.wasPressedThisFrame) return;
            // 잠깐 꺼내 둔 동안 Tab을 누르면 넣지 않고 그대로 열어 둔다.
            if (_peeking) _peeking = false;
            else _memoryPanel.SetShown(!_memoryPanel.IsShown);
        }

        /// <summary>
        /// 지금 상담 중인 내담자의 초상화를 얼굴 칸에 넣고, 초상화가 없으면 숨긴다. 책상 화면에서 미로에 들어가기 전에는 얼굴 칸을 통째로 숨긴다.
        /// d의 상담 케이스와 그 내담자, d.ClientFaceHidden을 사용하며, _clientFace의 그림과 표시 상태, _clientFacePanel의 활성 상태를 바꾼다.
        /// </summary>
        private void UpdateClientFace(EyeMazeDirector d)
        {
            ClientCase c = d.ActiveCase;
            Sprite face = c != null && c.Npc != null ? c.Npc.Portrait : null;
            if (_clientFace.sprite != face) _clientFace.sprite = face;
            bool show = face != null;
            if (_clientFace.enabled != show) _clientFace.enabled = show;
            bool panel = !d.ClientFaceHidden;
            if (_clientFacePanel.activeSelf != panel) _clientFacePanel.SetActive(panel);
        }

        // 부담감을 없애며 마음 읽기 중 휴식 신호 안내 줄을 만들던 처리를 지움

        /// <summary>
        /// 새로 들어온 단서(주운 파편이나 조합한 구슬)를 기억하고, 조사 글과 대화가 끝나면 목록을 잠깐 꺼내 그 줄을 강조하게 한다.
        /// flag를 사용하며, _highlightFlag, _highlightColor, _highlightT, _peekPending을 바꾼다.
        /// </summary>
        private void OnClueAdded(string flag)
        {
            _highlightFlag = flag;
            _highlightColor = _director.ClueColor(flag);
            // 강조는 목록이 나올 때 시작한다.
            _highlightT = 0f;
            _peekPending = true;
        }

        /// <summary>
        /// 기억 목록의 머리글을 쓰고, 단서(주운 파편과 조합한 구슬)를 줄 버튼에 하나씩 채운 뒤 남는 줄을 숨긴다. 새로 들어온 단서의 줄은 색을 강조하고, 조합 화면에서 처음 고른 단서의 줄은 흐리게 한다.
        /// d의 단서 목록과 요약 글, _highlightT를 사용하며, _memories 글, 줄 버튼의 활성 상태와 글, 글 색, _rowClues, _highlightT를 바꾼다.
        /// </summary>
        private void UpdateMemoryRows(EyeMazeDirector d)
        {
            // 구슬 홈이나 조합에 쓴 단서는 목록에 없다.
            _rowClues.Clear();
            foreach (string flag in d.Clues())
                if (_rowClues.Count < _memoryRows.Length) _rowClues.Add(flag);

            // 머리글만 쓰고, 단서 칸에 남은 단서가 없으면 '비어 있음' 줄을 붙인다.
            // 주운 파편을 모두 쓴 뒤에도 요약 글의 파편 목록을 그대로 쓰지 않는다.
            string summary = d.CollectedSummary();
            string header = summary.Substring(0, summary.IndexOf('\n'));
            Set(_memories, _rowClues.Count == 0 ? header + "\n" + Strings.Get("ui.fragments_none") : header);

            // 줄 색이 원래 색에서 파편 색으로 갔다가 돌아온다
            if (_highlightT > 0f) _highlightT = Mathf.Max(0f, _highlightT - Time.deltaTime);
            float progress = 1f - _highlightT / Mathf.Max(0.01f, _highlightSeconds);
            Color highlight = Color.Lerp(_memories.color, _highlightColor, Mathf.Sin(progress * Mathf.PI));

            for (int i = 0; i < _memoryRows.Length; i++)
            {
                bool show = i < _rowClues.Count;
                if (_memoryRows[i].gameObject.activeSelf != show) _memoryRows[i].gameObject.SetActive(show);
                if (!show) continue;
                string flag = _rowClues[i];
                string title = d.ClueTitle(flag);
                // 글 앞의 점 대신 구슬 모양을 붙인다.
                if (_memoryRowLabels[i].text != title) _memoryRowLabels[i].text = title;
                bool fresh = _highlightT > 0f && flag == _highlightFlag;
                bool picked = d.IsCombining && flag == d.CombineFirst;
                Color color = picked ? _pickedRowColor : fresh ? highlight : _memories.color;
                if (_memoryRowLabels[i].color != color) _memoryRowLabels[i].color = color;
                Color keyColor = d.ClueColor(flag);
                if (picked) keyColor.a *= _pickedRowColor.a;
                UpdateRowKey(_memoryRowKeys[i], flag, keyColor, fresh ? progress : 1f);
            }
            // 열쇠 줄이 칸 아래로 넘치면 칸을 늘림
            if (_fitMemoryPanel && Application.isPlaying) FitMemoryPanel(_rowClues.Count);
        }

        /// <summary>
        /// 보이는 마지막 열쇠 줄이 단서 칸 안에 들어오도록 칸 높이를 아래로 늘린다. 줄이 적으면 씬에 저장된 높이로 되돌린다.
        /// shownRows(보이는 줄 수), _memoryPanelMinHeight, _memoryPanelBottomPadding을 사용하며, 단서 칸의 높이를 바꾼다.
        /// </summary>
        private void FitMemoryPanel(int shownRows)
        {
            RectTransform panel = _memoryPanel.Panel;
            float height = _memoryPanelMinHeight;
            if (shownRows > 0)
            {
                ((RectTransform)_memoryRows[shownRows - 1].transform).GetWorldCorners(_rowCorners);
                // 칸 위끝에서 마지막 줄 아래끝까지의 거리를 칸 안 좌표로 잰다.
                float rowBottom = panel.rect.yMax - panel.InverseTransformPoint(_rowCorners[0]).y;
                height = Mathf.Max(height, rowBottom + _memoryPanelBottomPadding);
            }
            if (!Mathf.Approximately(panel.rect.height, height)) panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        /// <summary>
        /// 선택지 글 끝에 그 답이 쓰는 구슬 아이콘을 놓는다. 구슬이 없는 답이면 아이콘을 숨긴다.
        /// orb, label, flag(답이 쓰는 구슬, 없으면 null)와 _optionOrbGap을 사용하며, 아이콘의 표시, 무늬, 색, 자리를 바꾼다.
        /// </summary>
        private void PlaceOptionOrb(KeyGraphic orb, Text label, string flag)
        {
            bool show = !string.IsNullOrEmpty(flag);
            if (orb.gameObject.activeSelf != show) orb.gameObject.SetActive(show);
            if (!show) return;
            UpdateRowKey(orb, flag, _director.ClueColor(flag), 1f);
            // 글이 칸보다 길면 칸 오른쪽 끝을 넘지 않게 한다.
            float width = Mathf.Min(label.preferredWidth, label.rectTransform.rect.width);
            Vector2 pos = new Vector2(width + _optionOrbGap + orb.rectTransform.rect.width * 0.5f, orb.rectTransform.anchoredPosition.y);
            if (orb.rectTransform.anchoredPosition != pos) orb.rectTransform.anchoredPosition = pos;
        }

        /// <summary>
        /// 줄의 구슬을 그 파편의 속 무늬와 색으로 맞춘다. 새로 들어온 구슬은 크게 나타났다가 원래 크기로 줄어든다.
        /// 다른 단서와 합쳐야 하는 단서면 문 구슬에서 차지하는 크기만큼의 조각으로, 아니면 온전한 구슬로 그린다.
        /// key, flag(단서 플래그), color, progress(0이면 막 들어옴, 1이면 다 들어옴)를 사용하며, 구슬의 시드, 깨짐, 조각 크기, 색, 크기를 바꾼다.
        /// </summary>
        private void UpdateRowKey(KeyGraphic key, string flag, Color color, float progress)
        {
            key.Seed = KeyGraphic.SeedOf(flag);
            key.Broken = _director.NeedsCombining(flag);
            key.Portion = _director.CluePortion(flag);
            if (key.color != color) key.color = color;
            Vector3 scale = Vector3.one * Mathf.Lerp(_keyPopScale, 1f, Mathf.SmoothStep(0f, 1f, progress));
            if (key.rectTransform.localScale != scale) key.rectTransform.localScale = scale;
        }

        /// <summary>
        /// 눌린 줄의 단서로 단서 칸 왼쪽에 행동 버튼 칸을 열거나 닫는다. 잠깐 꺼내 둔 단서 칸이면 들어가지 않게 고정한다.
        /// 조합 화면이 열려 있으면 버튼 칸 대신 두 번째 단서로 고른다(고르는 중이 아니면 무시한다).
        /// row(줄 번호)와 _rowClues를 사용하며, 버튼 칸 상태, 조합 화면 상태, _peeking을 바꾼다.
        /// </summary>
        private void OpenClueActions(int row)
        {
            if (row >= _rowClues.Count) return;
            var rowRect = (RectTransform)_memoryRows[row].transform;
            if (_combiner.IsOpen)
            {
                if (_combiner.IsSelecting) _combiner.PickSecond(_rowClues[row], ClueActionMenu.KeyStartOf(rowRect));
                return;
            }
            _peeking = false;
            _clueActions.Toggle(_rowClues[row], rowRect);
        }

        /// <summary>
        /// 재생 중인 줄 강조와 기다리는 목록 꺼내기를 바로 지운다.
        /// 입력값은 없으며, _highlightT와 _peekPending을 바꾼다.
        /// </summary>
        private void OnFeedbackCleared()
        {
            _highlightT = 0f;
            _peekPending = false;
        }

        /// <summary>
        /// 강조 중이면 기억 목록에서 새 파편 줄에 색을 입히고 남은 시간을 줄인다.
        /// summary와 _highlightT를 사용하며, 색을 입힌 목록 글을 반환하고 _highlightT를 바꾼다.
        /// </summary>
        private string HighlightedSummary(string summary)
        {
            if (_highlightT <= 0f) return summary;
            _highlightT = Mathf.Max(0f, _highlightT - Time.deltaTime);
            // 줄 색이 원래 색에서 파편 색으로 갔다가 원래 색으로 돌아오도록 계산
            float progress = 1f - _highlightT / Mathf.Max(0.01f, _highlightSeconds);
            Color color = Color.Lerp(_memories.color, _highlightColor, Mathf.Sin(progress * Mathf.PI));
            string hex = ColorUtility.ToHtmlStringRGBA(color);
            string target = "· " + _director.ClueTitle(_highlightFlag);
            string[] lines = summary.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                if (lines[i] == target) lines[i] = $"<color=#{hex}>{target}</color>";
            return string.Join("\n", lines);
        }

        // 신뢰를 없애며 신뢰도 막대의 핸들, 채움, 색을 맞추던 처리를 지움

        /// <summary>
        /// 선택지가 버튼보다 많으면(예: 선택지 3개 + 뒤로가기) Play 중에 마지막 버튼을 복제해 늘린다.
        /// 복제한 버튼은 씬에 저장되지 않는다. count를 사용하며, _optionButtons와 _optionLabels를 늘린다.
        /// </summary>
        private void EnsureButtons(int count)
        {
            if (!Application.isPlaying || count <= _optionButtons.Length || _optionButtons.Length == 0) return;
            Button last = _optionButtons[_optionButtons.Length - 1];
            if (last == null) return;
            if (_bandMax < 0f) RememberBand();
            var buttons = new List<Button>(_optionButtons);
            var labels = new List<Text>(_optionLabels);
            // 복제한 버튼의 구슬 아이콘도 함께 늘림
            var orbs = new List<KeyGraphic>(_optionOrbs);
            while (buttons.Count < count)
            {
                int idx = buttons.Count;
                Button b = Instantiate(last, last.transform.parent);
                b.name = $"선택지 {idx + 1}";
                // 복제하면 원래 버튼의 클릭 연결(ChooseOption2)까지 따라오므로 새로 건다.
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(() => { if (_director != null && _director.AcceptInput) _director.ChooseOption(idx); });
                buttons.Add(b);
                labels.Add(b.GetComponentInChildren<Text>(true));
                orbs.Add(b.GetComponentInChildren<KeyGraphic>(true));
            }
            _optionButtons = buttons.ToArray();
            _optionLabels = labels.ToArray();
            _optionOrbs = orbs.ToArray();
        }

        // 원래 버튼들이 차지하던 세로 범위 (anchor y). 보이는 버튼 수에 맞춰 이 안을 나눠 쓴다.
        [System.NonSerialized] private float _bandMin = -1f, _bandMax = -1f, _bandGap;
        [System.NonSerialized] private int _laidOut = -1;
        // 공통 선택지 버튼의 씬 저장 자리 기억
        [System.NonSerialized] private bool _returnAnchorSaved;
        [System.NonSerialized] private Vector2 _returnAnchorMin;
        [System.NonSerialized] private Vector2 _returnAnchorMax;

        /// <summary>
        /// 원래 버튼들이 차지하던 세로 범위와 간격을 기억한다.
        /// _optionButtons를 사용하며, _bandMin/_bandMax/_bandGap을 쓴다.
        /// </summary>
        private void RememberBand()
        {
            _bandMin = 1f; _bandMax = 0f;
            float h = 0f;
            int n = 0;
            foreach (Button b in _optionButtons)
            {
                if (b == null) continue;
                var rt = (RectTransform)b.transform;
                _bandMin = Mathf.Min(_bandMin, rt.anchorMin.y);
                _bandMax = Mathf.Max(_bandMax, rt.anchorMax.y);
                h += rt.anchorMax.y - rt.anchorMin.y;
                n++;
            }
            _bandGap = n > 1 ? Mathf.Max(0f, (_bandMax - _bandMin - h) / (n - 1)) : 0f;
        }

        /// <summary>
        /// Play 중에 공통 선택지 버튼을 보이는 선택지 바로 다음 칸에 놓는다. 다음 칸이 없으면 씬에 저장된 자리로 돌아간다.
        /// 보이는 선택지 수 count를 사용하며, _returnButton의 anchor를 바꾼다.
        /// </summary>
        private void PlaceReturnButton(int count)
        {
            if (!Application.isPlaying) return;
            var rt = (RectTransform)_returnButton.transform;
            if (!_returnAnchorSaved)
            {
                _returnAnchorSaved = true;
                _returnAnchorMin = rt.anchorMin;
                _returnAnchorMax = rt.anchorMax;
            }
            // 선택지를 다시 배치한 뒤에는 다음 버튼 자리가 예전 배치라 겹치므로 씬 저장 자리를 씀
            bool hasSlot = _laidOut < 0 && count < _optionButtons.Length;
            RectTransform slot = hasSlot ? (RectTransform)_optionButtons[count].transform : null;
            rt.anchorMin = hasSlot ? slot.anchorMin : _returnAnchorMin;
            rt.anchorMax = hasSlot ? slot.anchorMax : _returnAnchorMax;
        }

        /// <summary>
        /// Play 중에 버튼이 원래보다 많아졌을 때만, 보이는 버튼 수에 맞춰 세로로 고르게 다시 놓는다.
        /// count를 사용하며, 버튼들의 anchor를 바꾼다.
        /// </summary>
        private void LayoutButtons(int count)
        {
            if (!Application.isPlaying || _bandMax < 0f || count == _laidOut || count <= 0) return;
            _laidOut = count;
            float slot = (_bandMax - _bandMin - _bandGap * (count - 1)) / count;
            for (int i = 0; i < count && i < _optionButtons.Length; i++)
            {
                if (_optionButtons[i] == null) continue;
                var rt = (RectTransform)_optionButtons[i].transform;
                float top = _bandMax - i * (slot + _bandGap);
                rt.anchorMin = new Vector2(rt.anchorMin.x, top - slot);
                rt.anchorMax = new Vector2(rt.anchorMax.x, top);
            }
        }

        /// <summary>
        /// 빈 줄이 아닌 각 문단 앞에 표시를 붙인다.
        /// text, prefix를 사용하며, 표시가 붙은 글을 반환한다.
        /// </summary>
        private static string Prefixed(string text, string prefix)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                bool startsParagraph = i == 0 || lines[i - 1].Trim().Length == 0;
                if (lines[i].Trim().Length > 0 && startsParagraph) lines[i] = prefix + lines[i];
                else if (lines[i].Trim().Length > 0) lines[i] = new string(' ', prefix.Length) + lines[i];
            }
            return string.Join("\n", lines);
        }

        /// <summary>
        /// 대화 칸 글을 말과 독백에 맞는 모양으로 바꾼다. 말이면 각 줄의 큰따옴표를 떼고, 독백이면 _thoughtColor 기울임으로 감싼다.
        /// text와 thought(독백인지)를 사용하며, 바꾼 글을 반환한다.
        /// </summary>
        private string MarkSpeech(string text, bool thought)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (thought) return $"<i><color=#{ColorUtility.ToHtmlStringRGBA(_thoughtColor)}>{text}</color></i>";
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++) lines[i] = Unquoted(lines[i]);
            return string.Join("\n", lines);
        }

        /// <summary>
        /// 큰따옴표로 감싼 줄에서 앞뒤 따옴표를 뗀다. 따옴표로 시작하지 않는 줄은 그대로 둔다.
        /// line을 사용하며, 따옴표를 뗀 줄을 반환한다.
        /// </summary>
        private static string Unquoted(string line)
        {
            string s = line.Trim();
            if (s.Length == 0 || (s[0] != '"' && s[0] != '“')) return line;
            s = s.Substring(1);
            if (s.Length > 0 && (s[s.Length - 1] == '"' || s[s.Length - 1] == '”')) s = s.Substring(0, s.Length - 1);
            return s;
        }

        /// <summary>
        /// 이름 칸을 켜거나 끄고, 켜면 지금 손님의 이름을 쓴다.
        /// show와 speaker(원래 이름, 자기소개 전이면 ???)를 사용하며, _nameBox의 활성 상태와 _nameLabel의 글을 바꾼다.
        /// </summary>
        private void UpdateNameBox(bool show, string speaker)
        {
            if (_nameBox.activeSelf != show) _nameBox.SetActive(show);
            if (!show) return;
            string name = Strings.Name(speaker);
            if (_nameLabel.text != name) _nameLabel.text = name;
        }

        /// <summary>
        /// Text에 글을 쓴다. Typewriter가 있으면 한 글자씩 찍는다.
        /// t, s를 사용하며, Text의 글을 바꾼다.
        /// </summary>
        private static void Set(Text t, string s) => Typewriter.SetText(t, s ?? "");
    }
}
