using UnityEngine;

namespace EyeMaze
{
    /// <summary>바깥쪽 끝으로 빛을 받으면 둥근 쪽부터 차올라 굴절 방향이 빛나는 눈물이다.</summary>
    internal sealed class IrisTear
    {
        private const int SEGMENTS = 28;

        private readonly LineRenderer _rim;
        private readonly LineRenderer _fill;
        private readonly LineRenderer _halo;
        private readonly LineRenderer _exit;
        private readonly Vector3[] _surface = new Vector3[SEGMENTS + 1];
        private readonly AnimationCurve _profile = new AnimationCurve();
        private readonly Color _water;
        private readonly Vector2 _point;
        private readonly Vector2 _tip;
        private readonly Vector2 _side;
        private float _previous = -1f;

        /// <summary>view에 stage의 회전 고리와 출구를 따라 반경 radius, 색 water인 물방울을 그린다.</summary>
        internal IrisTear(IrisView view, IrisBeamStage stage, float radius, Color water)
        {
            _water = water;
            var (point, exit) = stage.Deflector(view.Maze, 0f, view.GoalRadius);
            _point = point;
            _tip = point.normalized * radius;
            _side = Vector2.Perpendicular(_tip);
            int ring = stage.DeflectorRing;
            _rim = view.TearStroke(ring, radius * 0.14f, 4);
            _halo = view.TearStroke(ring, radius * 0.83f, 1, true);
            _fill = view.TearStroke(ring, radius * 1.4f, 3);
            _exit = view.TearStroke(ring, radius * 0.16f, 5);

            Vector3[] outline = new Vector3[SEGMENTS * 2];
            for (int i = 0; i <= SEGMENTS; i++)
            {
                float t = i / (float)SEGMENTS;
                _profile.AddKey(new Keyframe(t, 0f));
                outline[i] = Center(t) + _side * Width(t);
                if (i > 0 && i < SEGMENTS) outline[outline.Length - i] = Center(t) - _side * Width(t);
            }
            Shapes.SetPoints(_rim, outline, true);
            Shapes.SetPoints(_halo, outline, true);
            _fill.numCapVertices = 0;
            _fill.numCornerVertices = 0;
            _fill.positionCount = _surface.Length;
            Vector2 direction = (exit - point).normalized;
            _exit.SetPosition(0, point + direction * radius * 0.87f);
            _exit.SetPosition(1, point + direction * radius * 1.77f);

            LineRenderer glint = view.TearStroke(ring, radius * 0.12f, 5);
            glint.positionCount = 7;
            for (int i = 0; i < 7; i++)
            {
                float t = 0.13f + i * 0.032f;
                glint.SetPosition(i, Center(t) - _side * Width(t) * 0.62f);
            }
            Shapes.SetColor(glint, Color.white);
            Draw(0f);
        }

        /// <summary>바닥에서 꼭지까지의 높이 t에 해당하는 고리 안 좌표를 반환한다.</summary>
        private Vector2 Center(float t) => _point + _tip * Mathf.Lerp(-0.94f, 1.34f, t);

        /// <summary>높이 t를 받아 아래가 둥글고 위로 갈수록 뾰족한 물방울의 반폭 비율을 반환한다.</summary>
        private static float Width(float t) => 2.04f * Mathf.Sqrt(t) * (1f - t);

        /// <summary>수위 level에 맞춰 내부를 채우고 가득 차면 실제 출구 방향에 짧은 빛을 그린다.</summary>
        internal void Draw(float level)
        {
            if (_previous == level) return;
            _previous = level;
            Shapes.SetColor(_rim, Color.Lerp(_water, Color.white, level));
            Color tint = _water;
            tint.a = 0.14f + level * 0.52f;
            Shapes.SetColor(_halo, tint);
            tint.a = level >= 1f ? 1f : 0f;
            Shapes.SetColor(_exit, tint);
            tint.a = level > 0f ? 0.84f : 0f;
            Shapes.SetColor(_fill, tint);
            if (level <= 0f) return;
            for (int i = 0; i < _surface.Length; i++)
            {
                float t = i / (float)SEGMENTS;
                _surface[i] = Center(t * level);
                _profile.MoveKey(i, new Keyframe(t, Width(t * level)));
            }
            _fill.SetPositions(_surface);
            _fill.widthCurve = _profile;
        }
    }
}
