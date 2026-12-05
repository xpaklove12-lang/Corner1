using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 층 맞추기 퍼즐의 그림을 채운다. 곧은 선으로 그린 그림을 층 경계에서 잘라 층마다 나눠 담는다.
    /// 에디터 우클릭 메뉴에서 쓰며, 채운 선 목록은 퍼즐 컴포넌트에 저장된다.
    /// </summary>
    public class RingPuzzleArt
    {
        private const float MIN_PIECE = 0.0001f;
        private const int PIANO_KEYS = 14;
        private const float STAR_SIZE = 0.035f;
        private const int RETICLE_ARCS = 8;
        private const float RETICLE_RADIUS = 0.09f;
        private const float RETICLE_TICK_FROM = 0.13f;
        private const float RETICLE_TICK_TO = 0.22f;

        private readonly List<RingPuzzle.Segment> _segments;
        private readonly float[] _layerEdges;

        /// <summary>
        /// 채울 선 목록과 층 경계를 받아 만든다.
        /// segments(채울 목록), layerEdges(바깥부터의 층 경계 반지름 비율)를 사용하며, 채울 대상을 정한다.
        /// </summary>
        public RingPuzzleArt(List<RingPuzzle.Segment> segments, float[] layerEdges)
        {
            _segments = segments;
            _layerEdges = layerEdges;
        }

        private int LayerCount => _layerEdges != null ? Mathf.Max(0, _layerEdges.Length - 1) : 0;

        /// <summary>
        /// 그림을 정면에서 본 업라이트 피아노로 채운다.
        /// 층 경계를 사용하며, 선 목록을 바꾼다.
        /// </summary>
        public void FillPiano()
        {
            _segments.Clear();
            if (LayerCount == 0) return;
            // 뚜껑, 몸통 옆면, 바닥
            AddRect(-0.66f, 0.56f, 0.66f, 0.64f);
            AddLine(-0.6f, 0.56f, -0.6f, -0.62f);
            AddLine(0.6f, 0.56f, 0.6f, -0.62f);
            AddLine(-0.66f, -0.62f, 0.66f, -0.62f);
            // 악보대 판과 아래 판
            AddRect(-0.46f, 0.18f, 0.46f, 0.46f);
            AddRect(-0.46f, -0.52f, 0.46f, -0.14f);
            // 건반 받침과 건반
            AddRect(-0.68f, -0.04f, 0.68f, 0.1f);
            float keyW = 1.2f / PIANO_KEYS;
            for (int k = 1; k < PIANO_KEYS; k++)
            {
                float x = -0.6f + k * keyW;
                AddLine(x, -0.04f, x, 0.1f);
                // 검은 건반은 미와 시 뒤에는 없다.
                int note = (k - 1) % 7;
                if (note != 2 && note != 6) AddRect(x - 0.022f, 0.035f, x + 0.022f, 0.1f);
            }
            // 페달
            AddLine(-0.12f, -0.58f, -0.06f, -0.58f);
            AddLine(-0.03f, -0.58f, 0.03f, -0.58f);
            AddLine(0.06f, -0.58f, 0.12f, -0.58f);
        }

        /// <summary>
        /// 그림을 성도로 채운다. 별자리 셋이 층 경계를 넘어 가운데로 이어지고, 가운데에는 아무것도 없는 자리를 가리키는 조준선이 있다.
        /// 층 경계를 사용하며, 선 목록을 바꾼다.
        /// </summary>
        public void FillStarChart()
        {
            _segments.Clear();
            if (LayerCount == 0) return;
            // 별자리마다 별 자리와 별을 잇는 선이다. 마지막 별은 안쪽 층에 있어 층을 맞춰야 이어진다.
            Vector2[][] constellations =
            {
                new[] { new Vector2(-0.82f, 0.3f), new Vector2(-0.66f, 0.48f), new Vector2(-0.44f, 0.56f), new Vector2(-0.24f, 0.5f), new Vector2(-0.2f, 0.28f), new Vector2(-0.04f, 0.24f) },
                new[] { new Vector2(0.86f, 0.22f), new Vector2(0.62f, 0.3f), new Vector2(0.44f, 0.14f), new Vector2(0.58f, -0.12f), new Vector2(0.8f, -0.3f) },
                new[] { new Vector2(-0.62f, -0.58f), new Vector2(-0.4f, -0.4f), new Vector2(-0.16f, -0.52f), new Vector2(0.08f, -0.7f) },
            };
            foreach (Vector2[] stars in constellations)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    AddStar(stars[i], STAR_SIZE);
                    if (i > 0) AddLine(stars[i - 1].x, stars[i - 1].y, stars[i].x, stars[i].y);
                }
            }
            // 별자리에서 갈라져 안쪽 층으로 들어가는 가지
            AddBranch(new Vector2(0.44f, 0.14f), new Vector2(0.24f, -0.06f));
            AddBranch(new Vector2(-0.16f, -0.52f), new Vector2(-0.3f, -0.78f));
            AddBranch(new Vector2(-0.4f, -0.4f), new Vector2(-0.22f, -0.18f));
            // 이어지지 않은 외딴 별
            Vector2[] loose = { new Vector2(0.3f, 0.78f), new Vector2(0.7f, 0.62f), new Vector2(-0.1f, 0.86f), new Vector2(0.48f, -0.72f), new Vector2(-0.86f, -0.18f), new Vector2(0.92f, 0f) };
            foreach (Vector2 p in loose) AddStar(p, STAR_SIZE * 0.7f);

            // 가운데 조준선. 원은 층과 같이 돌아도 모양이 같도록 같은 길이의 호로 나눈다.
            int inner = LayerCount - 1;
            for (int k = 0; k < RETICLE_ARCS; k++)
            {
                float a0 = k * 360f / RETICLE_ARCS;
                _segments.Add(new RingPuzzle.Segment(inner, RingPuzzle.LineKind.Arc, RingPuzzle.LineTone.White, a0, a0 + 360f / RETICLE_ARCS, RETICLE_RADIUS, RETICLE_RADIUS));
            }
            AddLine(RETICLE_TICK_FROM, 0f, RETICLE_TICK_TO, 0f);
            AddLine(-RETICLE_TICK_FROM, 0f, -RETICLE_TICK_TO, 0f);
            AddLine(0f, RETICLE_TICK_FROM, 0f, RETICLE_TICK_TO);
            AddLine(0f, -RETICLE_TICK_FROM, 0f, -RETICLE_TICK_TO);
        }

        /// <summary>
        /// 그림을 캡슐 배치도로 채운다. 바깥 층의 큰 캡슐에서 나온 길이 층 경계를 넘어 가운데 방으로 이어지고, 관리자 구역마다 폭발 자국이 있다.
        /// 층 경계를 사용하며, 선 목록을 바꾼다.
        /// </summary>
        public void FillCapsuleMap()
        {
            _segments.Clear();
            if (LayerCount == 0) return;
            // 승객 캡슐 두 줄
            for (int i = 0; i < 7; i++)
            {
                float x = -0.45f + i * 0.15f;
                AddRect(x - 0.04f, 0.7f, x + 0.04f, 0.86f);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = -0.3f + i * 0.15f;
                AddRect(x - 0.04f, -0.88f, x + 0.04f, -0.72f);
            }
            // 명단에 없는 큰 캡슐과 그 안의 칸막이
            AddRect(-0.9f, -0.14f, -0.72f, 0.24f);
            AddLine(-0.9f, 0.14f, -0.72f, 0.14f);
            // 큰 캡슐에서 가운데 방까지 이어지는 길
            AddLine(-0.72f, 0.05f, -0.52f, 0.05f);
            AddLine(-0.52f, 0.05f, -0.52f, -0.3f);
            AddLine(-0.52f, -0.3f, -0.22f, -0.3f);
            AddLine(-0.22f, -0.3f, -0.22f, 0f);
            AddLine(-0.22f, 0f, -0.14f, 0f);
            // 가운데 방. 길이 들어오는 왼쪽 벽에 문틈이 있다.
            AddLine(-0.14f, -0.12f, 0.16f, -0.12f);
            AddLine(0.16f, -0.12f, 0.16f, 0.18f);
            AddLine(0.16f, 0.18f, -0.14f, 0.18f);
            AddLine(-0.14f, 0.18f, -0.14f, 0.04f);
            AddLine(-0.14f, -0.04f, -0.14f, -0.12f);
            // 방 안의 책상
            AddLine(0.02f, 0.08f, 0.12f, 0.08f);
            // 폭발 지점 가까이에 놓인 작은 캡슐
            AddRect(0.42f, -0.3f, 0.48f, -0.18f);
            // 관리자 구역마다 남은 폭발 자국
            AddBurst(new Vector2(0.56f, -0.1f), 0.07f);
            AddBurst(new Vector2(0.34f, 0.5f), 0.06f);
            AddBurst(new Vector2(0.05f, -0.56f), 0.06f);
        }

        /// <summary>
        /// 폭발 자국 하나를 가운데에서 뻗는 짧은 선 여덟 개로 그림에 더한다.
        /// center(퍼즐 반지름 비율 좌표)와 size(선 끝까지의 거리)를 사용하며, 선 목록에 선을 더한다.
        /// </summary>
        private void AddBurst(Vector2 center, float size)
        {
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f + 0.2f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float from = k % 2 == 0 ? 0.3f : 0.45f;
                Vector2 p = center + dir * size * from;
                Vector2 q = center + dir * size;
                AddLine(p.x, p.y, q.x, q.y);
            }
        }

        /// <summary>
        /// 별 하나를 작은 마름모로 그림에 더한다.
        /// p(퍼즐 반지름 비율 좌표)와 size(중심에서 꼭짓점까지)를 사용하며, 선 목록에 선을 더한다.
        /// </summary>
        private void AddStar(Vector2 p, float size)
        {
            AddLine(p.x - size, p.y, p.x, p.y + size);
            AddLine(p.x, p.y + size, p.x + size, p.y);
            AddLine(p.x + size, p.y, p.x, p.y - size);
            AddLine(p.x, p.y - size, p.x - size, p.y);
        }

        /// <summary>
        /// 이미 있는 별 from에서 새 별 to로 선을 긋고 to에 별을 더한다.
        /// from, to(퍼즐 반지름 비율 좌표)를 사용하며, 선 목록에 선을 더한다.
        /// </summary>
        private void AddBranch(Vector2 from, Vector2 to)
        {
            AddLine(from.x, from.y, to.x, to.y);
            AddStar(to, STAR_SIZE);
        }

        /// <summary>
        /// 사각형 테두리를 그림에 더한다.
        /// 두 모서리 (x0, y0), (x1, y1)(퍼즐 반지름 비율 좌표)을 사용하며, 선 목록에 선 네 개를 더한다.
        /// </summary>
        private void AddRect(float x0, float y0, float x1, float y1)
        {
            AddLine(x0, y0, x1, y0);
            AddLine(x1, y0, x1, y1);
            AddLine(x1, y1, x0, y1);
            AddLine(x0, y1, x0, y0);
        }

        /// <summary>
        /// 곧은 선 하나를 층 경계에서 잘라 그 조각들을 각 층의 선으로 더한다.
        /// 두 점 (x0, y0), (x1, y1)(퍼즐 반지름 비율 좌표)과 층 경계를 사용하며, 선 목록에 조각들을 더한다.
        /// </summary>
        private void AddLine(float x0, float y0, float x1, float y1)
        {
            var a = new Vector2(x0, y0);
            var d = new Vector2(x1 - x0, y1 - y0);
            for (int l = 0; l < LayerCount; l++)
            {
                float outer = _layerEdges[l];
                float inner = _layerEdges[l + 1];
                // 바깥 원 안쪽 구간에서 안쪽 원 안쪽 구간을 빼면 최대 두 조각이 남는다.
                if (!CircleSpan(a, d, outer, out float t0, out float t1)) continue;
                t0 = Mathf.Max(0f, t0);
                t1 = Mathf.Min(1f, t1);
                if (inner > 0f && CircleSpan(a, d, inner, out float s0, out float s1))
                {
                    AddPiece(l, a, d, t0, Mathf.Min(t1, s0));
                    AddPiece(l, a, d, Mathf.Max(t0, s1), t1);
                }
                else AddPiece(l, a, d, t0, t1);
            }
        }

        /// <summary>
        /// 선 a + t·d가 반지름 r인 원 안에 있는 t 구간을 구한다.
        /// a, d, r을 사용하며, 원과 만나면 true와 구간 (t0, t1)을 반환한다.
        /// </summary>
        private static bool CircleSpan(Vector2 a, Vector2 d, float r, out float t0, out float t1)
        {
            float qa = Vector2.Dot(d, d);
            float qb = 2f * Vector2.Dot(a, d);
            float qc = Vector2.Dot(a, a) - r * r;
            float disc = qb * qb - 4f * qa * qc;
            t0 = t1 = 0f;
            if (qa <= 0f || disc <= 0f) return false;
            float root = Mathf.Sqrt(disc);
            t0 = (-qb - root) / (2f * qa);
            t1 = (-qb + root) / (2f * qa);
            return true;
        }

        /// <summary>
        /// 선 a + t·d의 t0~t1 조각을 층 layer의 선으로 더한다. 너무 짧은 조각은 버린다.
        /// layer, a, d, t0, t1을 사용하며, 선 목록에 극좌표 선 하나를 더한다.
        /// </summary>
        private void AddPiece(int layer, Vector2 a, Vector2 d, float t0, float t1)
        {
            if (t1 - t0 < MIN_PIECE) return;
            Vector2 p = a + d * t0;
            Vector2 q = a + d * t1;
            _segments.Add(new RingPuzzle.Segment(layer, RingPuzzle.LineKind.Line, RingPuzzle.LineTone.White,
                Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg, p.magnitude, q.magnitude));
        }
    }
}
