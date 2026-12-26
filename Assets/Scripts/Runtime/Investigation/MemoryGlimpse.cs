using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>눈을 깜빡이며 광경에서 볼 곳을 차례로 보여 주고 조사 글을 적은 뒤, 본 곳부터 광경을 0과 1로 바꾸고 어둠을 거쳐 사진 창으로 넘긴다.</summary>
    public sealed class MemoryGlimpse : MonoBehaviour, IPointerClickHandler
    {
        private static readonly int View = Shader.PropertyToID("_View");
        private static readonly int Window = Shader.PropertyToID("_Window");
        private static readonly int Light = Shader.PropertyToID("_Light");
        private static readonly int Aspect = Shader.PropertyToID("_Aspect");
        private static readonly int Lid = Shader.PropertyToID("_Lid");
        private static readonly int Blur = Shader.PropertyToID("_Blur");
        private static readonly int Glare = Shader.PropertyToID("_Glare");
        private const float LONGEST_STEP = .05f;

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textGlimpseSkip;
        [SerializeField] private LocalizedString _textGlimpseOpen;

        [Header("광경")]
        [SerializeField] private Image _dark;
        [SerializeField] private RawImage _photo;
        [Tooltip("광경을 둥글게 가리는 칸. 광경의 자식으로 두고 크기를 따라가게 한다")]
        [SerializeField] private RawImage _rim;
        [Tooltip("둥근 가장자리를 그리는 점의 수")]
        [SerializeField] private Vector2Int _rimPixels = new Vector2Int(248, 186);

        // 광경의 볼 곳을 차례로 보여 주는 시선 추가
        [Header("시선과 눈 깜빡임")]
        [SerializeField] private GlimpseGaze _gaze = new GlimpseGaze();

        [Header("글")]
        [SerializeField] private TMP_Text _voice;
        [Tooltip("마음의 소리가 나올 때 광경을 덮는 어둠. 광경의 자식으로 둔다")]
        [SerializeField] private Image _shade;
        [SerializeField, Range(0f, 1f)] private float _shadeOpacity = 0.7f;
        [Tooltip("마음의 소리가 떠다니는 폭. 원 밖으로 나가지 않게 줄어든다")]
        [SerializeField] private Vector2 _driftRange = new Vector2(70f, 85f);
        [SerializeField, Min(0f)] private float _driftSpeed = 0.22f;
        [Tooltip("조사 글이 시작된 뒤 마음의 소리의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _fadedVoice = 0.75f;
        [SerializeField] private TMP_Text _survey;
        [SerializeField] private TMP_Text _hint;
        [Tooltip("사진을 열 수 있게 되면 안내 글이 이 색과 원래 색 사이를 천천히 오간다")]
        [SerializeField] private Color _hintReady = new Color32(226, 240, 232, 255);
        [Tooltip("안내의 앞말이 통째로 옅어져 사라지는 시간(초)")]
        [SerializeField, Min(.01f)] private float _hintLeaveSeconds = .3f;
        [Tooltip("이어서 새 말이 통째로 떠오르며 안내 전체가 밝아지는 시간(초). 그 뒤로는 밝은 채로 있다")]
        [SerializeField, Min(.01f)] private float _hintArriveSeconds = .55f;
        private Color _hintWaiting;

        // 장면을 보는 동안 바탕 소리를 가라앉히는 값 추가
        [Header("소리")]
        [Tooltip("장면을 보는 동안 깔리는 소리 전체에 곱하는 배율. 1이면 그대로다. 어두워지는 시간에 맞춰 가라앉는다")]
        [SerializeField, Range(0f, 1f)] private float _soundLevel = 0.35f;
        [Tooltip("장면을 놓아 준 뒤 깔리는 소리가 되돌아오는 시간(초)")]
        [SerializeField, Min(0f)] private float _soundReturnSeconds = 1.2f;

        [Header("연출 시간")]
        [SerializeField, Min(0.01f)] private float _darkSeconds = 0.5f;
        [Tooltip("볼 곳을 다 본 뒤 마음의 소리가 나오기까지의 시간")]
        [SerializeField, Min(0f)] private float _voiceDelay = 1.6f;
        [SerializeField, Min(0.01f)] private float _letterSeconds = 0.09f;
        [Tooltip("마음의 소리 하나가 다 나온 뒤 머무는 시간")]
        [SerializeField, Min(0f)] private float _voiceHoldSeconds = 1.6f;
        [Tooltip("하나가 사라지고 다음 글이 나오기까지의 시간")]
        [SerializeField, Min(0f)] private float _voiceGapSeconds = 0.3f;
        [Tooltip("마음의 소리가 모두 한 번씩 나온 뒤 조사 글이 나오기까지의 시간")]
        [SerializeField, Min(0f)] private float _surveyDelay = 0.9f;
        [SerializeField, Min(0.01f)] private float _surveyLetterSeconds = 0.04f;
        [Tooltip("조사 글의 글자 하나가 옅게 나타나 다 진해지는 시간")]
        [SerializeField, Min(0.01f)] private float _surveySoakSeconds = 0.25f;
        [Tooltip("조사 글의 한 줄이 끝나고 다음 줄이 나오기까지 쉬는 시간")]
        [SerializeField, Min(0f)] private float _surveyLinePause = 0.3f;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.4f;

        // 광경을 숫자로 바꿔 사진 창으로 넘기는 시간 추가
        [Header("사진 창으로 넘기는 시간")]
        [Tooltip("차례로 본 곳에서 0과 1이 번져 광경을 덮는 시간(초)")]
        [SerializeField, Min(.01f)] private float _digitSeconds = .36f;
        [Tooltip("본 곳마다 번지기 시작하는 시각의 차이(초)")]
        [SerializeField, Min(0f)] private float _digitStagger = .05f;
        [Tooltip("나머지가 어두워지고 본 곳의 숫자만 남아 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _digitHoldSeconds = .1f;
        [Tooltip("넘길 때 글이 사라지는 시간(초)")]
        [SerializeField, Min(.01f)] private float _textLeaveSeconds = .2f;
        [Tooltip("숫자가 어둠에 잠기는 시간(초)")]
        [SerializeField, Min(.01f)] private float _sinkSeconds = .15f;
        [Tooltip("어둠에 머무는 시간(초). 카메라가 모니터에 거의 다가간 뒤에 걷히게 맞춘다")]
        [SerializeField, Min(0f)] private float _blackSeconds = .05f;
        [Tooltip("어둠 속에서 모니터의 사진 칸이 먼저 드러나는 시간(초). 둘레는 사진이 되살아나는 박자에 맞춰 밝아진다")]
        [SerializeField, Min(.01f)] private float _windowSeconds = .1f;
        [Tooltip("먼저 드러나는 사진 칸의 가장자리가 어둠에 섞이는 폭. 어둠 칸의 높이에 대한 비율이다")]
        [SerializeField, Range(.0005f, .05f)] private float _windowEdge = .003f;
        private readonly PhotoDigits _digits = new PhotoDigits();
        private EvidenceRoute _route;
        private CrtDisplay _display;
        private Material _material;
        private Material _darkMaterial;
        private Texture2D _rimTexture;
        private Vector2 _homePosition;
        private Vector2 _hintPosition;
        private Vector2 _homeSize;
        private Vector2 _voiceSize;
        private string[] _lines;
        private int _line;
        private float _lineElapsed;
        private float _lineSeed;
        private float _surveyAt;
        private float _surveySeconds;
        private int _surveyShown;
        private float _elapsed;
        private bool _leaving;
        private float _left;
        private float _leftDark;

        private float VoiceAt => _gaze.EndsAt + _voiceDelay;
        private float ReadyAt => _surveyAt + _surveySeconds;

        internal bool IsPlaying => gameObject.activeSelf;
        internal bool Holding { get; private set; }
        private float SinkAt => _digitSeconds + _digitHoldSeconds;
        private float RevealAt => SinkAt + _sinkSeconds + _blackSeconds;
        /// <summary>어둠 속에서 모니터의 사진 칸이 드러나는 중인지</summary>
        internal bool Revealing => IsPlaying && _leaving && _left >= RevealAt;
        internal RawImage Photo => _photo;

        void Awake()
        {
            _hintWaiting = _hint.color;
            _hintPosition = _hint.rectTransform.anchoredPosition;
            _material = new Material(_photo.material);
            _photo.material = _material;
            _darkMaterial = new Material(_dark.material);
            _dark.material = _darkMaterial;
            _homePosition = _photo.rectTransform.localPosition;
            _homeSize = _photo.rectTransform.rect.size;
            DrawRim();
        }

        void OnDestroy()
        {
            Destroy(_material);
            Destroy(_darkMaterial);
            Destroy(_rimTexture);
        }

        // 어떻게 닫히든 바탕 소리가 작은 채로 남지 않게 한다.
        void OnDisable() => GameSound.HushLoops(1f, _soundReturnSeconds);

        void Update()
        {
            if (_leaving)
            {
                ShowLeaving();
                return;
            }
            if (!Holding) return;
            _elapsed += Time.unscaledDeltaTime;
            _lineElapsed += Time.unscaledDeltaTime;
            if (GameInputManager.TryConsumeConfirm()) Continue();
            Show();
        }

        public void OnPointerClick(PointerEventData eventData) => Continue();

        /// <summary>한 줄에 하나씩 적힌 마음의 소리 voice와 조사 글 survey, 차례로 볼 곳 looks로 연출을 처음부터 시작한다. voice가 비었으면 볼 곳을 다 본 뒤 조사 글만 보여 준다. 바탕 소리를 가라앉히고 장면이 떠오르는 소리를 낸다. 광경은 미리 Photo에 넣어 둔다.</summary>
        internal void Play(string voice, string survey, CaseDay.Look[] looks)
        {
            // 켜져야 광경의 재질이 만들어지므로 시선을 준비하기 전에 켠다.
            gameObject.SetActive(true);
            _lines = voice.Length > 0 ? voice.Split('\n') : System.Array.Empty<string>();
            _survey.text = survey;
            _gaze.Begin(looks, WindowView(), _darkSeconds);
            _surveyAt = VoiceAt + _surveyDelay - _voiceHoldSeconds - _fadeSeconds - _voiceGapSeconds;
            foreach (string line in _lines) _surveyAt += line.Length * _letterSeconds + _voiceHoldSeconds + _fadeSeconds + _voiceGapSeconds;
            if (_lines.Length > 0) Speak(0, VoiceAt);
            else
            {
                // 마음의 소리가 없으면 볼 곳을 다 본 뒤에 조사 글을 적는다.
                _voice.text = "";
                _surveyAt = _gaze.EndsAt;
            }
            _leaving = false;
            PhotoDigits.Clear(_material);
            _digits.Find(looks, new Vector2(_photo.color.r, _photo.color.g));
            _darkMaterial.SetVector(Light, Vector4.zero);
            _elapsed = 0f;
            Holding = true;
            _surveySeconds = SoakSurvey(0f);
            Show();
            // 어두워지는 동안 바탕 소리를 가라앉히고, 장면이 떠오르는 소리를 낸다.
            GameSound.HushLoops(_soundLevel, _darkSeconds);
            GameSound.Play(SoundCue.GlimpseFocus);
        }

        /// <summary>기억이 떠오르기 전에 seconds초에 걸쳐 바탕 소리를 기억 장면의 크기까지 먼저 가라앉힌다.</summary>
        internal void QuietEarly(float seconds) => GameSound.HushLoops(_soundLevel, seconds);

        /// <summary>기억이 떠오르기 전에 렌즈를 떠났을 때 먼저 가라앉힌 바탕 소리를 되돌린다.</summary>
        internal void RestoreSound() => GameSound.HushLoops(1f, _soundReturnSeconds);

        /// <summary>글이 남아 있으면 모두 보여 주고, 다 나왔으면 광경을 놓아 준다.</summary>
        private void Continue()
        {
            if (!Holding) return;
            if (_elapsed < ReadyAt)
            {
                _elapsed = ReadyAt;
                // 글이 나오기 전에 넘겼으면 마음의 소리도 기다리지 않고 시작한다.
                _lineElapsed = Mathf.Max(0f, _lineElapsed);
            }
            else Release();
        }

        /// <summary>광경을 붙잡아 두는 단계를 끝내 사진 창을 열어도 되게 하고, 가라앉힌 바탕 소리를 되돌린다.</summary>
        internal void Release()
        {
            Holding = false;
            GameSound.HushLoops(1f, _soundReturnSeconds);
        }

        /// <summary>보이던 광경을 숫자로 바꿔 route의 사진 칸으로 넘기기 시작한다. 지금의 어둠을 기억해 거기서 이어 간다.</summary>
        internal void Leave(EvidenceRoute route)
        {
            _route = route;
            _display = route.PhotoArea.GetComponentInParent<CrtDisplay>(true);
            _leaving = true;
            _left = 0f;
            _leftDark = _dark.color.a;
            // 글이 다 나오기 전에 넘기면 나온 글자까지만 남긴 채 사라지게 한다.
            _survey.maxVisibleCharacters = _surveyShown;
        }

        /// <summary>연출을 끝내고 화면에서 감춘다.</summary>
        internal void Stop()
        {
            Holding = false;
            _leaving = false;
            gameObject.SetActive(false);
        }

        /// <summary>지난 시간에 맞춰 어둠과 시선, 두 글에서 보이는 글자와 안내를 바꾼다.</summary>
        private void Show()
        {
            SetAlpha(_dark, _elapsed / _darkSeconds);
            _photo.gameObject.SetActive(_elapsed > _darkSeconds);
            _gaze.Move(_elapsed);
            ShowGaze();
            if (_lines.Length > 0)
            {
                DriftVoice();
                ShowVoice();
            }
            // 광경을 어둡게 하는 것은 그 위에 마음의 소리가 떠 있을 때만 필요하다.
            SetAlpha(_shade, _lines.Length == 0 ? 0f : _shadeOpacity * Mathf.Clamp01((_elapsed - VoiceAt) / _fadeSeconds));
            _survey.alpha = 1f;
            SoakSurvey(_elapsed - _surveyAt);
            // 새 안내가 떠오르는 동안 전체를 밝히고 그 밝기로 둔다.
            _hint.color = Color.Lerp(_hintWaiting, _hintReady, HintArrived(_elapsed - ReadyAt));
            ShowHint();
        }

        /// <summary>지금의 마음의 소리를 한 글자씩 보여 주고, 머문 뒤 사라지면 다음 글로 바꾼다. 글이 하나뿐이면 계속 둔다.</summary>
        private void ShowVoice()
        {
            float leaveAt = _voice.text.Length * _letterSeconds + _voiceHoldSeconds;
            if (_lines.Length > 1 && _lineElapsed >= leaveAt + _fadeSeconds) Speak((_line + 1) % _lines.Length, _voiceGapSeconds);
            float left = _lines.Length > 1 ? 1f - Mathf.Clamp01((_lineElapsed - leaveAt) / _fadeSeconds) : 1f;
            _voice.alpha = left * Mathf.Lerp(1f, _fadedVoice, (_elapsed - _surveyAt) / _fadeSeconds);
            _voice.maxVisibleCharacters = Letters(_lineElapsed, _letterSeconds);
        }

        /// <summary>line번째 마음의 소리를 wait초 뒤에 시작한다. 앞의 글에서 멀리 떨어진 자리를 골라 떠오르게 한다.</summary>
        private void Speak(int line, float wait)
        {
            Vector2 last = _voice.rectTransform.localPosition;
            _line = line;
            _lineElapsed = -wait;
            _voice.text = _lines[line];
            _voiceSize = _voice.GetPreferredValues(_lines[line]);
            float farthest = -1f;
            for (int i = 0; i < 6; i++)
            {
                float seed = Random.value * 100f;
                float distance = (VoicePlace(seed) - last).sqrMagnitude;
                if (distance <= farthest) continue;
                farthest = distance;
                _lineSeed = seed;
            }
        }

        /// <summary>글이 나오기 시작한 뒤 elapsed초가 지났고 글자당 seconds가 걸릴 때 보일 글자 수를 반환한다.</summary>
        private static int Letters(float elapsed, float seconds) => Mathf.Max(0, Mathf.CeilToInt(elapsed / seconds));

        /// <summary>지난 시간에 맞춰 본 곳부터 광경을 0과 1로 덮고 어둠에 잠기게 한 뒤, 모니터의 사진 칸부터 드러낸다. 사진이 다 되살아나면 끝낸다.</summary>
        private void ShowLeaving()
        {
            // 사진 창을 여는 프레임이 길어져도 숫자로 바뀌는 모습을 건너뛰지 않게 한다.
            _left += Mathf.Min(Time.unscaledDeltaTime, LONGEST_STEP);
            float revealed = _left - RevealAt;
            if (revealed >= 0f)
            {
                if (revealed >= _route.DecodeSeconds)
                {
                    Stop();
                    return;
                }
                _photo.gameObject.SetActive(false);
                SetAlpha(_dark, 1f);
                ShowWindow(revealed);
            }
            else ShowDigits();
            DriftVoice();
            float text = Mathf.GammaToLinearSpace(1f - PhotoDigits.Rise(0f, _textLeaveSeconds, _left));
            _voice.alpha = Mathf.Min(_voice.alpha, text);
            SetAlpha(_shade, Mathf.Min(_shade.color.a, text));
            _survey.alpha = _hint.alpha = text;
            // 안내가 바뀌는 도중에 넘겨도 사라지던 글자가 되살아나지 않게 한다.
            ShowHint();
        }

        /// <summary>
        /// 넘기기 시작한 뒤 지난 시간으로 본 곳마다 숫자가 번진 넓이를 구해 광경의 재질에 넘긴다. 다 덮이면 나머지가 먼저 어두워지고 본 곳의 숫자만 남았다가 잠긴다.
        /// </summary>
        private void ShowDigits()
        {
            float rest = 1f - PhotoDigits.Rise(_digitSeconds * .75f, _digitSeconds + _digitHoldSeconds * .8f, _left);
            float glow = 1f - PhotoDigits.Rise(SinkAt, SinkAt + _sinkSeconds * .95f, _left);
            for (int i = 0; i < _digits.Count; i++)
            {
                float progress = Mathf.Clamp((_left - i * _digitStagger) / _digitSeconds, 0f, 1.2f);
                _digits.Set(i, progress > 0f ? 1.45f * Mathf.Pow(progress, 1.5f) : -9f, glow);
            }
            float heat = .85f * (1f - PhotoDigits.Rise(_digitSeconds * .7f, _digitSeconds * 1.1f, _left));
            float sunk = PhotoDigits.Rise(SinkAt, SinkAt + _sinkSeconds, _left);
            // 밝기가 고르게 바뀌어 보이도록 불투명도를 선형 색 공간에 맞춘다.
            _digits.Spread(_material, rest, heat, 1f - Mathf.GammaToLinearSpace(1f - sunk));
            // 광경이 다 잠기면 둥근 가장자리까지 함께 꺼서 어둠만 남긴다.
            if (sunk >= 1f) _photo.gameObject.SetActive(false);
            SetAlpha(_dark, Mathf.Lerp(_leftDark, 1f, PhotoDigits.Rise(0f, _digitSeconds, _left)));
        }

        /// <summary>
        /// 드러나기 시작한 뒤 revealed초에 어둠에서 걷어 낼 사진 칸의 자리와 밝기, 둘레의 밝기를 어둠의 재질에 넘긴다.
        /// </summary>
        private void ShowWindow(float revealed)
        {
            RectTransform area = _route.PhotoArea;
            Vector2 low = DarkPoint(area.TransformPoint(area.rect.min));
            Vector2 high = DarkPoint(area.TransformPoint(area.rect.max));
            Vector2 center = (low + high) * .5f;
            Rect dark = _dark.rectTransform.rect;
            float aspect = dark.width / dark.height;
            // 사진 칸을 두른 밝은 테두리가 먼저 드러나지 않게 섞이는 폭의 두 배만큼 안쪽에서 걷는다.
            Vector2 half = (high - low) * .5f - new Vector2(1f / aspect, 1f) * (_windowEdge * 2f);
            _darkMaterial.SetVector(Window, new Vector4(center.x, center.y, half.x, half.y));
            _darkMaterial.SetVector(Light, new Vector4(_route.LightAt(revealed), PhotoDigits.Rise(0f, _windowSeconds, revealed), _windowEdge, aspect));
        }

        /// <summary>모니터 안의 월드 위치 point가 화면을 덮은 어둠 칸의 어디인지 0에서 1로 반환한다.</summary>
        private Vector2 DarkPoint(Vector3 point)
        {
            RectTransform dark = _dark.rectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dark, _display.ScreenPoint(point), null, out Vector2 local);
            return Rect.PointToNormalized(dark.rect, local);
        }

        /// <summary>시선과 눈꺼풀, 초점, 눈부심의 지금 값을 광경의 재질에 넘긴다.</summary>
        private void ShowGaze()
        {
            Vector3 view = _gaze.View;
            _material.SetVector(View, new Vector4(view.x, view.y, view.z, 1f));
            _material.SetFloat(Lid, _gaze.Lid);
            _material.SetFloat(Blur, _gaze.Blur);
            _material.SetFloat(Glare, _gaze.Glare);
        }

        /// <summary>사진 창에서 보이는 것과 같은 중심과 범위를 반환한다. 광경의 색에 담긴 값을 쓰고 사진 밖으로 나가지 않게 한다.</summary>
        private Vector3 WindowView()
        {
            Color view = _photo.color;
            float ratio = _photo.texture.height * _material.GetFloat(Aspect) / _photo.texture.width;
            Vector2 half = new Vector2(Mathf.Min(1f, ratio), Mathf.Min(1f, 1f / ratio)) * (view.b * 0.5f);
            return new Vector3(Mathf.Clamp(view.r, half.x, 1f - half.x), Mathf.Clamp(view.g, half.y, 1f - half.y), view.b);
        }

        /// <summary>글이 다 나온 뒤 지난 시간에 맞춰 넘기기 안내를 사진 열기 안내로 바꾼다. 두 안내에서 같은 앞부분은 그대로 두고 달라지는 말만 통째로 옅어졌다가 떠오르게 한다.</summary>
        private void ShowHint()
        {
            float time = _elapsed - ReadyAt;
            bool arrived = time >= _hintLeaveSeconds;
            string skip = _textGlimpseSkip.GetLocalizedString();
            string open = _textGlimpseOpen.GetLocalizedString();
            int same = 0;
            while (same < skip.Length && same < open.Length && skip[same] == open[same]) same++;
            _hint.text = arrived ? open : skip;
            // 가운데 맞춤이라 두 안내의 길이가 다르면 앞부분이 튄다. 사라지는 동안 새 자리로 미리 옮긴다.
            float shift = (_hint.GetPreferredValues(skip).x - _hint.GetPreferredValues(open).x) * 0.5f;
            _hint.rectTransform.anchoredPosition = _hintPosition + Vector2.right * (arrived ? 0f : shift * Mathf.SmoothStep(0f, 1f, time / _hintLeaveSeconds));
            _hint.ForceMeshUpdate();
            // 화면은 투명도를 선형 공간에서 섞으므로, 눈에 보이는 밝기가 고르게 변하도록 맞춰 넘긴다.
            float alpha = Mathf.GammaToLinearSpace(arrived ? HintArrived(time) : 1f - Mathf.Clamp01(time / _hintLeaveSeconds));
            TMP_TextInfo info = _hint.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo letter = info.characterInfo[i];
                if (letter.index >= same) FadeLetter(info, letter, alpha);
            }
            _hint.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        /// <summary>글이 다 나온 뒤 time초가 지났을 때 새 안내가 떠오른 정도를 0에서 1로 반환한다. 금방 읽히게 빨리 떠오르고 끝에서 부드럽게 멈춘다.</summary>
        private float HintArrived(float time)
        {
            float left = 1f - Mathf.Clamp01((time - _hintLeaveSeconds) / _hintArriveSeconds);
            return 1f - left * left;
        }

        /// <summary>글 info의 글자 letter의 불투명도에 alpha를 곱한다. 빈칸은 건너뛴다.</summary>
        private static void FadeLetter(TMP_TextInfo info, TMP_CharacterInfo letter, float alpha)
        {
            if (!letter.isVisible) return;
            Color32[] colors = info.meshInfo[letter.materialReferenceIndex].colors32;
            for (int corner = 0; corner < 4; corner++)
            {
                Color32 color = colors[letter.vertexIndex + corner];
                color.a = (byte)(color.a * alpha);
                colors[letter.vertexIndex + corner] = color;
            }
        }

        /// <summary>조사 글이 나오기 시작한 뒤 elapsed초가 지났을 때의 글자를 왼쪽부터 옅게 스며 나오게 그리고, 나온 글자 수를 _surveyShown에 저장한다. 글이 모두 진해지기까지 걸리는 시간을 반환한다.</summary>
        private float SoakSurvey(float elapsed)
        {
            TMP_TextInfo info = _survey.textInfo;
            _survey.maxVisibleCharacters = int.MaxValue;
            _survey.ForceMeshUpdate();
            float at = 0f;
            _surveyShown = 0;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo letter = info.characterInfo[i];
                if (i > 0 && letter.lineNumber != info.characterInfo[i - 1].lineNumber) at += _surveyLinePause;
                if (elapsed > at) _surveyShown = i + 1;
                float alpha = Mathf.SmoothStep(0f, 1f, (elapsed - at) / _surveySoakSeconds);
                at += _surveyLetterSeconds;
                FadeLetter(info, letter, alpha);
            }
            _survey.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
            return at + _surveySoakSeconds;
        }

        /// <summary>마음의 소리를 둥근 광경 안에서 천천히 떠다니게 한다.</summary>
        private void DriftVoice() => _voice.rectTransform.localPosition = VoicePlace(_lineSeed);

        /// <summary>시작값 seed의 길을 따라 지금 글이 있을 자리를 반환한다. 글의 네 귀퉁이가 원을 넘지 않게 자리를 줄인다.</summary>
        private Vector2 VoicePlace(float seed)
        {
            // 가장자리의 점무늬에 글이 겹치지 않도록 원을 조금 작게 본다.
            float radius = _homeSize.y * 0.5f * 0.9f;
            Vector2 half = _voiceSize * 0.5f;
            Vector2 offset = Vector2.Scale(Noise(seed, Time.unscaledTime * _driftSpeed, 40f), _driftRange);
            float highest = Mathf.Sqrt(Mathf.Max(0f, radius * radius - half.x * half.x)) - half.y;
            offset.y = Mathf.Clamp(offset.y, -Mathf.Max(0f, highest), Mathf.Max(0f, highest));
            float reach = Mathf.Abs(offset.y) + half.y;
            float widest = Mathf.Max(0f, Mathf.Sqrt(Mathf.Max(0f, radius * radius - reach * reach)) - half.x);
            offset.x = Mathf.Clamp(offset.x, -widest, widest);
            return _homePosition + offset;
        }

        /// <summary>시작값 seed, 시각 time, 갈래 channel로 -1에서 1 사이를 부드럽게 오가는 불규칙한 값 두 개를 반환한다.</summary>
        private static Vector2 Noise(float seed, float time, float channel)
        {
            // 정수 자리에서는 값이 멈춰 있을 수 있어 비스듬히 지나가며 읽는다.
            float x = Mathf.PerlinNoise(seed + time, channel + 0.37f + time * 0.31f) - 0.5f;
            float y = Mathf.PerlinNoise(seed + time, channel + 10.37f + time * 0.31f) - 0.5f;
            return Vector2.ClampMagnitude(new Vector2(x, y) * 2.8f, 1f);
        }

        /// <summary>그림 graphic의 불투명도만 alpha로 바꾼다.</summary>
        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = Mathf.Clamp01(alpha);
            graphic.color = color;
        }

        /// <summary>가운데 원만 비운 흰 텍스처를 만들어 광경 가장자리에 어둠의 색으로 씌운다.</summary>
        private void DrawRim()
        {
            _rimTexture = new Texture2D(_rimPixels.x, _rimPixels.y, TextureFormat.RGBA32, false);
            _rimTexture.filterMode = FilterMode.Point;
            _rimTexture.wrapMode = TextureWrapMode.Clamp;
            float radius = _rimPixels.y * 0.5f - 1f;
            for (int y = 0; y < _rimPixels.y; y++)
            for (int x = 0; x < _rimPixels.x; x++)
            {
                float edge = radius - new Vector2(x + 0.5f - _rimPixels.x * 0.5f, y + 0.5f - _rimPixels.y * 0.5f).magnitude;
                // 가장자리 안쪽은 엇갈린 점으로 어두워지게 해 도트 화면과 맞춘다.
                bool filled = edge < 0f || (edge < 4f && (x + y) % 2 == 0) || (edge < 10f && x % 2 == 0 && y % 2 == 0);
                _rimTexture.SetPixel(x, y, filled ? Color.white : Color.clear);
            }
            _rimTexture.Apply(false);
            _rim.texture = _rimTexture;
            // 흰 텍스처에 어둠의 색을 입혀야 뒤의 어둠과 경계 없이 이어진다.
            _rim.color = _shade.color = _dark.color;
            SetAlpha(_rim, 1f);
        }
    }
}
