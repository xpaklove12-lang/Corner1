using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈의 동공(Pupil)을 기억 구슬이 봉인된 껍질로 다룬다. 봉인 중에는 원래 동공을 그대로 두고 그 위에 금과 금 사이로 새는 빛만 그린다.
    /// 영혼이 동공에 닿으면 플레이어가 Crack을 올려 금이 가고, Break로 원래 동공 그림을 끄고 같은 크기와 색의 껍질 조각이 흩어지며 안의 구슬이 드러난다.
    /// 크기와 자리는 원래 동공의 반지름과 자리를 그대로 따른다.
    /// 드러난 구슬은 마음의 목소리가 TakeOrb로 넘겨받아 같은 자리에서 이어 보인다. 동공 안의 반짝이는 파편(Core)은 깨질 때 사라진다.
    /// 다음 스테이지가 나타나면 Reform으로 흩어졌던 껍질 조각이 돌아와 맞물리고 금이 닫힌 뒤, 모여드는 빛 알갱이와 함께 Core가 다시 맺힌다. Show는 그 과정 없이 바로 봉인된 동공을 보인다.
    /// </summary>
    public class PupilSeal : MonoBehaviour
    {
        private enum Phase { Hidden, Sealed, Breaking, Revealed, Reforming }

        [Header("연결")]
        [Tooltip("봉인된 껍질로 쓰는 눈의 원래 동공. 크기와 자리를 따른다")]
        [SerializeField] private Pupil _pupil;
        [Tooltip("원래 동공을 그리는 선. 깨질 때 끄고 다음 스테이지에서 다시 켠다")]
        [SerializeField] private Renderer _pupilDrawing;
        [Tooltip("눈을 비추는 카메라")]
        [SerializeField] private Camera _worldCamera;
        [Tooltip("동공 자리에 그리는 기억 구슬 그림")]
        [SerializeField] private MemoryOrbGraphic _orb;
        [Tooltip("동공 안의 가장 반짝이는 파편(Core). 깨질 때 사라지고 다시 봉인될 때 커지며 맺힌다")]
        [SerializeField] private Transform _core;

        [Header("봉인")]
        [Tooltip("중앙 파편을 감싸는 동공 선의 굵기. 0이면 동공을 채운다")]
        [SerializeField, Min(0f)] private float _rimWidth = 0.055f;
        [Tooltip("껍질과 구슬 지름 (원래 동공 지름에 대한 비율). 1이면 원래 동공과 같다")]
        [SerializeField, Min(0.01f)] private float _sizeScale = 1f;
        [Tooltip("다음 스테이지에서 금과 빛이 사라진 봉인 상태로 돌아오는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.6f;

        [Header("다시 봉인")]
        [Tooltip("흩어졌던 껍질 조각이 돌아와 맞물리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _shardReturnSeconds = 1f;
        [Tooltip("맞물린 껍질의 금이 빛나며 닫히는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _crackCloseSeconds = 0.4f;
        [Tooltip("반짝이는 파편(Core)이 커지며 맺히는 시간(초). 모여드는 빛 알갱이는 이때 가운데에 닿는다")]
        [SerializeField, Min(0.01f)] private float _coreGrowSeconds = 0.7f;
        [Tooltip("반짝이는 파편이 맺힐 때 잠깐 커졌다 돌아오는 폭 (크기에 대한 비율)")]
        [SerializeField, Min(0f)] private float _coreSwell = 0.3f;

        [Header("깨짐")]
        [Tooltip("껍질 조각이 흩어지며 안의 구슬이 드러나는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _breakSeconds = 0.8f;
        [Tooltip("깨지는 순간 구슬이 커졌다 돌아오는 폭 (크기에 대한 비율)")]
        [SerializeField, Min(0f)] private float _breakSwell = 0.25f;

        private RectTransform _root;
        private Canvas _canvas;
        private Phase _phase = Phase.Hidden;
        private float _t;
        private Color _color;
        private Vector3 _coreScale;
        // Core를 그리는 선들과 지금 보이는 크기 배율. 선 굵기는 Transform 크기를 따르지 않아 따로 줄인다.
        private LineRenderer[] _coreLines;
        private float _coreSize = 1f;

        /// <summary>껍질에 금이 간 정도 (0~1). 영혼이 동공에 닿은 뒤 플레이어가 올린다</summary>
        public float Crack { get; set; }
        public float Reflection { set => _orb.Reflection = value; }
        internal float WorldRadius => _pupil.TargetRadius * Mathf.Abs(_pupil.transform.lossyScale.x);
        /// <summary>껍질이 깨지는 중인지</summary>
        public bool IsBreaking => _phase == Phase.Breaking;
        /// <summary>동공이 깨진 채 비어 있어 다시 봉인해야 하는지</summary>
        public bool NeedsReform => _phase == Phase.Hidden || _phase == Phase.Revealed;
        /// <summary>동공 껍질이 다 맞물려 금까지 닫혔는지. 다시 봉인되는 중이면 껍질 조각이 돌아오고 금이 닫힌 뒤부터 참이다</summary>
        public bool IsClosed => _phase == Phase.Sealed || (_phase == Phase.Reforming && _t >= _shardReturnSeconds + _crackCloseSeconds);
        /// <summary>동공이 봉인된 채 반짝이는 파편(Core)까지 다 맺혔는지. 다시 봉인되는 중에는 거짓이다</summary>
        public bool IsSealed => _phase == Phase.Sealed;
        // 다시 봉인되는 전체 시간
        private float ReformSeconds => _shardReturnSeconds + _crackCloseSeconds + _coreGrowSeconds;

        void Awake()
        {
            _root = (RectTransform)_orb.canvas.transform;
            _pupilDrawing.enabled = true;
            _canvas = _orb.canvas;
            _color = _orb.color;
            _orb.enabled = false;
            _coreScale = _core.localScale;
            _coreLines = _core.GetComponentsInChildren<LineRenderer>(true);
        }

#if UNITY_EDITOR
        /// <summary>편집용 preview 아래에 동공과 같은 반지름의 봉인 고리를 그린다. 원래 동공의 선은 건드리지 않는다.</summary>
        internal void PreviewRim(Transform preview)
        {
            if (_pupil == null || _pupilDrawing.enabled || _rimWidth <= 0f) return;
            Transform pupil = _pupil.transform;
            var rim = new GameObject("봉인 미리보기");
            rim.transform.SetParent(preview, false);
            rim.transform.position = pupil.position;
            float scale = Mathf.Abs(pupil.lossyScale.x / preview.lossyScale.x);
            var line = Shapes.Ensure(rim, _pupilDrawing.sharedMaterial, 6);
            line.sortingOrder = _pupilDrawing.sortingOrder;
            Shapes.SetCircle(line, (_pupil.TargetRadius - _rimWidth * 0.5f) * scale, 96);
            line.widthMultiplier = _rimWidth * scale;
            Shapes.SetColor(line, Color.white);
        }
#endif

        void OnEnable()
        {
            _pupil.SealRimWidth = _rimWidth;
        }

        void OnDisable()
        {
            if (_pupil != null) _pupil.SealRimWidth = 0f;
        }

        void LateUpdate()
        {
            if (_phase != Phase.Hidden) Advance(Time.deltaTime);
            ApplyCore();
        }

        /// <summary>
        /// 단계 시간을 한 프레임 진행하고 단계가 끝나면 다음 단계로 넘긴 뒤 구슬 그림을 둔다.
        /// dt와 깨짐, 다시 봉인 시간을 사용하며, _phase, _t, _coreSize, 구슬 그림을 바꾼다.
        /// </summary>
        private void Advance(float dt)
        {
            _t += dt;
            if (_phase == Phase.Breaking && _t >= _breakSeconds)
            {
                _phase = Phase.Revealed;
                _t = 0f;
            }
            else if (_phase == Phase.Reforming && _t >= ReformSeconds)
            {
                // 이미 다 나타난 봉인 상태로 이어지도록 나타나는 시간을 건너뛴다.
                _phase = Phase.Sealed;
                _t = _fadeSeconds;
                _coreSize = 1f;
            }
            Place();
        }

        /// <summary>
        /// 봉인된 동공을 처음부터 보인다. 원래 동공 그림을 다시 켜고 금은 없앤다.
        /// 입력값은 없으며, _phase, _t, Crack, 원래 동공 그림의 켜짐, 구슬 그림을 바꾼다.
        /// </summary>
        public void Show()
        {
            _pupilDrawing.enabled = true;
            _coreSize = 1f;
            _phase = Phase.Sealed;
            _t = 0f;
            Crack = 0f;
            _orb.Lock = 0f;
            Place();
        }

        /// <summary>
        /// 동공을 바로 숨긴다.
        /// 입력값은 없으며, _phase와 구슬 그림의 보이는지를 바꾼다.
        /// </summary>
        public void Hide()
        {
            _phase = Phase.Hidden;
            _orb.enabled = false;
        }

        /// <summary>
        /// 껍질을 깨뜨리기 시작하고 깨지는 소리를 낸다. 원래 동공 그림을 끄고, 같은 크기와 색의 껍질 조각이 흩어지며 안의 구슬이 드러난다.
        /// 입력값은 없으며, _phase, _t, Crack, 원래 동공 그림의 켜짐을 바꾼다.
        /// </summary>
        public void Break()
        {
            if (_phase == Phase.Hidden) return;
            GameSound.Play(SoundCue.PupilBreak);
            _pupilDrawing.enabled = false;
            _coreSize = 0f;
            _phase = Phase.Breaking;
            _t = 0f;
            Crack = 1f;
        }

        /// <summary>
        /// 동공을 깨진 뒤처럼 비운다. 원래 동공 그림과 반짝이는 파편을 끄고, Reform으로 다시 봉인되기를 기다린다.
        /// 입력값은 없으며, _phase, 원래 동공 그림의 켜짐, _coreSize, 구슬 그림의 보이는지를 바꾼다.
        /// </summary>
        public void Empty()
        {
            Hide();
            _pupilDrawing.enabled = false;
            _coreSize = 0f;
        }

        /// <summary>
        /// 깨져 비어 있는 동공을 다시 봉인하기 시작하고, 파편이 다 맺힐 때까지 이어지는 다시 봉인 소리를 낸다. 껍질 조각이 돌아와 맞물리고, 금이 닫히고, 빛 알갱이가 모여들며 반짝이는 파편이 맺힌다.
        /// 입력값은 없으며, _phase, _t, Crack, 원래 동공 그림의 켜짐, Core 크기를 바꾼다.
        /// </summary>
        public void Reform()
        {
            _phase = Phase.Reforming;
            _t = 0f;
            Crack = 1f;
            GameSound.Play(SoundCue.PupilReseal);
            _orb.Lock = 0f;
            _pupilDrawing.enabled = false;
            _coreSize = 0f;
            Place();
        }

        /// <summary>
        /// 원래 동공을 한 번 경련하듯 짧게 떨게 한다. 금과 새는 빛, 반짝이는 파편도 동공 자리를 따라 함께 떨린다.
        /// 떨림 거리와 시간은 동공(_pupil)의 경련 설정을 사용하며, 동공의 경련 상태를 바꾼다.
        /// </summary>
        public void Twitch()
        {
            _pupil.Twitch();
        }

        /// <summary>
        /// 드러난 구슬을 넘겨주고 이 그림은 숨긴다. 넘겨받는 쪽이 같은 자리와 크기에서 이어 그리게 한다.
        /// 미로의 동공 크기를 사용하며, _phase와 구슬 그림의 보이는지를 바꾸고, 지금 구슬의 캔버스 지름을 반환한다.
        /// </summary>
        public float TakeOrb()
        {
            float size = Diameter(out _);
            Hide();
            return size;
        }

        /// <summary>
        /// 단계에 맞게 동공 구슬을 둔다. 봉인 중에는 껍질을 그리지 않고(원래 동공이 보인다) 금과 새는 빛만 그리며, 깨지는 중에는 껍질 조각이 흩어지며 구슬이 부풀었다 돌아온다.
        /// _phase, _t, Crack, 봉인과 깨짐 설정, 원래 동공의 자리와 크기를 사용하며, 구슬 그림의 자리, 크기, 색, 봉인 값들을 바꾼다.
        /// </summary>
        private void Place()
        {
            float size = Diameter(out Vector2 pupil);
            Color color = _color;
            float crack = Mathf.Clamp01(Crack);
            switch (_phase)
            {
                case Phase.Sealed:
                    color.a *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / _fadeSeconds));
                    _orb.ShellAlpha = 0f;
                    _orb.Gather = 0f;
                    _orb.Seal = 1f;
                    _orb.Crack = crack;
                    _orb.Shatter = 0f;
                    break;
                case Phase.Breaking:
                    float u = Mathf.Clamp01(_t / _breakSeconds);
                    size *= 1f + _breakSwell * Mathf.Sin(u * Mathf.PI);
                    _orb.ShellAlpha = 1f;
                    _orb.Gather = 0f;
                    _orb.Seal = 1f - Mathf.SmoothStep(0f, 1f, u);
                    _orb.Crack = 1f;
                    _orb.Shatter = u;
                    break;
                case Phase.Reforming:
                    PlaceReform();
                    break;
                default:
                    _orb.ShellAlpha = 1f;
                    _orb.Gather = 0f;
                    _orb.Seal = 0f;
                    _orb.Crack = 0f;
                    _orb.Shatter = 0f;
                    break;
            }
            _orb.enabled = true;
            RectTransform rect = _orb.rectTransform;
            rect.anchoredPosition = pupil;
            rect.sizeDelta = new Vector2(size, size);
            rect.localRotation = Quaternion.identity;
            _orb.color = color;
        }

        /// <summary>
        /// 다시 봉인되는 한 순간을 정한다. 껍질 조각이 돌아오는 동안과 금이 닫히는 동안은 이 그림이 껍질을 그리고, 그다음에는 원래 동공 그림을 켜고 반짝이는 파편을 키운다. 빛 알갱이는 처음부터 끝까지 모여든다.
        /// _t와 다시 봉인 설정을 사용하며, 구슬 그림의 봉인 값들, 원래 동공 그림의 켜짐, Core 크기를 바꾼다.
        /// </summary>
        private void PlaceReform()
        {
            _orb.Seal = 1f;
            _orb.Gather = _t / ReformSeconds;
            if (_t < _shardReturnSeconds)
            {
                _orb.ShellAlpha = 1f;
                _orb.Shatter = Mathf.Max(0.001f, 1f - Mathf.SmoothStep(0f, 1f, _t / _shardReturnSeconds));
                _orb.Crack = 1f;
                return;
            }
            float close = _t - _shardReturnSeconds;
            if (close < _crackCloseSeconds)
            {
                _orb.ShellAlpha = 1f;
                _orb.Shatter = 0f;
                _orb.Crack = 1f - Mathf.SmoothStep(0f, 1f, close / _crackCloseSeconds);
                return;
            }
            // 껍질이 다 닫히면 원래 동공이 그 자리를 이어 그린다.
            _pupilDrawing.enabled = true;
            _orb.ShellAlpha = 0f;
            _orb.Shatter = 0f;
            _orb.Crack = 0f;
            float u = Mathf.Clamp01((close - _crackCloseSeconds) / _coreGrowSeconds);
            _coreSize = (Mathf.SmoothStep(0f, 1f, u) + _coreSwell * Mathf.Sin(u * Mathf.PI));
        }

        /// <summary>
        /// 반짝이는 파편(Core)을 지금 크기 배율로 보인다. 0이면 선을 끄고, 그 밖에는 Core가 이번 프레임에 정한 선 굵기와 Transform 크기를 배율만큼 줄인다.
        /// _coreSize, _coreScale, _coreLines를 사용하며, Core의 크기와 선의 켜짐, 굵기를 바꾼다.
        /// </summary>
        private void ApplyCore()
        {
            _core.localScale = _coreScale * Mathf.Max(0f, _coreSize);
            bool visible = _coreSize > 0f;
            foreach (LineRenderer line in _coreLines)
            {
                line.enabled = visible;
                // Core는 매 프레임 굵기를 새로 정하므로 그 위에 배율만 곱한다.
                if (visible && !Mathf.Approximately(_coreSize, 1f)) line.widthMultiplier *= _coreSize;
            }
        }

        /// <summary>
        /// 원래 동공의 캔버스 지름과 자리를 구한다. 동공이 떨리거나 크기가 바뀌어도 따라간다.
        /// _pupil의 자리, 반지름, 크기 배율, _sizeScale, 카메라를 사용하며, 지름을 반환하고 pupil에 동공의 캔버스 자리를 넣는다.
        /// </summary>
        private float Diameter(out Vector2 pupil)
        {
            Transform eye = _pupil.transform;
            pupil = ToCanvas(eye.position);
            float world = _pupil.TargetRadius * Mathf.Abs(eye.lossyScale.x);
            float radius = Vector2.Distance(pupil, ToCanvas(eye.position + Vector3.right * world));
            return radius * 2f * _sizeScale;
        }

        /// <summary>
        /// 월드 좌표를 구슬 그림이 놓인 캔버스의 가운데 기준 자리로 바꾼다.
        /// world, _worldCamera, 캔버스 카메라를 사용하며, 캔버스 좌표를 반환한다.
        /// </summary>
        private Vector2 ToCanvas(Vector3 world)
        {
            Vector2 screen = _worldCamera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, _canvas.worldCamera, out Vector2 local);
            return local - _root.rect.center;
        }
    }
}
