using UnityEngine;

namespace EyeMaze
{
    /// <summary>고리와 함께 이동하되 수면은 수평을 지키는 둥근 눈물 프리즘이다.</summary>
    internal sealed class IrisPrism
    {
        internal const int BRANCHES = 3;
        private const int SEGMENTS = 32;

        private readonly LineRenderer _rim;
        private readonly LineRenderer _halo;
        private readonly LineRenderer _fill;
        private readonly LineRenderer _crest;
        private readonly LineRenderer _echo;
        private readonly LineRenderer[] _strokes;
        private readonly Vector3[] _surface = new Vector3[SEGMENTS + 1];
        private readonly Vector3[] _reflection = new Vector3[SEGMENTS + 1];
        private readonly Color _water;
        private readonly float _radius;

        /// <summary>view의 선과 번짐을 이용해 반경 radius와 물빛 water를 가진 수면, 반사선과 원형 테두리를 만든다.</summary>
        internal IrisPrism(IrisView view, float radius, Color water)
        {
            _water = water;
            _radius = radius;
            _halo = view.PrismStroke("눈물 번짐", radius * 0.78f, 1, true);
            LineRenderer disk = view.PrismStroke("눈물 바탕", radius * 2f, 2);
            _fill = view.PrismStroke("물빛", radius * 2f, 3);
            _rim = view.PrismStroke("눈물 테두리", radius * 0.14f, 4);
            _crest = view.PrismStroke("수면", radius * 0.13f, 5);
            _echo = view.PrismStroke("물결 반사", radius * 0.065f, 4);
            _strokes = new[] { _halo, disk, _fill, _rim, _crest, _echo };
            Shapes.SetCircle(_rim, radius, SEGMENTS * 2);
            Shapes.SetCircle(_halo, radius, SEGMENTS * 2);
            disk.numCapVertices = SEGMENTS;
            Shapes.SetBlob(disk, radius * 2f);
            Shapes.SetColor(disk, Color.Lerp(Color.black, water, 0.12f));

            _fill.numCapVertices = 0;
            _fill.numCornerVertices = 0;
            _fill.positionCount = _crest.positionCount = _echo.positionCount = SEGMENTS + 1;
            var profile = new AnimationCurve();
            for (int i = 0; i <= SEGMENTS; i++)
            {
                float t = i / (float)SEGMENTS;
                float y = t - 1f;
                _fill.SetPosition(i, Vector3.up * (y * radius));
                profile.AddKey(t, Mathf.Sqrt(1f - y * y));
            }
            _fill.widthCurve = profile;
        }

        /// <summary>중심 point와 출현률 reveal을 반영하고, 입사 여부 split에 따라 테두리를 밝히며 phase와 height로 물결을 움직인다.</summary>
        internal void Draw(Vector2 point, float reveal, bool split, float phase, float height)
        {
            float size = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.24f, 1f, reveal));
            foreach (LineRenderer stroke in _strokes)
            {
                stroke.enabled = size > 0f;
                stroke.transform.localPosition = point;
                stroke.transform.localScale = Vector3.one * size;
            }
            Shapes.SetColor(_rim, split ? Color.Lerp(_water, Color.white, 0.65f) : _water);
            Shapes.SetColor(_crest, split ? Color.white : Color.Lerp(_water, Color.white, 0.5f));
            Shapes.SetColor(_echo, _water);
            Color tint = _water;
            tint.a *= split ? 0.66f : 0.26f;
            Shapes.SetColor(_halo, tint);
            Shapes.SetColor(_fill, tint);
            for (int i = 0; i <= SEGMENTS; i++)
            {
                float u = 2f * i / SEGMENTS - 1f;
                float envelope = (1f - u * u) * height;
                float wave = Mathf.Sin(4.6f * u - phase) + 0.35f * Mathf.Sin(7.4f * u + phase * 1.6f);
                _surface[i] = new Vector3(0.95f * u, envelope * wave) * _radius;
                _reflection[i] = new Vector3(0.78f * u, -0.28f + envelope * Mathf.Sin(5f * u - phase - 0.8f)) * _radius;
            }
            _crest.SetPositions(_surface);
            _echo.SetPositions(_reflection);
        }
    }
}
