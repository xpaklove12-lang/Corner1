using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>퍼즐이 풀린 뒤 맞춘 빛이 바깥에서 동공 속 한 점으로 모여 사라지는 모습을 고리 그림 위에 그린다.</summary>
    [Serializable]
    internal sealed class IrisGather
    {
        private const float OUTER = 1.06f;
        private const float LENS = 0.96f;
        private const float PUPIL = 0.36f;
        private const float SOFT = 0.1f;
        private const int RIM_SEGMENTS = 120;
        private const int GLOW_SEGMENTS = 20;

        [SerializeField, Min(0f)] private float _holdSeconds = 0.28f;
        [SerializeField, Min(0.05f)] private float _gatherSeconds = 0.64f;
        [SerializeField, Range(0f, 1f)] private float _rimAlpha = 0.55f;
        [SerializeField, Range(0f, 1f)] private float _whiten = 0.3f;

        private VertexHelper _mesh;
        private float _scale;

        internal float Seconds => _gatherSeconds;

        /// <summary>dial의 완성된 모습을 보여 주는 시간이 지나 빛이 움직이기 시작했는지 반환한다.</summary>
        internal bool Started(IrisDial dial) => dial.GatherAge >= _holdSeconds;

        /// <summary>dial의 빛이 동공 속으로 모두 사라졌는지 반환한다.</summary>
        internal bool Done(IrisDial dial) => dial.GatherAge >= _holdSeconds + _gatherSeconds;

        /// <summary>dial의 빛이 지금 움직이는 중인지 반환한다.</summary>
        internal bool Moving(IrisDial dial) => Started(dial) && !Done(dial);

        /// <summary>
        /// 이미 그린 mesh에서 모이는 원의 바깥을 지우고, 모이는 원과 빛줄기가 잘린 자리를 밝힌다.
        /// dial의 빛 경로와 모으기 시작한 뒤의 시간, 화면 배율 scale을 사용하며 mesh의 정점을 바꾼다.
        /// </summary>
        internal void Draw(VertexHelper mesh, IrisDial dial, float scale)
        {
            if (!Moving(dial)) return;
            _mesh = mesh;
            _scale = scale;
            float t = (dial.GatherAge - _holdSeconds) / _gatherSeconds;
            // 천천히 떠나 부드럽게 멎는다.
            float eased = t * t * t * (t * (t * 6f - 15f) + 10f);
            float cut = Mathf.Lerp(OUTER, 0f, eased);
            // 원이 렌즈 안쪽에 들어온 뒤에만 서서히 드러낸다.
            float shown = Mathf.Clamp01((LENS - cut) / 0.07f);
            Trim(cut, shown);
            // 원은 동공 테두리에서 멈추고, 빛이 그 안으로 들어가는 동안 사라진다.
            float rim = Mathf.Max(cut, PUPIL);
            float alpha = _rimAlpha * shown * Mathf.Clamp01(cut / PUPIL);
            Rim(rim, 0.006f, alpha);
            Rim(rim, 0.034f, alpha * 0.22f);
            float glow = shown * Mathf.Clamp01(cut / 0.16f);
            // 색깔 렌즈를 지난 빛은 물든 색 그대로 모인다. 표적에 닿지 않은 빛은 밝히지 않는다.
            foreach (IrisBeamPiece piece in dial.Pieces)
                if (piece.Connected) Heads(piece.From, piece.To, cut, glow, piece.Color != IrisColor.White ? IrisHue.Of(piece.Color) : IrisPainter.Connected);
            for (int i = 0; i < dial.RayCount && !dial.Stage.UsesColor; i++)
            {
                IrisBeamPath ray = dial.Rays[i];
                if (ray.Target < 0 && !ray.Split) continue;
                bool branch = dial.Stage.HasPrism && i > 0;
                Color hue = branch ? IrisPainter.Spectrum(i - 1) : IrisPainter.Connected;
                if (ray.Bend.HasValue) Heads(ray.Origin, ray.Bend.Value, cut, glow, hue);
                Heads(ray.Bend ?? ray.Origin, ray.End, cut, glow, hue);
            }
            _mesh = null;
        }

        /// <summary>반경 cut의 원 바깥 정점을 투명하게 하고, shown에 맞춰 원 가까운 정점을 희게 밝힌다.</summary>
        private void Trim(float cut, float shown)
        {
            UIVertex vertex = new UIVertex();
            for (int i = 0; i < _mesh.currentVertCount; i++)
            {
                _mesh.PopulateUIVertex(ref vertex, i);
                float depth = cut - ((Vector2)vertex.position).magnitude / _scale;
                Color color = vertex.color;
                color = Color.Lerp(color, new Color(1f, 1f, 1f, color.a), _whiten * shown * (1f - Mathf.Clamp01(depth / 0.22f)));
                color.a *= Mathf.SmoothStep(0f, 1f, depth / SOFT);
                vertex.color = color;
                _mesh.SetUIVertex(vertex, i);
            }
        }

        /// <summary>a와 b를 잇는 빛줄기가 반경 cut의 원과 만나는 자리마다 hue 색의 빛을 glow 세기로 그린다.</summary>
        private void Heads(Vector2 a, Vector2 b, float cut, float glow, Color hue)
        {
            Vector2 path = b - a;
            float length = path.sqrMagnitude;
            float half = Vector2.Dot(a, path);
            float root = half * half - length * (a.sqrMagnitude - cut * cut);
            if (length < 0.0001f || root < 0f) return;
            root = Mathf.Sqrt(root);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float at = (-half + sign * root) / length;
                if (at < 0f || at > 1f) continue;
                Vector2 point = a + path * at;
                Vector2 axis = path.normalized;
                Glow(point, axis, 0.085f, 0.045f, new Color(hue.r, hue.g, hue.b, 0.5f * glow));
                Glow(point, axis, 0.032f, 0.02f, new Color(1f, 1f, 1f, 0.85f * glow));
            }
        }

        /// <summary>center에 axis 방향 반경 length와 옆 반경 width로 가장자리가 사라지는 color 빛을 더한다.</summary>
        private void Glow(Vector2 center, Vector2 axis, float length, float width, Color color)
        {
            int n = _mesh.currentVertCount;
            Vector2 normal = Vector2.Perpendicular(axis);
            _mesh.AddVert(center * _scale, color, Vector2.zero);
            color.a = 0f;
            for (int i = 0; i <= GLOW_SEGMENTS; i++)
            {
                float angle = -2f * Mathf.PI * i / GLOW_SEGMENTS;
                Vector2 offset = axis * (length * Mathf.Cos(angle)) + normal * (width * Mathf.Sin(angle));
                _mesh.AddVert((center + offset) * _scale, color, Vector2.zero);
                if (i > 0) _mesh.AddTriangle(n, n + i, n + i + 1);
            }
        }

        /// <summary>반경 radius에 안팎으로 width만큼 번지는 원을 alpha 진하기로 더한다.</summary>
        private void Rim(float radius, float width, float alpha)
        {
            if (alpha <= 0f) return;
            Color lit = IrisPainter.Connected;
            Color clear = new Color(lit.r, lit.g, lit.b, 0f);
            lit.a = alpha;
            for (int i = 0; i <= RIM_SEGMENTS; i++)
            {
                float angle = 2f * Mathf.PI * i / RIM_SEGMENTS;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                int n = _mesh.currentVertCount;
                _mesh.AddVert(direction * ((radius + width) * _scale), clear, Vector2.zero);
                _mesh.AddVert(direction * (radius * _scale), lit, Vector2.zero);
                _mesh.AddVert(direction * ((radius - width) * _scale), clear, Vector2.zero);
                if (i == 0) continue;
                for (int j = n; j < n + 2; j++)
                {
                    _mesh.AddTriangle(j - 3, j, j + 1);
                    _mesh.AddTriangle(j - 3, j + 1, j - 2);
                }
            }
        }
    }
}
