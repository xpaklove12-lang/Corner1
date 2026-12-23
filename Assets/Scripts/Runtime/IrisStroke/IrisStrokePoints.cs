using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 선이 지나야 하는 점들의 그림. 밝은 심, 가는 고리, 둘레로 옅어지는 빛이 겹친 갇힌 빛이다.
    /// 선이 지나면 고리가 퍼지며 사라지고, 심이 하얗게 번쩍인 뒤 선의 색으로 식는다. 달리는 빛이 지나면 다시 빛이 번진다. 선이 되돌아가면 거꾸로 다시 갇힌다.
    /// </summary>
    [Serializable]
    public class IrisStrokePoints
    {
        private const int ROUND_VERTICES = 12;
        private const int RING_SEGMENTS = 48;
        private const int GLOW_SEGMENTS = 32;
        private const int GLOW_RINGS = 10;
        // 점마다 숨 쉬는 박자가 겹치지 않게 어긋나는 각도(라디안)
        private const float BREATH_OFFSET = 2.4f;

        [Header("심")]
        [SerializeField] private Color _coreColor = new Color(1f, 0.97f, 0.88f, 1f);
        [SerializeField, Min(0.01f)] private float _coreSize = 0.13f;
        [Tooltip("선이 지나간 뒤의 크기. 선의 두께보다 커야 선 위에서 보인다")]
        [SerializeField, Min(0.01f)] private float _earnedSize = 0.25f;

        [Header("고리")]
        [SerializeField] private Color _ringColor = new Color(1f, 0.9f, 0.68f, 0.6f);
        [SerializeField, Min(0.01f)] private float _ringSize = 0.36f;
        [SerializeField, Min(0.001f)] private float _ringWidth = 0.028f;
        [Tooltip("선이 지날 때 고리가 사라지며 더 퍼지는 폭 (크기에 대한 비율)")]
        [SerializeField, Min(0f)] private float _ringSpread = 1.2f;

        [Header("번지는 빛")]
        [Tooltip("번지는 빛과 점을 얻을 때 튀는 반짝임의 색")]
        [SerializeField] private Color _glowColor = new Color(1f, 0.9f, 0.68f, 1f);
        [SerializeField, Min(0.01f)] private float _glowSize = 1.1f;
        [Tooltip("가운데의 세기")]
        [SerializeField, Range(0f, 1f)] private float _glowStrength = 0.3f;
        [Tooltip("완성된 선을 달리는 빛이 지난 뒤 남는 세기")]
        [SerializeField, Range(0f, 1f)] private float _litStrength = 0.5f;
        [Tooltip("숨 쉬듯 세기가 오르내리는 폭 (세기에 대한 비율)")]
        [SerializeField, Range(0f, 1f)] private float _breath = 0.35f;
        [Tooltip("한 번 밝아졌다 어두워지는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _breathSeconds = 3f;

        [Header("얻고 잃을 때")]
        [Tooltip("선이 지난 뒤 번쩍이고 선의 색으로 식기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _earnSeconds = 0.5f;
        [Tooltip("선이 되돌아간 뒤 다시 갇힌 빛이 되기까지의 시간(초)")]
        [SerializeField, Min(0.01f)] private float _returnSeconds = 0.25f;
        [Tooltip("번쩍일 때 심이 더 커지는 크기")]
        [SerializeField, Min(0f)] private float _flashSwell = 0.16f;
        [Tooltip("번쩍이거나 막혔을 때 번지는 빛에 더해지는 세기")]
        [SerializeField, Range(0f, 1f)] private float _flashGlow = 0.45f;
        [Tooltip("점을 얻을 때 튀는 반짝임 수")]
        [SerializeField, Min(0)] private int _burst = 6;

        [Header("막혔을 때")]
        [Tooltip("점을 덜 모으고 동공에 들어가려 할 때 남은 점의 고리가 조여드는 폭 (크기에 대한 비율)")]
        [SerializeField, Range(0f, 0.9f)] private float _blockedSqueeze = 0.35f;

        private readonly List<Spot> _spots = new List<Spot>();
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();
        private Mesh _glowMesh;
        private Material _material;
        private IrisStrokeSparkle _sparkle;
        private int _order;

        /// <summary>선이 지나간 점의 크기</summary>
        public float EarnedSize => _earnedSize;

        /// <summary>
        /// 번지는 빛을 그릴 오브젝트를 만든다. 이미 만들었으면 그대로 쓴다.
        /// 부모 parent, 재질 material, 번지는 빛의 Sorting Order인 order, 반짝임 sparkle을 사용하며, _glowMesh를 정한다. 고리와 심은 order보다 하나 위에 그린다.
        /// </summary>
        public void Prepare(Transform parent, Material material, int order, IrisStrokeSparkle sparkle)
        {
            if (_glowMesh != null) return;
            _material = material;
            _sparkle = sparkle;
            _order = order;
            var go = new GameObject("점의 빛");
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            _glowMesh = new Mesh { name = "점의 빛" };
            _glowMesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = _glowMesh;
            MeshRenderer meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.sortingOrder = order;
        }

        /// <summary>
        /// 앞 판의 점을 잊고 새 판의 점을 만든다.
        /// 점을 담을 drawing, 판 board, 자리를 물을 view를 사용하며, _spots를 새로 채운다.
        /// </summary>
        public void Build(Transform drawing, IrisStrokeBoard board, IrisStrokeView view)
        {
            _spots.Clear();
            foreach (int point in board.Points)
            {
                Vector2 position = view.SpotPosition(point);
                LineRenderer ring = NewLine("점의 고리", drawing, position);
                LineRenderer core = NewLine("점", drawing, position);
                Shapes.SetBlob(core, _coreSize);
                _spots.Add(new Spot(point, position, core, ring));
            }
        }

        /// <summary>
        /// 번지는 빛을 비운다. 그림이 깨질 때 부른다.
        /// 입력값은 없으며, _glowMesh를 비운다.
        /// </summary>
        public void Clear() => _glowMesh.Clear();

        /// <summary>
        /// 번지는 빛을 그리던 모양을 지운다. 씬을 떠날 때 부른다.
        /// 입력값은 없으며, _glowMesh를 없앤다.
        /// </summary>
        public void Release() => UnityEngine.Object.Destroy(_glowMesh);

        /// <summary>
        /// 달리는 빛이 지난 점을 한 번 더 번쩍이게 하고 반짝임을 튀긴다. 그 뒤로 점에서 빛이 번진다.
        /// 점의 갈림길 번호 index를 사용하며, 그 점의 Flare, IsLit와 반짝임을 바꾼다.
        /// </summary>
        public void Flash(int index)
        {
            Spot spot = _spots.Find(other => other.Index == index);
            spot.Flare = 1f;
            spot.IsLit = true;
            _sparkle.Burst(spot.Core.transform.position, _burst, _glowColor);
        }

        /// <summary>
        /// 모든 점을 그린다. 선이 지난 점은 번쩍인 뒤 선의 색으로 식고, 선이 막히면 남은 점의 고리가 두 번 조여들며 밝아진다.
        /// 지난 시간 seconds, 막힌 뒤 남은 정도 bounce(1~0), 점을 지난 선의 색을 알려 주는 strokeColor(지나지 않았으면 null), 나타난 정도를 알려 주는 appeared를 사용하며, 점의 그림과 반짝임을 바꾼다.
        /// </summary>
        public void Paint(float seconds, float bounce, Func<int, Color?> strokeColor, Func<int, float> appeared)
        {
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();
            float squeeze = Mathf.Abs(Mathf.Sin(2f * Mathf.PI * bounce));
            for (int i = 0; i < _spots.Count; i++)
            {
                Spot spot = _spots[i];
                Color? passed = strokeColor(spot.Index);
                if (passed.HasValue && !spot.IsEarned) _sparkle.Burst(spot.Core.transform.position, _burst, _glowColor);
                spot.IsEarned = passed.HasValue;
                if (passed.HasValue) spot.StrokeColor = passed.Value;
                spot.Amount = Mathf.MoveTowards(spot.Amount, spot.IsEarned ? 1f : 0f, seconds / (spot.IsEarned ? _earnSeconds : _returnSeconds));
                spot.Flare = Mathf.MoveTowards(spot.Flare, 0f, seconds / _earnSeconds);
                float breath = 1f + _breath * Mathf.Sin(Time.time / _breathSeconds * 2f * Mathf.PI + i * BREATH_OFFSET);
                PaintSpot(spot, breath, spot.IsEarned ? 0f : squeeze, appeared(spot.Index));
            }
            _glowMesh.Clear();
            _glowMesh.SetVertices(_vertices);
            _glowMesh.SetColors(_colors);
            _glowMesh.SetTriangles(_triangles, 0);
        }

        /// <summary>
        /// 점 하나의 심과 고리를 그리고 번지는 빛을 모양에 더한다.
        /// spot, 숨 쉬는 배율 breath, 막혀서 조여든 정도 squeeze(0~1), 나타난 정도 shown(0~1)을 사용하며, spot의 그림과 빛의 꼭짓점을 바꾼다.
        /// </summary>
        private void PaintSpot(Spot spot, float breath, float squeeze, float shown)
        {
            float amount = spot.Amount;
            // 얻을 때만 번쩍인다. 처음에 빠르게 밝아지고 천천히 식는다.
            float flash = spot.IsEarned ? Mathf.Max(Mathf.Sin(Mathf.PI * Mathf.Sqrt(amount)), Mathf.Sin(Mathf.PI * Mathf.Sqrt(1f - spot.Flare))) : 0f;

            Color core = Color.Lerp(_coreColor, spot.StrokeColor, amount);
            Shapes.SetColor(spot.Core, Color.Lerp(core, Color.white, flash));
            spot.Core.widthMultiplier = (Mathf.Lerp(_coreSize, _earnedSize, Mathf.SmoothStep(0f, 1f, amount)) + _flashSwell * flash) * shown;

            float left = 1f - amount;
            Color ring = _ringColor;
            ring.a = Mathf.Lerp(ring.a, 1f, squeeze) * left;
            spot.Ring.enabled = ring.a > 0f && shown > 0f;
            if (spot.Ring.enabled)
            {
                Shapes.SetColor(spot.Ring, ring);
                spot.Ring.widthMultiplier = _ringWidth * shown;
                spot.ResizeRing(_ringSize * 0.5f * (1f + _ringSpread * (1f - left * left)) * (1f - _blockedSqueeze * squeeze) * shown);
            }

            float strength = _glowStrength * breath * left + (spot.IsLit ? _litStrength : 0f) + _flashGlow * Mathf.Max(flash, squeeze);
            if (strength * shown > 0f) AddGlow(spot.Position, _glowSize * 0.5f * (1f + 0.4f * flash), Mathf.Min(1f, strength) * shown);
        }

        /// <summary>
        /// 가운데에서 바깥으로 부드럽게 옅어지는 원 하나를 모양에 더한다.
        /// 자리 center, 반지름 radius, 가운데의 세기 strength(0~1)를 사용하며, _vertices, _colors, _triangles에 더한다.
        /// </summary>
        private void AddGlow(Vector3 center, float radius, float strength)
        {
            for (int ring = 0; ring <= GLOW_RINGS; ring++)
            {
                float u = ring / (float)GLOW_RINGS;
                Color color = _glowColor.linear;
                color.a *= strength * (1f - u) * (1f - u) * (1f - u);
                for (int i = 0; i <= GLOW_SEGMENTS; i++)
                {
                    _vertices.Add(center + Shapes.Polar(radius * u, 360f * i / GLOW_SEGMENTS));
                    _colors.Add(color);
                    if (ring == 0 || i == 0) continue;
                    int at = _vertices.Count - 1;
                    int under = at - GLOW_SEGMENTS - 1;
                    _triangles.Add(under - 1);
                    _triangles.Add(at - 1);
                    _triangles.Add(at);
                    _triangles.Add(under - 1);
                    _triangles.Add(at);
                    _triangles.Add(under);
                }
            }
        }

        /// <summary>
        /// 점의 그림 하나를 자식으로 만든다.
        /// 이름 label, 부모 parent, 자리 position, _material과 _order를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer NewLine(string label, Transform parent, Vector2 position)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            go.transform.localPosition = position;
            LineRenderer line = Shapes.Ensure(go, _material, ROUND_VERTICES);
            line.sortingOrder = _order + 1;
            return line;
        }

        /// <summary>
        /// 점 하나. 갈림길 번호와 자리, 심과 고리의 그림, 선이 지난 상태를 기억한다.
        /// </summary>
        private class Spot
        {
            private float _ringRadius = -1f;

            public int Index { get; }
            public Vector2 Position { get; }
            public LineRenderer Core { get; }
            public LineRenderer Ring { get; }
            public bool IsEarned { get; set; }
            /// <summary>갇힌 빛에서 선의 색으로 바뀐 정도 (0~1)</summary>
            public float Amount { get; set; }
            /// <summary>달리는 빛이 지나며 번쩍인 뒤 남은 정도 (1~0)</summary>
            public float Flare { get; set; }
            /// <summary>완성된 선을 달리는 빛이 지났는지</summary>
            public bool IsLit { get; set; }
            /// <summary>마지막으로 이 점을 지난 선의 색</summary>
            public Color StrokeColor { get; set; } = Color.white;

            /// <summary>
            /// 아직 선이 지나지 않은 점을 만든다.
            /// index, position, core, ring을 사용하며, 같은 이름의 값을 정한다.
            /// </summary>
            public Spot(int index, Vector2 position, LineRenderer core, LineRenderer ring)
            {
                Index = index;
                Position = position;
                Core = core;
                Ring = ring;
            }

            /// <summary>
            /// 고리의 크기를 바꾼다. 크기가 그대로면 다시 그리지 않는다.
            /// radius를 사용하며, Ring의 모양과 _ringRadius를 바꾼다.
            /// </summary>
            public void ResizeRing(float radius)
            {
                if (Mathf.Approximately(radius, _ringRadius)) return;
                _ringRadius = radius;
                Shapes.SetCircle(Ring, radius, RING_SEGMENTS);
            }
        }
    }
}
