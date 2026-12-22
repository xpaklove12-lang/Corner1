using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 연출 편집기가 고친 줄의 효과 상자를 적용하기 전까지 담아 두는 숨은 사본. 저장하지 않고 SerializedObject로 그리기 위해서만 쓴다.
    /// </summary>
    public class FxDraft : ScriptableObject
    {
        [Header("효과")]
        [SerializeReference] private List<FxEffect> _effects = new List<FxEffect>();

        public List<FxEffect> Effects => _effects;
    }
}
