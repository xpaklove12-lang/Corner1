using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 동공의 빛. 점을 얻을 때마다 한 번 두근거리고 둘레로 더 번지며, 끊긴 입구 길이 그만큼 이어진다. 점을 잃으면 그만큼 줄어든다.
    /// 선이 동공에 닿으면 지나온 점들의 빛이 그은 선을 따라 차례로 달려와 박히며 흰 동공에 검은 금을 낸다. 동공에 들어갈 수 있는지는 IrisStrokeBoard가 정한다.
    /// </summary>
    [Serializable]
    public class IrisStrokeLight
    {
        private const int ROUND_VERTICES = 4;

        [Header("번지는 빛")]
        [SerializeField] private IrisStrokeHalo _halo = new IrisStrokeHalo();
        [Tooltip("점을 얻거나 잃은 뒤 빛과 입구 길이 바뀌는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _chargeSeconds = 0.35f;
        [Tooltip("점을 얻을 때 빛이 한 번 두근거리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _beatSeconds = 0.5f;

        [Header("입구 길")]
        [Tooltip("점을 하나도 얻지 않았을 때 동공 쪽과 바깥쪽에 남아 있는 길 (입구 길의 길이에 대한 비율)")]
        [SerializeField, Range(0f, 0.5f)] private float _stub = 0.15f;

        [Header("달려오는 빛")]
        [Tooltip("점의 빛이 선을 따라 달려와 동공에 박히기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _flySeconds = 0.45f;
        [Tooltip("다음 빛이 출발하기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _launchGap = 0.1f;
        [Tooltip("첫 빛부터 마지막 빛까지 출발하는 데 걸리는 가장 긴 시간(초). 점이 많으면 사이가 이만큼으로 줄어든다")]
        [SerializeField, Min(0f)] private float _maxLaunchSeconds = 0.4f;
        [SerializeField, Min(0.01f)] private float _boltSize = 0.2f;
        [SerializeField] private Color _boltColor = new Color(1f, 0.9f, 0.68f, 1f);
        [Tooltip("빛이 박히는 자리 (동공 반지름에 대한 비율)")]
        [SerializeField, Range(0f, 0.9f)] private float _impactPlace = 0.6f;
        [Tooltip("점이 하나뿐일 때 빛이 박히는 자리. 가운데에 가까워야 금이 동공 전체로 고르게 퍼진다")]
        [SerializeField, Range(0f, 0.9f)] private float _singleImpactPlace = 0.35f;
        [Tooltip("빛이 박힐 때 튀는 반짝임 수")]
        [SerializeField, Min(0)] private int _burst = 8;

        [Header("금")]
        [SerializeField] private IrisStrokeCracks _cracks = new IrisStrokeCracks();
        [Tooltip("빛 하나가 박혀 금이 퍼지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _crackSeconds = 0.25f;
        [Tooltip("금이 다 간 뒤 동공이 깨지기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 0.12f;

        [Header("그리는 순서")]
        [Tooltip("번지는 빛이 길의 Sorting Order에 더하는 값. 길과 선 아래에 깔리게 한다")]
        [SerializeField] private int _haloOffset = -1;
        [Tooltip("금이 길의 Sorting Order에 더하는 값. 눈의 동공(8)과 그 안의 반짝이는 파편(11)보다 커야 보인다")]
        [SerializeField] private int _crackOffset = 13;

        private readonly List<Bolt> _bolts = new List<Bolt>();
        private readonly List<float> _crackAmounts = new List<float>();
        private Mesh _haloMesh;
        private Mesh _crackMesh;
        private IrisStrokeBoard _board;
        private IrisStrokeView _view;
        private IrisStrokeSparkle _sparkle;
        private Transform _drawing;
        private Material _material;
        private int _boltOrder;
        private int _earned;
        private float _charge;
        private float _beat;
        private float _held;

        /// <summary>끊긴 입구 길의 안쪽 끝. 동공에서 잰 거리로, 입구 길의 길이에 대한 비율이다</summary>
        public float GapFrom => _stub;
        /// <summary>끊긴 입구 길의 바깥쪽 끝. 점을 얻을수록 안쪽 끝에 가까워지고, 모두 얻으면 만난다</summary>
        public float GapTo => Mathf.Lerp(1f - _stub, _stub, _charge);
        /// <summary>점을 모두 얻어 입구 길이 다 이어졌는지</summary>
        public bool IsCharged => _charge >= 1f;
        /// <summary>이번 프레임에 빛이 동공에 박혀 동공이 움찔해야 하는지</summary>
        public bool WasHit { get; private set; }
        /// <summary>빛이 모두 박히고 금이 다 퍼져 깨질 때가 됐는지</summary>
        public bool IsCracked => _held >= _holdSeconds && _bolts.Count > 0;

        /// <summary>
        /// 번지는 빛과 금을 그릴 오브젝트를 만든다. 이미 만들었으면 그대로 쓴다.
        /// 부모 parent, 재질 material, 길의 Sorting Order인 order, 반짝임 sparkle을 사용하며, _haloMesh와 _crackMesh를 정한다.
        /// </summary>
        public void Prepare(Transform parent, Material material, int order, IrisStrokeSparkle sparkle)
        {
            if (_haloMesh != null) return;
            _material = material;
            _sparkle = sparkle;
            _haloMesh = NewMesh("번지는 빛", parent, order + _haloOffset);
            _crackMesh = NewMesh("동공의 금", parent, order + _crackOffset);
            _boltOrder = order + _crackOffset + 1;
        }

        /// <summary>
        /// 점을 하나도 얻지 않은 상태로 되돌린다.
        /// 달려올 빛을 담을 drawing, 판 board, 자리를 물을 view를 사용하며, 빛과 금의 상태를 새로 정한다.
        /// </summary>
        public void Build(Transform drawing, IrisStrokeBoard board, IrisStrokeView view)
        {
            _drawing = drawing;
            _board = board;
            _view = view;
            _earned = 0;
            _charge = 0f;
            _beat = 0f;
            _held = 0f;
            WasHit = false;
            _bolts.Clear();
            _crackAmounts.Clear();
        }

        /// <summary>
        /// 번지는 빛과 금을 비운다. 동공이 깨질 때 부른다.
        /// 입력값은 없으며, _haloMesh와 _crackMesh를 비운다.
        /// </summary>
        public void Clear()
        {
            _haloMesh.Clear();
            _crackMesh.Clear();
        }

        /// <summary>
        /// 빛과 금을 그리던 모양을 지운다. 씬을 떠날 때 부른다.
        /// 입력값은 없으며, _haloMesh와 _crackMesh를 없앤다.
        /// </summary>
        public void Release()
        {
            UnityEngine.Object.Destroy(_haloMesh);
            UnityEngine.Object.Destroy(_crackMesh);
        }

        /// <summary>
        /// 얻은 점만큼 빛을 번지게 하고, 선이 동공에 닿았으면 점의 빛을 날려 금을 낸다.
        /// 지난 시간 seconds, 나타나는 장면에서 동공이 보이는 정도 amount(0~1), 보이는 선을 사용하며, 빛과 금의 상태와 그림, WasHit을 바꾼다.
        /// </summary>
        public void Tick(float seconds, float amount)
        {
            WasHit = false;
            int earned = 0;
            foreach (int point in _board.Points)
            {
                if (_view.IsTraced(point)) earned++;
            }
            if (earned > _earned) _beat = 1f;
            _earned = earned;
            _charge = Mathf.MoveTowards(_charge, earned / (float)_board.Points.Count, seconds / _chargeSeconds);
            _beat = Mathf.MoveTowards(_beat, 0f, seconds / _beatSeconds);
            if (_view.HasArrived) Pierce(seconds);
            _halo.Draw(_haloMesh, _view.PupilRadius, _charge, Mathf.Sin(Mathf.PI * Mathf.Sqrt(_beat)), amount);
        }

        /// <summary>
        /// 점의 빛을 날리고 박힌 자리마다 금을 퍼뜨린다. 금이 다 퍼지면 잠깐 머무는 시간을 잰다.
        /// 지난 시간 seconds를 사용하며, _bolts, _crackAmounts, _held와 금의 그림을 바꾼다.
        /// </summary>
        private void Pierce(float seconds)
        {
            if (_bolts.Count == 0) Launch();
            bool cracked = true;
            for (int i = 0; i < _bolts.Count; i++)
            {
                if (_bolts[i].Flight < 1f) Fly(_bolts[i], seconds);
                else _crackAmounts[i] = Mathf.MoveTowards(_crackAmounts[i], 1f, seconds / _crackSeconds);
                cracked &= _crackAmounts[i] >= 1f;
            }
            if (cracked) _held += seconds;
            _cracks.Draw(_crackMesh, _crackAmounts);
        }

        /// <summary>
        /// 매 프레임 바뀌는 모양을 그릴 오브젝트를 만든다.
        /// 이름 label, 부모 parent, Sorting Order인 order, _material을 사용하며, 모양을 담을 Mesh를 반환한다.
        /// </summary>
        private Mesh NewMesh(string label, Transform parent, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = label };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingOrder = order;
            return mesh;
        }

        /// <summary>
        /// 점마다 빛을 만들고 박힐 자리를 고르게 나눠 동공에 금이 갈 자리를 정한다. 선이 먼저 지난 점의 빛부터 출발한다.
        /// 판의 점과 선, 출발 시간 설정을 사용하며, _bolts와 _crackAmounts, 금의 모양을 정한다.
        /// </summary>
        private void Launch()
        {
            var points = new List<int>(_board.Points);
            points.Sort((a, b) => _view.StrokeOrder(a).CompareTo(_view.StrokeOrder(b)));
            float gap = Mathf.Min(_launchGap, _maxLaunchSeconds / points.Count);
            float place = points.Count == 1 ? _singleImpactPlace : _impactPlace;
            // 첫 빛은 선이 들어오는 쪽에 박히고, 나머지는 거기서부터 한 바퀴를 고르게 나눈다.
            Vector2 gate = _view.StrokePosition(points[0], 1f);
            float turn = Mathf.Atan2(gate.y, gate.x) * Mathf.Rad2Deg;
            var impacts = new List<Vector2>();
            for (int i = 0; i < points.Count; i++)
            {
                impacts.Add(Shapes.Polar(_view.PupilRadius * place, turn + 360f / points.Count * i));
                _crackAmounts.Add(0f);
                _bolts.Add(new Bolt(points[i], impacts[i], NewBolt(), -gap * i / _flySeconds));
            }
            _cracks.Build(_view.PupilRadius, impacts, UnityEngine.Random.Range(0, int.MaxValue));
            GameSound.Play(SoundCue.SoulLaunch);
        }

        /// <summary>
        /// 빛을 선을 따라 달리게 하고, 동공에 닿으면 박히며 금 소리를 낸다.
        /// bolt와 지난 시간 seconds를 사용하며, bolt의 Flight와 빛의 자리, 보이는지, WasHit을 바꾼다.
        /// </summary>
        private void Fly(Bolt bolt, float seconds)
        {
            Vector3 before = PositionOf(bolt);
            bolt.Flight = Mathf.Min(1f, bolt.Flight + seconds / _flySeconds);
            if (bolt.Flight <= 0f) return;
            Vector3 now = PositionOf(bolt);
            bolt.Line.transform.localPosition = now;
            bolt.Line.enabled = bolt.Flight < 1f;
            _sparkle.Emit(_view.transform.TransformPoint(before), _view.transform.TransformPoint(now), _boltColor);
            if (bolt.Flight < 1f) return;

            _sparkle.Burst(_view.transform.TransformPoint(now), _burst, _boltColor);
            WasHit = true;
            GameSound.Play(SoundCue.PupilCrack);
        }

        /// <summary>
        /// 달리는 빛의 자리를 구한다. 선을 따라 동공 앞까지 간 뒤 박힐 자리로 곧게 날아가며, 처음에는 느리고 갈수록 빨라진다.
        /// bolt의 점과 박힐 자리, Flight를 사용하며, 홍채 중심 기준 자리를 반환한다.
        /// </summary>
        private Vector3 PositionOf(Bolt bolt)
        {
            const float ALONG_STROKE = 0.8f;
            float t = Mathf.Max(0f, bolt.Flight);
            t *= t;
            if (t < ALONG_STROKE) return _view.StrokePosition(bolt.Point, t / ALONG_STROKE);
            return Vector2.Lerp(_view.StrokePosition(bolt.Point, 1f), bolt.Impact, (t - ALONG_STROKE) / (1f - ALONG_STROKE));
        }

        /// <summary>
        /// 숨겨 둔 빛 하나를 만든다.
        /// _drawing과 _material, 빛의 설정을 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer NewBolt()
        {
            var go = new GameObject("달려오는 빛");
            go.transform.SetParent(_drawing, false);
            LineRenderer line = Shapes.Ensure(go, _material, ROUND_VERTICES);
            line.sortingOrder = _boltOrder;
            Shapes.SetBlob(line, _boltSize);
            Shapes.SetColor(line, _boltColor);
            line.enabled = false;
            return line;
        }

        /// <summary>
        /// 점 하나에서 나오는 빛. 나온 점, 박힐 자리, 그림, 달린 정도를 기억한다.
        /// </summary>
        private class Bolt
        {
            public int Point { get; }
            public Vector2 Impact { get; }
            public LineRenderer Line { get; }
            /// <summary>달린 정도 (0~1). 출발을 기다리는 동안에는 0보다 작다</summary>
            public float Flight { get; set; }

            /// <summary>
            /// 출발을 기다리는 빛을 만든다.
            /// 나올 점 point, 박힐 자리 impact, 그림 line, 기다리는 만큼 0보다 작은 flight를 사용하며, 모든 값을 정한다.
            /// </summary>
            public Bolt(int point, Vector2 impact, LineRenderer line, float flight)
            {
                Point = point;
                Impact = impact;
                Line = line;
                Flight = flight;
            }
        }
    }
}
