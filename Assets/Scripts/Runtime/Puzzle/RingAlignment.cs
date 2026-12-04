using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 층 맞추기 퍼즐의 층 상태를 맡는다. 층마다 어긋난 칸 수, 화면에 보이는 각도, 돌려도 같아 보이는 칸, 선이 모두 이어졌는지 판정이다.
    /// </summary>
    public class RingAlignment
    {
        private const float ANGLE_EPS = 0.01f;
        private const float RADIUS_EPS = 0.001f;

        private int[] _offsets;
        private float[] _visualDeg;
        private List<int>[] _symmetry;

        /// <summary>
        /// 층 수에 맞는 층 상태가 있는지 본다.
        /// layers(층 수)를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        public bool HasLayers(int layers) => _offsets != null && _offsets.Length == layers;

        /// <summary>
        /// 층의 지금 화면 각도를 구한다. 층 상태가 없으면 0이다.
        /// layer를 사용하며, 각도(도)를 반환한다.
        /// </summary>
        public float VisualDeg(int layer) => _visualDeg != null && layer < _visualDeg.Length ? _visualDeg[layer] : 0f;

        /// <summary>
        /// 층 상태를 처음 어긋난 칸으로 맞춘다. 적지 않은 층은 0칸이다.
        /// layers(층 수), steps(한 바퀴 칸 수), startOffsets(층마다 처음 어긋난 칸)를 사용하며, 어긋난 칸과 화면 각도를 바꾼다.
        /// </summary>
        public void Init(int layers, int steps, int[] startOffsets)
        {
            float stepDeg = 360f / steps;
            _offsets = new int[layers];
            _visualDeg = new float[layers];
            for (int i = 0; i < layers; i++)
            {
                _offsets[i] = startOffsets != null && i < startOffsets.Length ? startOffsets[i] : 0;
                _visualDeg[i] = _offsets[i] * stepDeg;
            }
        }

        /// <summary>
        /// 한 층을 한 칸 돌린다.
        /// layer와 delta(+1이면 반시계)를 사용하며, 그 층의 어긋난 칸을 바꾼다.
        /// </summary>
        public void Turn(int layer, int delta) => _offsets[layer] += delta;

        /// <summary>
        /// 모든 층을 shift칸만큼 함께 되돌린다. 다 맞춘 그림을 원래 방향으로 돌릴 때 쓴다.
        /// shift를 사용하며, 모든 층의 어긋난 칸을 바꾼다.
        /// </summary>
        public void ShiftAll(int shift)
        {
            for (int i = 0; i < _offsets.Length; i++) _offsets[i] -= shift;
        }

        /// <summary>
        /// 화면에 보이는 층 각도를 목표 칸 각도로 한 칸 시간에 맞춰 옮긴다.
        /// dt, steps, turnSeconds(한 칸 도는 시간)를 사용하며, 화면 각도를 바꾼다.
        /// </summary>
        public void TurnVisuals(float dt, int steps, float turnSeconds)
        {
            float stepDeg = 360f / steps;
            float speed = stepDeg / Mathf.Max(0.01f, turnSeconds);
            for (int i = 0; i < _visualDeg.Length; i++)
                _visualDeg[i] = Mathf.MoveTowards(_visualDeg[i], _offsets[i] * stepDeg, speed * dt);
        }

        /// <summary>
        /// 층마다 돌려도 그림이 똑같아 보이는 칸 수를 모은다. 0칸은 항상 들어간다.
        /// segments, layers, steps를 사용하며, 층별 칸 수 목록을 바꾼다.
        /// </summary>
        public void BuildSymmetry(List<RingPuzzle.Segment> segments, int layers, int steps)
        {
            _symmetry = new List<int>[layers];
            float stepDeg = 360f / steps;
            for (int l = 0; l < layers; l++)
            {
                _symmetry[l] = new List<int>();
                for (int k = 0; k < steps; k++)
                    if (LayerMatchesRotated(segments, l, k * stepDeg)) _symmetry[l].Add(k);
            }
        }

        /// <summary>
        /// 모든 층을 같은 칸만큼 함께 되돌리면 원래 그림이 되는지 찾는다. 선이 모두 이어진 상태다.
        /// steps와 어긋난 칸, 대칭 칸을 사용하며, 찾으면 true와 가장 짧은 방향의 되돌릴 칸 수를 반환한다.
        /// </summary>
        public bool FindAlignment(int steps, out int shift)
        {
            for (int g = 0; g < steps; g++)
            {
                bool all = true;
                for (int l = 0; l < _offsets.Length && all; l++)
                {
                    int k = ((_offsets[l] - g) % steps + steps) % steps;
                    all = _symmetry[l].Contains(k);
                }
                if (!all) continue;
                shift = g <= steps / 2 ? g : g - steps;
                return true;
            }
            shift = 0;
            return false;
        }

        /// <summary>
        /// 한 층의 선들을 deg만큼 돌렸을 때 원래 선들과 겹치는지 본다.
        /// segments, layer, deg를 사용하며, 모든 선이 같은 층의 같은 선과 겹치면 true를 반환한다.
        /// </summary>
        private static bool LayerMatchesRotated(List<RingPuzzle.Segment> segments, int layer, float deg)
        {
            foreach (RingPuzzle.Segment s in segments)
            {
                if (s.Layer != layer) continue;
                bool found = false;
                foreach (RingPuzzle.Segment o in segments)
                {
                    if (o.Layer != layer || o.Kind != s.Kind || o.Tone != s.Tone) continue;
                    if (Mathf.Abs(o.RadiusFrom - s.RadiusFrom) > RADIUS_EPS) continue;
                    if (Mathf.Abs(Mathf.DeltaAngle(o.Angle, s.Angle + deg)) > ANGLE_EPS) continue;
                    if (s.Kind != RingPuzzle.LineKind.Arc && Mathf.Abs(o.RadiusTo - s.RadiusTo) > RADIUS_EPS) continue;
                    if (s.Kind != RingPuzzle.LineKind.Radial && Mathf.Abs(Mathf.DeltaAngle(o.AngleEnd, s.AngleEnd + deg)) > ANGLE_EPS) continue;
                    found = true;
                    break;
                }
                if (!found) return false;
            }
            return true;
        }
    }
}
