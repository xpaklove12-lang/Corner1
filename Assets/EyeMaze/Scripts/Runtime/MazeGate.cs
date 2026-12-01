using System;

using UnityEngine;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>층 사이의 문. 조건(여는 플래그, 동공 크기)을 채워야 지나갈 수 있다.</summary>
    [ExecuteAlways]
    public class MazeGate : MonoBehaviour
    {
        [Header("위치")]
        [Tooltip("이 문이 있는 원호 자리 (ring과 ring+1 사이, 자기 층 기준 sector)")]
        [SerializeField, FormerlySerializedAs("ring")] private int _ring;
        [SerializeField, FormerlySerializedAs("sector")] private int _sector;

        [Header("조건")]
        [Tooltip("필요한 동공 열림 0~1 (-1 = 조건 없음)")]
        [SerializeField, FormerlySerializedAs("requiredDilation")] private float _requiredDilation = -1f;
        [Tooltip("이 문을 여는 플래그 (비우면 플래그 조건 없음)")]
        [SerializeField] private string _requiredFlag = "";
        [Tooltip("바깥에서 몇 번째 층 문인지. 막혔을 때 문구를 고르는 데 쓴다")]
        [SerializeField] private int _order = 1;
        [SerializeField, FormerlySerializedAs("lockedMessage"), TextArea] private string _lockedMessage = "잠겨 있다.";

        [Header("그림")]
        [SerializeField, FormerlySerializedAs("line")] private LineRenderer _line;
        [SerializeField, FormerlySerializedAs("lockedColor")] private Color _lockedColor = new Color(1f, 0.72f, 0.2f, 1f);
        [Tooltip("열리는 연출에서 문이 가장 밝을 때의 색")]
        [SerializeField] private Color _revealColor = Color.white;
        [Tooltip("열리는 연출에서 문이 가장 밝을 때 굵어지는 배율")]
        [SerializeField] private float _revealWidthScale = 1.6f;
        [Tooltip("열리는 연출 진행도(0~1) 중 빛이 다 차오르는 지점. 그 뒤로는 사라진다")]
        [SerializeField, Range(0.05f, 0.95f)] private float _revealGlowPart = 0.4f;

        [NonSerialized] private int _drawnKey = int.MinValue;
        // 연출 중 문 색에 곱할 투명도 추가
        [NonSerialized] private float _visualAlpha = 1f;
        [NonSerialized] private float _reveal = -1f;
        private IrisMaze _maze;

        public int Ring => _ring;
        public int Sector => _sector;
        /// <summary>이 문을 여는 플래그. 비면 플래그 조건이 없다.</summary>
        public string RequiredFlag => _requiredFlag;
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
        /// 막혔을 때 문구. Loc/UI.csv의 gate.pupil(동공 문) / gate.first(첫 문) / gate.deep(그 안쪽 문)이 있으면 그걸 쓴다.
        /// </summary>
        public string LockedMessage => Strings.Get(_requiredDilation >= 0f ? "gate.pupil" : _order <= 1 ? "gate.first" : "gate.deep", _lockedMessage);

        /// <summary>
        /// 새로 만든 문의 위치, 조건, 그림을 한 번에 설정한다.
        /// ring, sector, requiredDilation, lockedMessage, line, requiredFlag, order를 사용하며, 이 문의 설정값을 바꾼다.
        /// </summary>
        public void Setup(int ring, int sector, float requiredDilation, string lockedMessage, LineRenderer line, string requiredFlag, int order)
        {
            _requiredFlag = requiredFlag;
            _order = order;
            _ring = ring;
            _sector = sector;
            _requiredDilation = requiredDilation;
            _lockedMessage = lockedMessage;
            _line = line;
            _drawnKey = int.MinValue;
        }

        /// <summary>
        /// 상대의 지금 상태로 이 문을 지나갈 수 있는지 판단한다.
        /// p의 동공 열림과 _requiredFlag를 사용하며, 지나갈 수 있으면 true를 반환한다.
        /// </summary>
        public bool CanPass(Person p)
        {
            if (p == null) return true;
            bool flagOk = string.IsNullOrEmpty(_requiredFlag) || Flags.IsOn(_requiredFlag);
            bool dilOk = _requiredDilation < 0f || p.Dilation >= _requiredDilation;
            return flagOk && dilOk;
        }

        void OnEnable() { _drawnKey = int.MinValue; }
        void OnValidate() { _drawnKey = int.MinValue; EyeHooks.Repaint(); }

        void Update()
        {
            if (_maze == null) _maze = GetComponentInParent<IrisMaze>();
            if (_maze == null || _line == null) return;
            bool open = CanPass(_maze.Person);
            // 표시 투명도가 바뀌어도 다시 칠하도록 키에 포함
            int key = HashCode.Combine(_ring, _sector, _maze.GeometryKey, open, _maze.WallAlpha, _maze.Focus, HashCode.Combine(_lockedColor, _revealColor, _revealWidthScale, _revealGlowPart), HashCode.Combine(_visualAlpha, _reveal));
            if (key == _drawnKey) return;
            _drawnKey = key;

            float d = _maze.SectorDeg;
            Shapes.SetArc(_line, _maze.RingInner(_ring), _sector * d + d * 0.12f, (_sector + 1) * d - d * 0.12f, 6);
            float width = 2.4f;
            Color c = _lockedColor;
            if (_reveal >= 0f)
            {
                // 연출 앞부분에서는 밝아지며 굵어지고, 뒷부분에서는 그 빛 그대로 사라진다.
                float glow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_reveal / _revealGlowPart));
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_revealGlowPart, 1f, _reveal));
                c = Color.Lerp(_lockedColor, _revealColor, glow);
                c.a *= 1f - fade;
                width *= Mathf.Lerp(1f, _revealWidthScale, glow);
            }
            // 열린 문은 선을 남기지 않고 길이 트인 자리만 보인다.
            else if (open) c.a = 0f;
            _line.widthMultiplier = _maze.WallWidthNow * width;
            c.a *= Mathf.Lerp(0.5f, 1f, _maze.WallAlpha) * _maze.FocusAlpha * _visualAlpha;
            Shapes.SetColor(_line, c);
            _line.sortingOrder = 6;
        }
    }
}
