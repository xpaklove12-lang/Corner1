using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>빛과 렌즈, 표적의 색. 발사점에서 나온 빛은 흰색이다.</summary>
    internal enum IrisColor { White, Yellow, Blue, Red }

    /// <summary>고리와 함께 도는 색깔 렌즈 하나. 지나는 빛의 색만 바꾼다.</summary>
    [Serializable]
    internal sealed class IrisLens
    {
        [Tooltip("렌즈가 놓인 고리. 바깥부터 0으로 센다.")]
        [SerializeField, Min(0)] private int _ring;
        [Tooltip("고리 기준의 칸")]
        [SerializeField, Min(0)] private int _sector;
        [Tooltip("빛을 물들이는 색. 반반 렌즈에서는 눈 가운데 쪽 반의 색이다.")]
        [SerializeField] private IrisColor _color = IrisColor.Yellow;
        [Tooltip("반반 렌즈에서 바깥쪽 반의 색. 빛은 나가는 쪽 반의 색으로 물든다. White면 한 가지 색 렌즈다. 가장 바깥 고리에서는 빛이 나가기만 하므로 쓰지 않는다.")]
        [SerializeField] private IrisColor _outer;

        internal int Ring => _ring;
        internal int Sector => _sector;
        /// <summary>눈 가운데 쪽의 색. 반반 렌즈가 아니면 렌즈 전체의 색이다.</summary>
        internal IrisColor Color => _color;
        /// <summary>반반 렌즈에서 바깥쪽 반의 색. 반반 렌즈가 아니면 White다.</summary>
        internal IrisColor Outer => _outer;

        /// <summary>렌즈를 지난 빛의 색을 반환한다. outward는 빛이 눈 바깥쪽으로 나가며 지났는지다.</summary>
        internal IrisColor Dye(bool outward) => _outer != IrisColor.White && outward ? _outer : _color;
    }

    /// <summary>한 가지 색으로 이어지는 빛의 한 토막</summary>
    internal readonly struct IrisBeamPiece
    {
        internal Vector2 From { get; }
        internal Vector2 To { get; }
        internal IrisColor Color { get; }
        /// <summary>이 빛이 맞는 표적을 켰는지</summary>
        internal bool Connected { get; }

        /// <summary>양 끝 from과 to, 색 color, 표적을 켰는지 connected를 담은 토막을 만든다.</summary>
        internal IrisBeamPiece(Vector2 from, Vector2 to, IrisColor color, bool connected = false)
        {
            From = from;
            To = to;
            Color = color;
            Connected = connected;
        }
    }

    /// <summary>렌즈 화면과 편집 창이 함께 쓰는 화면 색</summary>
    internal static class IrisHue
    {
        private static readonly Color White = new Color(1f, 0.97f, 0.9f);
        private static readonly Color Yellow = new Color(1f, 0.8f, 0.16f);
        private static readonly Color Blue = new Color(0.27f, 0.5f, 1f);
        private static readonly Color Red = new Color(1f, 0.24f, 0.2f);

        /// <summary>빛과 렌즈, 표적의 색 color에 맞는 화면 색을 반환한다.</summary>
        internal static Color Of(IrisColor color) => color switch
        {
            IrisColor.Yellow => Yellow,
            IrisColor.Blue => Blue,
            IrisColor.Red => Red,
            _ => White
        };
    }
}
