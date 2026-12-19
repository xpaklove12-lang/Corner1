using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 동공의 빛. 점을 얻을 때마다 한 번 두근거리고 둘레로 더 번지며, 끊긴 입구 길이 그만큼 이어진다. 점을 잃으면 그만큼 줄어든다.
    /// 선을 따라 달려온 빛이 동공에 닿으면 얻은 점의 수만큼 흰 동공에 검은 금이 연달아 간다. 동공에 들어갈 수 있는지는 IrisStrokeBoard가 정한다.
    /// </summary>
    [Serializable]
    public class IrisStrokeLight
    {
        [Header("번지는 빛")]
        [SerializeField] private IrisStrokeHalo _halo = new IrisStrokeHalo();
        [Tooltip("점을 얻거나 잃은 뒤 빛과 입구 길이 바뀌는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _chargeSeconds = 0.35f;
        [Tooltip("점을 얻을 때 빛이 한 번 두근거리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _beatSeconds = 0.5f;

        [Header("입구 길")]
        [Tooltip("점을 하나도 얻지 않았을 때 동공 쪽과 바깥쪽에 남아 있는 길 (입구 길의 길이에 대한 비율)")]
        [SerializeField, Range(0f, 0.5f)] private float _stub = 0.15f;

        [Header("박히는 빛")]
        [Tooltip("금 하나가 가고 다음 금이 가기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _strikeGap = 0.08f;
        [Tooltip("첫 금부터 마지막 금까지 걸리는 가장 긴 시간(초). 점이 많으면 사이가 이만큼으로 줄어든다")]
        [SerializeField, Min(0f)] private float _maxStrikeSeconds = 0.25f;
        [Tooltip("금이 갈 때 튀는 반짝임의 색")]
        [SerializeField] private Color _strikeColor = new Color(1f, 0.9f, 0.68f, 1f);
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

        private readonly List<Vector2> _impacts = new List<Vector2>();
        private readonly List<float> _crackAmounts = new List<float>();
        private Mesh _haloMesh;
        private Mesh _crackMesh;
        private IrisStrokeBoard _board;
        private IrisStrokeView _view;
        private IrisStrokeSparkle _sparkle;
        private Material _material;
        private int _earned;
        private float _charge;
        private float _beat;
        // 빛이 동공에 닿은 뒤의 시간과 지금까지 간 금의 수
        private float _struckTime;
        private int _strikes;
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
        public bool IsCracked => _held >= _holdSeconds && _impacts.Count > 0;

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
        }

        /// <summary>
        /// 점을 하나도 얻지 않은 상태로 되돌린다.
        /// 판 board, 자리를 물을 view를 사용하며, 빛과 금의 상태를 새로 정한다.
        /// </summary>
        public void Build(IrisStrokeBoard board, IrisStrokeView view)
        {
            _board = board;
            _view = view;
            _earned = 0;
            _charge = 0f;
            _beat = 0f;
            _struckTime = 0f;
            _strikes = 0;
            _held = 0f;
            WasHit = false;
            _impacts.Clear();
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
        /// 얻은 점만큼 빛을 번지게 하고, 달려온 빛이 동공에 닿았으면 금을 낸다.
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
            if (_view.HasLightArrived) Pierce(seconds);
            _halo.Draw(_haloMesh, _view.PupilRadius, _charge, Mathf.Sin(Mathf.PI * Mathf.Sqrt(_beat)), amount);
        }

        /// <summary>
        /// 얻은 점의 수만큼 금을 연달아 내고 퍼뜨린다. 금이 다 퍼지면 잠깐 머무는 시간을 잰다.
        /// 지난 시간 seconds와 금 사이의 시간 설정을 사용하며, _struckTime, _strikes, _crackAmounts, _held와 금의 그림을 바꾼다.
        /// </summary>
        private void Pierce(float seconds)
        {
            if (_impacts.Count == 0) Aim();
            else _struckTime += seconds;
            float gap = Mathf.Min(_strikeGap, _maxStrikeSeconds / _impacts.Count);
            while (_strikes < _impacts.Count && _struckTime >= gap * _strikes) Strike(_impacts[_strikes++]);
            bool cracked = true;
            for (int i = 0; i < _impacts.Count; i++)
            {
                if (i < _strikes) _crackAmounts[i] = Mathf.MoveTowards(_crackAmounts[i], 1f, seconds / _crackSeconds);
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
        /// 얻은 점의 수만큼 박힐 자리를 고르게 나눠 동공에 금이 갈 자리를 정한다.
        /// 판의 점과 선이 들어오는 자리, 박히는 자리 설정을 사용하며, _impacts와 _crackAmounts, 금의 모양을 정한다.
        /// </summary>
        private void Aim()
        {
            int count = _board.Points.Count;
            float place = count == 1 ? _singleImpactPlace : _impactPlace;
            // 첫 금은 선이 들어오는 쪽에 가고, 나머지는 거기서부터 한 바퀴를 고르게 나눈다.
            Vector2 gate = _view.GatePosition;
            float turn = Mathf.Atan2(gate.y, gate.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                _impacts.Add(Shapes.Polar(_view.PupilRadius * place, turn + 360f / count * i));
                _crackAmounts.Add(0f);
            }
            _cracks.Build(_view.PupilRadius, _impacts, UnityEngine.Random.Range(0, int.MaxValue));
        }

        /// <summary>
        /// 동공에 금 하나가 가기 시작할 때 반짝임을 튀기고 금 소리를 낸다.
        /// 박힌 자리 impact와 반짝임 설정을 사용하며, 반짝임과 WasHit을 바꾼다.
        /// </summary>
        private void Strike(Vector2 impact)
        {
            _sparkle.Burst(_view.transform.TransformPoint(impact), _burst, _strikeColor);
            WasHit = true;
            GameSound.Play(SoundCue.PupilCrack);
        }
    }
}
