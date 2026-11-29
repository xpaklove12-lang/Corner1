using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 무대에 잠깐씩 나타나는 진심 조각. 흰 마름모 선으로 그리고, 오래 두면 깜빡이다 사라진다.
    /// 그림은 Play 중에 만들어 재사용하며 씬에는 저장되지 않는다. 좌표는 이 오브젝트 기준 로컬이다.
    /// </summary>
    public class ShardField : MonoBehaviour
    {
        private const int SHARD_SORTING_ORDER = 9;

        /// <summary>조각 하나의 자리, 남은 시간, 그림.</summary>
        private class Shard
        {
            public bool Active;
            public Vector2 Position;
            public float Life;
            public LineRenderer Line;
        }

        [Header("연결")]
        [SerializeField] private Material _material;

        [Header("조각")]
        [SerializeField] private Color _color = new Color(0.75f, 0.88f, 1f, 1f);
        [Tooltip("마름모의 반 크기")]
        [SerializeField] private float _size = 0.16f;
        [SerializeField] private float _lineWidth = 0.035f;
        [Tooltip("조각이 남아 있는 시간(초)")]
        [SerializeField] private float _lifeTime = 6f;
        [Tooltip("사라지기 전 깜빡이는 시간(초)")]
        [SerializeField] private float _fadeWarnTime = 1.5f;
        [Tooltip("숨 쉬듯 커졌다 작아지는 빠르기")]
        [SerializeField] private float _pulseSpeed = 5f;
        [Tooltip("주울 수 있는 거리(조각 가운데에서)")]
        [SerializeField] private float _pickRadius = 0.22f;

        private readonly List<Shard> _shards = new List<Shard>();

        public int ActiveCount => _shards.FindAll(s => s.Active).Count;

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (Shard shard in _shards)
            {
                if (!shard.Active) continue;
                shard.Life -= dt;
                if (shard.Life <= 0f) { Hide(shard); continue; }
                Draw(shard);
            }
        }

        /// <summary>
        /// 조각 하나를 position에 놓는다.
        /// position(로컬)과 _lifeTime을 사용하며, 쉬고 있는 조각을 꺼내거나 새로 만든다.
        /// </summary>
        public void Spawn(Vector2 position)
        {
            Shard shard = _shards.Find(s => !s.Active);
            if (shard == null)
            {
                shard = new Shard { Line = CreateLine() };
                _shards.Add(shard);
            }
            shard.Active = true;
            shard.Position = position;
            shard.Life = _lifeTime;
            Draw(shard);
        }

        /// <summary>
        /// position에서 extraRadius 안에 있는 조각을 모두 줍는다.
        /// position(로컬), extraRadius와 _pickRadius를 사용하며, 주운 조각을 숨기고 그 수를 반환한다.
        /// </summary>
        public int Collect(Vector2 position, float extraRadius)
        {
            float reach = _pickRadius + extraRadius;
            int count = 0;
            foreach (Shard shard in _shards)
            {
                if (!shard.Active || (shard.Position - position).sqrMagnitude > reach * reach) continue;
                Hide(shard);
                count++;
            }
            return count;
        }

        /// <summary>
        /// 모든 조각을 거둔다.
        /// 입력값은 없으며, 모든 조각의 상태와 표시를 바꾼다.
        /// </summary>
        public void ClearAll()
        {
            foreach (Shard shard in _shards) Hide(shard);
        }

        /// <summary>
        /// 조각을 숨 쉬듯 크기를 바꾸며 마름모로 그리고, 사라지기 직전에는 깜빡인다.
        /// shard와 조각 설정을 사용하며, 선의 점, 굵기, 색, 표시를 바꾼다.
        /// </summary>
        private void Draw(Shard shard)
        {
            float size = _size * (1f + 0.15f * Mathf.Sin(Time.time * _pulseSpeed));
            Vector3 p = shard.Position;
            Shapes.SetPoints(shard.Line, new[] { p + Vector3.up * size, p + Vector3.right * size * 0.7f, p + Vector3.down * size, p + Vector3.left * size * 0.7f }, true);
            shard.Line.widthMultiplier = _lineWidth;
            Shapes.SetColor(shard.Line, _color);
            bool fading = shard.Life < _fadeWarnTime;
            shard.Line.enabled = !fading || Mathf.FloorToInt(shard.Life * 10f) % 2 == 0;
        }

        /// <summary>
        /// 조각 하나를 쉬게 하고 숨긴다.
        /// shard를 사용하며, 상태와 선의 표시를 바꾼다.
        /// </summary>
        private static void Hide(Shard shard)
        {
            shard.Active = false;
            shard.Line.enabled = false;
        }

        /// <summary>
        /// 이 오브젝트 아래에 조각 선 하나를 만든다.
        /// _material을 사용하며, 만든 LineRenderer를 반환한다.
        /// </summary>
        private LineRenderer CreateLine()
        {
            var go = new GameObject("진심 조각");
            go.transform.SetParent(transform, false);
            LineRenderer line = Shapes.Ensure(go, _material, 0);
            line.sortingOrder = SHARD_SORTING_ORDER;
            line.enabled = false;
            return line;
        }
    }
}
