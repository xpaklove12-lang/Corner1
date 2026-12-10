using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 눈 속 구슬의 물리를 맡는다. 구슬을 둥근 원 안의 공으로 보고 중력으로 떨어뜨려 서로, 그리고 원 선과 부딪히며 굴러 쌓이게 한다.
    /// 구슬 칸(UI)을 만들거나 옮기지는 않고, 구슬마다의 위치만 계산해 알려 준다. 위치는 원 한가운데를 (0, 0)으로 하는 캔버스 단위다.
    /// </summary>
    public class OrbPile : MonoBehaviour
    {
        // 구슬 하나의 물리 상태
        private sealed class Body
        {
            public OrbCard Card;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Radius;
        }

        // 한 번에 계산하는 시간의 최댓값. 프레임이 길어도 이 이상은 쪼개서 계산한다.
        private const float MAX_STEP = 1f / 120f;
        // 한 프레임에 계산하는 시간의 최댓값(초). 멈췄다 돌아와도 구슬이 날아가지 않게 한다.
        private const float MAX_FRAME = 0.05f;
        // 겹침을 밀어내는 반복 횟수
        private const int RELAX_ITERATIONS = 4;

        [Header("중력")]
        [Tooltip("아래로 당기는 세기(캔버스 단위/초^2)")]
        [SerializeField, Min(0f)] private float _gravity = 2600f;
        [Tooltip("구슬끼리 부딪혔을 때 튕기는 정도 (0이면 튕기지 않음)")]
        [SerializeField, Range(0f, 1f)] private float _orbBounce = 0.25f;
        [Tooltip("원 선에 부딪혔을 때 튕기는 정도")]
        [SerializeField, Range(0f, 1f)] private float _wallBounce = 0.3f;
        [Tooltip("부딪힐 때 옆으로 미끄러지는 속도가 줄어드는 정도. 클수록 덜 구른다")]
        [SerializeField, Range(0f, 1f)] private float _friction = 0.08f;
        [Tooltip("공기 저항. 초당 속도가 줄어드는 비율")]
        [SerializeField, Min(0f)] private float _damping = 0.35f;
        [Tooltip("이 속도(캔버스 단위/초)보다 느리고 쌓여 있으면 멈춘 것으로 본다")]
        [SerializeField, Min(0f)] private float _restSpeed = 14f;

        [Header("떨어지는 자리")]
        [Tooltip("새 구슬이 나타나는 높이. 원 반지름에 대한 비율 (1이면 원의 맨 위)")]
        [SerializeField, Range(-1f, 1f)] private float _spawnHeight = 0.55f;
        [Tooltip("새 구슬이 나타나는 가로 흩어짐. 원 반지름에 대한 비율")]
        [SerializeField, Range(0f, 1f)] private float _spawnSpread = 0.3f;
        [Tooltip("새 구슬이 나타날 때 옆으로 튀는 속도의 최댓값(캔버스 단위/초)")]
        [SerializeField, Min(0f)] private float _spawnSideSpeed = 120f;

        [Header("튀어 오름")]
        [Tooltip("점수를 셀 때 구슬이 위로 튀어 오르는 처음 속도(캔버스 단위/초)")]
        [SerializeField, Min(0f)] private float _hopSpeed = 720f;

        private readonly List<Body> _bodies = new List<Body>();
        // 구슬이 들어가는 원 선 안쪽의 반지름
        private float _radius = 300f;

        /// <summary>지금 계산 중인 구슬 수</summary>
        public int Count => _bodies.Count;

        void Update() => Step(Mathf.Min(Time.unscaledDeltaTime, MAX_FRAME));

        /// <summary>
        /// 구슬이 들어가는 원의 크기를 정한다. 겹이 바뀌어 원이 작아지면 밖에 있는 구슬은 다음 계산에서 안으로 밀려 들어온다.
        /// radius(원 선 안쪽의 반지름)를 사용하며, 원의 크기를 바꾼다.
        /// </summary>
        public void SetContainer(float radius) => _radius = Mathf.Max(1f, radius);

        /// <summary>
        /// 구슬 목록에 맞춰 계산 중인 구슬을 늘리고 줄인다. 같은 구슬은 그대로 이어 가고(번호가 같은 쪽을 먼저), 새 구슬은 원 위쪽에서 떨어지게 하고, 없어진 구슬은 지운다.
        /// cards(눈 속 구슬 전체)와 orbRadius(구슬 반지름)를 사용하며, 구슬 상태 목록을 cards와 같은 순서로 바꾼다.
        /// </summary>
        public void Sync(IReadOnlyList<OrbCard> cards, int count, float orbRadius)
        {
            var next = new List<Body>(count);
            var used = new bool[_bodies.Count];
            for (int k = 0; k < count; k++)
            {
                int found = -1;
                if (k < _bodies.Count && !used[k] && SameCard(_bodies[k].Card, cards[k])) found = k;
                for (int i = 0; found < 0 && i < _bodies.Count; i++)
                    if (!used[i] && SameCard(_bodies[i].Card, cards[k])) found = i;
                if (found >= 0)
                {
                    used[found] = true;
                    _bodies[found].Radius = orbRadius;
                    next.Add(_bodies[found]);
                }
                else
                {
                    next.Add(Spawn(cards[k], orbRadius));
                }
            }
            _bodies.Clear();
            _bodies.AddRange(next);
        }

        /// <summary>
        /// 구슬의 지금 위치를 알려 준다.
        /// index(구슬 번호)를 사용하며, 원 한가운데 기준 위치를 반환한다.
        /// </summary>
        public Vector2 PositionOf(int index) => _bodies[index].Position;

        /// <summary>
        /// 구슬 하나를 위로 튀어 오르게 한다. 올라간 구슬은 중력으로 다시 떨어진다.
        /// index(구슬 번호)를 사용하며, 그 구슬의 위쪽 속도를 바꾼다.
        /// </summary>
        public void Hop(int index)
        {
            if (index < 0 || index >= _bodies.Count) return;
            _bodies[index].Velocity = new Vector2(_bodies[index].Velocity.x, _hopSpeed);
        }

        /// <summary>
        /// 구슬을 모두 지운다. 새 겹을 시작할 때 쓴다.
        /// 입력값은 없으며, 계산 중인 구슬을 비운다.
        /// </summary>
        public void Clear() => _bodies.Clear();

        /// <summary>
        /// 구슬이 다 쌓일 때까지 한꺼번에 계산한다. 에디터에서 화면을 미리 그리거나 확인할 때 쓴다.
        /// seconds(계산할 시간)를 사용하며, 구슬 위치를 바꾼다.
        /// </summary>
        public void Settle(float seconds)
        {
            for (float t = 0f; t < seconds; t += MAX_STEP) Step(MAX_STEP);
        }

        /// <summary>
        /// 시간을 dt만큼 진행해 구슬을 움직인다. 너무 큰 시간은 작은 걸음으로 쪼갠다.
        /// dt(초)와 중력 설정을 사용하며, 모든 구슬의 위치와 속도를 바꾼다.
        /// </summary>
        private void Step(float dt)
        {
            if (_bodies.Count == 0) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / MAX_STEP));
            float h = dt / steps;
            for (int s = 0; s < steps; s++) Integrate(h);
        }

        /// <summary>
        /// 아주 짧은 시간 h만큼 중력으로 움직이고, 구슬끼리와 원 선의 충돌을 풀어 겹침을 없앤다.
        /// h(초)와 중력 설정을 사용하며, 모든 구슬의 위치와 속도를 바꾼다.
        /// </summary>
        private void Integrate(float h)
        {
            float damp = Mathf.Max(0f, 1f - _damping * h);
            foreach (Body b in _bodies)
            {
                b.Velocity += Vector2.down * (_gravity * h);
                b.Velocity *= damp;
                b.Position += b.Velocity * h;
            }
            bool[] touching = new bool[_bodies.Count];
            for (int it = 0; it < RELAX_ITERATIONS; it++)
            {
                for (int i = 0; i < _bodies.Count; i++)
                {
                    for (int j = i + 1; j < _bodies.Count; j++) CollideOrbs(_bodies[i], _bodies[j], it == 0, touching, i, j);
                    if (CollideWall(_bodies[i], it == 0)) touching[i] = true;
                }
            }
            // 쌓여서 거의 멈춘 구슬은 완전히 멈춘 것으로 본다. 중력이 매 걸음 더해 주는 속도는 충돌이 지워 준다.
            for (int i = 0; i < _bodies.Count; i++)
                if (touching[i] && _bodies[i].Velocity.sqrMagnitude < _restSpeed * _restSpeed) _bodies[i].Velocity = Vector2.zero;
        }

        /// <summary>
        /// 구슬 둘이 겹쳤으면 서로 밀어내고 부딪힌 방향의 속도를 튕긴다. 질량은 같다고 본다.
        /// a, b(구슬 둘), applyVelocity(속도도 바꾸는 첫 반복인지), touching(닿은 구슬 표시)과 그 번호 i, j를 사용하며, 위치와 속도, 닿음 표시를 바꾼다.
        /// </summary>
        private void CollideOrbs(Body a, Body b, bool applyVelocity, bool[] touching, int i, int j)
        {
            Vector2 d = b.Position - a.Position;
            float min = a.Radius + b.Radius;
            float sq = d.sqrMagnitude;
            if (sq >= min * min) return;
            float dist = Mathf.Sqrt(sq);
            // 한 점에 겹친 구슬은 임의의 방향으로 민다.
            Vector2 n = dist > 0.0001f ? d / dist : Vector2.up;
            float push = (min - dist) * 0.5f;
            a.Position -= n * push;
            b.Position += n * push;
            touching[i] = touching[j] = true;
            if (!applyVelocity) return;
            Vector2 rel = b.Velocity - a.Velocity;
            float vn = Vector2.Dot(rel, n);
            if (vn >= 0f) return;
            float impulse = -(1f + _orbBounce) * vn * 0.5f;
            a.Velocity -= n * impulse;
            b.Velocity += n * impulse;
            // 닿은 면을 따라 미끄러지는 속도를 조금 줄인다.
            Vector2 tangent = new Vector2(-n.y, n.x);
            float vt = Vector2.Dot(rel, tangent) * _friction * 0.5f;
            a.Velocity += tangent * vt;
            b.Velocity -= tangent * vt;
        }

        /// <summary>
        /// 구슬이 원 선 밖으로 나갔으면 안으로 밀어 넣고 부딪힌 방향의 속도를 튕긴다.
        /// body, applyVelocity(속도도 바꾸는 첫 반복인지)를 사용하며, 위치와 속도를 바꾸고 닿았으면 true를 반환한다.
        /// </summary>
        private bool CollideWall(Body body, bool applyVelocity)
        {
            float limit = Mathf.Max(0f, _radius - body.Radius);
            float dist = body.Position.magnitude;
            if (dist <= limit) return false;
            Vector2 n = body.Position / dist;
            body.Position = n * limit;
            if (!applyVelocity) return true;
            float vn = Vector2.Dot(body.Velocity, n);
            if (vn > 0f)
            {
                Vector2 tangent = new Vector2(-n.y, n.x);
                float vt = Vector2.Dot(body.Velocity, tangent) * (1f - _friction);
                body.Velocity = tangent * vt - n * (vn * _wallBounce);
            }
            return true;
        }

        /// <summary>
        /// 새 구슬 상태를 원 위쪽에서 만든다.
        /// card, radius와 떨어지는 자리 설정을 사용하며, 새 구슬 상태를 반환한다.
        /// </summary>
        private Body Spawn(OrbCard card, float radius)
        {
            float x = Random.Range(-_spawnSpread, _spawnSpread) * _radius;
            float y = _spawnHeight * _radius;
            // 원 밖에서 시작하지 않게 한다.
            Vector2 p = new Vector2(x, y);
            float limit = Mathf.Max(0f, _radius - radius);
            if (p.magnitude > limit) p = p.normalized * limit;
            return new Body
            {
                Card = card,
                Position = p,
                Velocity = new Vector2(Random.Range(-_spawnSideSpeed, _spawnSideSpeed), 0f),
                Radius = radius,
            };
        }

        /// <summary>
        /// 두 구슬이 같은 구슬(감정과 숫자가 같음)인지 비교한다.
        /// a, b를 사용하며, 같으면 true를 반환한다.
        /// </summary>
        private static bool SameCard(OrbCard a, OrbCard b) => a.Emotion == b.Emotion && a.Value == b.Value;
    }
}
