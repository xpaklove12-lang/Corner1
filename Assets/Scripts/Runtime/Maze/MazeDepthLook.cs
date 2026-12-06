using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 깊이 옵션을 켠 미로에서 깊이 하나의 모양이다. 벽 색, 바탕색, 벽에 감정 색이 드는 정도, 선 굵기, 깜빡임 간격을 정한다.
    /// </summary>
    [Serializable]
    public class MazeDepthLook
    {
        [Tooltip("이 깊이의 벽 색")]
        [SerializeField] private Color _wallColor = new Color(0.96f, 0.86f, 0.66f, 1f);
        [Tooltip("이 깊이의 눈 속 바탕색. 벽이 어두워질 때 섞는 색으로도 쓴다")]
        [SerializeField] private Color _backgroundColor = Color.black;
        [Tooltip("이 깊이의 벽에 상대의 핵심 감정 색(상대 데이터의 미로 색)이 드는 정도 (0~1). 0이면 위의 벽 색 그대로이고, 1이면 벽이 그 색이 된다. 안쪽 깊이일수록 크게 둔다")]
        [SerializeField, Range(0f, 1f)] private float _emotionAmount;
        [Tooltip("이 깊이의 벽 굵기 배율 (1이 기본)")]
        [SerializeField, Min(0.1f)] private float _wallWidthScale = 1f;
        [Tooltip("이 깊이에서 몇 초마다 깜빡이는지. 0이면 깜빡임 컴포넌트의 기본 간격을 쓴다")]
        [SerializeField, Min(0f)] private float _blinkSeconds;

        public Color WallColor => _wallColor;
        public Color BackgroundColor => _backgroundColor;
        public float EmotionAmount => _emotionAmount;
        public float WallWidthScale => _wallWidthScale;
        public float BlinkSeconds => _blinkSeconds;
    }
}
