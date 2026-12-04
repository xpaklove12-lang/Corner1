using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 미로 화면의 UI를 맡는다. 잠긴 문의 의문 문장과 자물쇠, 파편 목록 칸(줄, 구슬, 강조, 잠깐 꺼내기), 단서 행동 버튼과 조합 화면, 손님 얼굴 칸을 디렉터 상태에 맞춘다.
    /// 대화 칸과 선택지는 DialogueUI가 맡는다.
    /// </summary>
    public class MazeUI : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("대화 칸. 새 파편을 얻은 뒤 대화 칸이 내려가야 파편 목록 칸을 잠깐 꺼낸다")]
        [SerializeField] private RisingPanel _dialoguePanel;
        [Tooltip("공통 UI의 만남 UI 묶음. 만남 화면에서만 보이도록 이 묶음의 투명도와 입력 받기를 미로 UI에 그대로 따른다")]
        [SerializeField] private CanvasGroup _encounterGroup;
        [Tooltip("미로 UI 캔버스의 묶음. 만남 UI 묶음을 따라 보이고 숨는다")]
        [SerializeField] private CanvasGroup _group;
        [Tooltip("잠긴 문에 막혔을 때 내담자에 대한 의문을 띄우는 화면 가운데 자막")]
        [SerializeField] private CenterCaption _gateQuestion;
        [Tooltip("의문 문장 창의 구슬 홈. 그 문을 여는 구슬의 색으로 칠한다")]
        [SerializeField] private LockGraphic _gateLock;

        [Header("내담자 얼굴")]
        [Tooltip("지금 상담 중인 내담자의 초상화를 넣는 칸")]
        [SerializeField] private Image _clientFace;
        [Tooltip("얼굴 칸 전체. 책상 화면에서 미로에 들어가기 전에는 숨긴다")]
        [SerializeField] private GameObject _clientFacePanel;

        [Header("기억 목록 강조")]
        [Tooltip("새로 얻은 파편 줄이 원래 색으로 돌아오는 시간(초)")]
        [SerializeField] private float _highlightSeconds = 0.6f;

        [Header("기억 목록 줄")]
        [Tooltip("기억 목록의 머리글. 줄 버튼이 없으면 목록 전체를 이 글 하나로 보여 준다")]
        [SerializeField] private Text _memories;
        [Tooltip("주운 파편을 한 줄씩 보여 주는 버튼. 비우면 기억 목록 글 하나로 보여 준다")]
        [SerializeField] private Button[] _memoryRows = new Button[0];
        [SerializeField] private Text[] _memoryRowLabels = new Text[0];
        [Tooltip("줄마다 글 왼쪽에 붙는 구슬 모양. 파편마다 속 무늬가 다르고, 색은 미로 속 그 파편의 색이다")]
        [SerializeField] private KeyGraphic[] _memoryRowKeys = new KeyGraphic[0];
        [Tooltip("새로 얻은 파편 줄의 구슬이 들어올 때 처음 크기 배율")]
        [SerializeField] private float _keyPopScale = 1.8f;
        [Tooltip("줄을 눌렀을 때 단서 칸 왼쪽에 여는 사용하기, 조사하기, 조합하기 버튼 칸")]
        [SerializeField] private ClueActionMenu _clueActions;
        [Tooltip("지정하면 문 질문을 문 화면이 열린 동안에만 보인다")]
        [SerializeField] private DoorScreen _doorScreen;
        [Tooltip("조합하기로 여는 조합 화면. 여는 동안 줄을 누르면 두 번째 단서로 고른다")]
        [SerializeField] private ClueCombiner _combiner;
        [Tooltip("조합 화면에서 처음 고른 단서 줄의 흐린 색")]
        [SerializeField] private Color _pickedRowColor = new Color(1f, 1f, 1f, 0.35f);
        [Tooltip("Tab으로 꺼내고 넣는 파편 목록 칸. 처음에는 숨겨 둔다")]
        [SerializeField] private SidePanel _memoryPanel;
        [Tooltip("새 파편을 얻은 뒤 파편 목록 칸이 잠깐 나와 있는 시간(초). 회상이나 파편 글 읽기가 끝난 뒤부터 센다")]
        [SerializeField] private float _peekSeconds = 2.5f;
        [Tooltip("켜면 열쇠 줄이 칸 아래로 넘칠 때 단서 칸을 마지막 줄 아래까지 늘린다. 줄이 적으면 씬에 저장된 높이로 둔다")]
        [SerializeField] private bool _fitMemoryPanel;
        [Tooltip("단서 칸을 늘릴 때 마지막 열쇠 줄 아래에 남기는 여백(캔버스 단위)")]
        [SerializeField] private float _memoryPanelBottomPadding = 26f;

        private float _highlightT;
        private string _highlightFlag;
        private Color _highlightColor;
        private readonly List<string> _rowClues = new List<string>();
        // 새 파편으로 목록을 잠깐 꺼낼 차례를 기다리는지, 잠깐 꺼내 둔 중인지, 남은 시간
        private bool _peekPending;
        private bool _peeking;
        private float _peekT;
        // 단서 칸의 씬에 저장된 높이와 줄 모서리를 재는 배열
        private float _memoryPanelMinHeight;
        private readonly Vector3[] _rowCorners = new Vector3[4];

        void Awake()
        {
            for (int i = 0; i < _memoryRows.Length; i++)
            {
                int row = i;
                _memoryRows[i].onClick.AddListener(() => OpenClueActions(row));
            }
            // 단서 칸을 늘렸다 줄일 때 돌아올 씬 저장 높이를 기억함
            _memoryPanelMinHeight = _memoryPanel.Panel.rect.height;
        }

        // 파편 획득과 연출 정리 이벤트 구독
        void OnEnable()
        {
            if (_director != null) _director.Inventory.ClueAdded += OnClueAdded;
            MemoryFragment.FeedbackCleared += OnFeedbackCleared;
        }

        void OnDisable()
        {
            if (_director != null) _director.Inventory.ClueAdded -= OnClueAdded;
            MemoryFragment.FeedbackCleared -= OnFeedbackCleared;
        }

        void Update()
        {
            FollowEncounterGroup();
            EyeMazeDirector d = _director;
            UpdateClientFace(d);
            UpdateMemoryPanel(d);
            // 단서 칸이 들어가면 버튼 칸도 닫는다.
            if (!_memoryPanel.IsShown && _clueActions.IsOpen) _clueActions.Close();
            // 잠긴 문 옆에 있는 동안 그 문의 의문 문장을 화면 가운데에 띄운다.
            string question = d.Inquiry.ActiveGateQuestion;
            // 문 여는 장면이 나오는 동안에는 의문 창을 내림
            bool showQuestion = question != null && !d.Keys.View.Pending
                && (_doorScreen == null || _doorScreen.IsDoorOpen);
            _gateQuestion.SetShown(showQuestion, showQuestion ? d.Client.Personalize(question) : null);
            // 자물쇠는 그 문을 여는 열쇠의 색이다.
            Color? lockColor = question != null ? d.Inquiry.ActiveGateKeyColor() : null;
            if (lockColor.HasValue && _gateLock.color != lockColor.Value) _gateLock.color = lockColor.Value;
            // 줄 버튼이 있으면 머리글만 글로 쓰고 파편은 줄 버튼으로 보인다.
            if (_memoryRows.Length == 0) Set(_memories, HighlightedSummary(d.Fragments.CollectedSummary()));
            else UpdateMemoryRows(d);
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
            if (d.Keys.View.Pending || d.Judge.AbyssPulling || d.Inquiry.Conclusion.Active)
            {
                if (_memoryPanel.IsShown) _memoryPanel.SetShown(false);
                return;
            }
            // 조합 화면이 열려 있는 동안에는 단서 칸을 그대로 열어 둔다.
            if (d.Combine.IsCombining) return;
            // 문이 열리는 연출 동안에는 단서 칸을 넣어 두고 Tab을 받지 않는다.
            if (d.Gates.IsRevealing)
            {
                _peeking = false;
                if (_memoryPanel.IsShown) _memoryPanel.SetShown(false);
                return;
            }
            // 새 파편을 얻었으면 조사 글과 그 파편의 대화가 끝나 대화 칸이 내려간 뒤 목록을 잠깐 꺼내고 그 줄을 강조한다.
            // 회상 방을 없애며 회상 재생 중 조건을 지움
            if (_peekPending && !d.Judge.IsReading && !d.Judge.ClueRevealHeld && _dialoguePanel.IsLowered)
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
            if (ModalInput.Blocks(Modal.Encounter)) return;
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
            ClientCase c = d.Client.ActiveCase;
            Sprite face = c != null && c.Npc != null ? c.Npc.Portrait : null;
            if (_clientFace.sprite != face) _clientFace.sprite = face;
            bool show = face != null;
            if (_clientFace.enabled != show) _clientFace.enabled = show;
            bool panel = !d.Judge.ClientFaceHidden;
            if (_clientFacePanel.activeSelf != panel) _clientFacePanel.SetActive(panel);
        }

        /// <summary>
        /// 새로 들어온 단서(주운 파편이나 조합한 구슬)를 기억하고, 조사 글과 대화가 끝나면 목록을 잠깐 꺼내 그 줄을 강조하게 한다.
        /// flag를 사용하며, _highlightFlag, _highlightColor, _highlightT, _peekPending을 바꾼다.
        /// </summary>
        private void OnClueAdded(string flag)
        {
            _highlightFlag = flag;
            _highlightColor = _director.Inventory.ClueColor(flag);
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
            foreach (string flag in d.Inventory.Clues())
                if (_rowClues.Count < _memoryRows.Length) _rowClues.Add(flag);

            // 머리글만 쓰고, 단서 칸에 남은 단서가 없으면 '비어 있음' 줄을 붙인다.
            // 주운 파편을 모두 쓴 뒤에도 요약 글의 파편 목록을 그대로 쓰지 않는다.
            string summary = d.Fragments.CollectedSummary();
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
                string title = d.Inventory.ClueTitle(flag);
                // 글 앞의 점 대신 구슬 모양을 붙인다.
                if (_memoryRowLabels[i].text != title) _memoryRowLabels[i].text = title;
                bool fresh = _highlightT > 0f && flag == _highlightFlag;
                bool picked = d.Combine.IsCombining && flag == d.Combine.CombineFirst;
                Color color = picked ? _pickedRowColor : fresh ? highlight : _memories.color;
                Color keyColor = d.Inventory.ClueColor(flag);
                if (picked) keyColor.a *= _pickedRowColor.a;
                if (_memoryRowLabels[i].color != color) _memoryRowLabels[i].color = color;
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
        /// 줄의 구슬을 그 파편의 속 무늬와 색으로 맞춘다. 새로 들어온 구슬은 크게 나타났다가 원래 크기로 줄어든다.
        /// 다른 단서와 합쳐야 하는 단서면 문 구슬에서 차지하는 크기만큼의 조각으로, 아니면 온전한 구슬로 그린다.
        /// key, flag(단서 플래그), color, progress(0이면 막 들어옴, 1이면 다 들어옴)를 사용하며, 구슬의 시드, 깨짐, 조각 크기, 색, 크기를 바꾼다.
        /// </summary>
        private void UpdateRowKey(KeyGraphic key, string flag, Color color, float progress)
        {
            key.Seed = KeyGraphic.SeedOf(flag);
            key.Broken = _director.Inventory.NeedsCombining(flag);
            key.Portion = _director.Inventory.CluePortion(flag);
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
            string target = "· " + _director.Inventory.ClueTitle(_highlightFlag);
            string[] lines = summary.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                if (lines[i] == target) lines[i] = $"<color=#{hex}>{target}</color>";
            return string.Join("\n", lines);
        }

        /// <summary>
        /// 미로 UI 캔버스를 공통 UI의 만남 UI 묶음과 같은 투명도, 입력 받기 상태로 맞춘다. 만남 화면이 아닐 때 미로 UI가 함께 숨는다.
        /// _encounterGroup을 사용하며, _group의 투명도, 상호작용, 입력 막기를 바꾼다.
        /// </summary>
        private void FollowEncounterGroup()
        {
            if (_encounterGroup == null || _group == null) return;
            if (!Mathf.Approximately(_group.alpha, _encounterGroup.alpha)) _group.alpha = _encounterGroup.alpha;
            if (_group.interactable != _encounterGroup.interactable) _group.interactable = _encounterGroup.interactable;
            if (_group.blocksRaycasts != _encounterGroup.blocksRaycasts) _group.blocksRaycasts = _encounterGroup.blocksRaycasts;
        }

        /// <summary>
        /// 글을 글자 연출로 바꾼다. t와 s를 사용하며, t의 목표 글을 바꾼다.
        /// </summary>
        private static void Set(Text t, string s) => Typewriter.SetText(t, s ?? "");
    }
}
