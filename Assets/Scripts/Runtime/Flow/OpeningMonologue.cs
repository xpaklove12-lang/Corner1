using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 게임 시작 독백. 검은 화면에서 한 줄씩 한 글자씩 찍히고, 다 찍히면 ▼가 깜빡인다.
    /// 아무 키(보조 키 제외) / 클릭으로 (찍히는 중이면 한 번에 다 보여주고) 다음 줄로 넘긴다.
    /// 마지막 줄 다음엔 검은 화면이 서서히 걷히며 필드가 시작된다.
    /// 대사는 DefaultLines()에서 고치면 반영된다 (useScriptLines 켜짐). 인스펙터에서 고치려면 useScriptLines를 끈다.
    /// </summary>
    [ExecuteAlways]
    public class OpeningMonologue : MonoBehaviour
    {
        // 넘김 표시가 한 주기 중 보이는 비율
        private const float NEXT_MARK_ON_RATIO = 0.625f;
        // 줄 건너뛰기가 블록 고리에 빠지지 않게 하는 최대 진행 횟수
        private const int MAX_SKIP_STEPS = 500;

        private static OpeningMonologue _current;

        [Header("재생")]
        [SerializeField, FormerlySerializedAs("playOnStart")] private bool _playOnStart = true;
        [Tooltip("에디트 모드에서 검은 화면과 첫 줄을 미리 보기")]
        [SerializeField, FormerlySerializedAs("previewInEditor")] private bool _previewInEditor;

        [Header("대사")]
        [Tooltip("켜면 lines 대신 이 스크립트의 DefaultLines() 대사를 쓴다. 끄면 인스펙터의 lines를 쓴다")]
        [SerializeField, FormerlySerializedAs("useScriptLines")] private bool _useScriptLines = true;
        [SerializeField, FormerlySerializedAs("lines"), TextArea(1, 3)] private List<string> _lines = DefaultLines();
        [Tooltip("지정하면 Play 때 이 대사 파일의 @wake 줄을 독백으로 쓰고, lines와 useScriptLines는 무시한다")]
        [SerializeField] private TextAsset _dialogueCsv;

        [Header("연결")]
        [SerializeField] private OpeningDream _dream;
        [SerializeField, FormerlySerializedAs("group")] private CanvasGroup _group;
        [SerializeField, FormerlySerializedAs("text")] private Text _text;
        [Tooltip("다 찍히면 깜빡이는 ▼")]
        [SerializeField, FormerlySerializedAs("nextMark")] private Text _nextMark;

        [Header("연출")]
        [SerializeField, FormerlySerializedAs("fadeOutSeconds")] private float _fadeOutSeconds = 1.4f;
        [Tooltip("줄이 바뀔 때 잠깐 비워 두는 시간(초)")]
        [SerializeField, FormerlySerializedAs("gapBetweenLines")] private float _gapBetweenLines = 0.25f;
        [Tooltip("넘김 표시가 한 번 켜졌다 꺼지는 데 걸리는 시간(초). 길수록 천천히 깜빡인다")]
        [SerializeField, Min(0.1f)] private float _nextMarkBlinkSeconds = 0.8f;
        // 첫 줄 전에 캡슐 소리를 기다리는 시간 추가
        [Tooltip("검은 화면에서 캡슐 열리는 소리가 끝나기를 기다린 뒤 첫 줄을 띄우는 시간(초)")]
        [SerializeField, Min(0f)] private float _firstLineDelay = 3.3f;
        // 한 번에 넘길 때 글자 소리를 한 번 내는 기준 추가
        [Tooltip("찍히는 중에 넘겨 줄을 한 번에 보여 줄 때, 남은 글자(빈칸 제외)가 이 수보다 많으면 글자 소리를 한 번 낸다. 이 수 이하로 남았으면 소리 없이 보여 준다")]
        [SerializeField, Min(0)] private int _skipSoundMinRemaining = 3;

        // 넘김 표시를 글 끝에 붙이는 옵션과 간격 추가
        [Header("두 번째 외침")]
        [SerializeField, Min(0.05f)] private float _shoutSeconds = 0.42f;
        [SerializeField, Min(1f)] private float _shoutScale = 2.25f;
        [SerializeField, Min(0f)] private float _shoutShake = 13f;
        private float _shoutLeft;
        private Vector3 _restScale;
        private Vector2 _restPosition;
        private FontStyle _restStyle;

        [Header("넘김 표시 위치")]
        [Tooltip("켜면 줄이 다 찍힌 뒤 ▼를 마지막 줄 끝의 오른쪽 아래로 옮긴다. 끄면 씬에 놓인 자리 그대로 둔다")]
        [SerializeField] private bool _markFollowsText;
        [Tooltip("마지막 글자의 오른쪽 끝과 그 줄의 아래쪽에서 ▼ 가운데까지의 거리(글 칸 단위). 아래쪽은 음수")]
        [SerializeField] private Vector2 _markOffset = new Vector2(45f, -20f);

        [NonSerialized] private bool _playing;
        [NonSerialized] private bool _resumeDesk;
        [NonSerialized] private bool _finishing;
        [NonSerialized] private bool _waitingForSound;
        [NonSerialized] private int _index;
        [NonSerialized] private float _gap;
        [NonSerialized] private float _blinkT;
        private readonly OpeningChoices _choices = new OpeningChoices();

        public static bool IsPlaying => _current != null && _current._playing;
        public static bool WaitingForDreamAnswer => IsPlaying && _current.Dreaming && _current._dream.WaitingForAnswer;

        /// <summary>마지막 줄을 넘겨 검은 화면이 걷히는 중인지.</summary>
        public static bool IsFinishing => IsPlaying && _current._finishing;

        /// <summary>줄 사이 공백이나 암전 해제 중이 아니라 넘기기 입력을 받을 수 있는 상태인지.</summary>
        public bool CanAdvance => _playing && !_finishing && !_waitingForSound && !Dreaming && _gap <= 0f && !_choices.IsOpen;
        private bool Dreaming => _dream != null && _dream.gameObject.activeSelf;

        /// <summary>
        /// 재생 중인 시작 독백을 즉시 끝내고 검은 화면을 걷어낸다.
        /// 현재 재생 중인 독백 인스턴스를 사용하며, 재생 상태와 사운드 루프를 필드 상태로 전환한다.
        /// </summary>
        public static void SkipImmediate()
        {
            if (_current == null || !_current._playing) return;
            _current._finishing = false;
            _current._choices.Reset();
            Typewriter.SetText(_current._text, "");
            if (_current._nextMark != null) _current._nextMark.enabled = false;
            GameSound.StopLoop(SoundLoop.CryoBed, 0.1f);
            GameSound.StartLoop(SoundLoop.RoomEngine);
            GameSound.StartLoop(SoundLoop.RoomAir);
            _current.Hide();
        }

        /// <summary>
        /// 재생 중인 시작 독백을 text가 들어간 줄까지 바로 넘기고 그 줄을 띄운다. 도중에 선택지가 열리면 첫 항목을 고른다.
        /// text를 사용하며, 독백 진행 위치와 선택 결과를 바꾼다. 그 줄을 찾았으면 true, 독백이 없거나 끝까지 못 찾았으면 false를 반환한다.
        /// </summary>
        public static bool SkipToLine(string text)
        {
            if (_current == null || !_current._playing || _current._finishing || !_current.UseBlockFlow) return false;
            if (_current.Dreaming)
            {
                _current._dream.gameObject.SetActive(false);
                _current.StartWake();
            }
            OpeningChoices choices = _current._choices;
            for (int guard = 0; guard < MAX_SKIP_STEPS; guard++)
            {
                if (choices.IsOpen)
                {
                    choices.Choose(0);
                    continue;
                }
                if (choices.HasCurrentLine && choices.Resolve(choices.CurrentLine).Contains(text))
                {
                    _current._gap = 0f;
                    _current.ShowLine();
                    return true;
                }
                if (choices.OpenCurrent(_current._text)) continue;
                if (!choices.AdvanceLine()) return false;
            }
            return false;
        }

        void OnValidate() => EyeHooks.Repaint();

        void Awake()
        {
            // GameFlow가 Start에서 전환 정보를 소비하기 전에 복귀 여부를 읽는다.
            _resumeDesk = Application.isPlaying && SceneTransition.ReturningToDesk;
        }

        void Start()
        {
            if (!Application.isPlaying) return;
            // 편집용으로 프리팹에 둔 글이 첫 줄이 뜨기 전 잠깐 보이지 않게 바로 비운다.
            if (_text != null) _text.text = "";
            _current = this;
            SyncLines();
            UseDialogueLines();
            if (!_resumeDesk && _playOnStart && _lines != null && _lines.Count > 0) Begin();
            else Hide();
        }

        void Update()
        {
            if (!Application.isPlaying)
            {
                SyncLines();
                // 에디트 모드에서는 저장된 투명도를 그대로 두고, 미리보기를 켜면 첫 줄을 보여준다.
                if (_previewInEditor && _text != null && _lines != null && _lines.Count > 0 && _text.text != _lines[0]) _text.text = _lines[0];
                return;
            }
            if (!_playing) return;
            if (Dreaming)
            {
                _dream.Tick(Time.deltaTime);
                if (_dream.Waking) StartWake();
                if (!Dreaming && _gap <= 0f) ShowLine();
                return;
            }
            if (_choices.IsOpen)
            {
                if (_nextMark != null) _nextMark.enabled = false;
                if (_choices.Poll(_text)) Advance();
                return;
            }

            // 빨리감기 배속이 줄 간격과 암전 해제에도 적용되도록 timeScale을 따른다.
            float dt = Time.deltaTime;
            if (_shoutLeft > 0f) AnimateShout(dt);
            if (_finishing)
            {
                if (_group != null) _group.alpha = Mathf.MoveTowards(_group.alpha, 0f, dt / Mathf.Max(0.05f, _fadeOutSeconds));
                if (_group == null || _group.alpha <= 0f) Hide();
                return;
            }

            if (_gap > 0f)
            {
                _gap -= dt;
                if (_gap <= 0f) ShowLine();
                if (_nextMark != null) _nextMark.enabled = false;
                return;
            }

            if (_waitingForSound)
            {
                if (!GameSound.MonologueLineSoundPlaying) ShowLine();
                return;
            }

            Typewriter tw = _text != null ? _text.GetComponent<Typewriter>() : null;
            bool typing = tw != null && tw.IsTyping;
            // 줄에 붙은 소리가 나는 동안은 넘김 표시를 숨기고 누름을 받지 않도록 추가
            bool soundPlaying = GameSound.MonologueLineSoundPlaying;

            if (_nextMark != null)
            {
                _blinkT += dt;
                bool show = _shoutLeft <= 0f && !typing && !soundPlaying && Mathf.Repeat(_blinkT, _nextMarkBlinkSeconds) < _nextMarkBlinkSeconds * NEXT_MARK_ON_RATIO;
                // 넘김 표시를 보일 때 지금 줄의 끝 자리로 옮긴다.
                if (show && _markFollowsText) PlaceMarkAtTextEnd();
                if (_nextMark.enabled != show) _nextMark.enabled = show;
            }

            if (!soundPlaying && Pressed())
            {
                // 다 찍힌 줄을 넘기는 누름이면 넘김 소리를 낸다.
                if (!typing) GameSound.Play(SoundCue.Advance);
                // 찍히는 줄을 한 번에 보여 주는 누름이면, 많이 남았을 때만 글자 소리를 한 번 내도록 추가
                else if (tw.RemainingVisibleChars() > _skipSoundMinRemaining && CanAdvance) GameSound.Play(SoundCue.TextBlip, true);
                Advance();
            }
        }

        /// <summary>대사 CSV의 블록 기반 독백·분기 흐름을 쓰는지.</summary>
        private bool UseBlockFlow => _dialogueCsv != null && _choices.HasBlocks;

        /// <summary>
        /// 넘기기 입력 한 번을 처리한다. 찍히는 중이면 줄을 끝까지 보여주고, 다 보였으면 다음 줄로 넘기거나 암전 해제를 시작한다.
        /// _index, _lines, _choices, Typewriter 상태를 사용하며, 진행 위치와 _gap 또는 _finishing을 바꾼다.
        /// </summary>
        public void Advance()
        {
            if (!CanAdvance) return;
            Typewriter tw = _text != null ? _text.GetComponent<Typewriter>() : null;
            if (tw != null && tw.IsTyping) { tw.Complete(); return; }
            if (_shoutLeft > 0f) AnimateShout(_shoutLeft);
            if (UseBlockFlow)
            {
                if (_choices.OpenCurrent(_text))
                {
                    if (_nextMark != null) _nextMark.enabled = false;
                    return;
                }
                if (_choices.AdvanceLine())
                {
                    Typewriter.SetText(_text, "");
                    _gap = _gapBetweenLines;
                }
                else
                {
                    FinishMonologue();
                }
                return;
            }

            _index++;
            if (_index >= _lines.Count)
            {
                FinishMonologue();
            }
            else
            {
                Typewriter.SetText(_text, "");
                _gap = _gapBetweenLines;
            }
        }

        /// <summary>
        /// 독백의 마지막 줄을 마치고 암전 해제와 방 환경음 전환을 시작한다.
        /// 입력값은 없으며, _finishing과 사운드 루프를 바꾼다.
        /// </summary>
        private void FinishMonologue()
        {
            _finishing = true;
            PlayMetrics.PrologueEnd();
            Typewriter.SetText(_text, "");
            if (_nextMark != null) _nextMark.enabled = false;
            // 독백이 걷히는 동안 수면실 기계음을 줄이고 엔진과 상담실 공기 소리를 깐다. 걷힘은 게임 시간을 따르므로 빨리감기 배속만큼 짧게 줄인다.
            GameSound.StopLoop(SoundLoop.CryoBed, _fadeOutSeconds / Mathf.Max(1f, Time.timeScale));
            GameSound.StartLoop(SoundLoop.RoomEngine);
            GameSound.StartLoop(SoundLoop.RoomAir);
        }

        /// <summary>
        /// 스크립트에 적힌 기본 독백 대사를 만든다.
        /// 입력값은 없으며, 새 대사 목록을 반환한다.
        /// </summary>
        public static List<string> DefaultLines() => new List<string>
        {
            "눈은 영혼의 창이라는 말이 있다.",
            "내겐 이 말이 단순한 비유가 아니다.",
            "언제부터인가, 사람의 눈을 들여다보면 그 너머 마음의 조각을 읽을 수 있게 되었다.",
            "상담소를 연 것도 그래서였다. 내가 본 것을 그들도 보았으면 해서.",
            "그토록 아름다운 마음의 조각들을.",
            "..?",
        };

        /// <summary>
        /// 독백을 처음부터 시작한다.
        /// 입력값은 없으며, 재생 상태를 켜고 검은 화면과 첫 줄을 보여준다.
        /// </summary>
        public void Begin()
        {
            _playing = true;
            _finishing = false;
            _waitingForSound = false;
            PlayMetrics.PrologueBegin();
            _index = 0;
            _choices.Reset();
            SetGroup(1f, true);
            Typewriter.SetText(_text, "");
            if (_nextMark != null) _nextMark.enabled = false;
            if (_dream != null && _dream.enabled)
            {
                _dream.Begin();
                return;
            }
            StartWake();
            if (_gap <= 0f) ShowLine();
        }

        /// <summary>
        /// 캡슐 소리와 수면실 기계음을 시작하고 첫 독백까지의 대기를 설정한다.
        /// 첫 줄 지연 시간을 사용해 남은 시간을 기록한다.
        /// </summary>
        private void StartWake()
        {
            // 독백이 나오는 동안 수면실 기계음을 깐다.
            GameSound.StartLoop(SoundLoop.CryoBed);
            // 캡슐 소리를 먼저 내고 그 소리가 끝난 뒤 첫 줄을 띄우도록 바꿈
            GameSound.Play(SoundCue.CapsuleOpen);
            _gap = _firstLineDelay;
        }

        /// <summary>
        /// useScriptLines가 켜져 있으면 스크립트의 대사를 lines에 옮긴다.
        /// DefaultLines()를 사용하며, 다를 때만 _lines를 바꾼다.
        /// </summary>
        private void SyncLines()
        {
            if (!_useScriptLines) return;
            // Loc/UI.csv에 opening 줄들이 있으면 그걸 쓴다 (Play 중에만, 씬은 바꾸지 않음).
            List<string> csv = Application.isPlaying ? Strings.Lines("opening") : null;
            if (csv != null) { _lines = csv; return; }
            List<string> d = DefaultLines();
            if (_lines != null && _lines.Count == d.Count && _lines.SequenceEqual(d)) return;
            _lines = d;
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        /// <summary>
        /// 대사 파일이 연결돼 있으면 그 파일의 @wake 줄을 독백으로 쓴다. Play 중에만 부르므로 씬에 저장된 lines는 바뀌지 않는다.
        /// _dialogueCsv를 사용하며, @wake 글이 있으면 _lines를 그 줄들로 바꾼다.
        /// </summary>
        private void UseDialogueLines()
        {
            if (_dialogueCsv == null) return;
            _lines = _choices.Read(_dialogueCsv);
        }

        /// <summary>
        /// 현재 독백 줄의 글과 소리를 재생한다. 글이 없는 효과음은 입력 없이 다음 줄로 넘긴다.
        /// _index 또는 _choices의 현재 줄을 사용해 글과 대기 상태를 바꾸고, 마지막 효과음과 함께 암전을 걷는다.
        /// </summary>
        private void ShowLine()
        {
            _waitingForSound = false;
            string line = UseBlockFlow ? _choices.Resolve(_choices.CurrentLine) : _choices.Resolve(_lines[_index]);
            Typewriter.SetText(_text, line);
            if (line.Contains("!!!") && (UseBlockFlow ? _choices.PlayedLineIndex : _index) == 1)
            {
                if (_text.TryGetComponent(out Typewriter writer)) writer.Complete();
                _restScale = _text.rectTransform.localScale;
                _restPosition = _text.rectTransform.anchoredPosition;
                _restStyle = _text.fontStyle;
                _shoutLeft = _shoutSeconds;
                AnimateShout(0f);
            }
            // 대사 CSV에 sound 열이 지정된 파일이면 줄 번호 대신 그 줄의 sound 신호로 재생한다.
            if (UseBlockFlow && _choices.HasExplicitSounds)
            {
                SoundCue? cue = _choices.CurrentSoundCue;
                if (cue.HasValue) GameSound.NoteMonologueCue(cue.Value);
                if (cue.HasValue && line.Length == 0)
                {
                    if (_nextMark != null) _nextMark.enabled = false;
                    _waitingForSound = _choices.AdvanceLine();
                    if (!_waitingForSound) FinishMonologue();
                }
                return;
            }
            int soundIndex = UseBlockFlow ? _choices.SoundLineIndex : _index;
            if (soundIndex >= 0) GameSound.NoteMonologueLine(soundIndex);
        }

        // 넘김 표시를 마지막 줄 끝에 놓는 메서드 추가
        /// <summary>
        /// 넘김 표시를 지금 글의 마지막 글자 오른쪽 끝, 그 글자가 있는 줄의 아래쪽에서 _markOffset만큼 떨어진 자리로 옮긴다.
        /// 독백 Text의 글자 배치(cachedTextGenerator)와 _markOffset을 사용하며, 넘김 표시 RectTransform의 위치를 바꾼다.
        /// 그려진 글자가 없으면 옮기지 않는다.
        /// </summary>
        private void PlaceMarkAtTextEnd()
        {
            TextGenerator gen = _text.cachedTextGenerator;
            IList<UIVertex> verts = gen.verts;
            int count = Mathf.Min(gen.vertexCount, verts.Count);

            // 글자마다 사각형 하나(꼭짓점 넷)다. 뒤에서부터 폭이 있는 사각형을 찾아 공백을 건너뛴다.
            for (int i = count - 4; i >= 0; i -= 4)
            {
                float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
                for (int v = i; v < i + 4; v++)
                {
                    Vector3 p = verts[v].position;
                    xMin = Mathf.Min(xMin, p.x);
                    xMax = Mathf.Max(xMax, p.x);
                    yMin = Mathf.Min(yMin, p.y);
                    yMax = Mathf.Max(yMax, p.y);
                }
                if (xMax - xMin <= 0.01f) continue;

                // 따옴표처럼 위에 붙은 글자로 끝나도 높이가 같도록 글자 대신 그 줄의 아래쪽을 쓴다.
                float lineBottom = yMin;
                float glyphMid = (yMin + yMax) * 0.5f;
                IList<UILineInfo> lines = gen.lines;
                for (int l = 0; l < gen.lineCount && l < lines.Count; l++)
                {
                    float top = lines[l].topY;
                    float bottom = top - lines[l].height;
                    if (glyphMid <= top && glyphMid >= bottom) { lineBottom = bottom; break; }
                }

                float ppu = _text.pixelsPerUnit;
                Vector3 local = new Vector3(xMax / ppu + _markOffset.x, lineBottom / ppu + _markOffset.y, 0f);
                _nextMark.rectTransform.position = _text.rectTransform.TransformPoint(local);
                return;
            }
        }

        /// <summary>
        /// 독백을 끝내고 화면을 숨긴다.
        /// 입력값은 없으며, 재생 상태를 끄고 CanvasGroup을 숨긴다.
        /// </summary>
        private void Hide()
        {
            if (_shoutLeft > 0f) AnimateShout(_shoutLeft);
            if (Dreaming) _dream.gameObject.SetActive(false);
            _playing = false;
            SetGroup(0f, false);
        }

        /// <summary>dt만큼 외침을 진행해 글을 굵고 크게 튀긴 뒤 진동을 줄이고 원래 위치와 크기, 굵기로 돌린다.</summary>
        private void AnimateShout(float dt)
        {
            _shoutLeft = Mathf.Max(0f, _shoutLeft - dt);
            float t = 1f - _shoutLeft / _shoutSeconds;
            float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 1f, t));
            _text.fontStyle = _shoutLeft > 0f ? FontStyle.Bold : _restStyle;
            _text.rectTransform.localScale = _restScale * Mathf.Lerp(1f, _shoutScale, weight);
            _text.rectTransform.anchoredPosition = _restPosition +
                new Vector2(Mathf.Sin(t * 36f), Mathf.Cos(t * 51f) * 0.65f) * (_shoutShake * weight * weight);
        }

        /// <summary>
        /// 독백 화면의 투명도와 입력 차단을 정한다.
        /// alpha, block을 사용하며, CanvasGroup 상태를 바꾼다.
        /// </summary>
        private void SetGroup(float alpha, bool block)
        {
            if (_group == null) return;
            if (!Mathf.Approximately(_group.alpha, alpha)) _group.alpha = alpha;
            if (_group.blocksRaycasts != block) _group.blocksRaycasts = block;
        }

        /// <summary>
        /// 이번 프레임에 넘기기 입력이 들어왔는지 확인한다.
        /// 키보드 아무 키(보조 키 제외), 마우스 왼쪽, 게임패드 아래 버튼 입력을 사용하며, 눌렸으면 true를 반환한다.
        /// </summary>
        private static bool Pressed()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            // 넘기기 키를 보조 키를 뺀 아무 키로 넓힘. 다른 키를 누르고 있어도 새로 누른 키를 받도록 isPressed로 거름
            if (kb != null && kb.anyKey.isPressed && NonModifierKeyPressed(kb)) return true;
            // 검은 띠 클릭으로는 넘어가지 않도록 16:9 칸 안인지 확인 추가
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && CameraAspectFit.InFrame(mouse.position.ReadValue())) return true;
            if (pad != null && pad.buttonSouth.wasPressedThisFrame) return true;
            return false;
        }

        // 보조 키를 뺀 키 입력 확인 메서드 추가
        /// <summary>
        /// 이번 프레임에 보조 키가 아닌 키보드 키가 눌렸는지 확인한다.
        /// kb의 모든 키를 사용하며, 그런 키가 있으면 true를 반환한다.
        /// </summary>
        private static bool NonModifierKeyPressed(Keyboard kb)
        {
            foreach (KeyControl key in kb.allKeys)
            {
                if (key != null && key.wasPressedThisFrame && !IsModifierKey(key.keyCode)) return true;
            }
            return false;
        }

        // 넘기기에서 뺄 보조 키 판별 메서드 추가
        /// <summary>
        /// 키가 넘기기에서 빼는 보조 키인지 확인한다. Ctrl은 빨리감기 키이고, Alt와 Windows 키는 창 전환에 쓰인다.
        /// key를 사용하며, Ctrl, Alt, Shift, Windows 키면 true를 반환한다.
        /// </summary>
        private static bool IsModifierKey(Key key)
        {
            switch (key)
            {
                case Key.LeftCtrl:
                case Key.RightCtrl:
                case Key.LeftAlt:
                case Key.RightAlt:
                case Key.LeftShift:
                case Key.RightShift:
                case Key.LeftMeta:
                case Key.RightMeta:
                    return true;
                default:
                    return false;
            }
        }
    }
}
