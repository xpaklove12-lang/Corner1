using System;
using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 눈에만 집중하는 화면의 UI. 단서 대화와 엔딩은 아래 대화창(초상화, 이름, 대사)으로, 고를 말은 선택지 칸으로 보여 준다.
    /// 부담감은 위쪽 가로 게이지로 늘 보여 준다. 에디트 모드에서도 갱신되고, 미리 볼 화면을 고르면 그 화면만 켠다.
    /// </summary>
    [ExecuteAlways]
    public class EyeFocusUI : MonoBehaviour
    {
        /// <summary>상황마다 보이는 화면</summary>
        public enum FocusScreen { None, Talk, Choice }

        /// <summary>대화창에서 초상화와 이름 칸이 서는 쪽</summary>
        public enum PortraitSide { Left, Right }

        [Header("연결")]
        [SerializeField] private EyeMazeDirector _director;

        [Header("편집 미리보기")]
        [Tooltip("에디트 모드에서 이 화면만 켜서 본다. Talk는 대화창, Choice는 대화창과 선택지 칸. None이면 씬에 저장된 대로 둔다")]
        [SerializeField] private FocusScreen _editPreview = FocusScreen.None;

        [Header("대화창")]
        [Tooltip("단서 글과 반응이 이어서 나오는 아래 대화창")]
        [SerializeField] private GameObject _talkPanel;
        [SerializeField] private Text _lineText;
        [Tooltip("한 줄이 다 찍혀 넘길 수 있을 때 깜빡이는 표시")]
        [SerializeField] private Text _advanceMark;
        [Tooltip("넘김 표시가 한 번 깜빡이는 시간(초)")]
        [SerializeField] private float _advanceBlinkSeconds = 0.8f;

        [Header("초상화와 이름 칸")]
        [Tooltip("초상화와 이름 칸이 대사 칸의 왼쪽에 설지 오른쪽에 설지")]
        [SerializeField] private PortraitSide _portraitSide = PortraitSide.Left;
        [Tooltip("왼쪽에 서는 초상화")]
        [SerializeField] private Image _leftPortrait;
        [Tooltip("왼쪽에 서는 이름 칸과 그 안의 이름")]
        [SerializeField] private GameObject _leftNameBox;
        [SerializeField] private Text _leftName;
        [Tooltip("오른쪽에 서는 초상화")]
        [SerializeField] private Image _rightPortrait;
        [Tooltip("오른쪽에 서는 이름 칸과 그 안의 이름")]
        [SerializeField] private GameObject _rightNameBox;
        [SerializeField] private Text _rightName;

        [Header("선택지 칸")]
        [Tooltip("대사가 다 찍힌 뒤 화면 가운데에 뜨는 선택지 칸")]
        [SerializeField] private GameObject _choicePanel;
        [SerializeField] private Button[] _optionButtons = new Button[3];
        [SerializeField] private Text[] _optionLabels = new Text[3];
        [Tooltip("선택지마다 글 왼쪽에 있는 커서 표시. 커서가 가리키는 선택지의 것만 보인다")]
        [SerializeField] private Text[] _cursorMarks = new Text[3];
        [SerializeField] private Color _selectedColor = new Color(1f, 0.85f, 0.4f, 1f);
        [SerializeField] private Color _unselectedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        [Tooltip("바탕 단서를 아직 줍지 않아 고를 수 없는 선택지 대신 보일 글")]
        [SerializeField] private string _lockedText = "???";
        [Tooltip("바탕 단서를 아직 줍지 않은 선택지의 글 색")]
        [SerializeField] private Color _lockedColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        [Tooltip("이미 고른 선택지의 글 색. 연하고 투명하게 두어 꺼진 것처럼 보이게 한다")]
        [SerializeField] private Color _usedColor = new Color(0.6f, 0.6f, 0.6f, 0.35f);

        [Header("알림")]
        [Tooltip("들여다보는 동안 디렉터 문구(휩쓸림, 닫힌 문, 문 열림 등)를 잠깐 보여 주는 글")]
        [SerializeField] private Text _notice;
        [Tooltip("알림이 또렷하게 보이는 시간(초)")]
        [SerializeField, Min(0f)] private float _noticeSeconds = 2f;
        [Tooltip("알림이 흐려지며 사라지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _noticeFadeSeconds = 0.6f;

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
        // 마지막으로 초상화를 찾은 손님 이름
        [NonSerialized] private string _portraitName;
        // 마지막으로 본 디렉터 문구와 알림이 남은 시간
        [NonSerialized] private string _lastMessage;
        [NonSerialized] private float _noticeT;

        void Update()
        {
            EyeMazeDirector d = _director;
            if (d == null) return;

            // Play에서는 디렉터 상태로, 에디트 모드에서는 미리 볼 화면을 골랐을 때만 화면을 바꾼다.
            if (Application.isPlaying) ShowOnly(ScreenOf(d));
            else if (_editPreview != FocusScreen.None) ShowOnly(_editPreview);
            bool ending = d.CurrentMode == EyeMazeDirector.Mode.Ending;
            // 엔딩에서 서술 줄은 이름 칸 없이 보인다.
            ApplyPortraitSide(!Application.isPlaying || !ending || d.EndingSpeaker.Length > 0);

            if (Application.isPlaying)
            {
                UpdateNotice(d);
                if (d.InClueTalk || ending) UpdateTalk(d);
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
        /// 디렉터 상태에 맞는 화면을 고른다. 엔딩이면 대화창, 단서 대화에서 고를 말이 있고 반응을 넘기는 중이 아니면 선택지, 그 밖의 단서 대화는 대화창, 나머지는 없음.
        /// 선택지 칸은 대사가 다 찍힌 뒤에 뜬다. d의 모드, 단서 대화 상태, 선택지를 사용하며, 보일 화면을 반환한다.
        /// </summary>
        private static FocusScreen ScreenOf(EyeMazeDirector d)
        {
            if (d.CurrentMode == EyeMazeDirector.Mode.Ending) return FocusScreen.Talk;
            if (!d.InClueTalk) return FocusScreen.None;
            bool choosing = !d.IsReadingResponse && d.CurrentChoices().Count > 0 && !Typewriter.AnyTyping;
            return choosing ? FocusScreen.Choice : FocusScreen.Talk;
        }

        /// <summary>
        /// 고른 화면만 켜고 나머지 화면은 끈다. 선택지 화면은 대화창과 선택지 칸을 함께 켠다. None이면 모두 끈다.
        /// screen을 사용하며, 대화창과 선택지 칸의 활성 상태를 바꾼다.
        /// </summary>
        private void ShowOnly(FocusScreen screen)
        {
            SetActive(_talkPanel, screen == FocusScreen.Talk || screen == FocusScreen.Choice);
            SetActive(_choicePanel, screen == FocusScreen.Choice);
        }

        /// <summary>
        /// 고른 쪽의 초상화와 이름 칸만 켜고 반대쪽은 끈다. showName이 꺼져 있으면 이름 칸은 양쪽 모두 끈다. 위치는 씬에 배치한 그대로 둔다.
        /// _portraitSide와 showName을 사용하며, 양쪽 초상화와 이름 칸의 활성 상태를 바꾼다.
        /// </summary>
        private void ApplyPortraitSide(bool showName)
        {
            bool left = _portraitSide == PortraitSide.Left;
            SetActive(_leftPortrait.gameObject, left);
            SetActive(_leftNameBox, left && showName);
            SetActive(_rightPortrait.gameObject, !left);
            SetActive(_rightNameBox, !left && showName);
        }

        /// <summary>
        /// 대화창의 초상화, 이름, 대사와 넘김 표시, 선택지 칸의 글과 커서를 채운다. 엔딩이면 엔딩 줄과 그 줄을 말하는 사람을,
        /// 반응을 넘기는 중이면 반응 줄을, 아니면 단서 글을 보여 준다.
        /// d의 손님, 엔딩 줄과 말하는 사람, 단서 글, 문구, 선택지, 커서를 사용하며, 대화창과 선택지 칸의 글, 색, 활성 상태, _portraitName을 바꾼다.
        /// </summary>
        private void UpdateTalk(EyeMazeDirector d)
        {
            string name = d.Person != null ? d.Person.DisplayName : "";
            // 손님이 바뀔 때만 씬의 필드 인물에서 초상화를 다시 찾는다. 못 찾으면 씬에 넣어 둔 초상화를 그대로 쓴다.
            if (_portraitName != name)
            {
                _portraitName = name;
                Sprite face = FieldNPC.PortraitOf(name);
                if (face != null) { _leftPortrait.sprite = face; _rightPortrait.sprite = face; }
            }
            bool ending = d.CurrentMode == EyeMazeDirector.Mode.Ending;
            string speaker = ending ? d.EndingSpeaker : name;
            // 초상화 쪽을 Play 중에 바꿔도 맞도록 양쪽 이름을 모두 채운다.
            Set(_leftName, Strings.Name(speaker));
            Set(_rightName, Strings.Name(speaker));
            Set(_lineText, d.Personalize(ending || d.IsReadingResponse ? d.Message : d.ClueSituation));

            IReadOnlyList<EyeMazeDirector.ChoiceView> choices = d.CurrentChoices();
            bool choosing = !ending && !d.IsReadingResponse && choices.Count > 0;
            bool anySelectable = false;
            foreach (EyeMazeDirector.ChoiceView c in choices) anySelectable |= c.Available && !c.Used;
            // 넘길 수 있을 때(반응 중이거나 고를 수 있는 말이 없을 때) 글이 다 찍히면 넘김 표시가 깜빡인다.
            bool canAdvance = (!choosing || !anySelectable) && !Typewriter.AnyTyping;
            bool blinkOn = Mathf.Repeat(Time.unscaledTime, Mathf.Max(0.1f, _advanceBlinkSeconds)) < _advanceBlinkSeconds * 0.6f;
            bool mark = canAdvance && blinkOn;
            if (_advanceMark.enabled != mark) _advanceMark.enabled = mark;

            if (!choosing) return;
            for (int i = 0; i < _optionButtons.Length; i++)
            {
                bool show = i < choices.Count;
                SetActive(_optionButtons[i].gameObject, show);
                if (!show) continue;
                EyeMazeDirector.ChoiceView choice = choices[i];
                bool selectable = choice.Available && !choice.Used;
                bool selected = selectable && i == d.ChoiceCursor;
                // 바탕 단서가 없는 말은 내용을 가리고, 이미 고른 말은 흐리게 보인다.
                Set(_optionLabels[i], choice.Available ? WrapByWord(_optionLabels[i], choice.Text) : _lockedText);
                if (_cursorMarks[i].enabled != selected) _cursorMarks[i].enabled = selected;
                Color c = selected ? _selectedColor : choice.Used ? _usedColor : !choice.Available ? _lockedColor : _unselectedColor;
                if (_optionLabels[i].color != c) _optionLabels[i].color = c;
                if (_cursorMarks[i].color != c) _cursorMarks[i].color = c;
            }
        }

        /// <summary>
        /// 들여다보는 동안 디렉터 문구가 새로 바뀌면 알림 글로 잠깐 보였다가 흐려지게 한다. 대화와 엔딩 중의 문구는 알림으로 띄우지 않는다.
        /// d의 모드와 문구, _noticeSeconds, _noticeFadeSeconds를 사용하며, _lastMessage, _noticeT, 알림 글과 색을 바꾼다.
        /// </summary>
        private void UpdateNotice(EyeMazeDirector d)
        {
            string message = d.Message ?? "";
            if (message != _lastMessage)
            {
                _lastMessage = message;
                if (d.CurrentMode == EyeMazeDirector.Mode.Gaze && message.Length > 0)
                {
                    Set(_notice, d.Personalize(message));
                    _noticeT = _noticeSeconds + _noticeFadeSeconds;
                }
                else _noticeT = 0f;
            }
            if (_noticeT > 0f) _noticeT -= Time.deltaTime;
            Color c = _notice.color;
            c.a = Mathf.Clamp01(_noticeT / _noticeFadeSeconds);
            if (_notice.color != c) _notice.color = c;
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
        /// 글을 띄어쓰기 자리에서만 끊어 글 칸 너비에 맞게 줄을 바꾼다. 한 단어가 칸보다 길면 그 단어는 Text가 알아서 끊는다.
        /// t(글 칸의 글꼴, 크기, 너비)와 s를 사용하며, 줄바꿈을 넣은 글을 반환한다.
        /// </summary>
        private static string WrapByWord(Text t, string s)
        {
            float width = t.rectTransform.rect.width;
            if (string.IsNullOrEmpty(s) || width <= 0f) return s;
            // 줄을 바꾸지 않았을 때의 너비를 잰다.
            TextGenerationSettings settings = t.GetGenerationSettings(new Vector2(float.MaxValue, float.MaxValue));
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            TextGenerator generator = t.cachedTextGeneratorForLayout;
            float unit = Mathf.Max(0.0001f, t.pixelsPerUnit);

            var result = new StringBuilder();
            string line = "";
            foreach (string word in s.Split(' '))
            {
                string trial = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && generator.GetPreferredWidth(trial, settings) / unit > width)
                {
                    result.Append(line).Append('\n');
                    line = word;
                }
                else line = trial;
            }
            return result.Append(line).ToString();
        }

        /// <summary>
        /// Text에 글을 쓴다. Typewriter가 있으면 한 글자씩 찍는다.
        /// t, s를 사용하며, Text의 글을 바꾼다.
        /// </summary>
        private static void Set(Text t, string s) => Typewriter.SetText(t, s ?? "");
    }
}
