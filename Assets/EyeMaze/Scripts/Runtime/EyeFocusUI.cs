using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 눈에만 집중하는 화면의 UI. 상황마다 화면 하나만 켠다(단서, 반응, 엔딩, 들여다보는 중에는 없음).
    /// 부담감은 위쪽 가로 게이지로 늘 보여 준다. 에디트 모드에서도 갱신되고, 미리 볼 화면을 고르면 그 화면만 켠다.
    /// </summary>
    [ExecuteAlways]
    public class EyeFocusUI : MonoBehaviour
    {
        /// <summary>상황마다 보이는 화면</summary>
        public enum FocusScreen { None, Clue, Response, Ending }

        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;

        [Header("편집 미리보기")]
        [Tooltip("에디트 모드에서 이 화면만 켜서 본다. None이면 씬에 저장된 대로 둔다")]
        [SerializeField] private FocusScreen _editPreview = FocusScreen.None;

        [Header("단서 화면")]
        [Tooltip("단서를 주웠을 때 뜨는 화면 (단서 글과 선택지)")]
        [SerializeField] private GameObject _cluePanel;
        [SerializeField] private Text _clueText;
        [SerializeField] private Button[] _optionButtons = new Button[3];
        [SerializeField] private Text[] _optionLabels = new Text[3];
        [Tooltip("단서 글 앞에 붙는 표시")]
        [SerializeField] private string _cluePrefix = "▶ ";

        [Header("반응 화면")]
        [Tooltip("말을 고른 뒤 손님의 반응을 한 줄씩 보여 주는 화면")]
        [SerializeField] private GameObject _responsePanel;
        [SerializeField] private Text _responseText;
        [Tooltip("반응 앞에 붙는 표시")]
        [SerializeField] private string _responsePrefix = "* ";

        [Header("엔딩 화면")]
        [Tooltip("엔딩 설명과 엔딩 대사를 보여 주는 화면")]
        [SerializeField] private GameObject _endingPanel;
        [SerializeField] private Text _endingSituation;
        [SerializeField] private Text _endingLine;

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

        void Update()
        {
            EyeMazeDirector d = _director;
            if (d == null) return;

            // Play에서는 디렉터 상태로, 에디트 모드에서는 미리 볼 화면을 골랐을 때만 화면을 바꾼다.
            if (Application.isPlaying) ShowOnly(ScreenOf(d));
            else if (_editPreview != FocusScreen.None) ShowOnly(_editPreview);

            if (Application.isPlaying)
            {
                UpdateClue(d);
                UpdateResponse(d);
                UpdateEnding(d);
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
        /// 디렉터 상태에 맞는 화면을 고른다. 엔딩이면 엔딩, 단서 대화에서 반응을 넘기는 중이면 반응, 단서 대화면 단서, 그 밖에는 없음.
        /// d의 모드와 단서 대화 상태를 사용하며, 보일 화면을 반환한다.
        /// </summary>
        private static FocusScreen ScreenOf(EyeMazeDirector d)
        {
            if (d.CurrentMode == EyeMazeDirector.Mode.Ending) return FocusScreen.Ending;
            if (d.InClueTalk) return d.IsReadingResponse ? FocusScreen.Response : FocusScreen.Clue;
            return FocusScreen.None;
        }

        /// <summary>
        /// 고른 화면 하나만 켜고 나머지 화면은 끈다. None이면 모두 끈다.
        /// screen을 사용하며, 단서·반응·엔딩 화면의 활성 상태를 바꾼다.
        /// </summary>
        private void ShowOnly(FocusScreen screen)
        {
            SetActive(_cluePanel, screen == FocusScreen.Clue);
            SetActive(_responsePanel, screen == FocusScreen.Response);
            SetActive(_endingPanel, screen == FocusScreen.Ending);
        }

        /// <summary>
        /// 단서 화면의 단서 글과 선택지를 채운다. 선택지가 없으면 버튼을 모두 숨긴다.
        /// d의 단서 글과 지금 선택지를 사용하며, 단서 글과 선택지 버튼의 활성 상태, 글을 바꾼다.
        /// </summary>
        private void UpdateClue(EyeMazeDirector d)
        {
            if (!d.InClueTalk || d.IsReadingResponse) return;
            string clue = d.Personalize(d.ClueSituation);
            Set(_clueText, string.IsNullOrEmpty(clue) ? "" : _cluePrefix + clue);

            IReadOnlyList<EyeMazeDirector.ChoiceView> choices = d.CurrentChoices();
            for (int i = 0; i < _optionButtons.Length; i++)
            {
                bool show = i < choices.Count;
                SetActive(_optionButtons[i].gameObject, show);
                // 번호와 글을 잇는 순서도 언어별 글(ui.choice)이 정한다.
                if (show) Set(_optionLabels[i], Strings.Get("ui.choice", ("n", i + 1), ("text", choices[i].Text)));
            }
        }

        /// <summary>
        /// 반응 화면에 지금 반응 줄을 쓴다.
        /// d의 문구를 사용하며, 반응 글을 바꾼다.
        /// </summary>
        private void UpdateResponse(EyeMazeDirector d)
        {
            if (!d.InClueTalk || !d.IsReadingResponse) return;
            Set(_responseText, Prefixed(d.Personalize(d.Message), _responsePrefix));
        }

        /// <summary>
        /// 엔딩 화면에 엔딩 설명과 지금 엔딩 대사를 쓴다.
        /// d의 엔딩과 문구를 사용하며, 엔딩 설명과 엔딩 대사 글을 바꾼다.
        /// </summary>
        private void UpdateEnding(EyeMazeDirector d)
        {
            if (d.CurrentMode != EyeMazeDirector.Mode.Ending) return;
            EndingDef e = d.CurrentEnding;
            Person p = d.Person;
            string sit = e != null && !string.IsNullOrEmpty(e.Situation)
                ? e.Situation
                : Strings.Get("ui.ending_situation", ("name", p != null ? Strings.Name(p.DisplayName) : ""));
            Set(_endingSituation, d.Personalize(sit));
            Set(_endingLine, d.Personalize(d.Message));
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
        /// 오브젝트의 활성 상태가 다를 때만 바꾼다.
        /// go와 on을 사용하며, go의 활성 상태를 바꾼다.
        /// </summary>
        private static void SetActive(GameObject go, bool on)
        {
            if (go.activeSelf != on) go.SetActive(on);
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
