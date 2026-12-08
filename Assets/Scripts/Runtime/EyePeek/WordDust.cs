using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 글을 작은 가루 조각으로 흩어 사라지게 그리는 UI 그래픽.
    /// 조각들을 한 메시에 사각형으로 그리며, 마스크 안에 두면 마스크 모양대로 잘린다.
    /// </summary>
    public class WordDust : MaskableGraphic
    {
        /// <summary>
        /// 가루 조각 하나. Age가 0보다 작으면 아직 나오기 전이다.
        /// </summary>
        private struct Grain
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Age;
            public float Lifetime;
            public float Size;
            public float Rise;
            public Color Color;
        }

        [Header("가루 양")]
        [Tooltip("글자 하나에서 나오는 가루 조각 수")]
        [SerializeField, Min(1)] private int _grainsPerChar = 16;
        [Tooltip("한꺼번에 그릴 수 있는 가루 조각 수")]
        [SerializeField, Min(1)] private int _maxGrains = 1200;

        [Header("흩어짐")]
        [Tooltip("누른 자리에서 글자가 부서져 나가는 속도 (글자 높이/초)")]
        [SerializeField, Min(0.01f)] private float _waveSpeed = 18f;
        [Tooltip("가루가 남아 있는 최소, 최대 시간(초)")]
        [SerializeField] private Vector2 _lifetimeRange = new Vector2(0.7f, 1.6f);
        [Tooltip("가루가 사방으로 튀는 최소, 최대 속도 (글자 높이/초)")]
        [SerializeField] private Vector2 _spreadRange = new Vector2(0.3f, 1.6f);
        [Tooltip("가루가 위로 떠오르는 가속 (글자 높이/초²)")]
        [SerializeField] private float _rise = 0.8f;
        [Tooltip("글이 흐르던 속도를 가루가 이어받는 비율")]
        [SerializeField, Range(0f, 1f)] private float _carry = 0.6f;
        [Tooltip("1초 동안 남는 속도 비율. 작을수록 빨리 멈춘다")]
        [SerializeField, Range(0f, 1f)] private float _drag = 0.35f;

        [Header("모양")]
        [Tooltip("가루 조각 크기 최소, 최대 (글자 높이에 대한 비율)")]
        [SerializeField] private Vector2 _sizeRange = new Vector2(0.05f, 0.13f);
        [Tooltip("사라질 때까지 줄어드는 크기 비율")]
        [SerializeField, Range(0f, 1f)] private float _endSize = 0.3f;

        private Grain[] _grains;
        private int _count;

        /// <summary>글자가 부서져 나가는 속도 (글자 높이/초)</summary>
        public float WaveSpeed => _waveSpeed;

        protected override void Awake()
        {
            base.Awake();
            _grains = new Grain[_maxGrains];
        }

        void Update()
        {
            if (_count == 0) return;
            Step(Time.deltaTime);
            SetVerticesDirty();
        }

        /// <summary>
        /// 글 칸의 보이는 글자마다 가루 조각을 만든다. 누른 자리에서 먼 글자일수록 늦게 나온다.
        /// label(지금 글과 글자 자리), originX(누른 자리, 글 칸 기준 가로 좌표), velocity(글이 흐르던 속도, 이 그래픽 기준 단위/초)를 사용하며,
        /// _grains와 _count를 바꾼다. 조각이 가득 차면 남은 조각은 만들지 않는다.
        /// </summary>
        public void Burst(TMP_Text label, float originX, Vector2 velocity)
        {
            TMP_TextInfo info = label.textInfo;
            float charHeight = label.fontSize;
            float waveUnits = _waveSpeed * charHeight;
            Color baseColor = label.color;
            baseColor.a = label.alpha;

            for (int c = 0; c < info.characterCount; c++)
            {
                TMP_CharacterInfo ch = info.characterInfo[c];
                if (!ch.isVisible) continue;

                for (int g = 0; g < _grainsPerChar; g++)
                {
                    if (_count >= _grains.Length) return;

                    Vector2 local = new Vector2(
                        Random.Range(ch.bottomLeft.x, ch.topRight.x),
                        Random.Range(ch.bottomLeft.y, ch.topRight.y));
                    float delay = Mathf.Abs(local.x - originX) / waveUnits;
                    Vector2 here = rectTransform.InverseTransformPoint(label.rectTransform.TransformPoint(local));

                    // 나오기 전에도 글은 흐르므로, 나오는 순간의 자리로 옮겨 둔다.
                    Vector2 spread = Random.insideUnitCircle.normalized * Random.Range(_spreadRange.x, _spreadRange.y) * charHeight;
                    _grains[_count++] = new Grain
                    {
                        Position = here + velocity * delay,
                        Velocity = velocity * _carry + spread,
                        Age = -delay,
                        Lifetime = Random.Range(_lifetimeRange.x, _lifetimeRange.y),
                        Size = Random.Range(_sizeRange.x, _sizeRange.y) * charHeight,
                        Rise = _rise * charHeight,
                        Color = baseColor,
                    };
                }
            }
            SetVerticesDirty();
        }

        /// <summary>
        /// 가루 조각들을 dt만큼 움직이고 수명이 다한 조각을 지운다.
        /// dt와 _drag, 조각마다 정한 떠오름을 사용하며, _grains와 _count를 바꾼다.
        /// </summary>
        private void Step(float dt)
        {
            float keep = Mathf.Pow(_drag, dt);
            int i = 0;
            while (i < _count)
            {
                ref Grain grain = ref _grains[i];
                grain.Age += dt;
                if (grain.Age >= grain.Lifetime)
                {
                    // 마지막 조각을 이 자리로 옮겨 배열을 촘촘히 둔다.
                    _grains[i] = _grains[--_count];
                    continue;
                }
                if (grain.Age >= 0f)
                {
                    grain.Velocity = grain.Velocity * keep + Vector2.up * grain.Rise * dt;
                    grain.Position += grain.Velocity * dt;
                }
                i++;
            }
        }

        /// <summary>
        /// 나와 있는 가루 조각마다 사각형 하나를 그린다.
        /// _grains, _count, _endSize를 사용하며, vh에 정점과 삼각형을 채운다.
        /// </summary>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i < _count; i++)
            {
                Grain grain = _grains[i];
                if (grain.Age < 0f) continue;

                float t = grain.Age / grain.Lifetime;
                float half = grain.Size * Mathf.Lerp(1f, _endSize, t) * 0.5f;
                Color tint = grain.Color * color;
                tint.a *= (1f - t) * (1f - t);

                int start = vh.currentVertCount;
                Vector2 p = grain.Position;
                vh.AddVert(new Vector3(p.x - half, p.y - half), tint, Vector2.zero);
                vh.AddVert(new Vector3(p.x - half, p.y + half), tint, Vector2.up);
                vh.AddVert(new Vector3(p.x + half, p.y + half), tint, Vector2.one);
                vh.AddVert(new Vector3(p.x + half, p.y - half), tint, Vector2.right);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start + 2, start + 3, start);
            }
        }
    }
}
