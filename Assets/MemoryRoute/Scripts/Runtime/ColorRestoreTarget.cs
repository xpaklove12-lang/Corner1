using System;

using UnityEngine;
using UnityEngine.UI;

namespace MemoryRoute
{
    /// <summary>
    /// 기억 완성 때 색을 되찾는 그래픽 하나와 그 그래픽의 따뜻한 색.
    /// 시작 색은 씬에 저장된 그래픽의 현재 색(회색)이다.
    /// </summary>
    [Serializable]
    public class ColorRestoreTarget
    {
        [Header("대상")]
        [SerializeField] private Graphic _graphic;
        [SerializeField] private Color _warmColor = Color.white;

        public Graphic Graphic => _graphic;
        public Color WarmColor => _warmColor;
    }
}
