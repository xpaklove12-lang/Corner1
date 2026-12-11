using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 맞는 구슬로 문을 여는 장면 창. 정면을 본 채 오른손이 구슬을 벽의 홈에 밀어 넣고, 끼우는 순간 받침과 홈 테두리가 초록으로 켜진다.
    /// 손을 떼어 아래로 빼면 구슬과 받침이 잠깐 흔들리고, 홈 가운데에서 힘 줄기가 둥글게 퍼져 나온 뒤 창이 닫힌다. 창은 기본으로 흐려지지 않는다.
    /// 받침, 줄기, 홈 테두리, 손 그림은 모두 원화와 같은 크기의 층이라 겹쳐 놓고, 구슬은 그림이 아니라 단서 칸과 같은 구슬 그래픽으로 그린다.
    /// 창과 층은 씬에 미리 만들어 두고 여기서는 참조만 한다. 좌표는 원화 픽셀(왼쪽 위가 0, 아래로 늘어남)로 적는다.
    /// </summary>
    public class GateUnlockScene : MonoBehaviour
    {
        // 구슬이 홈에 들어가는 방식 종류 추가
        /// <summary>구슬이 홈에 들어가는 방식</summary>
        public enum OrbEntry
        {
            /// <summary>손이 구슬을 밀어 넣는다</summary>
            Hand,
            /// <summary>떠 있던 구슬을 홈이 끌어당긴다</summary>
            Pull,
            /// <summary>화면 앞에서 크게 보이던 구슬이 작아지며 홈에 꽂힌다</summary>
            Front,
        }

        [Header("연결")]
        [Tooltip("창 전체의 투명도를 맡는 그룹. 나타나기와 사라지기에 쓴다")]
        [SerializeField] private CanvasGroup _group;
        [Tooltip("원화 전체를 덮는 층들의 부모. 이 크기로 원화 좌표를 창 좌표로 바꾼다")]
        [SerializeField] private RectTransform _art;
        [Tooltip("받침과 홈 그림 층")]
        [SerializeField] private Image _wall;
        [Tooltip("약한 줄기를 드러내는 둥근 가림막. 홈 가운데에 두고 지름을 키운다")]
        [SerializeField] private RectTransform _weakReveal;
        [Tooltip("약한 줄기 그림 층. 가림막의 자식이다")]
        [SerializeField] private Image _weakLines;
        [Tooltip("중간 줄기(약한 줄기에 없는 것)를 드러내는 둥근 가림막")]
        [SerializeField] private RectTransform _midReveal;
        [Tooltip("중간 줄기 그림 층. 가림막의 자식이다")]
        [SerializeField] private Image _midLines;
        [Tooltip("홈에 끼우는 구슬. 피벗과 앵커를 가운데에 둔다")]
        [SerializeField] private KeyGraphic _orb;
        [Tooltip("끼운 구슬의 가장자리를 덮는 홈 테두리 층. 끼운 뒤에만 보인다")]
        [SerializeField] private Image _rim;
        [Tooltip("손 층. 처음 스프라이트는 구슬을 밀어 넣는 손 그림이다")]
        [SerializeField] private Image _hand;
        [Tooltip("구슬을 홈에 끼운 손 그림")]
        [SerializeField] private Sprite _seatHandSprite;
        [Tooltip("구슬에서 손을 뗀 손 그림")]
        [SerializeField] private Sprite _releaseHandSprite;

        [Header("원화 좌표 (원화 픽셀)")]
        [Tooltip("원화 크기")]
        [SerializeField] private Vector2 _artSize = new Vector2(1536f, 928f);
        [Tooltip("홈 가운데. 끼운 구슬과 줄기가 퍼지는 중심이다")]
        [SerializeField] private Vector2 _holeCenter = new Vector2(760f, 355f);
        [Tooltip("밀어 넣는 동안 손에 든 구슬의 가운데")]
        [SerializeField] private Vector2 _pushOrbCenter = new Vector2(840f, 425f);
        [Tooltip("밀어 넣는 동안 구슬 지름")]
        [SerializeField, Min(1f)] private float _pushOrbDiameter = 144f;
        [Tooltip("홈에 끼운 구슬 지름")]
        [SerializeField, Min(1f)] private float _seatOrbDiameter = 124f;
        [Tooltip("출발 자세에서 손과 구슬이 밀어 넣는 자세보다 비켜 있는 거리")]
        [SerializeField] private Vector2 _startOffset = new Vector2(650f, 550f);
        [Tooltip("손을 뗀 뒤 손이 아래로 빠지는 거리. 창 밖까지 나가게 한다")]
        [SerializeField, Min(0f)] private float _handOutDistance = 520f;
        [Tooltip("흔들림이 시작될 때의 폭. 끝으로 갈수록 0으로 줄어든다")]
        [SerializeField, Min(0f)] private float _shakeAmplitude = 6f;
        [Tooltip("줄기가 처음 보이는 반지름")]
        [SerializeField, Min(0f)] private float _linesStartRadius = 67f;
        [Tooltip("줄기 구간이 끝날 때 드러나는 반지름")]
        [SerializeField, Min(0f)] private float _linesEndRadius = 837f;

        [Header("색")]
        [Tooltip("끼우기 전 받침 색")]
        [SerializeField] private Color _idleWallColor = Color.white;
        [Tooltip("끼운 뒤 받침 색")]
        [SerializeField] private Color _activeWallColor = new Color(60f / 255f, 150f / 255f, 95f / 255f, 1f);
        [Tooltip("끼운 뒤 홈 테두리 색")]
        [SerializeField] private Color _rimColor = new Color(153f / 255f, 1f, 179f / 255f, 1f);
        [Tooltip("힘 줄기 색. 구슬 색과 상관없이 이 색이다")]
        [SerializeField] private Color _linesColor = new Color(153f / 255f, 1f, 179f / 255f, 1f);

        [Header("시간(초)")]
        [Tooltip("켜면 처음과 끝 구간에 창이 흐려지며 나타나고 사라진다. 끄면 그 시간 동안 창은 불투명한 채 처음 자세와 끝 자세로 머문다")]
        [SerializeField] private bool _fadeWindow;
        [Tooltip("창이 나타나는 시간")]
        [SerializeField, Min(0f)] private float _appearSeconds = 0.2f;
        [Tooltip("손이 구슬을 홈 앞까지 고른 속도로 밀어 넣는 시간")]
        [SerializeField, Min(0.01f)] private float _pushSeconds = 0.6f;
        [Tooltip("홈 앞에서 멈추는 시간")]
        [SerializeField, Min(0f)] private float _pauseSeconds = 0.2f;
        [Tooltip("구슬을 끼운 그림이 머무는 시간. 끼우는 순간 받침과 홈 테두리가 켜진다")]
        [SerializeField, Min(0f)] private float _seatSeconds = 0.3f;
        [Tooltip("손을 뗀 그림이 머무는 시간")]
        [SerializeField, Min(0f)] private float _releaseSeconds = 0.2f;
        [Tooltip("손이 아래로 빠지는 시간")]
        [SerializeField, Min(0.01f)] private float _handOutSeconds = 0.35f;
        [Tooltip("손이 빠질 때의 가속 정도 (1이면 고른 속도, 클수록 처음이 느리다)")]
        [SerializeField, Range(1f, 3f)] private float _handOutPower = 1.4f;
        [Tooltip("구슬과 받침이 흔들리는 시간")]
        [SerializeField, Min(0.01f)] private float _shakeSeconds = 0.4f;
        [Tooltip("흔들림 빠르기(초당 왕복 수)")]
        [SerializeField, Min(0f)] private float _shakeFrequency = 4f;
        [Tooltip("줄기가 퍼지는 시간")]
        [SerializeField, Min(0.01f)] private float _linesSeconds = 1.6f;
        [Tooltip("중간 줄기가 자라기 시작하는 때 (줄기 시간에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float _midLinesStart = 0.3f;
        [Tooltip("줄기 반지름이 느려지는 정도 (1이면 고른 속도, 클수록 처음이 빠르고 끝이 느리다)")]
        [SerializeField, Range(1f, 4f)] private float _linesEasePower = 2f;
        [Tooltip("줄기가 다 퍼진 뒤 머무는 시간")]
        [SerializeField, Min(0f)] private float _endHoldSeconds = 0.4f;
        [Tooltip("창이 사라지는 시간")]
        [SerializeField, Min(0f)] private float _fadeSeconds = 0.2f;

        // 손 없이 구슬이 홈에 들어가는 방식을 고르는 설정 추가
        [Header("구슬이 홈에 들어가는 방식")]
        [Tooltip("손이 밀어 넣기, 홈이 끌어당기기, 화면 앞에서 다가오기 중 하나. 손이 아니면 손 층을 숨기고 손을 떼고 빼는 구간을 건너뛴다")]
        [SerializeField] private OrbEntry _entry = OrbEntry.Hand;
        // 매번 같지 않게 가끔 다른 방식으로 들어가게 하는 설정 추가
        [Tooltip("가끔 섞어 나오는 방식. 들어가는 방식과 같으면 섞지 않는다")]
        [SerializeField] private OrbEntry _rareEntry = OrbEntry.Front;
        [Tooltip("문을 열 때마다 가끔 섞는 방식이 나올 확률. 바로 앞 장면에서 나왔으면 이번에는 나오지 않는다")]
        [SerializeField, Range(0f, 0.5f)] private float _rareChance = 0.15f;
        [Tooltip("끌어당기기: 구슬이 처음 떠 있는 자리(원화 픽셀)")]
        [SerializeField] private Vector2 _floatOrbCenter = new Vector2(760f, 680f);
        [Tooltip("끌어당기기: 떠 있는 동안 위아래로 흔들리는 폭(원화 픽셀)")]
        [SerializeField, Min(0f)] private float _floatAmplitude = 15f;
        [Tooltip("끌어당기기: 떠 있는 흔들림 빠르기(초당 왕복 수)")]
        [SerializeField, Min(0f)] private float _floatFrequency = 1.6f;
        [Tooltip("끌어당기기: 떠 있다가 끌려가기 시작할 때까지의 시간")]
        [SerializeField, Min(0f)] private float _floatSeconds = 0.35f;
        [Tooltip("끌어당기기: 홈까지 끌려 들어가는 시간")]
        [SerializeField, Min(0.01f)] private float _pullSeconds = 0.5f;
        [Tooltip("끌어당기기: 끌려갈 때의 가속 정도 (1이면 고른 속도, 클수록 처음이 느리고 끝이 빠르다)")]
        [SerializeField, Range(1f, 3f)] private float _pullPower = 1.5f;
        [Tooltip("앞에서 다가오기: 구슬이 처음 보이는 자리(원화 픽셀)")]
        [SerializeField] private Vector2 _frontStartCenter = new Vector2(760f, 520f);
        [Tooltip("앞에서 다가오기: 구슬이 처음 보이는 지름(원화 픽셀)")]
        [SerializeField, Min(1f)] private float _frontStartDiameter = 380f;
        [Tooltip("앞에서 다가오기: 처음 자리에 머문 뒤 움직이기 시작할 때까지의 시간")]
        [SerializeField, Min(0f)] private float _frontHoldSeconds = 0.25f;
        [Tooltip("앞에서 다가오기: 홈에 꽂힐 때까지의 시간")]
        [SerializeField, Min(0.01f)] private float _frontSeconds = 0.7f;
        [Tooltip("앞에서 다가오기: 다가갈 때의 가속 정도 (1이면 고른 속도, 클수록 처음이 느리고 끝이 빠르다)")]
        [SerializeField, Range(1f, 3f)] private float _frontPower = 1.25f;
        [Tooltip("앞에서 다가오기: 홈에 닿은 순간 구슬이 더 눌려 작아지는 정도 (끼운 지름에 대한 비율)")]
        [SerializeField, Range(0f, 0.3f)] private float _frontSnapDepth = 0.04f;
        [Tooltip("끌어당기기: 홈에 닿은 순간 구슬이 더 눌려 작아지는 정도 (끼운 지름에 대한 비율)")]
        [SerializeField, Range(0f, 0.3f)] private float _snapDepth = 0.08f;
        [Tooltip("손 없이 들어갈 때 눌렸다가 돌아오는 시간")]
        [SerializeField, Min(0.01f)] private float _snapSeconds = 0.12f;

        private Sprite _pushHandSprite;
        private bool _saved;
        private bool _open;
        private float _elapsed;
        private Action _onFinished;
        // 이번 장면에서 쓰는 방식과 바로 앞 장면에서 가끔 섞는 방식이 나왔는지 기억하도록 추가
        private OrbEntry _playing;
        private bool _rareShownLast;

        /// <summary>장면 창이 열려 재생 중인지</summary>
        public bool IsOpen => _open;

        // 손 없이 들어가면 손만 움직이던 두 구간을 0초로 보는 프로퍼티 추가
        /// <summary>손이 구슬을 밀어 넣는 방식인지</summary>
        private bool HandEntry => _playing == OrbEntry.Hand;

        /// <summary>손을 뗀 그림이 머무는 시간. 손 없이 들어가면 0이다</summary>
        private float ReleaseSeconds => HandEntry ? _releaseSeconds : 0f;

        /// <summary>손이 아래로 빠지는 시간. 손 없이 들어가면 0이다</summary>
        private float HandOutSeconds => HandEntry ? _handOutSeconds : 0f;

        /// <summary>창이 나타난 뒤 구슬이 홈에 앉을 때까지의 시간. 들어가는 방식마다 다르다</summary>
        private float EntrySeconds => _playing switch
        {
            OrbEntry.Pull => _floatSeconds + _pullSeconds,
            OrbEntry.Front => _frontHoldSeconds + _frontSeconds,
            _ => _pushSeconds + _pauseSeconds,
        };

        void Update()
        {
            // 대화 기록 창이 열려 있으면 장면을 멈춘다.
            if (!_open || ModalInput.Blocks(Modal.DialogueLog | Modal.Settings)) return;
            float before = _elapsed;
            _elapsed += Time.unscaledDeltaTime;
            // 구슬이 홈에 앉는 때와 빛줄기가 뻗기 시작하는 때를 이번 프레임에 지났으면 그 소리를 낸다.
            PlayCrossedSounds(before, _elapsed);
            Apply();
            if (_elapsed < TotalSeconds()) return;
            Action done = _onFinished;
            Close();
            done?.Invoke();
        }

        /// <summary>
        /// 장면 창을 열고 처음부터 재생한다. 구슬을 넣는 구슬과 같은 색과 모양으로 그리고, 끝나면 onFinished를 한 번 부른다.
        /// orbColor, orbSeed(구슬 모양 씨앗), onFinished를 사용하며, 창의 표시, 구슬 모양과 색, 진행 시간, 끝 알림을 바꾼다.
        /// </summary>
        public void Open(Color orbColor, int orbSeed, Action onFinished)
        {
            gameObject.SetActive(true);
            if (!_saved)
            {
                // 씬에 저장된 손 그림을 밀어 넣는 그림으로 삼는다.
                _saved = true;
                _pushHandSprite = _hand.sprite;
            }
            _orb.Seed = orbSeed;
            _orb.Broken = false;
            Color c = orbColor;
            c.a = 1f;
            _orb.color = c;
            _weakLines.color = _linesColor;
            _midLines.color = _linesColor;
            _onFinished = onFinished;
            // 열 때마다 이번 장면에서 구슬이 들어가는 방식을 정한다.
            _playing = PickEntry();
            // 장면 창이 새로 열리는 순간 창 소리를 낸다.
            if (!_open) GameSound.Play(SoundCue.PanelOpen);
            _open = true;
            _elapsed = 0f;
            Apply();
        }

        // 대부분은 들어가는 방식으로, 가끔만 섞는 방식으로 고르는 메서드 추가
        /// <summary>
        /// 이번 장면에서 구슬이 들어가는 방식을 고른다. _rareChance 확률로 가끔 섞는 방식을 고르되, 바로 앞 장면에서 나왔으면 고르지 않는다.
        /// _entry, _rareEntry, _rareChance, _rareShownLast를 사용하며, 고른 방식을 반환하고 _rareShownLast를 바꾼다.
        /// </summary>
        private OrbEntry PickEntry()
        {
            bool rare = _rareEntry != _entry && !_rareShownLast && UnityEngine.Random.value < _rareChance;
            _rareShownLast = rare;
            return rare ? _rareEntry : _entry;
        }

        /// <summary>
        /// 장면 창을 닫는다. 끝 알림은 보내지 않고 지운다.
        /// 입력값은 없으며, 창의 표시, 열림 상태, 끝 알림을 바꾼다.
        /// </summary>
        public void Close()
        {
            _onFinished = null;
            if (!_open) return;
            _open = false;
            // 장면 창이 닫히는 순간 창 소리를 낸다.
            GameSound.Play(SoundCue.PanelClose);
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 진행 시간이 이번 프레임에 구슬이 홈에 앉는 때나 빛줄기가 뻗기 시작하는 때를 지났으면 그 소리를 낸다.
        /// from과 to(지난 프레임과 이번 프레임의 진행 시간), 각 구간의 시간 설정값을 사용하며, 상태는 바꾸지 않는다.
        /// </summary>
        private void PlayCrossedSounds(float from, float to)
        {
            // 구슬이 앉는 때는 들어가는 방식마다 다르다.
            float seatFrom = _appearSeconds + EntrySeconds;
            // 손을 숨겼으면 빛줄기 소리도 건너뛴 구간만큼 당겨진다.
            float linesFrom = seatFrom + _seatSeconds + ReleaseSeconds + HandOutSeconds + _shakeSeconds;
            if (from < seatFrom && to >= seatFrom) GameSound.Play(SoundCue.OrbSeat);
            if (from < linesFrom && to >= linesFrom) GameSound.Play(SoundCue.LightBeam);
        }

        /// <summary>
        /// 장면 전체 길이를 구한다.
        /// 각 구간의 시간을 사용하며, 합친 시간(초)을 반환한다.
        /// </summary>
        private float TotalSeconds()
        {
            // 손을 숨겼으면 손을 떼고 빼는 구간을 빼고 더한다.
            return _appearSeconds + EntrySeconds + _seatSeconds + ReleaseSeconds
                + HandOutSeconds + _shakeSeconds + _linesSeconds + _endHoldSeconds + _fadeSeconds;
        }

        /// <summary>
        /// 지금 진행 시간에 맞춰 창 투명도, 손 그림과 자리, 구슬 자리와 크기, 받침과 홈 테두리 색, 흔들림, 줄기 반지름을 정한다.
        /// _elapsed와 각 구간의 시간, 원화 좌표 설정값을 사용하며, 창 그룹과 각 층의 표시, 자리, 크기, 색을 바꾼다.
        /// </summary>
        private void Apply()
        {
            float t = _elapsed;
            float pushFrom = _appearSeconds;
            float seatFrom = pushFrom + EntrySeconds;
            float releaseFrom = seatFrom + _seatSeconds;
            // 손을 숨겼으면 손을 떼고 빼는 구간이 0초라 끼운 그림 뒤에 바로 흔들린다.
            float handOutFrom = releaseFrom + ReleaseSeconds;
            float shakeFrom = handOutFrom + HandOutSeconds;
            float linesFrom = shakeFrom + _shakeSeconds;
            float fadeFrom = linesFrom + _linesSeconds + _endHoldSeconds;

            // 흐려지기를 켜면 처음에 나타나고 끝에 사라진다. 끄면 처음부터 끝까지 불투명하다.
            float appear = _appearSeconds > 0f ? Mathf.Clamp01(t / _appearSeconds) : 1f;
            float fade = _fadeSeconds > 0f ? 1f - Mathf.Clamp01((t - fadeFrom) / _fadeSeconds) : 1f;
            _group.alpha = _fadeWindow ? Mathf.Min(appear, fade) : 1f;

            Vector2 scale = ArtScale();
            bool seated = t >= seatFrom;

            // 밀어 넣는 동안 손과 구슬은 출발 자세에서 고른 속도로 함께 들어간다.
            float remain = 1f - Mathf.Clamp01((t - pushFrom) / _pushSeconds);
            Vector2 pushOffset = ToLocalOffset(_startOffset * remain, scale);

            // 손을 뗀 뒤에는 손만 아래로 빠진다. 처음은 느리고 조금씩 빨라진다.
            float outK = Mathf.Clamp01((t - handOutFrom) / _handOutSeconds);
            Vector2 handOut = ToLocalOffset(new Vector2(0f, _handOutDistance * Mathf.Pow(outK, _handOutPower)), scale);
            _hand.sprite = t < seatFrom ? _pushHandSprite : t < releaseFrom ? _seatHandSprite : _releaseHandSprite;
            _hand.rectTransform.anchoredPosition = seated ? handOut : pushOffset;
            // 손 없이 들어가는 방식이면 손 층을 그리지 않는다.
            _hand.enabled = HandEntry;

            // 끼운 뒤 구슬, 받침, 홈 테두리가 함께 흔들리고 폭은 0으로 줄어든다.
            Vector2 shake = Vector2.zero;
            float shakeK = (t - shakeFrom) / _shakeSeconds;
            if (shakeK >= 0f && shakeK < 1f)
            {
                float s = t - shakeFrom;
                float w = 2f * Mathf.PI * _shakeFrequency;
                shake = ToLocalOffset(new Vector2(Mathf.Cos(w * s), Mathf.Sin(w * 1.3f * s)) * (_shakeAmplitude * (1f - shakeK)), scale);
            }

            RectTransform orb = _orb.rectTransform;
            // 손 없이 들어가면 앉기 전에는 끌려오는 자세를, 앉은 직후에는 눌렸다 돌아오는 크기를 쓴다.
            Vector2 orbAt;
            float orbDiameter;
            if (seated)
            {
                orbAt = ArtLocal(_holeCenter, scale);
                orbDiameter = _seatOrbDiameter * SnapScale(t - seatFrom);
            }
            else if (HandEntry)
            {
                orbAt = ArtLocal(_pushOrbCenter, scale) + pushOffset;
                orbDiameter = _pushOrbDiameter;
            }
            else
            {
                // 들어가는 방식에 맞는 앉기 전 자세를 쓴다.
                if (_playing == OrbEntry.Front) FrontPose(t - pushFrom, scale, out orbAt, out orbDiameter);
                else PullPose(t - pushFrom, scale, out orbAt, out orbDiameter);
            }
            orb.anchoredPosition = orbAt + shake;
            float diameter = orbDiameter * scale.x;
            orb.sizeDelta = new Vector2(diameter, diameter);

            _wall.rectTransform.anchoredPosition = shake;
            // 손 없이 들어가면 눌렸다 돌아온 뒤에 받침과 홈 테두리가 켜져, 눌림이 테두리에 가리지 않는다. 흔들림보다 늦게 켜지지는 않는다.
            bool lit = seated && (HandEntry || t >= seatFrom + Mathf.Min(_snapSeconds, _seatSeconds));
            _wall.color = lit ? _activeWallColor : _idleWallColor;
            _rim.enabled = lit;
            _rim.color = _rimColor;
            _rim.rectTransform.anchoredPosition = shake;

            // 줄기는 홈 가운데에서 드러나는 반지름이 커진다. 중간 줄기는 줄기 시간의 일부가 지난 뒤부터 자란다.
            float linesK = (t - linesFrom) / _linesSeconds;
            PlaceReveal(_weakReveal, _weakLines, RevealRadius(linesK, 0f), scale);
            PlaceReveal(_midReveal, _midLines, RevealRadius(linesK, _midLinesStart), scale);
        }

        // 홈이 끌어당기는 동안의 구슬 자리와 크기를 구하는 메서드 추가
        /// <summary>
        /// 홈이 끌어당기는 방식에서 앉기 전 구슬의 자리와 지름을 구한다. 떠 있는 동안은 제자리에서 위아래로 흔들리고, 그 뒤 처음은 느리고 끝이 빠르게 홈으로 끌려가며 끼운 지름까지 작아진다.
        /// entry(창이 나타난 뒤 지난 시간, 나타나는 동안은 음수), scale과 떠 있기·끌려가기 설정값을 사용하며, 창 좌표 자리와 원화 픽셀 지름을 내보낸다.
        /// </summary>
        private void PullPose(float entry, Vector2 scale, out Vector2 at, out float diameter)
        {
            float k = Mathf.Clamp01((entry - _floatSeconds) / _pullSeconds);
            float eased = Mathf.Pow(k, _pullPower);
            // 흔들림은 창이 다 나타난 뒤 시작하고, 끌려가는 만큼 줄어 홈에 닿을 때 0이 된다.
            float bob = _floatAmplitude * Mathf.Sin(2f * Mathf.PI * _floatFrequency * Mathf.Max(0f, entry)) * (1f - eased);
            Vector2 from = ArtLocal(_floatOrbCenter, scale) + ToLocalOffset(new Vector2(0f, bob), scale);
            at = Vector2.Lerp(from, ArtLocal(_holeCenter, scale), eased);
            diameter = Mathf.Lerp(_pushOrbDiameter, _seatOrbDiameter, eased);
        }

        // 화면 앞에서 다가와 홈에 꽂히는 동안의 구슬 자리와 크기를 구하는 메서드 추가
        /// <summary>
        /// 앞에서 다가오는 방식에서 앉기 전 구슬의 자리와 지름을 구한다. 처음 자리에 크게 머문 뒤, 처음은 느리고 끝이 빠르게 홈 쪽으로 옮겨 가며 끼운 지름까지 작아진다.
        /// entry(창이 나타난 뒤 지난 시간), scale과 앞에서 다가오기 설정값을 사용하며, 창 좌표 자리와 원화 픽셀 지름을 내보낸다.
        /// </summary>
        private void FrontPose(float entry, Vector2 scale, out Vector2 at, out float diameter)
        {
            float k = Mathf.Clamp01((entry - _frontHoldSeconds) / _frontSeconds);
            float eased = Mathf.Pow(k, _frontPower);
            at = Vector2.Lerp(ArtLocal(_frontStartCenter, scale), ArtLocal(_holeCenter, scale), eased);
            diameter = Mathf.Lerp(_frontStartDiameter, _seatOrbDiameter, eased);
        }

        // 손 없이 홈에 닿은 순간 눌렸다 돌아오는 크기를 구하는 메서드 추가
        /// <summary>
        /// 손 없이 들어가는 방식에서 홈에 앉은 직후 구슬이 더 눌려 작아졌다가 돌아오는 비율을 구한다. 손이 밀어 넣는 방식이면 언제나 1이다.
        /// sinceSeat(앉은 뒤 지난 시간), 이번 방식의 눌림 정도(_snapDepth 또는 _frontSnapDepth), _snapSeconds를 사용하며, 끼운 지름에 곱할 비율을 반환한다.
        /// </summary>
        private float SnapScale(float sinceSeat)
        {
            if (HandEntry || sinceSeat >= _snapSeconds) return 1f;
            float depth = _playing == OrbEntry.Front ? _frontSnapDepth : _snapDepth;
            return 1f - depth * Mathf.Sin(Mathf.PI * Mathf.Clamp01(sinceSeat / _snapSeconds));
        }

        /// <summary>
        /// 줄기 층이 드러나는 반지름을 구한다. 시작 때부터 줄기 구간 끝까지 처음은 빠르고 끝은 느리게 커진다.
        /// linesK(줄기 구간 진행 비율), startK(이 층이 자라기 시작하는 비율)와 반지름 설정값을 사용하며, 원화 픽셀 반지름(시작 전이면 0)을 반환한다.
        /// </summary>
        private float RevealRadius(float linesK, float startK)
        {
            if (linesK < startK) return 0f;
            float k = startK < 1f ? Mathf.Clamp01((linesK - startK) / (1f - startK)) : 1f;
            float eased = 1f - Mathf.Pow(1f - k, _linesEasePower);
            return Mathf.Lerp(_linesStartRadius, _linesEndRadius, eased);
        }

        /// <summary>
        /// 둥근 가림막을 홈 가운데에 놓고 지름을 반지름에 맞춘다. 그 안의 줄기 층은 원화 전체와 같은 자리와 크기를 지키게 되돌려 놓는다.
        /// reveal(가림막), lines(줄기 층), radius(원화 픽셀 반지름), scale을 사용하며, 가림막과 줄기 층의 자리, 크기, 활성 상태를 바꾼다.
        /// </summary>
        private void PlaceReveal(RectTransform reveal, Image lines, float radius, Vector2 scale)
        {
            bool on = radius > 0f;
            if (reveal.gameObject.activeSelf != on) reveal.gameObject.SetActive(on);
            if (!on) return;
            Vector2 hole = ArtLocal(_holeCenter, scale);
            reveal.anchoredPosition = hole;
            float d = radius * 2f * scale.x;
            reveal.sizeDelta = new Vector2(d, d);
            RectTransform r = lines.rectTransform;
            r.anchoredPosition = -hole;
            r.sizeDelta = _art.rect.size;
        }

        /// <summary>
        /// 원화 한 픽셀이 창에서 차지하는 크기를 구한다.
        /// _art의 크기와 _artSize를 사용하며, 가로와 세로 배율을 반환한다.
        /// </summary>
        private Vector2 ArtScale()
        {
            Rect r = _art.rect;
            return new Vector2(r.width / _artSize.x, r.height / _artSize.y);
        }

        /// <summary>
        /// 원화 픽셀 좌표를 원화 층 가운데 기준의 창 좌표로 바꾼다.
        /// px(원화 좌표), scale과 _artSize를 사용하며, 창 좌표를 반환한다.
        /// </summary>
        private Vector2 ArtLocal(Vector2 px, Vector2 scale)
        {
            return new Vector2((px.x - _artSize.x * 0.5f) * scale.x, (_artSize.y * 0.5f - px.y) * scale.y);
        }

        /// <summary>
        /// 원화 픽셀 이동량(아래로 늘어남)을 창 좌표 이동량(위로 늘어남)으로 바꾼다.
        /// offset과 scale을 사용하며, 창 좌표 이동량을 반환한다.
        /// </summary>
        private Vector2 ToLocalOffset(Vector2 offset, Vector2 scale)
        {
            return new Vector2(offset.x * scale.x, -offset.y * scale.y);
        }
    }
}
