using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>디렉터 상태를 UI에 보여준다. 에디트 모드에서도 갱신된다.</summary>
    [ExecuteAlways]
    public class EyeMazeUI : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField, FormerlySerializedAs("director")] private EyeMazeDirector _director;

        [Header("글")]
        [SerializeField, FormerlySerializedAs("situation")] private Text _situation;
        [SerializeField, FormerlySerializedAs("message")] private Text _message;
        [Tooltip("기억 목록 머리글. 비우면 기억 목록을 그리지 않는다")]
        [SerializeField, FormerlySerializedAs("memories")] private Text _memories;
        [Tooltip("단서 대화와 엔딩 중에만 켜는 패널 (장면 설명, 반응, 선택지)")]
        [SerializeField] private GameObject[] _talkPanels = new GameObject[0];
        [Tooltip("상황 앞에 붙는 표시")]
        [SerializeField, FormerlySerializedAs("situationPrefix")] private string _situationPrefix = "▶ ";
        [Tooltip("대화(반응) 앞에 붙는 표시")]
        [SerializeField, FormerlySerializedAs("messagePrefix")] private string _messagePrefix = "* ";

        [Header("선택지")]
        [SerializeField, FormerlySerializedAs("optionButtons")] private Button[] _optionButtons = new Button[3];
        [SerializeField, FormerlySerializedAs("optionLabels")] private Text[] _optionLabels = new Text[3];

        [Header("부담감 게이지")]
        [Tooltip("부담감 게이지의 채움. 피벗을 왼쪽에 두고 가로 스케일로 채운다")]
        [SerializeField] private RectTransform _burdenFill;
        [Tooltip("부담감에 따라 색이 바뀌는 채움 그림")]
        [SerializeField] private Graphic _burdenFillGraphic;
        [Tooltip("부담감이 0일 때 채움 색")]
        [SerializeField] private Color _burdenLowColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        [Tooltip("부담감이 가득일 때 채움 색")]
        [SerializeField] private Color _burdenHighColor = new Color(0.75f, 0.08f, 0.1f, 1f);
        [Tooltip("이 값(0~1) 이상이면 채움이 맥동한다")]
        [SerializeField, Range(0f, 1f)] private float _burdenPulseFrom = 0.8f;
        [Tooltip("맥동 한 번의 시간(초)")]
        [SerializeField] private float _burdenPulseSeconds = 0.9f;
        [Tooltip("맥동할 때 가장 어두워지는 밝기 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _burdenPulseMin = 0.55f;
        [Tooltip("대화로 부담감이 갑자기 바뀔 때 게이지가 따라가는 속도 (초당 0~1 비율)")]
        [SerializeField] private float _burdenAnimSpeed = 0.5f;
        [Tooltip("깜빡일 때 함께 가려지는 부담감 게이지 그림")]
        [SerializeField] private Graphic[] _burdenGraphics = new Graphic[0];

        [NonSerialized] private float _burdenShown = -1f;
        [NonSerialized] private float _burdenAlpha = -1f;

        // 기억 목록 줄 강조 시간과 현재 강조 상태 추가
        [Header("기억 목록 강조")]
        [Tooltip("새로 얻은 파편 줄이 원래 색으로 돌아오는 시간(초)")]
        [SerializeField] private float _highlightSeconds = 0.6f;

        [NonSerialized] private float _highlightT;
        [NonSerialized] private string _highlightTitle;
        [NonSerialized] private Color _highlightColor;

        // 기억 목록을 줄마다 누를 수 있는 버튼으로 표시
        [Header("기억 목록 줄")]
        [Tooltip("주운 파편을 한 줄씩 보여 주는 버튼. 비우면 기억 목록 글 하나로 보여 준다")]
        [SerializeField] private Button[] _memoryRows = new Button[0];
        [SerializeField] private Text[] _memoryRowLabels = new Text[0];
        [Tooltip("줄을 눌렀을 때 여는 파편 요약 패널")]
        [SerializeField] private FragmentRecapUI _recap;

        [NonSerialized] private readonly List<MemoryFragment> _rowFragments = new List<MemoryFragment>();

        // 깜빡임 전체 화면 페이드 필드 제거

        void Awake()
        {
            // 줄 버튼 클릭은 Play를 시작할 때 한 번만 연결한다.
            if (!Application.isPlaying) return;
            for (int i = 0; i < _memoryRows.Length; i++)
            {
                int row = i;
                _memoryRows[i].onClick.AddListener(() => OpenRecap(row));
            }
        }

        // 파편 획득과 연출 정리 이벤트 구독
        void OnEnable()
        {
            MemoryFragment.PickedUp += OnFragmentPickedUp;
            MemoryFragment.FeedbackCleared += OnFeedbackCleared;
        }

        void OnDisable()
        {
            MemoryFragment.PickedUp -= OnFragmentPickedUp;
            MemoryFragment.FeedbackCleared -= OnFeedbackCleared;
        }

        void Update()
        {
            EyeMazeDirector d = _director;
            if (d == null) return;
            Person p = d.Person;

            // 장면 설명, 반응, 선택지 패널은 단서 대화와 엔딩 중에만 보인다. 에디트 모드에서는 씬에 저장된 대로 둔다.
            bool talking = d.InClueTalk || d.CurrentMode == EyeMazeDirector.Mode.Ending;
            if (Application.isPlaying)
                foreach (GameObject panel in _talkPanels)
                    if (panel.activeSelf != talking) panel.SetActive(talking);

            string sit;
            if (d.CurrentMode == EyeMazeDirector.Mode.Ending)
            {
                EndingDef e = d.CurrentEnding;
                sit = e != null && !string.IsNullOrEmpty(e.Situation) ? e.Situation : Strings.Get("ui.ending_situation", ("name", p != null ? Strings.Name(p.DisplayName) : ""));
            }
            else sit = d.InClueTalk ? d.ClueSituation : "";
            // 공용 문구 속 이름과 대명사를 지금 손님에 맞춘다.
            sit = d.Personalize(sit);
            Set(_situation, string.IsNullOrEmpty(sit) ? "" : _situationPrefix + sit);
            Set(_message, talking ? Prefixed(d.Personalize(d.Message), _messagePrefix) : "");
            // 새로 얻은 파편 줄을 강조해 표시
            // 줄 버튼이 있으면 머리글만 글로 쓰고 파편은 줄 버튼으로 보인다
            if (_memories != null)
            {
                if (_memoryRows.Length == 0) Set(_memories, HighlightedSummary(d.CollectedSummary()));
                else UpdateMemoryRows(d);
            }

            // 선택지 결과를 한 줄씩 넘기는 동안에는 선택지를 숨긴다.
            IReadOnlyList<EyeMazeDirector.ChoiceView> choices = d.CurrentMode == EyeMazeDirector.Mode.Talk && !d.IsReadingResponse
                ? d.CurrentChoices() : System.Array.Empty<EyeMazeDirector.ChoiceView>();
            EnsureButtons(choices.Count);
            LayoutButtons(choices.Count);
            for (int i = 0; i < _optionButtons.Length; i++)
            {
                bool show = i < choices.Count;
                if (_optionButtons[i] != null && _optionButtons[i].gameObject.activeSelf != show)
                    _optionButtons[i].gameObject.SetActive(show);
                if (!show || i >= _optionLabels.Length) continue;
                EyeMazeDirector.ChoiceView c = choices[i];
                // 번호와 글을 잇는 순서도 언어별 글(ui.choice)이 정한다.
                Set(_optionLabels[i], Strings.Get("ui.choice", ("n", i + 1), ("text", c.Available ? c.Text : Strings.Get("ui.locked_choice"))));

            }

            UpdateBurdenGauge(d.Burden);

            // 눈꺼풀이 닫히는 만큼 부담감 게이지를 가린다.
            float burdenAlpha = 1f - d.BlinkAmount;
            if (!Mathf.Approximately(burdenAlpha, _burdenAlpha))
            {
                _burdenAlpha = burdenAlpha;
                foreach (Graphic g in _burdenGraphics) g.canvasRenderer.SetAlpha(burdenAlpha);
            }
        }

        /// <summary>
        /// 새로 얻은 파편의 이름과 색을 기억하고 줄 강조를 시작한다.
        /// fragment를 사용하며, _highlightTitle, _highlightColor, _highlightT를 바꾼다.
        /// </summary>
        private void OnFragmentPickedUp(MemoryFragment fragment)
        {
            _highlightTitle = fragment.Title;
            _highlightColor = fragment.Tint;
            _highlightT = _highlightSeconds;
        }

        /// <summary>
        /// 기억 목록의 머리글을 쓰고, 주운 파편을 줄 버튼에 하나씩 채운 뒤 남는 줄을 숨긴다. 새로 얻은 파편의 줄은 색을 강조한다.
        /// d의 파편 목록과 요약 글, _highlightT를 사용하며, _memories 글, 줄 버튼의 활성 상태와 글, 글 색, _rowFragments, _highlightT를 바꾼다.
        /// </summary>
        private void UpdateMemoryRows(EyeMazeDirector d)
        {
            _rowFragments.Clear();
            foreach (MemoryFragment f in d.Fragments)
                if (f.Collected && _rowFragments.Count < _memoryRows.Length) _rowFragments.Add(f);

            // 주운 파편이 없으면 요약 글의 '아직 없음' 줄까지 그대로 쓴다.
            string summary = d.CollectedSummary();
            Set(_memories, _rowFragments.Count == 0 ? summary : summary.Substring(0, summary.IndexOf('\n')));

            // 줄 색이 원래 색에서 파편 색으로 갔다가 돌아온다
            if (_highlightT > 0f) _highlightT = Mathf.Max(0f, _highlightT - Time.deltaTime);
            float progress = 1f - _highlightT / Mathf.Max(0.01f, _highlightSeconds);
            Color highlight = Color.Lerp(_memories.color, _highlightColor, Mathf.Sin(progress * Mathf.PI));

            for (int i = 0; i < _memoryRows.Length; i++)
            {
                bool show = i < _rowFragments.Count;
                if (_memoryRows[i].gameObject.activeSelf != show) _memoryRows[i].gameObject.SetActive(show);
                if (!show) continue;
                string title = _rowFragments[i].Title;
                string line = "· " + title;
                if (_memoryRowLabels[i].text != line) _memoryRowLabels[i].text = line;
                Color color = _highlightT > 0f && title == _highlightTitle ? highlight : _memories.color;
                if (_memoryRowLabels[i].color != color) _memoryRowLabels[i].color = color;
            }
        }

        /// <summary>
        /// 눌린 줄의 파편으로 요약 패널을 연다.
        /// row(줄 번호)와 _rowFragments를 사용하며, 요약 패널의 상태를 바꾼다.
        /// </summary>
        private void OpenRecap(int row)
        {
            if (row < _rowFragments.Count) _recap.Open(_rowFragments[row]);
        }

        /// <summary>
        /// 재생 중인 줄 강조를 바로 지운다.
        /// 입력값은 없으며, _highlightT를 0으로 바꾼다.
        /// </summary>
        private void OnFeedbackCleared() => _highlightT = 0f;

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
            string target = "· " + _highlightTitle;
            string[] lines = summary.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                if (lines[i] == target) lines[i] = $"<color=#{hex}>{target}</color>";
            return string.Join("\n", lines);
        }

        /// <summary>
        /// 부담감 게이지의 채움 길이와 색을 부담감에 맞추고, 거의 찼으면 맥동시킨다.
        /// burden(0~1), _burdenAnimSpeed, 색과 맥동 설정을 사용하며, _burdenShown, 채움의 가로 스케일과 색을 바꾼다.
        /// </summary>
        private void UpdateBurdenGauge(float burden)
        {
            // Play에서는 게이지가 실제 값을 일정한 속도로 따라가 차오르거나 줄어드는 모습이 보인다. 에디트 모드에서는 바로 맞춘다.
            bool snap = !Application.isPlaying || _burdenShown < 0f;
            _burdenShown = snap ? burden : Mathf.MoveTowards(_burdenShown, burden, _burdenAnimSpeed * Time.deltaTime);
            Vector3 scale = new Vector3(_burdenShown, 1f, 1f);
            if (_burdenFill.localScale != scale) _burdenFill.localScale = scale;

            Color c = Color.Lerp(_burdenLowColor, _burdenHighColor, _burdenShown);
            if (Application.isPlaying && _burdenShown >= _burdenPulseFrom)
            {
                // 깜빡임이나 창으로 시간이 멈춰도 맥동이 이어지도록 실제 시간을 쓴다.
                float wave = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime / Mathf.Max(0.05f, _burdenPulseSeconds) * Mathf.PI * 2f);
                float k = Mathf.Lerp(_burdenPulseMin, 1f, wave);
                c = new Color(c.r * k, c.g * k, c.b * k, c.a);
            }
            if (_burdenFillGraphic.color != c) _burdenFillGraphic.color = c;
        }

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
            while (buttons.Count < count)
            {
                int idx = buttons.Count;
                Button b = Instantiate(last, last.transform.parent);
                b.name = $"선택지 {idx + 1}";
                // 복제하면 원래 버튼의 클릭 연결(ChooseOption2)까지 따라오므로 새로 건다.
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(() => { if (_director != null) _director.ChooseOption(idx); });
                buttons.Add(b);
                labels.Add(b.GetComponentInChildren<Text>(true));
            }
            _optionButtons = buttons.ToArray();
            _optionLabels = labels.ToArray();
        }

        // 원래 버튼들이 차지하던 세로 범위 (anchor y). 보이는 버튼 수에 맞춰 이 안을 나눠 쓴다.
        [System.NonSerialized] private float _bandMin = -1f, _bandMax = -1f, _bandGap;
        [System.NonSerialized] private int _laidOut = -1;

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
        /// Text에 글을 쓴다. Typewriter가 있으면 한 글자씩 찍는다.
        /// t, s를 사용하며, Text의 글을 바꾼다.
        /// </summary>
        private static void Set(Text t, string s) => Typewriter.SetText(t, s ?? "");
    }
}
