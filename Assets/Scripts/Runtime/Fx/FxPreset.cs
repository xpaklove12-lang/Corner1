using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 이름 붙여 저장한 효과 묶음. 연출 편집기에서 다른 대사 줄에 이 효과들을 한 번에 입힌다.
    /// </summary>
    [CreateAssetMenu(fileName = "FxPreset", menuName = "EyeMaze/연출 묶음")]
    public class FxPreset : ScriptableObject
    {
        [Header("효과")]
        [SerializeReference] private List<FxEffect> _effects = new List<FxEffect>();

        public IReadOnlyList<FxEffect> Effects => _effects;

        /// <summary>
        /// 묶음의 효과를 넘겨받은 효과들의 복사본으로 바꾼다.
        /// effects를 사용하며, _effects를 바꾼다.
        /// </summary>
        public void SetEffects(IReadOnlyList<FxEffect> effects)
        {
            _effects.Clear();
            foreach (FxEffect effect in effects)
            {
                if (effect != null) _effects.Add(effect.Clone());
            }
        }
    }
}
