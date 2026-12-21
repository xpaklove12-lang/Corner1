using UnityEngine;

namespace EyeMaze
{
    /// <summary>둥근 고리 안에서 수면이 일렁이고 빛이 차면 굴절 방향을 밝히는 눈물이다.</summary>
    internal sealed class IrisTear
    {
        private const int SEGMENTS = 32;

        private readonly LineRenderer _rim;
        private readonly LineRenderer _halo;
        private readonly LineRenderer _fill;
        private readonly LineRenderer _crest;
        private readonly LineRenderer _echo;
        private readonly LineRenderer _exit;
        private readonly LineRenderer[] _strokes;
        private readonly Vector3[] _surface = new Vector3[SEGMENTS + 1];
        private readonly Vector3[] _reflection = new Vector3[SEGMENTS + 1];
        private readonly AnimationCurve _profile = new AnimationCurve();
        private readonly Color _water;
        private readonly float _radius;
        private float _level = -1f;

        /// <summary>view의 stage 고리에 반경 radius와 색 water를 사용한 원형 수면과 출구를 배치한다.</summary>
        internal IrisTear(IrisView view, IrisBeamStage stage, float radius, Color water)
        {
            _water = water;
            _radius = radius;
            var (point, exit) = stage.Deflector(view.Maze, 0f, view.GoalRadius);
            int ring = stage.DeflectorRing;
            _halo = view.TearStroke(ring, radius * 0.74f, 1, true);
            LineRenderer baseDisk = view.TearStroke(ring, radius * 2f, 2);
            _fill = view.TearStroke(ring, radius * 2f, 3);
            _rim = view.TearStroke(ring, radius * 0.13f, 4);
            _crest = view.TearStroke(ring, radius * 0.12f, 5);
            _echo = view.TearStroke(ring, radius * 0.055f, 4);
            _exit = view.TearStroke(ring, radius * 0.16f, 5);
            _strokes = new[] { _halo, baseDisk, _fill, _rim, _crest, _echo, _exit };
            foreach (LineRenderer stroke in _strokes) stroke.transform.localPosition = point;

            Vector3[] outline = new Vector3[SEGMENTS * 2];
            for (int i = 0; i < outline.Length; i++)
                outline[i] = Shapes.Polar(radius, 360f * i / outline.Length);
            Shapes.SetPoints(_rim, outline, true);
            Shapes.SetPoints(_halo, outline, true);
            baseDisk.numCapVertices = SEGMENTS;
            Shapes.SetBlob(baseDisk, radius * 2f);
            Shapes.SetColor(baseDisk, Color.Lerp(Color.black, water, 0.1f));

            _fill.numCapVertices = 0;
            _fill.numCornerVertices = 0;
            _fill.positionCount = SEGMENTS + 1;
            _crest.positionCount = SEGMENTS + 1;
            _echo.positionCount = SEGMENTS + 1;
            for (int i = 0; i <= SEGMENTS; i++)
                _profile.AddKey(new Keyframe(i / (float)SEGMENTS, 0f));
            Vector2 direction = (exit - point).normalized;
            _exit.SetPosition(0, direction * radius);
            _exit.SetPosition(1, direction * radius * 1.77f);
            Draw(0f);
            Ripple(0f, 0f);
        }

        /// <summary>진행률 t에 따라 중심을 유지하며 원과 내부의 수면을 함께 키운다.</summary>
        internal void Appear(float t)
        {
            float size = Mathf.SmoothStep(0.05f, 1f, t);
            foreach (LineRenderer stroke in _strokes) stroke.transform.localScale = Vector3.one * size;
        }

        /// <summary>공급량 level에 맞춰 원의 아래쪽부터 물빛을 밝히고 가득 차면 실제 출구를 표시한다.</summary>
        internal void Draw(float level)
        {
            if (_level == level) return;
            _level = level;
            Shapes.SetColor(_rim, Color.Lerp(_water, Color.white, level * 0.85f));
            Shapes.SetColor(_crest, Color.Lerp(_water, Color.white, 0.6f + 0.4f * level));
            Color tint = _water;
            tint.a = 0.16f + 0.46f * level;
            Shapes.SetColor(_halo, tint);
            tint.a = level >= 1f ? 1f : 0f;
            Shapes.SetColor(_exit, tint);
            tint.a = 0.5f + 0.4f * level;
            Shapes.SetColor(_echo, tint);
            tint.a = 0.25f + 0.57f * level;
            Shapes.SetColor(_fill, tint);
            for (int i = 0; i <= SEGMENTS; i++)
            {
                float t = i / (float)SEGMENTS;
                float y = Mathf.Lerp(-1f, level * 0.94f, t);
                _profile.MoveKey(i, new Keyframe(t, Mathf.Sqrt(1f - y * y)));
                _fill.SetPosition(i, Vector3.up * (y * _radius));
            }
            _fill.widthCurve = _profile;
        }

        /// <summary>위상 phase와 진폭 height로 원 안에 두 겹의 물결을 그린다. 고리를 돌릴 때도 수면은 수평을 지킨다.</summary>
        internal void Ripple(float phase, float height)
        {
            Quaternion upright = Quaternion.Inverse(_rim.transform.parent.rotation);
            _fill.transform.localRotation = upright;
            _crest.transform.localRotation = upright;
            _echo.transform.localRotation = upright;
            float y = _level * 0.78f;
            float half = Mathf.Sqrt(1f - y * y) * 0.94f;
            for (int i = 0; i <= SEGMENTS; i++)
            {
                float u = 2f * i / SEGMENTS - 1f;
                float envelope = (1f - u * u) * height * (1f - 0.55f * _level);
                float wave = Mathf.Sin(4.6f * u - phase) + 0.35f * Mathf.Sin(7.4f * u + phase * 1.6f);
                _surface[i] = new Vector3(half * u, y + envelope * wave) * _radius;
                _reflection[i] = new Vector3(half * u * 0.81f, y - 0.24f + envelope * Mathf.Sin(5f * u - phase - 0.8f)) * _radius;
            }
            _crest.SetPositions(_surface);
            _echo.SetPositions(_reflection);
        }
    }
}
