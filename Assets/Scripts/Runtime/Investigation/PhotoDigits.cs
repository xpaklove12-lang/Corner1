using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>사진을 본 곳부터 0과 1로 바꿔 흩어지게 한다. 시간을 거꾸로 넘기면 흩어진 숫자가 모여 사진이 된다.</summary>
    [Serializable]
    internal sealed class PhotoDigits
    {
        private const int MAX_SPOTS = 3;
        private const float UNTOUCHED = -9f;
        private static readonly int Digits = Shader.PropertyToID("_Digits");
        private static readonly int Spots = Shader.PropertyToID("_Spots");
        private static readonly int Heat = Shader.PropertyToID("_Heat");

        [Tooltip("본 곳에서 0과 1이 번져 사진을 덮는 시간(초)")]
        [SerializeField, Min(.01f)] private float _spreadSeconds = .6f;
        [Tooltip("본 곳마다 번지기 시작하는 시각의 차이(초)")]
        [SerializeField, Min(0f)] private float _stagger = .08f;
        [Tooltip("나머지가 어두워지고 본 곳의 숫자만 남아 머무는 시간(초)")]
        [SerializeField, Min(0f)] private float _holdSeconds = .3f;
        [Tooltip("남은 숫자가 흩어져 사라지는 시간(초)")]
        [SerializeField, Min(.01f)] private float _sinkSeconds = .35f;
        private readonly Vector4[] _spots = new Vector4[MAX_SPOTS];

        // 지금 사진에서 숫자가 번지기 시작할 곳의 수
        private int _count;

        /// <summary>숫자가 사진을 다 덮는 때(초)</summary>
        internal float CoveredAt => _spreadSeconds;
        /// <summary>남은 숫자가 흩어지기 시작하는 때(초)</summary>
        internal float SinkAt => _spreadSeconds + _holdSeconds;
        /// <summary>사진이 숫자가 되어 다 사라지기까지의 시간(초)</summary>
        internal float Seconds => SinkAt + _sinkSeconds;

        /// <summary>
        /// 시선이 차례로 머문 looks의 중심을 숫자가 번질 곳으로 삼는다. 볼 곳을 정하지 않은 사진이면 보이는 자리의 한가운데 center 한 곳만 쓴다.
        /// 찾은 자리와 수를 저장하고 모두 아직 번지지 않은 상태로 둔다.
        /// </summary>
        internal void Find(CaseDay.Look[] looks, Vector2 center)
        {
            for (int i = 0; i < MAX_SPOTS; i++) _spots[i] = new Vector4(center.x, center.y, UNTOUCHED, 0f);
            _count = 0;
            foreach (CaseDay.Look look in looks)
            {
                // 물러나며 전체를 보는 단계는 한 곳을 가리키지 않으므로 뺀다.
                if (look.PullSeconds > 0f || _count == MAX_SPOTS) continue;
                _spots[_count++] = new Vector4(look.Center.x, look.Center.y, UNTOUCHED, 0f);
            }
            _count = Mathf.Max(1, _count);
        }

        /// <summary>
        /// 숫자로 바뀌기 시작한 뒤 seconds초가 지난 모습을 사진의 재질 material에 넘긴다. 본 곳마다 숫자가 번져 다 덮이면 나머지가 먼저 어두워지고 본 곳의 숫자만 남았다가 흩어진다.
        /// </summary>
        internal void Show(Material material, float seconds)
        {
            float rest = 1f - Rise(_spreadSeconds * .75f, _spreadSeconds + _holdSeconds * .8f, seconds);
            float glow = 1f - Rise(SinkAt, SinkAt + _sinkSeconds * .95f, seconds);
            for (int i = 0; i < _count; i++)
            {
                float progress = Mathf.Clamp((seconds - i * _stagger) / _spreadSeconds, 0f, 1.2f);
                _spots[i].z = progress > 0f ? 1.45f * Mathf.Pow(progress, 1.5f) : UNTOUCHED;
                _spots[i].w = glow;
            }
            float sunk = Rise(SinkAt, Seconds, seconds);
            material.SetVectorArray(Spots, _spots);
            material.SetFloat(Heat, .85f * (1f - Rise(_spreadSeconds * .7f, _spreadSeconds * 1.1f, seconds)));
            // 밝기가 고르게 바뀌어 보이도록 불투명도를 선형 색 공간에 맞춘다.
            material.SetVector(Digits, new Vector4(1f, Time.unscaledTime, 1f - Mathf.GammaToLinearSpace(1f - sunk), rest));
        }

        /// <summary>재질 material이 숫자 없이 사진만 그리게 한다.</summary>
        internal static void Clear(Material material) => material.SetVector(Digits, Vector4.zero);

        /// <summary>time이 from에서 to로 가는 동안 0에서 1로 부드럽게 오르는 값을 반환한다.</summary>
        internal static float Rise(float from, float to, float time) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, time));
    }
}
