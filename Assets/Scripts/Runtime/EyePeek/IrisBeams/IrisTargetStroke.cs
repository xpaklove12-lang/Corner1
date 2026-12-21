using UnityEngine;

namespace EyeMaze
{
    /// <summary>표적 원호의 마지막 접선을 따라 동공까지 이어지는 경로의 앞과 뒤를 따로 움직인다.</summary>
    internal sealed class IrisTargetStroke
    {
        private const int CURVE_STEPS = 64;

        private readonly LineRenderer _line;
        private readonly LineRenderer _glow;
        private readonly Vector3[] _points;
        private readonly float[] _distance;
        private readonly float _initialWidth;
        private readonly float _thinWidth;
        private readonly float _arcLength;
        private readonly float _length;
        private readonly Color _color;

        /// <summary>표적 line의 실제 점을 복사해 곡률 curl의 곡선을 잇고 거리표를 만든다. glow는 번짐, thinWidth는 풀린 실선의 두께다.</summary>
        internal IrisTargetStroke(LineRenderer line, LineRenderer glow, float curl, float thinWidth)
        {
            _line = line;
            _glow = glow;
            _color = line.startColor;
            _initialWidth = line.widthMultiplier;
            _thinWidth = thinWidth;
            int arc = line.positionCount;
            _points = new Vector3[arc + CURVE_STEPS];
            line.GetPositions(_points);
            Vector3 edge = _points[arc - 1];
            Vector3 tangent = new Vector3(-edge.y, edge.x);
            Vector3 first = edge + tangent * curl;
            Vector3 second = tangent * curl - edge * 0.18f;
            for (int i = 1; i <= CURVE_STEPS; i++)
            {
                float t = i / (float)CURVE_STEPS;
                float u = 1f - t;
                _points[arc - 1 + i] = u * u * u * edge + 3f * u * t * (u * first + t * second);
            }

            _distance = new float[_points.Length];
            for (int i = 1; i < _points.Length; i++)
                _distance[i] = _distance[i - 1] + Vector3.Distance(_points[i - 1], _points[i]);
            _arcLength = _distance[arc - 1];
            _length = _distance[_distance.Length - 1];
            if (_glow != null)
                _glow.widthCurve = new AnimationCurve(new Keyframe(0f, 0.04f), new Keyframe(0.09f, 1f),
                    new Keyframe(0.91f, 1f), new Keyframe(1f, 0.04f));
        }

        /// <summary>진행률 t에 맞춰 앞끝이 동공에 먼저 닿고 뒷끝이 따라오도록 원호와 번짐의 표시 범위를 줄인다.</summary>
        internal void Draw(float t)
        {
            if (t >= 1f)
            {
                _line.enabled = false;
                if (_glow != null) _glow.enabled = false;
                return;
            }

            float head = Mathf.SmoothStep(_arcLength, _length, t / 0.69f);
            float tail = _length * t * t;
            int first = 1;
            while (first < _points.Length - 1 && _distance[first] <= tail) first++;
            int last = first;
            while (last < _points.Length - 1 && _distance[last] < head) last++;
            int count = last - first + 2;
            _line.positionCount = count;
            if (_glow != null) _glow.positionCount = count;
            Place(0, Interpolate(first, tail));
            for (int i = first; i < last; i++) Place(i - first + 1, _points[i]);
            Place(count - 1, Interpolate(last, head));

            float pull = Mathf.SmoothStep(0f, 1f, t / 0.46f);
            _line.widthMultiplier = Mathf.Lerp(_initialWidth, _thinWidth, pull);
            _line.startColor = _color;
            _line.endColor = Color.Lerp(_color, Color.white, pull * 0.92f);
            if (_glow == null) return;
            _glow.widthMultiplier = _line.widthMultiplier + 3.5f * _thinWidth;
            Color light = _color;
            light.a *= Mathf.SmoothStep(0f, 0.68f, t * 4f);
            Shapes.SetColor(_glow, light);
        }

        /// <summary>끝점 번호 end와 경로 누적 거리 distance로 두 점 사이에 놓일 좌표를 구한다.</summary>
        private Vector3 Interpolate(int end, float distance)
        {
            float t = Mathf.InverseLerp(_distance[end - 1], _distance[end], distance);
            return Vector3.Lerp(_points[end - 1], _points[end], t);
        }

        /// <summary>index번째 선과 번짐의 점을 같은 position에 놓는다.</summary>
        private void Place(int index, Vector3 position)
        {
            _line.SetPosition(index, position);
            if (_glow != null) _glow.SetPosition(index, position);
        }
    }
}
