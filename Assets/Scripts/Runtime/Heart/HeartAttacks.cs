using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 심장부 원판의 공격을 맡는다. 네모 줄, 조여 오는 고리, 도는 막대, 광선을 정해진 순서로 내보내고 시선에 닿았는지 알려 준다.
    /// 좌표는 모두 판 가운데 기준이고, 판 밖으로 나가는 부분은 그리지 않는다.
    /// </summary>
    public class HeartAttacks : MonoBehaviour
    {
        public enum Pattern { Opening, Wave, Aimed, Closing }

        private enum Rule { Always, StillSafe, MoveSafe }

        private const int RING_SEGMENTS = 90;

        // 곧은 공격은 가운데, 방향, 길이를 갖는 네모이고, 고리는 반지름과 틈을 갖는다.
        private class Hazard
        {
            public bool Ring;
            public Rule Rule;
            public float Delay;
            public float Warn;
            // 곧은 공격이 축의 어느 쪽 바깥에서 들어오는지
            public float Side = 1f;
            // 판 밖에서도 그대로 보이며 날아오는 네모인지
            public bool Flying;
            public float Life;
            public Vector2 Center;
            public Vector2 Velocity;
            public float Angle;
            public float Spin;
            public float Offset;
            public float Length;
            public float Width;
            public float Radius;
            public float Shrink;
            public float GapAngle;
            public float GapSize;
            public LineRenderer Line;
            // 밝은 배경에서도 모양이 보이게 뒤에 덧대는 검은 테두리
            public LineRenderer Outline;
            // 광선이 지나갈 길과 그 위로 차오르는 칸. 광선에만 있다.
            public LineRenderer Lane;
            public LineRenderer Fill;
        }

        [Header("공통")]
        [Tooltip("공격이 나오기 전에 눈 바깥에서 예고하는 시간(초)")]
        [SerializeField] private float _warnSeconds = 0.7f;
        [Tooltip("시선의 판정 반지름")]
        [SerializeField] private float _gazeRadius = 0.03f;
        [SerializeField] private Color _color = new Color(0.95f, 0.95f, 1f, 1f);
        [SerializeField] private Color _stillColor = new Color(0.25f, 0.65f, 1f, 1f);
        [SerializeField] private Color _moveColor = new Color(1f, 0.6f, 0.15f, 1f);
        [SerializeField] private int _sortingOrder = 14;
        [SerializeField] private Color _outlineColor = new Color(0f, 0f, 0f, 0.85f);
        [SerializeField] private float _outlineWidth = 0.1f;

        [Header("눈 바깥 예고")]
        [Tooltip("판 테두리에서 예고 표시까지의 거리")]
        [SerializeField] private float _warnDistance = 0.45f;
        [Tooltip("예고 발사대의 길이")]
        [SerializeField] private float _warnLength = 0.4f;
        [Tooltip("예고를 그리는 순서. 눈꺼풀보다 위여야 한다")]
        [SerializeField] private int _warnSortingOrder = 24;

        [Header("네모 줄")]
        [SerializeField] private float _blockSize = 0.36f;
        [SerializeField] private float _blockSpeed = 2.8f;
        [SerializeField] private float _blockSpacing = 0.55f;
        [Tooltip("네모가 판 테두리에서 얼마나 바깥에서 날아오기 시작하는지")]
        [SerializeField] private float _blockStartDistance = 2f;
        [Tooltip("줄에 비워 두는 틈의 폭")]
        [SerializeField] private float _blockGap = 1.5f;

        [Header("고리")]
        [SerializeField] private float _ringWidth = 0.24f;
        [SerializeField] private float _ringSpeed = 1.4f;
        [Tooltip("틈의 각도")]
        [SerializeField] private float _ringGapDeg = 70f;
        [Tooltip("다가가는 말을 골랐을 때 속도 배율과 틈 배율")]
        [SerializeField] private float _gentleSpeed = 0.7f;
        [SerializeField] private float _gentleGap = 1.5f;

        [Header("도는 막대")]
        [SerializeField] private float _barWidth = 0.16f;
        [SerializeField] private float _barSpinDeg = 75f;
        [SerializeField] private float _barSeconds = 3.2f;

        [Header("광선")]
        [SerializeField] private float _beamWidth = 0.55f;
        [SerializeField] private float _beamWarnSeconds = 0.85f;
        [SerializeField] private float _beamSeconds = 0.4f;
        [Tooltip("광선이 지나갈 길을 깔아 두는 색")]
        [SerializeField] private Color _laneColor = new Color(1f, 0.85f, 0.2f, 0.12f);
        [Tooltip("쏘기 전까지 길 가운데에서 좌우로 펴지는 색")]
        [SerializeField] private Color _fillColor = new Color(1f, 0.85f, 0.2f, 0.2f);
        [Tooltip("길을 그리는 순서. 공격과 시선 점보다 아래여야 한다")]
        [SerializeField] private int _laneSortingOrder = 10;

        private readonly List<Hazard> _hazards = new List<Hazard>();
        private float _spawnT;
        private int _step;
        private Transform _root;
        private Material _material;
        private float _radius;

        /// <summary>
        /// 남은 공격을 모두 지우고 순서를 처음으로 돌린다.
        /// 입력값은 없으며, 공격 목록, 내보내기 시간, 순서 번호를 바꾼다.
        /// </summary>
        public void Clear()
        {
            foreach (Hazard h in _hazards) Destroy(h.Line.gameObject);
            _hazards.Clear();
            _spawnT = 0f;
            _step = 0;
        }

        /// <summary>
        /// 공격을 한 프레임 진행하고 시선에 닿았는지 본다.
        /// pattern, dt, gaze(판 기준 시선 위치), moving(시선이 움직이는 중인지), radius(판 반지름), root, material을 사용하며,
        /// 공격 목록을 바꾸고 이번 프레임에 닿아 있으면 true를 반환한다.
        /// </summary>
        public bool Tick(Pattern pattern, float dt, Vector2 gaze, bool moving, float radius, Transform root, Material material)
        {
            _root = root;
            _material = material;
            _radius = radius;
            _spawnT -= dt;
            if (_spawnT <= 0f) _spawnT = Spawn(pattern, _step++, gaze);

            bool touched = false;
            for (int i = _hazards.Count - 1; i >= 0; i--)
            {
                Hazard h = _hazards[i];
                bool live = h.Delay <= 0f;
                if (!live) h.Delay -= dt;
                else
                {
                    h.Life -= dt;
                    h.Center += h.Velocity * dt;
                    h.Angle += h.Spin * dt;
                    h.Radius -= h.Shrink * dt;
                }
                if (h.Life <= 0f || (h.Ring && h.Radius <= 0.1f))
                {
                    Destroy(h.Line.gameObject);
                    _hazards.RemoveAt(i);
                    continue;
                }
                bool harmful = h.Rule == Rule.Always || (h.Rule == Rule.StillSafe ? moving : !moving);
                if (h.Lane != null) DrawLane(h, live);
                if (!live) DrawWarning(h);
                else if (h.Ring) touched |= DrawRing(h, gaze) && harmful;
                else if (h.Flying) touched |= DrawBlock(h, gaze) && harmful;
                else touched |= DrawBox(h, gaze) && harmful;
            }
            return touched;
        }

        /// <summary>
        /// 고리를 그리고 시선이 겹치는지 본다.
        /// h와 gaze를 사용하며, 선 모양과 색을 바꾸고 겹치면 true를 반환한다.
        /// </summary>
        private bool DrawRing(Hazard h, Vector2 gaze)
        {
            float from = h.GapAngle + h.GapSize * 0.5f;
            Shapes.SetArc(h.Line, h.Radius, from, from + 360f - h.GapSize, RING_SEGMENTS);
            h.Line.widthMultiplier = h.Width;
            h.Line.enabled = true;
            Paint(h, 1f, _sortingOrder);
            if (Mathf.Abs(gaze.magnitude - h.Radius) > h.Width * 0.5f + _gazeRadius) return false;
            float angle = Mathf.Atan2(gaze.y, gaze.x) * Mathf.Rad2Deg;
            return h.GapSize <= 0f || Mathf.Abs(Mathf.DeltaAngle(angle, h.GapAngle)) > h.GapSize * 0.5f;
        }

        /// <summary>
        /// 날아오는 네모를 판 안팎 구분 없이 그리고 시선이 겹치는지 본다. 판 밖에서는 눈꺼풀 위에 그린다.
        /// h, gaze, 판 반지름을 사용하며, 선 모양과 색을 바꾸고 겹치면 true를 반환한다.
        /// </summary>
        private bool DrawBlock(Hazard h, Vector2 gaze)
        {
            Vector2 dir = Shapes.Polar(1f, h.Angle);
            Vector2 half = dir * (h.Length * 0.5f);
            Shapes.SetPoints(h.Line, new Vector3[] { h.Center - half, h.Center + half }, false);
            h.Line.widthMultiplier = h.Width;
            h.Line.enabled = true;
            Paint(h, 1f, h.Center.magnitude > _radius ? _warnSortingOrder : _sortingOrder);
            Vector2 local = gaze - h.Center;
            float x = Mathf.Abs(Vector2.Dot(local, dir));
            float y = Mathf.Abs(local.x * dir.y - local.y * dir.x);
            return x < h.Length * 0.5f + _gazeRadius && y < h.Width * 0.5f + _gazeRadius;
        }

        /// <summary>
        /// 곧은 공격에서 판 안에 있는 부분만 그리고 시선이 겹치는지 본다.
        /// h, gaze와 판 반지름을 사용하며, 선 모양과 색을 바꾸고 겹치면 true를 반환한다.
        /// </summary>
        private bool DrawBox(Hazard h, Vector2 gaze)
        {
            Vector2 dir = Shapes.Polar(1f, h.Angle);
            Vector2 mid = h.Center + dir * h.Offset;
            Vector2 start = mid - dir * (h.Length * 0.5f);
            // 선분과 판 원이 만나는 구간을 구해 판 밖을 잘라 낸다.
            float along = Vector2.Dot(start, dir);
            float disc = along * along - (start.sqrMagnitude - _radius * _radius);
            float t0 = 0f;
            float t1 = 0f;
            if (disc > 0f)
            {
                float root = Mathf.Sqrt(disc);
                t0 = Mathf.Clamp(-along - root, 0f, h.Length);
                t1 = Mathf.Clamp(-along + root, 0f, h.Length);
            }
            h.Line.enabled = t1 - t0 > 0.01f;
            h.Outline.enabled = h.Line.enabled;
            if (!h.Line.enabled) return false;
            Shapes.SetPoints(h.Line, new Vector3[] { start + dir * t0, start + dir * t1 }, false);
            h.Line.widthMultiplier = h.Width;
            Paint(h, 1f, _sortingOrder);
            Vector2 local = gaze - start;
            float x = Vector2.Dot(local, dir);
            float y = Mathf.Abs(local.x * dir.y - local.y * dir.x);
            return x > t0 - _gazeRadius && x < t1 + _gazeRadius && y < h.Width * 0.5f + _gazeRadius;
        }

        /// <summary>
        /// 아직 나오지 않은 공격을 눈 바깥에서 예고한다. 고리는 바깥에서 테두리로 좁아지고, 곧은 공격은 들어올 쪽 바깥에 발사대가 힘을 모은다.
        /// h, 판 반지름, 예고 설정을 사용하며, 선 모양과 색을 바꾼다.
        /// </summary>
        private void DrawWarning(Hazard h)
        {
            float charge = 1f - Mathf.Clamp01(h.Delay / h.Warn);
            if (h.Ring)
            {
                float from = h.GapAngle + h.GapSize * 0.5f;
                Shapes.SetArc(h.Line, _radius + _warnDistance * (1f - charge), from, from + 360f - h.GapSize, RING_SEGMENTS);
                h.Line.widthMultiplier = h.Width * Mathf.Lerp(0.4f, 1f, charge);
            }
            else
            {
                // 공격 축이 판 테두리와 만나는 곳을 찾아 그 바깥에 발사대를 둔다.
                Vector2 outward = (Vector2)Shapes.Polar(1f, h.Angle) * h.Side;
                float along = Vector2.Dot(h.Center, outward);
                float disc = along * along - (h.Center.sqrMagnitude - _radius * _radius);
                if (disc <= 0f)
                {
                    h.Line.enabled = false;
                    h.Outline.enabled = false;
                    return;
                }
                Vector2 mouth = h.Center + outward * (-along + Mathf.Sqrt(disc) + _warnDistance * 0.4f);
                Shapes.SetPoints(h.Line, new Vector3[] { mouth, mouth + outward * _warnLength }, false);
                h.Line.widthMultiplier = h.Width * Mathf.Lerp(0.4f, 1f, charge);
            }
            h.Line.enabled = true;
            Paint(h, Mathf.Lerp(0.45f, 1f, charge), _warnSortingOrder);
        }

        /// <summary>
        /// 광선이 지나갈 길을 연하게 깔고, 가운데 선에서 좌우로 펴져 길을 다 채우는 순간 쏘게 한다. 쏘기 시작하면 감춘다.
        /// h, live(쏘는 중인지), 판 반지름을 사용하며, 길과 펴지는 칸의 모양과 표시를 바꾼다.
        /// </summary>
        private void DrawLane(Hazard h, bool live)
        {
            Vector2 dir = Shapes.Polar(1f, h.Angle);
            float along = Vector2.Dot(h.Center, dir);
            float disc = along * along - (h.Center.sqrMagnitude - _radius * _radius);
            bool show = !live && disc > 0f;
            h.Lane.enabled = show;
            h.Fill.enabled = show;
            if (!show) return;
            float half = Mathf.Sqrt(disc);
            Vector2 from = h.Center + dir * (-along - half);
            Vector2 to = h.Center + dir * (-along + half);
            float charge = 1f - Mathf.Clamp01(h.Delay / h.Warn);
            Shapes.SetPoints(h.Lane, new Vector3[] { from, to }, false);
            Shapes.SetPoints(h.Fill, new Vector3[] { from, to }, false);
            h.Lane.widthMultiplier = h.Width;
            h.Fill.widthMultiplier = h.Width * charge;
            Shapes.SetColor(h.Lane, _laneColor);
            Shapes.SetColor(h.Fill, _fillColor);
        }

        /// <summary>
        /// 공격의 규칙에 맞는 색을 칠하고 뒤에 검은 테두리를 덧댄다.
        /// h, alpha, order(그리는 순서)를 사용하며, 선과 테두리의 색과 순서를 바꾼다.
        /// </summary>
        private void Paint(Hazard h, float alpha, int order)
        {
            Color c = h.Rule == Rule.StillSafe ? _stillColor : h.Rule == Rule.MoveSafe ? _moveColor : _color;
            c.a *= alpha;
            Shapes.SetColor(h.Line, c);
            h.Line.sortingOrder = order;
            // 검은 테두리는 본체와 같은 모양을 더 굵게 그린다.
            var points = new Vector3[h.Line.positionCount];
            h.Line.GetPositions(points);
            Shapes.SetPoints(h.Outline, points, false);
            h.Outline.widthMultiplier = h.Line.widthMultiplier + _outlineWidth;
            h.Outline.sortingOrder = order - 1;
            h.Outline.enabled = true;
            Shapes.SetColor(h.Outline, _outlineColor);
        }

        /// <summary>
        /// 차례의 모양에 정해 둔 순서대로 공격 하나를 내보낸다.
        /// pattern, step(순서 번호), gaze를 사용하며, 공격 목록을 늘리고 다음 공격까지의 시간을 반환한다.
        /// </summary>
        private float Spawn(Pattern pattern, int step, Vector2 gaze)
        {
            switch (pattern)
            {
                case Pattern.Wave:
                    switch (step % 4)
                    {
                        case 0: AddRing(90f, _ringGapDeg * _gentleGap, _ringSpeed * _gentleSpeed, Rule.Always); return 1.5f;
                        case 1: AddRow(180f, 0.8f, _blockSpeed * _gentleSpeed); return 1.8f;
                        case 2: AddRing(270f, _ringGapDeg * _gentleGap, _ringSpeed * _gentleSpeed, Rule.Always); return 1.5f;
                        default: AddRow(0f, -0.8f, _blockSpeed * _gentleSpeed); return 1.8f;
                    }
                case Pattern.Aimed:
                    switch (step % 6)
                    {
                        case 0:
                        case 1:
                        case 2:
                            AddBeam(gaze, step * 55f);
                            return 0.55f;
                        case 3:
                            AddBeam(gaze, 0f);
                            AddBeam(gaze, 90f);
                            return 1.2f;
                        case 4:
                            AddBeam(gaze, 45f);
                            AddBeam(gaze, 135f);
                            return 1.2f;
                        default:
                            for (int i = -1; i <= 1; i++) AddBeam(new Vector2(i * 1.6f, 0f), 90f);
                            return 1.3f;
                    }
                case Pattern.Closing:
                    switch (step % 5)
                    {
                        case 0: AddRing(0f, 0f, _ringSpeed, Rule.StillSafe); return 1.1f;
                        case 1: AddRing(0f, 0f, _ringSpeed, Rule.MoveSafe); return 2f;
                        case 2: AddBars(2, _barSpinDeg); return _barSeconds + _warnSeconds;
                        case 3: AddRing(0f, 0f, _ringSpeed, Rule.MoveSafe); return 1.1f;
                        default: AddRing(0f, 0f, _ringSpeed, Rule.StillSafe); return 2f;
                    }
                default:
                    switch (step % 6)
                    {
                        case 0: AddRow(180f, -0.9f, _blockSpeed); return 0.9f;
                        case 1: AddRow(0f, 0.9f, _blockSpeed); return 0.9f;
                        case 2: AddRow(270f, 0f, _blockSpeed); return 1.6f;
                        case 3: AddBeam(gaze, 0f); return 0.8f;
                        case 4: AddBeam(gaze, 90f); return 1f;
                        default: AddRing(90f, _ringGapDeg, _ringSpeed, Rule.Always); return 2f;
                    }
            }
        }

        /// <summary>
        /// 테두리에서 가운데로 좁아지는 고리를 만든다.
        /// gapAngle, gapSize(0이면 틈 없음), speed, rule을 사용하며, 공격 목록에 더한다.
        /// </summary>
        private void AddRing(float gapAngle, float gapSize, float speed, Rule rule)
        {
            Add(new Hazard
            {
                Ring = true, Rule = rule, Delay = _warnSeconds, Life = _radius / speed,
                Radius = _radius, Shrink = speed, Width = _ringWidth, GapAngle = gapAngle, GapSize = gapSize,
            });
        }

        /// <summary>
        /// 눈 바깥에서 틈이 하나 있는 네모 줄이 날아와 곧게 지나가게 한다.
        /// from(나오는 쪽 각도), gap(틈 가운데의 옆 위치), speed를 사용하며, 공격 목록에 더한다.
        /// </summary>
        private void AddRow(float from, float gap, float speed)
        {
            Vector2 dir = Shapes.Polar(1f, from);
            Vector2 side = new Vector2(-dir.y, dir.x);
            for (float x = -_radius; x <= _radius; x += _blockSpacing)
            {
                if (Mathf.Abs(x - gap) < _blockGap * 0.5f) continue;
                Add(new Hazard
                {
                    Flying = true, Life = (_radius + _blockStartDistance) * 2f / speed,
                    Center = dir * (_radius + _blockStartDistance) + side * x,
                    Velocity = -dir * speed, Angle = from, Length = _blockSize, Width = _blockSize,
                });
            }
        }

        /// <summary>
        /// 가운데에서 테두리까지 뻗어 도는 막대들을 만든다.
        /// count(막대 수)와 spin(초당 각도)을 사용하며, 공격 목록에 더한다.
        /// </summary>
        private void AddBars(int count, float spin)
        {
            for (int i = 0; i < count; i++)
            {
                Add(new Hazard
                {
                    Delay = _warnSeconds, Life = _barSeconds, Angle = 360f * i / count, Spin = spin,
                    Offset = _radius * 0.5f, Length = _radius, Width = _barWidth,
                });
            }
        }

        /// <summary>
        /// 한 점을 지나 판을 가로지르는 광선을 만든다.
        /// through(지나는 점)와 angle을 사용하며, 공격 목록에 더한다.
        /// </summary>
        private void AddBeam(Vector2 through, float angle)
        {
            var beam = new Hazard
            {
                Delay = _beamWarnSeconds, Life = _beamSeconds, Center = through, Angle = angle,
                Side = -1f,
                Length = _radius * 4f, Width = _beamWidth,
            };
            Add(beam);
            beam.Lane = AddPart(beam, "길", _laneSortingOrder);
            beam.Fill = AddPart(beam, "차오름", _laneSortingOrder);
        }

        /// <summary>
        /// 공격 하나에 그림을 붙여 목록에 더한다.
        /// h와 판 그림 설정을 사용하며, 선 오브젝트를 만든다.
        /// </summary>
        private void Add(Hazard h)
        {
            var go = new GameObject("공격");
            go.transform.SetParent(_root, false);
            h.Warn = Mathf.Max(0.01f, h.Delay);
            h.Line = Shapes.Ensure(go, _material, 0);
            h.Line.sortingOrder = _sortingOrder;
            h.Line.enabled = false;
            h.Outline = AddPart(h, "테두리", _sortingOrder - 1);
            _hazards.Add(h);
        }

        /// <summary>
        /// 공격 그림 아래에 꺼진 선 하나를 덧붙인다. 공격이 지워질 때 함께 지워진다.
        /// h, partName, order를 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer AddPart(Hazard h, string partName, int order)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(h.Line.transform, false);
            LineRenderer line = Shapes.Ensure(go, _material, 0);
            line.sortingOrder = order;
            line.enabled = false;
            return line;
        }
    }
}
