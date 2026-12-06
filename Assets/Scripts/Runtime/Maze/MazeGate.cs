using System;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>층 사이의 문과 동공 입구. 문을 여는 플래그가 켜져야 지나갈 수 있고, 열쇠로 열면 먼지로 흩어져 사라진다.</summary>
    [ExecuteAlways]
    public class MazeGate : MonoBehaviour
    {
        // 결 띠 문 셰이더에 선마다 넘기는 값
        private static readonly int LENGTH_U = Shader.PropertyToID("_LengthU");
        private static readonly int NEUTRAL_COLOR = Shader.PropertyToID("_NeutralColor");

        [Header("위치")]
        [Tooltip("이 문이 있는 원호 자리 (ring과 ring+1 사이, 자기 층 기준 sector)")]
        [SerializeField, FormerlySerializedAs("ring")] private int _ring;
        [SerializeField, FormerlySerializedAs("sector")] private int _sector;

        [Header("조건")]
        // 신뢰와 동공 크기를 없애며 신뢰·동공 조건을 지우고 문 플래그만 남김
        [Tooltip("이 문을 여는 플래그. 비어 있으면 닫힌 채로 남는다")]
        [SerializeField] private string _requiredFlag = "";
        [Tooltip("바깥에서 몇 번째 층 문인지 (0 = 동공 입구). 막혔을 때 문구를 고르는 데 쓴다")]
        [SerializeField] private int _order = 1;
        [SerializeField, FormerlySerializedAs("lockedMessage"), TextArea] private string _lockedMessage = "잠겨 있다.";

        [Header("문구")]
        [Tooltip("동공 입구(순서 0)가 막혔을 때 글. 표에 없으면 lockedMessage를 쓴다")]
        [SerializeField] private LocalizedString _pupilLockedText = new LocalizedString(LocText.UI, "gate.pupil");
        [Tooltip("첫 층 문(순서 1)이 막혔을 때 글")]
        [SerializeField] private LocalizedString _firstLockedText = new LocalizedString(LocText.UI, "gate.first");
        [Tooltip("더 깊은 층 문이 막혔을 때 글")]
        [SerializeField] private LocalizedString _deepLockedText = new LocalizedString(LocText.UI, "gate.deep");

        [Header("그림")]
        [SerializeField, FormerlySerializedAs("line")] private LineRenderer _line;
        [SerializeField, FormerlySerializedAs("lockedColor")] private Color _lockedColor = new Color(1f, 0.72f, 0.2f, 1f);
        [SerializeField, FormerlySerializedAs("openColor")] private Color _openColor = new Color(0.6f, 1f, 0.7f, 0.45f);
        [Tooltip("열리는 연출에서 문이 가장 밝을 때의 색")]
        [SerializeField] private Color _revealColor = Color.white;
        [Tooltip("열리는 연출에서 문이 가장 밝을 때 굵어지는 배율")]
        [SerializeField] private float _revealWidthScale = 1.6f;
        [Tooltip("열리는 연출 진행도(0~1) 중 빛이 다 차오르는 지점. 그 뒤로는 사라진다")]
        [SerializeField, Range(0.05f, 0.95f)] private float _revealGlowPart = 0.4f;

        [NonSerialized] private int _drawnKey = int.MinValue;
        // 빨간 문을 조금 얇게 그리는 잠긴 문 굵기 배율 추가
        [NonSerialized] private float _lockedWidthScale = 1f;
        // 연출 중 문 색에 곱할 투명도 추가
        [NonSerialized] private float _visualAlpha = 1f;
        [NonSerialized] private float _pulseAlpha = 1f;
        // 먼지가 흩어진 시간(음수면 흩어지는 중이 아님), 이번에 먼지를 이미 날렸는지, 먼지 파티클
        [NonSerialized] private float _dustT = -1f;
        [NonSerialized] private bool _dustEmitted;
        [NonSerialized] private ParticleSystem _dust;
        [NonSerialized] private float _reveal = -1f;
        // 결 띠 문 셰이더에 선 길이와 흑백 부분 색을 넘기는 값 묶음
        [NonSerialized] private MaterialPropertyBlock _fiberBlock;
        private IrisMaze _maze;

        public int Ring => _ring;
        public int Sector => _sector;
        /// <summary>이 문을 여는 플래그. 비면 닫힌 채로 남는 문이다.</summary>
        public string RequiredFlag => _requiredFlag;
        public Color LockedColor => _lockedColor;
        /// <summary>목표 문을 알릴 때 잠긴 문 색에 곱하는 투명도. 평소에는 1이다.</summary>
        public float PulseAlpha { get => _pulseAlpha; set => _pulseAlpha = value; }
        /// <summary>여는 순서. 0은 동공 문이다</summary>
        public int Order => _order;
        // 흩어진 먼지 알갱이가 아직 화면에 남아 있는지 알려 주는 속성 추가
        public bool HasDustLeft => _dust != null && _dust.particleCount > 0;

        /// <summary>
        /// 잠긴 문의 색을 바꾼다. 심연으로 가는 문처럼 다른 문과 구별할 때 쓴다.
        /// color를 사용하며, _lockedColor를 바꾼다.
        /// </summary>
        // 빨간 문을 위해 잠긴 색을 바꾸는 메서드 추가
        public void SetLockedColor(Color color)
        {
            _lockedColor = color;
        }

        /// <summary>
        /// 잠긴 문의 굵기 배율을 바꾼다. 1이 다른 문과 같은 굵기다.
        /// scale을 사용하며, _lockedWidthScale을 바꾼다.
        /// </summary>
        // 빨간 문 굵기를 따로 정하는 메서드 추가
        public void SetLockedWidthScale(float scale)
        {
            _lockedWidthScale = scale;
        }
        /// <summary>연출 중 문 색에 곱하는 투명도. 통과 판정에는 쓰지 않는다.</summary>
        public float VisualAlpha { get => _visualAlpha; set => _visualAlpha = value; }
        /// <summary>
        /// 열리는 연출 진행도. 0 미만이면 연출 중이 아니다. 0~1 동안 잠긴 모양에서 밝게 빛났다가 사라진다.
        /// 연출 중에는 문이 이미 열렸어도 잠긴 모양에서 시작한다. 통과 판정에는 쓰지 않는다.
        /// </summary>
        public float Reveal { get => _reveal; set => _reveal = value; }
        /// <summary>문 선 가운데의 월드 자리. 열리는 연출에서 화면이 다가갈 곳이다.</summary>
        public Vector3 WorldCenter
        {
            get
            {
                if (_maze == null) _maze = GetComponentInParent<IrisMaze>();
                if (_maze == null) return transform.position;
                Transform space = _line != null ? _line.transform : transform;
                return space.TransformPoint(Shapes.Polar(_maze.RingInner(_ring), (_sector + 0.5f) * _maze.SectorDeg));
            }
        }
        /// <summary>
        /// 막혔을 때 문구. UI 문구 표의 gate.pupil(동공 문) / gate.first(첫 문) / gate.deep(그 안쪽 문)이 있으면 그걸 쓴다.
        /// </summary>
        public string LockedMessage => LocText.GetOr(_order <= 0 ? _pupilLockedText : _order <= 1 ? _firstLockedText : _deepLockedText, _lockedMessage);

        /// <summary>
        /// 새로 만든 문의 위치, 조건, 그림을 한 번에 설정한다.
        /// ring, sector, lockedMessage, line, requiredFlag, order를 사용하며, 이 문의 설정값을 바꾼다.
        /// </summary>
        public void Setup(int ring, int sector, string lockedMessage, LineRenderer line, string requiredFlag, int order)
        {
            _requiredFlag = requiredFlag;
            _order = order;
            _ring = ring;
            _sector = sector;
            _lockedMessage = lockedMessage;
            _line = line;
            _drawnKey = int.MinValue;
        }

        /// <summary>
        /// 이 문을 지나갈 수 있는지 판단한다. 문 플래그만 보고, 플래그가 비어 있으면 닫힌 것으로 본다.
        /// p(상대가 없으면 열린 것으로 봄), _requiredFlag, 미로의 OpenAllGates를 사용하며, 지나갈 수 있으면 true를 반환한다.
        /// </summary>
        public bool CanPass(Person p)
        {
            if (p == null) return true;
            if (_maze == null) _maze = GetComponentInParent<IrisMaze>();
            // 미로가 모든 문을 열어 두라고 하면 조건을 보지 않는다.
            if (_maze != null && _maze.OpenAllGates) return true;
            // 신뢰와 동공 조건을 지우고, 빈 문 플래그는 몰래 열지 않고 닫힌 채로 둠
            return !string.IsNullOrEmpty(_requiredFlag) && Flags.IsOn(_requiredFlag);
        }

        /// <summary>
        /// 열쇠로 연 문이 먼지가 되어 흩어지기 시작한다. 미로에 이 고리의 문이 사라졌다고 알려, 벽을 다시 만들어도 문 선을 그리지 않게 한다.
        /// 이미 흩어지는 중이면 아무것도 하지 않는다. _ring과 미로를 사용하며, _dustT, _dustEmitted, 미로의 사라진 문 기록을 바꾼다.
        /// </summary>
        public void BeginDust()
        {
            if (_dustT >= 0f) return;
            if (_maze == null) _maze = GetComponentInParent<IrisMaze>();
            if (_maze == null) return;
            _maze.MarkGateDissolved(_ring);
            _dustT = 0f;
            _dustEmitted = false;
            _drawnKey = int.MinValue;
            // 문이 먼지로 흩어지기 시작하면 흩어지는 소리를 낸다.
            GameSound.Play(SoundCue.GateDust);
        }

        /// <summary>
        /// 흩어지는 중인 먼지를 바로 지운다. 만남을 처음부터 다시 시작할 때 부른다.
        /// 입력값은 없으며, _dustT와 날리던 먼지를 바꾼다.
        /// </summary>
        public void CancelDust()
        {
            _dustT = -1f;
            _drawnKey = int.MinValue;
            if (_dust != null) _dust.Clear();
        }

        void OnEnable() { _drawnKey = int.MinValue; }
        void OnValidate() { _drawnKey = int.MinValue; EyeHooks.Repaint(); }

        void Update()
        {
            if (_maze == null) _maze = GetComponentInParent<IrisMaze>();
            if (_maze == null || _line == null) return;
            // 먼지로 흩어지는 동안에는 문 선이 옅어지며 사라진다.
            if (_dustT >= 0f) { TickDust(); return; }
            bool open = CanPass(_maze.Person);
            // 열쇠로 열어 먼지로 사라진 문은 선을 투명하게 그려 벽을 다시 만들 때의 잔상에도 남지 않게 한다.
            bool dissolved = _maze.IsGateDissolved(_ring);
            // 깊이 옵션을 켠 미로에서는 지금 깊이의 문만 보인다.
            float depthShow = _maze.RingVisibility(_ring, true);
            // 표시 투명도가 바뀌어도 다시 칠하도록 키에 포함
            int key = HashCode.Combine(_ring, _sector, _maze.GeometryKey, open, _maze.WallAlpha, _maze.Focus, HashCode.Combine(_lockedColor, _openColor, dissolved, _lockedWidthScale), HashCode.Combine(_visualAlpha, _pulseAlpha, depthShow, _maze.DepthFade, _maze.DepthBackground));
            if (key == _drawnKey) return;
            _drawnKey = key;

            float d = _maze.SectorDeg;
            // 잠긴 문 굵기에 문마다 정한 배율을 곱함
            _line.widthMultiplier = _maze.WallWidthNow * (open ? 1.2f : 2.4f * _lockedWidthScale);
            SetGateArc(_sector * d + d * 0.12f, (_sector + 1) * d - d * 0.12f);
            // 깊이를 오가는 동안에는 반투명 대신 바탕색과 섞어 흐리게 한다.
            Color c = _maze.FadeToBackground(open ? _openColor : _lockedColor);
            // 문 색에 표시 투명도를 곱함
            c.a *= Mathf.Lerp(0.5f, 1f, _maze.WallAlpha) * _maze.FocusAlpha * _visualAlpha * (dissolved ? 0f : 1f) * (open ? 1f : _pulseAlpha) * depthShow;
            // Play 중 결 띠 문이 바탕색에 거의 다 녹으면 벽과 같이 투명해지게 한다.
            if (Application.isPlaying) c.a *= _maze.WallFadeAlpha(_maze.DepthBackground.HasValue ? _maze.DepthFade : 1f);
            Shapes.SetColor(_line, c);
            _line.sortingOrder = 6;
        }

        /// <summary>
        /// 문이 먼지로 흩어지는 장면을 한 프레임 진행한다. 시작할 때 문 선을 따라 먼지를 날리고, 선은 앞쪽 절반 동안 옅어지며 사라진다.
        /// Time.deltaTime과 미로의 먼지 길이를 사용하며, 문 선의 모양과 색, 먼지, _dustT를 바꾼다.
        /// </summary>
        private void TickDust()
        {
            float d = _maze.SectorDeg;
            float from = _sector * d + d * 0.12f;
            float to = (_sector + 1) * d - d * 0.12f;
            if (!_dustEmitted)
            {
                _dustEmitted = true;
                SetGateArc(from, to);
                EmitDust(from, to);
            }
            _dustT += Time.deltaTime;
            float progress = Mathf.Clamp01(_dustT / Mathf.Max(0.05f, _maze.DustSeconds));
            Color c = _openColor;
            c.a = Mathf.Lerp(0.5f, 1f, _maze.WallAlpha) * _maze.FocusAlpha * _visualAlpha * (1f - Mathf.Clamp01(progress / 0.5f));
            Shapes.SetColor(_line, c);
            if (progress < 1f) return;
            _dustT = -1f;
            _drawnKey = int.MinValue;
        }

        /// <summary>
        /// 문 선을 고리 호로 그린다. Play 중에는 결 띠 재질을 입히고, 끝 그림이 둥근 끝을 맡도록 둥근 끝 꼭짓점을 끈 뒤 호를 양쪽으로 굵기 절반씩 늘려 같은 길이로 보이게 한다.
        /// from, to(호 각도), _line의 굵기, 미로의 문 재질을 사용하며, _line의 점·재질·끝 꼭짓점·결 배율과 _fiberBlock을 바꾼다.
        /// </summary>
        private void SetGateArc(float from, float to)
        {
            float radius = _maze.RingInner(_ring);
            int segments = 6;
            // 에디트 모드에서는 저장된 선 재질과 둥근 끝을 그대로 둔다.
            if (!Application.isPlaying)
            {
                Shapes.SetArc(_line, radius, from, to, segments);
                return;
            }
            Material fiber = _maze.GateMaterial;
            float width = Mathf.Max(0.0001f, _line.widthMultiplier);
            float pad = width * 0.5f / Mathf.Max(0.0001f, radius) * Mathf.Rad2Deg;
            Shapes.SetArc(_line, radius, from - pad, to + pad, segments);
            _line.sharedMaterial = fiber;
            _line.numCapVertices = 0;
            _line.textureMode = LineTextureMode.Tile;
            // 띠 그림 한 장이 문 굵기의 (가로 ÷ 세로)배 길이마다 반복되게 한다.
            Texture tile = fiber.mainTexture;
            float repeat = width * tile.width / tile.height;
            _line.textureScale = new Vector2(1f / repeat, 1f);
            // 셰이더가 끝 그림 자리를 알 수 있게, 호를 곧은 선으로 나눈 길이의 합을 띠 반복 단위로 넘긴다.
            float step = (to - from + pad * 2f) / segments * Mathf.Deg2Rad;
            float length = segments * 2f * radius * Mathf.Sin(step * 0.5f);
            _fiberBlock ??= new MaterialPropertyBlock();
            _line.GetPropertyBlock(_fiberBlock);
            _fiberBlock.SetFloat(LENGTH_U, length / repeat);
            _fiberBlock.SetColor(NEUTRAL_COLOR, _maze.FadeToBackground(Color.white));
            _line.SetPropertyBlock(_fiberBlock);
        }

        /// <summary>
        /// 문 선이 있던 자리를 따라 먼지 알갱이를 날린다. 알갱이는 천천히 흩어지며 아래로 가라앉고 작아지면서 사라진다.
        /// from, to(문 선의 시작과 끝 각도)와 미로의 먼지 수, 속도, 가라앉음, 색, 길이를 사용하며, _dust를 만들거나 다시 쓰고 알갱이를 내보낸다.
        /// </summary>
        private void EmitDust(float from, float to)
        {
            if (_dust == null)
            {
                var go = new GameObject("먼지");
                go.transform.SetParent(transform, false);
                _dust = go.AddComponent<ParticleSystem>();
                _dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule main = _dust.main;
                main.playOnAwake = false;
                main.loop = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                ParticleSystem.EmissionModule emission = _dust.emission;
                emission.enabled = false;
                ParticleSystem.ShapeModule shape = _dust.shape;
                shape.enabled = false;
                ParticleSystem.ColorOverLifetimeModule fade = _dust.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
                fade.color = gradient;
                ParticleSystem.SizeOverLifetimeModule shrink = _dust.sizeOverLifetime;
                shrink.enabled = true;
                shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
                var dustRenderer = go.GetComponent<ParticleSystemRenderer>();
                dustRenderer.material = _maze.LineMaterial;
                dustRenderer.sortingOrder = 6;
            }
            // 가라앉는 정도는 Play 중에 미로 Inspector에서 바꿔도 다음 먼지에 반영한다.
            ParticleSystem.MainModule mainNow = _dust.main;
            mainNow.gravityModifier = _maze.DustFall;
            float radius = _maze.RingInner(_ring);
            float grain = _maze.WallWidthNow;
            float seconds = Mathf.Max(0.05f, _maze.DustSeconds);
            int count = Mathf.Max(1, _maze.DustCount);
            Color color = _maze.DustColor;
            color.a *= Mathf.Lerp(0.5f, 1f, _maze.WallAlpha) * _maze.FocusAlpha;
            for (int i = 0; i < count; i++)
            {
                float degrees = Mathf.Lerp(from, to, (i + UnityEngine.Random.value) / count);
                var emit = new ParticleSystem.EmitParams
                {
                    position = transform.TransformPoint(Shapes.Polar(radius, degrees)),
                    velocity = UnityEngine.Random.insideUnitCircle * _maze.DustSpeed,
                    startLifetime = seconds * UnityEngine.Random.Range(0.6f, 1.3f),
                    startSize = grain * UnityEngine.Random.Range(0.7f, 1.8f),
                    startColor = color,
                };
                _dust.Emit(emit, 1);
            }
            _dust.Play();
        }
    }
}
