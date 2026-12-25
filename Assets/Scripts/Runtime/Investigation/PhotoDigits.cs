using UnityEngine;

namespace EyeMaze
{
    /// <summary>광경에서 본 곳마다 0과 1이 번진 정도와, 사진 창에서 어긋난 줄이 맞물린 정도를 사진 재질에 넘긴다.</summary>
    internal sealed class PhotoDigits
    {
        private const int MAX_SPOTS = 3;
        private const float UNTOUCHED = -9f;
        private static readonly int Digits = Shader.PropertyToID("_Digits");
        private static readonly int Spots = Shader.PropertyToID("_Spots");
        private static readonly int Heat = Shader.PropertyToID("_Heat");
        private static readonly int Slide = Shader.PropertyToID("_Slide");
        private static readonly int Snap = Shader.PropertyToID("_Snap");

        private readonly Vector4[] _spots = new Vector4[MAX_SPOTS];

        /// <summary>지금 사진에서 숫자가 번지기 시작할 곳의 수</summary>
        internal int Count { get; private set; }

        /// <summary>
        /// 시선이 차례로 머문 looks의 중심을 숫자가 번질 곳으로 삼는다. 볼 곳을 정하지 않은 사진이면 보이는 자리의 한가운데 center 한 곳만 쓴다.
        /// 찾은 자리와 수를 저장하고 모두 아직 번지지 않은 상태로 둔다.
        /// </summary>
        internal void Find(CaseDay.Look[] looks, Vector2 center)
        {
            for (int i = 0; i < MAX_SPOTS; i++) _spots[i] = new Vector4(center.x, center.y, UNTOUCHED, 0f);
            Count = 0;
            foreach (CaseDay.Look look in looks)
            {
                // 물러나며 전체를 보는 단계는 한 곳을 가리키지 않으므로 뺀다.
                if (look.PullSeconds > 0f || Count == MAX_SPOTS) continue;
                _spots[Count++] = new Vector4(look.Center.x, look.Center.y, UNTOUCHED, 0f);
            }
            Count = Mathf.Max(1, Count);
        }

        /// <summary>
        /// index번째 곳에서 번진 거리 reach와 그 둘레의 숫자가 빛나는 정도 glow를 저장한다.
        /// 거리는 보이는 사진의 높이에 대한 비율이고 glow는 0에서 1이다.
        /// </summary>
        internal void Set(int index, float reach, float glow)
        {
            _spots[index].z = reach;
            _spots[index].w = glow;
        }

        /// <summary>
        /// 저장한 값을 광경의 재질 material에 넘겨 번진 곳을 숫자로 그리게 한다.
        /// rest는 본 곳에서 먼 숫자의 밝기, heat는 번지는 가장자리의 밝기, sink는 전체가 어둠에 잠긴 정도다.
        /// </summary>
        internal void Spread(Material material, float rest, float heat, float sink)
        {
            material.SetVectorArray(Spots, _spots);
            material.SetFloat(Heat, heat);
            material.SetVector(Digits, new Vector4(1f, Time.unscaledTime, sink, rest));
        }

        /// <summary>
        /// 사진 창의 재질 material이 옆으로 어긋난 숫자 줄을 제자리로 밀어 넣으며 사진으로 바꾸게 한다.
        /// seconds는 드러난 뒤 지난 시간, locks는 첫 줄과 마지막 줄이 맞물리는 때, snap은 줄이 달리기 시작하는 때와 맞물린 뒤 번쩍임이 가라앉는 시간, strength는 어긋난 폭과 번쩍임의 세기, bright는 숫자의 밝기다.
        /// </summary>
        internal static void Align(Material material, float seconds, Vector2 locks, Vector2 snap, float strength, float bright)
        {
            material.SetVector(Slide, new Vector4(seconds, strength, locks.x, locks.y));
            material.SetVector(Snap, snap);
            material.SetVector(Digits, new Vector4(2f, Time.unscaledTime, 0f, bright));
        }

        /// <summary>재질 material이 숫자 없이 사진만 그리게 한다.</summary>
        internal static void Clear(Material material) => material.SetVector(Digits, Vector4.zero);

        /// <summary>time이 from에서 to로 가는 동안 0에서 1로 부드럽게 오르는 값을 반환한다.</summary>
        internal static float Rise(float from, float to, float time) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, time));
    }
}
