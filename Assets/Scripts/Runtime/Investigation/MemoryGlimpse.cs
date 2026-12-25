using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>눈 안에 광경을 떠올려 마음의 소리와 조사 글을 보여 주고, 광경을 사진 창의 사진 자리로 옮긴다.</summary>
    public sealed class MemoryGlimpse : MonoBehaviour, IPointerClickHandler
    {
        private static readonly int Density = Shader.PropertyToID("_Density");
        private static readonly int Aspect = Shader.PropertyToID("_Aspect");

        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textGlimpseSkip;
        [SerializeField] private LocalizedString _textGlimpseOpen;

        [Header("광경")]
        [SerializeField] private Image _dark;
        [SerializeField] private RawImage _photo;
        [Tooltip("광경을 둥글게 가리는 칸. 광경의 자식으로 두고 크기를 따라가게 한다")]
        [SerializeField] private RawImage _rim;
        [Tooltip("광경이 떠오르는 동안 걷히는 어둠")]
        [SerializeField] private Image _cover;
        [Tooltip("둥근 가장자리를 그리는 점의 수")]
        [SerializeField] private Vector2Int _rimPixels = new Vector2Int(248, 186);
        [Tooltip("처음 떠오를 때 광경 가로의 점 수. 작을수록 흐릿하다")]
        [SerializeField, Min(2f)] private float _blurredColumns = 10f;

        [Header("시야의 흔들림")]
        [Tooltip("시야가 흔들리는 폭. 사진 크기에 대한 비율이며 0이면 멈춘다")]
        [SerializeField, Range(0f, 0.1f)] private float _swayAmount = 0.03f;
        [SerializeField, Min(0f)] private float _swaySpeed = 0.55f;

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
        [Tooltip("안내 글이 밝아졌다가 돌아오는 데 걸리는 시간(초)")]
        [SerializeField, Min(.1f)] private float _hintPulse = 2f;
        private Color _hintWaiting;

        // 장면을 보는 동안 바탕 소리를 가라앉히는 값 추가
        [Header("소리")]
        [Tooltip("장면을 보는 동안 깔리는 소리 전체에 곱하는 배율. 1이면 그대로다. 어두워지는 시간에 맞춰 가라앉는다")]
        [SerializeField, Range(0f, 1f)] private float _soundLevel = 0.35f;
        [Tooltip("장면을 놓아 준 뒤 깔리는 소리가 되돌아오는 시간(초)")]
        [SerializeField, Min(0f)] private float _soundReturnSeconds = 1.2f;

        [Header("연출 시간")]
        [SerializeField, Min(0.01f)] private float _darkSeconds = 0.5f;
        [SerializeField, Min(0.01f)] private float _focusSeconds = 2f;
        [Tooltip("다 어두워진 뒤 마음의 소리가 나오기까지의 시간")]
        [SerializeField, Min(0f)] private float _voiceDelay = 1.6f;
        [SerializeField, Min(0.01f)] private float _letterSeconds = 0.09f;
        [Tooltip("마음의 소리 하나가 다 나온 뒤 머무는 시간")]
        [SerializeField, Min(0f)] private float _voiceHoldSeconds = 1.6f;
        [Tooltip("하나가 사라지고 다음 글이 나오기까지의 시간")]
        [SerializeField, Min(0f)] private float _voiceGapSeconds = 0.3f;
        [Tooltip("마음의 소리가 모두 한 번씩 나온 뒤 조사 글이 나오기까지의 시간")]
        [SerializeField, Min(0f)] private float _surveyDelay = 0.9f;
        [SerializeField, Min(0.01f)] private float _surveyLetterSeconds = 0.04f;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.4f;
        [Tooltip("광경이 사진 창의 사진 자리까지 가는 시간. 사진 창의 주사 시간보다 짧으면 끝에 사진이 덜 보인다")]
        [SerializeField, Min(0.01f)] private float _landSeconds = 1.1f;
        [Tooltip("그 가운데 둥근 가장자리가 다 벌어지는 때")]
        [SerializeField, Range(0.05f, 1f)] private float _openPortion = 0.45f;
        private Material _material;
        private Texture2D _rimTexture;
        private RectTransform _target;
        private Vector2 _homePosition;
        private Vector2 _homeSize;
        private Color _homeView;
        private Vector2 _voiceSize;
        private string[] _lines;
        private int _line;
        private float _lineElapsed;
        private float _lineSeed;
        private float _surveyAt;
        private float _seed;
        private float _columns;
        private float _elapsed;
        private float _landed;
        private CrtDisplay _display;

        private float VoiceAt => _darkSeconds + _voiceDelay;
        private float ReadyAt => _surveyAt + _survey.text.Length * _surveyLetterSeconds;

        internal bool IsPlaying => gameObject.activeSelf;
        internal bool Holding { get; private set; }
        internal RawImage Photo => _photo;

        void Awake()
        {
            _hintWaiting = _hint.color;
            _material = new Material(_photo.material);
            _columns = _material.GetFloat(Density);
            _photo.material = _material;
            _homePosition = _photo.rectTransform.localPosition;
            _homeSize = _photo.rectTransform.rect.size;
            DrawRim();
        }

        void OnDestroy()
        {
            Destroy(_material);
            Destroy(_rimTexture);
        }

        // 어떻게 닫히든 바탕 소리가 작은 채로 남지 않게 한다.
        void OnDisable() => GameSound.HushLoops(1f, _soundReturnSeconds);

        void Update()
        {
            if (_target != null)
            {
                MoveToTarget();
                return;
            }
            if (!Holding) return;
            _elapsed += Time.unscaledDeltaTime;
            _lineElapsed += Time.unscaledDeltaTime;
            if (GameInputManager.TryConsumeConfirm()) Continue();
            Show();
        }

        public void OnPointerClick(PointerEventData eventData) => Continue();

        /// <summary>한 줄에 하나씩 적힌 마음의 소리 voice와 조사 글 survey로 연출을 처음부터 시작한다. 바탕 소리를 가라앉히고 장면이 떠오르는 소리를 낸다. 광경은 미리 Photo에 넣어 둔다.</summary>
        internal void Play(string voice, string survey)
        {
            _lines = voice.Split('\n');
            _survey.text = survey;
            _homeView = _photo.color;
            _seed = Random.value * 100f;
            _surveyAt = VoiceAt + _surveyDelay - _voiceHoldSeconds - _fadeSeconds - _voiceGapSeconds;
            foreach (string line in _lines) _surveyAt += line.Length * _letterSeconds + _voiceHoldSeconds + _fadeSeconds + _voiceGapSeconds;
            Speak(0, VoiceAt);
            _target = null;
            _elapsed = 0f;
            Holding = true;
            gameObject.SetActive(true);
            _photo.rectTransform.localPosition = _homePosition;
            _photo.rectTransform.sizeDelta = _homeSize;
            OpenRim(0f);
            Show();
            // 어두워지는 동안 바탕 소리를 가라앉히고, 장면이 떠오르는 소리를 낸다.
            GameSound.HushLoops(_soundLevel, _darkSeconds);
            GameSound.Play(SoundCue.GlimpseFocus);
        }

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

        /// <summary>열린 사진 창의 큰 사진 자리 target으로 광경을 옮기기 시작한다.</summary>
        internal void Land(RectTransform target)
        {
            _target = target;
            _display = target.GetComponentInParent<CrtDisplay>();
            _landed = 0f;
        }

        /// <summary>연출을 끝내고 화면에서 감춘다.</summary>
        internal void Stop()
        {
            Holding = false;
            _target = null;
            gameObject.SetActive(false);
        }

        /// <summary>지난 시간에 맞춰 어둠과 광경의 선명도, 두 글에서 보이는 글자 수와 안내를 바꾼다.</summary>
        private void Show()
        {
            float focus = Mathf.Clamp01((_elapsed - _darkSeconds) / _focusSeconds);
            SetAlpha(_dark, _elapsed / _darkSeconds);
            _photo.gameObject.SetActive(focus > 0f);
            SetAlpha(_cover, 1f - focus * 2f);
            SetFocus(focus);
            Sway(1f);
            DriftVoice();
            ShowVoice();
            SetAlpha(_shade, _shadeOpacity * Mathf.Clamp01((_elapsed - VoiceAt) / _fadeSeconds));
            _survey.alpha = 1f;
            _survey.maxVisibleCharacters = Letters(_elapsed - _surveyAt, _surveyLetterSeconds);
            float ready = _elapsed - ReadyAt;
            _hint.text = (ready < 0f ? _textGlimpseSkip : _textGlimpseOpen).GetLocalizedString();
            _hint.color = ready < 0f ? _hintWaiting
                : Color.Lerp(_hintWaiting, _hintReady, .5f + .5f * Mathf.Cos(ready / _hintPulse * Mathf.PI * 2f));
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

        /// <summary>둥근 가장자리를 벌려 네모난 사진으로 만들며 사진 창의 사진 자리로 옮긴다. 다 겹치거나 사진 창이 닫히면 끝낸다.</summary>
        private void MoveToTarget()
        {
            _landed += Time.unscaledDeltaTime / _landSeconds;
            // 큰 사진은 창이 열린 다음 프레임에 켜지므로 창이 닫혔는지는 사진을 담은 칸으로 본다.
            if (_landed >= 1f || !_target.parent.gameObject.activeInHierarchy)
            {
                Stop();
                return;
            }
            float open = Mathf.SmoothStep(0f, 1f, _landed / _openPortion);
            float move = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_openPortion * 0.5f, 0.95f, _landed));
            Vector2 low = PhotoPoint(_target.rect.min);
            Vector2 high = PhotoPoint(_target.rect.max);
            RectTransform photo = _photo.rectTransform;
            photo.localPosition = Vector2.Lerp(_homePosition, (low + high) * 0.5f, move);
            photo.sizeDelta = Vector2.Lerp(_homeSize, high - low, move);
            _photo.gameObject.SetActive(true);
            OpenRim(open);
            Sway(1f - move);
            DriftVoice();
            SetFocus(Mathf.Max(open, (_elapsed - _darkSeconds) / _focusSeconds));
            SetAlpha(_cover, Mathf.Min(_cover.color.a, 1f - open));
            SetAlpha(_dark, 1f - move);
            float text = 1f - open;
            _voice.alpha = Mathf.Min(_voice.alpha, text);
            SetAlpha(_shade, Mathf.Min(_shade.color.a, text));
            _survey.alpha = _hint.alpha = text;
        }

        /// <summary>사진 창의 모서리 corner를 CRT 카메라로 투영해 광경 캔버스의 로컬 좌표로 반환한다.</summary>
        private Vector2 PhotoPoint(Vector2 corner)
        {
            Vector3 world = _target.TransformPoint(corner);
            Vector2 screen = _display
                ? _display.ScreenPoint(world)
                : RectTransformUtility.WorldToScreenPoint(_target.GetComponentInParent<Canvas>().worldCamera, world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, null, out Vector2 point);
            return point;
        }

        /// <summary>광경의 점 수를 focus가 0이면 흐릿하게, 1이면 원래대로 바꾼다.</summary>
        private void SetFocus(float focus)
        {
            // 점 수를 곱으로 늘려 흐릿한 덩어리에서 고르게 또렷해지게 한다.
            _material.SetFloat(Density, _blurredColumns * Mathf.Pow(_columns / _blurredColumns, Mathf.Clamp01(focus)));
        }

        /// <summary>사진에서 보이는 범위를 불규칙하게 옮겨 시야처럼 흔든다. strength가 0이면 원래 사진과 같다.</summary>
        private void Sway(float strength)
        {
            float time = Time.unscaledTime * _swaySpeed;
            // 느린 흐름에 빠르고 작은 떨림을 더해 되풀이되는 움직임으로 보이지 않게 한다.
            Vector2 offset = (Noise(_seed, time, 0f) * 0.75f + Noise(_seed, time * 3.1f, 20f) * 0.25f) * _swayAmount;
            // 사진 셰이더는 색의 빨강과 초록을 보이는 범위의 중심으로, 파랑을 크기로 읽는다.
            float ratio = _photo.texture.height * _material.GetFloat(Aspect) / _photo.texture.width;
            Vector2 size = new Vector2(Mathf.Min(1f, ratio), Mathf.Min(1f, 1f / ratio)) * _homeView.b;
            Color view = _homeView;
            view.r = Mathf.Clamp(_homeView.r, size.x * 0.5f, 1f - size.x * 0.5f) + offset.x * size.x;
            view.g = Mathf.Clamp(_homeView.g, size.y * 0.5f, 1f - size.y * 0.5f) + offset.y * size.y;
            view.b = _homeView.b * (1f - _swayAmount * 2f);
            _photo.color = Color.Lerp(_homeView, view, strength);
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

        /// <summary>둥근 가장자리를 open만큼 벌린다. 1이면 원이 네 귀퉁이 밖으로 나가 네모난 사진만 남는다.</summary>
        private void OpenRim(float open)
        {
            float corner = Mathf.Sqrt(_rimPixels.x * _rimPixels.x + _rimPixels.y * _rimPixels.y) / _rimPixels.y;
            float size = 1f / Mathf.Lerp(1f, corner * 1.2f, open);
            _rim.uvRect = new Rect((1f - size) * 0.5f, (1f - size) * 0.5f, size, size);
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
            _rim.color = _cover.color = _shade.color = _dark.color;
            SetAlpha(_rim, 1f);
        }
    }
}
