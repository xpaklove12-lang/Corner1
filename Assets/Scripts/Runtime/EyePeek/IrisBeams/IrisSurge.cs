using UnityEngine;

namespace EyeMaze
{
    /// <summary>흔들리는 두 겹의 파동이 홍채 안에서 굴절 벽 하나로 모이는 모습을 그린다.</summary>
    internal sealed class IrisSurge
    {
        private const int SAMPLES = 144;

        private readonly Vector3[] _points = new Vector3[SAMPLES];
        private readonly LineRenderer _main;
        private readonly LineRenderer _echo;
        private readonly LineRenderer _glow;
        private readonly Color _hot;
        private readonly Color _ink;
        private readonly float _opacity;
        private Vector2 _center;

        /// <summary>본선 main과 잔선 echo, 번짐 glow를 받고 기존 퍼즐의 두 색과 번짐 불투명도를 저장한다.</summary>
        internal IrisSurge(LineRenderer main, LineRenderer echo, LineRenderer glow, Color hot, Color ink, float opacity)
        {
            _main = main;
            _echo = echo;
            _glow = glow;
            _hot = hot;
            _ink = ink;
            _opacity = opacity;
        }

        /// <summary>진행률 t로 반경 limit 안에서 엇박자로 퍼지는 두 개의 붉은 파동을 갱신한다.</summary>
        internal void Pulse(float t, float limit)
        {
            float first = Mathf.Clamp01(t / 0.72f);
            float second = Mathf.InverseLerp(0.28f, 1f, t);
            float r = limit * Mathf.Lerp(0.12f, 0.88f, first);
            Draw(_main, r, t, 1f, _hot, Mathf.Sin(first * Mathf.PI) * 0.86f);
            Draw(_echo, limit * Mathf.Lerp(0.12f, 0.85f, second), t + 0.32f, 1f, _ink, Mathf.Sin(second * Mathf.PI) * 0.87f);
        }

        /// <summary>진행률 t에 따라 limit 안에서 중심을 point까지 옮기고 흔들림을 줄여 벽 반경 size에 맞춘다.</summary>
        internal void Focus(float t, float limit, Vector2 point, float size)
        {
            float travel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 1f, t));
            float rise = Mathf.SmoothStep(0f, 1f, t / 0.28f);
            _center = point * travel;
            float radius = Mathf.Lerp(limit * Mathf.Lerp(0.12f, 0.78f, rise), size, travel);
            Color color = Color.Lerp(_hot, _ink, travel);
            Draw(_main, radius, t, 1f - travel, color, rise * 0.97f);
            Draw(_echo, radius * (1.1f - 0.1f * travel), t + 0.2f, 1f - travel, _ink, rise * (1f - travel) * 0.65f);
        }

        /// <summary>굴절점에서 시작 반경 size를 넓히며 진행률 t에 맞춰 남은 빛을 지운다.</summary>
        internal void Dissipate(float t, float size)
        {
            float fade = (1f - t) * (1f - t);
            Draw(_main, size * (3f - 2f * fade), t, 0f, _ink, fade);
        }

        /// <summary>반경과 위상, 요동 세기로 굴곡을 만들고 선에 색과 불투명도를 입힌다. 본선에는 같은 궤적으로 빛을 겹친다.</summary>
        private void Draw(LineRenderer line, float radius, float phase, float strength, Color color, float alpha)
        {
            float shift = phase * Mathf.PI * 2f;
            for (int i = 0; i < SAMPLES; i++)
            {
                float a = i * Mathf.PI * 2f / SAMPLES;
                float wave = 0.052f * Mathf.Sin(5f * a + shift) + 0.027f * Mathf.Sin(9f * a - 2f * shift)
                    + 0.014f * Mathf.Sin(17f * a + 3f * shift);
                _points[i] = _center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (radius * (1f + strength * wave));
            }
            color.a = Mathf.Clamp01(alpha);
            Shapes.SetPoints(line, _points, true);
            Shapes.SetColor(line, color);
            if (line != _main) return;
            Shapes.SetPoints(_glow, _points, true);
            color.a *= _opacity;
            Shapes.SetColor(_glow, color);
        }

        /// <summary>한 차례 파동을 그린 월드 선 세 개를 모두 해제한다.</summary>
        internal void Clear()
        {
            Object.Destroy(_main.gameObject);
            Object.Destroy(_echo.gameObject);
            Object.Destroy(_glow.gameObject);
        }
    }
}
