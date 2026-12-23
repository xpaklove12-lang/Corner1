using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 동공의 빛. 점을 얻을 때마다 한 번 두근거리고 둘레로 더 번지며, 끊긴 입구 길이 그만큼 이어진다. 점을 잃으면 그만큼 줄어든다.
    /// 완성된 선을 달리는 빛이 점을 지날 때마다 그 점이 동공으로 빛줄기를 쏘고, 닿은 쪽에 검은 금이 간다. 달리던 빛까지 동공에 닿으면 금이 동공 전체로 퍼진다. 동공에 들어갈 수 있는지는 IrisStrokeBoard가 정한다.
    /// </summary>
    [Serializable]
    public class IrisStrokeLight
    {
        // 박힐 자리를 벌리는 계산을 되풀이하는 횟수
        private const int SPREAD_PASSES = 12;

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
        [SerializeField] private IrisStrokeBeams _beams = new IrisStrokeBeams();
        [Tooltip("금이 갈 때 튀는 반짝임의 색")]
        [SerializeField] private Color _strikeColor = new Color(1f, 0.9f, 0.68f, 1f);
        [Tooltip("빛이 박히는 자리 (동공 반지름에 대한 비율)")]
        [SerializeField, Range(0f, 0.9f)] private float _impactPlace = 0.75f;
        [Tooltip("이웃한 두 빛이 박히는 자리 사이의 가장 좁은 각도(도). 같은 쪽의 점들이 한 자리에 박히지 않게 벌린다")]
        [SerializeField, Range(0f, 60f)] private float _minSpread = 40f;
        [Tooltip("점이 하나뿐일 때 빛이 박히는 자리. 가운데에 가까워야 금이 동공 전체로 고르게 퍼진다")]
        [SerializeField, Range(0f, 0.9f)] private float _singleImpactPlace = 0.35f;
        [Tooltip("빛이 박힐 때 튀는 반짝임 수")]
        [SerializeField, Min(0)] private int _burst = 8;

        [Header("금")]
        [SerializeField] private IrisStrokeCracks _cracks = new IrisStrokeCracks();
        [Tooltip("빛줄기 하나가 박혔을 때 금이 퍼지는 정도. 나머지는 달리던 빛이 동공에 닿을 때 퍼진다")]
        [SerializeField, Range(0.1f, 1f)] private float _firstCrack = 0.55f;
        [Tooltip("빛줄기가 박힐 때 금이 퍼지는 빠르기. 금 하나가 끝까지 퍼진다고 볼 때의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _crackSeconds = 0.25f;
        [Tooltip("달리던 빛이 동공에 닿은 뒤 금이 동공 전체로 퍼지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _breakSeconds = 0.5f;
        [Tooltip("금이 다 간 뒤 동공이 깨지기까지의 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = 0.3f;

        [Header("그리는 순서")]
        [Tooltip("번지는 빛이 길의 Sorting Order에 더하는 값. 길과 선 아래에 깔리게 한다")]
        [SerializeField] private int _haloOffset = -1;
        [Tooltip("금이 길의 Sorting Order에 더하는 값. 눈의 동공(8)과 그 안의 반짝이는 파편(11)보다 커야 보인다")]
        [SerializeField] private int _crackOffset = 13;

        private readonly List<Vector2> _impacts = new List<Vector2>();
        private readonly List<float> _crackAmounts = new List<float>();
        // 빛줄기를 쏜 순서대로, 박힐 자리의 번호
        private readonly List<int> _aims = new List<int>();
        private Mesh _haloMesh;
        private Mesh _crackMesh;
        private IrisStrokeBoard _board;
        private IrisStrokeView _view;
        private IrisStrokeSparkle _sparkle;
        private Material _material;
        private int _earned;
        private float _charge;
        private float _beat;
        // 지금까지 동공에 박힌 빛줄기의 수
        private int _strikes;
        // 달리던 빛까지 닿아 동공이 깨지기 시작했는지
        private bool _isBreaking;
        // 금이 동공 전체로 퍼질 때까지 남은 시간
        private float _breakLeft;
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
        public bool IsCracked => _isBreaking && _held >= _holdSeconds;

        /// <summary>
        /// 번지는 빛과 빛줄기, 금을 그릴 오브젝트를 만든다. 이미 만들었으면 그대로 쓴다.
        /// 부모 parent, 재질 material, 길의 Sorting Order인 order, 반짝임 sparkle을 사용하며, _haloMesh와 _crackMesh, _beams를 준비한다.
        /// </summary>
        public void Prepare(Transform parent, Material material, int order, IrisStrokeSparkle sparkle)
        {
            _beams.Prepare(parent, material, order);
            if (_haloMesh != null) return;
            _material = material;
            _sparkle = sparkle;
            _haloMesh = NewMesh("번지는 빛", parent, order + _haloOffset);
            _crackMesh = NewMesh("동공의 금", parent, order + _crackOffset);
        }

        /// <summary>
        /// 점을 하나도 얻지 않은 상태로 되돌린다.
        /// 그림을 담을 drawing, 판 board, 자리를 물을 view를 사용하며, 빛과 금의 상태를 새로 정한다.
        /// </summary>
        public void Build(Transform drawing, IrisStrokeBoard board, IrisStrokeView view)
        {
            _board = board;
            _view = view;
            _earned = 0;
            _charge = 0f;
            _beat = 0f;
            _strikes = 0;
            _isBreaking = false;
            _held = 0f;
            WasHit = false;
            _impacts.Clear();
            _crackAmounts.Clear();
            _aims.Clear();
            _beams.Build(drawing);
        }

        /// <summary>
        /// 번지는 빛과 빛줄기, 금을 비운다. 동공이 깨질 때 부른다.
        /// 입력값은 없으며, _haloMesh와 _crackMesh, _beams를 비운다.
        /// </summary>
        public void Clear()
        {
            _haloMesh.Clear();
            _crackMesh.Clear();
            _beams.Clear();
        }

        /// <summary>
        /// 점에서 동공으로 빛줄기를 쏜다. 달리는 빛이 그 점을 지날 때 부른다.
        /// 점의 갈림길 번호 point를 사용하며, _beams와 _aims에 더한다. 처음 쏠 때는 모든 점의 박힐 자리와 금의 모양도 정한다.
        /// </summary>
        public void Shoot(int point)
        {
            if (_impacts.Count == 0) Aim();
            int aim = 0;
            foreach (int other in _board.Points)
            {
                if (other == point) break;
                aim++;
            }
            _aims.Add(aim);
            _beams.Shoot(_view.SpotPosition(point), _impacts[aim].normalized * _view.PupilRadius);
        }

        /// <summary>
        /// 빛과 빛줄기, 금을 그리던 모양을 지운다. 씬을 떠날 때 부른다.
        /// 입력값은 없으며, _haloMesh와 _crackMesh, _beams의 모양을 없앤다.
        /// </summary>
        public void Release()
        {
            UnityEngine.Object.Destroy(_haloMesh);
            UnityEngine.Object.Destroy(_crackMesh);
            _beams.Release();
        }

        /// <summary>
        /// 얻은 점만큼 빛을 번지게 하고, 쏜 빛줄기가 동공에 닿으면 금을 낸다.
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
            _beams.Tick(seconds, _isBreaking);
            if (_aims.Count > 0) Pierce(seconds);
            _halo.Draw(_haloMesh, _view.PupilRadius, _charge, Mathf.Sin(Mathf.PI * Mathf.Sqrt(_beat)), amount);
        }

        /// <summary>
        /// 닿은 빛줄기마다 금을 내고, 달리던 빛까지 닿으면 모든 금을 끝까지 퍼뜨린다. 금이 다 퍼지면 잠깐 머무는 시간을 잰다.
        /// 지난 시간 seconds와 _beams, _aims를 사용하며, _strikes, _isBreaking, _breakLeft, _crackAmounts, _held와 금의 그림을 바꾼다.
        /// </summary>
        private void Pierce(float seconds)
        {
            while (_strikes < _aims.Count && _beams.HasLanded(_strikes)) Strike(_impacts[_aims[_strikes++]]);
            if (!_isBreaking && _view.HasLightArrived && _strikes == _impacts.Count) Break();
            bool cracked = _isBreaking;
            for (int i = 0; i < _strikes; i++)
            {
                int aim = _aims[i];
                float amount = _crackAmounts[aim];
                // 깨질 때는 저마다 남은 만큼을 나눠 퍼뜨려 모든 금이 함께 끝난다.
                _crackAmounts[aim] = _isBreaking
                    ? Mathf.Lerp(amount, 1f, _breakLeft > seconds ? seconds / _breakLeft : 1f)
                    : Mathf.MoveTowards(amount, _firstCrack, seconds / _crackSeconds);
                cracked &= _crackAmounts[aim] >= 1f;
            }
            if (_isBreaking) _breakLeft -= seconds;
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
            go.layer = parent.gameObject.layer;
            var mesh = new Mesh { name = label };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingOrder = order;
            return mesh;
        }

        /// <summary>
        /// 점마다 그 점이 있는 쪽으로 동공에 빛이 박힐 자리를 정한다.
        /// 판의 점과 박히는 자리 설정을 사용하며, 점과 같은 순서로 _impacts와 _crackAmounts를 채우고 금의 모양을 정한다.
        /// </summary>
        private void Aim()
        {
            var angles = new List<float>();
            foreach (int point in _board.Points)
            {
                Vector2 spot = _view.SpotPosition(point);
                angles.Add(Mathf.Atan2(spot.y, spot.x) * Mathf.Rad2Deg);
            }
            Spread(angles);
            float place = angles.Count == 1 ? _singleImpactPlace : _impactPlace;
            foreach (float angle in angles)
            {
                _impacts.Add(Shapes.Polar(_view.PupilRadius * place, angle));
                _crackAmounts.Add(0f);
            }
            _cracks.Build(_view.PupilRadius, _impacts, UnityEngine.Random.Range(0, int.MaxValue));
        }

        /// <summary>
        /// 너무 가까운 각도들을 서로 밀어 벌린다. 한 바퀴에 다 들어가지 않으면 고르게 나눈 간격까지만 벌린다.
        /// 각도(도) 목록 angles와 _minSpread를 사용하며, angles의 값을 바꾼다.
        /// </summary>
        private void Spread(List<float> angles)
        {
            float gap = Mathf.Min(_minSpread, 360f / angles.Count);
            for (int pass = 0; pass < SPREAD_PASSES; pass++)
            {
                for (int a = 0; a < angles.Count; a++)
                {
                    for (int b = a + 1; b < angles.Count; b++)
                    {
                        float between = Mathf.DeltaAngle(angles[a], angles[b]);
                        if (Mathf.Abs(between) >= gap) continue;
                        float push = (gap - Mathf.Abs(between)) * 0.5f * (between < 0f ? -1f : 1f);
                        angles[a] -= push;
                        angles[b] += push;
                    }
                }
            }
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

        /// <summary>
        /// 달리던 빛이 닿아 동공이 깨지기 시작한다. 꽂힌 빛줄기가 함께 밝아지고 금이 마저 퍼진다.
        /// 선이 들어온 쪽의 동공 가장자리와 반짝임 설정을 사용하며, _isBreaking과 _breakLeft, WasHit, 반짝임을 바꾸고 금 소리를 낸다.
        /// </summary>
        private void Break()
        {
            _isBreaking = true;
            _breakLeft = _breakSeconds;
            Strike(_view.GatePosition.normalized * _view.PupilRadius);
        }
    }
}
