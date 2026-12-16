using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대사 줄 하나에 붙인 연출. 줄의 원래 글과 그 줄에서 재생할 효과 목록이다.
    /// </summary>
    [Serializable]
    public class FxCue
    {
        [SerializeField] private string _line;
        [SerializeReference] private List<FxEffect> _effects = new List<FxEffect>();

        public string Line => _line;
        public List<FxEffect> Effects => _effects;

        /// <summary>
        /// 줄 글로 빈 연출을 만든다.
        /// line을 사용하며, _line을 정한다.
        /// </summary>
        public FxCue(string line)
        {
            _line = line;
        }
    }

    /// <summary>
    /// 연출 표. 대사 줄의 원래 글마다 붙인 효과 목록을 담는다. Resources/Fx/FxCues에 하나 두고 게임과 연출 편집기가 함께 읽는다.
    /// </summary>
    [CreateAssetMenu(fileName = "FxCues", menuName = "EyeMaze/연출 표")]
    public class FxCueTable : ScriptableObject
    {
        public const string RESOURCE_PATH = "Fx/FxCues";

        [Header("연출")]
        [SerializeField] private List<FxCue> _cues = new List<FxCue>();

        public IReadOnlyList<FxCue> Cues => _cues;

        /// <summary>
        /// 줄 글에 붙은 연출을 찾는다. 앞뒤 공백은 보지 않는다.
        /// line을 사용하며, 찾으면 그 연출을, 없으면 null을 반환한다.
        /// </summary>
        public FxCue Find(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;
            string key = line.Trim();
            foreach (FxCue cue in _cues)
            {
                if (cue != null && cue.Line == key) return cue;
            }
            return null;
        }

        /// <summary>
        /// 줄 글에 붙은 효과 수를 센다.
        /// line을 사용하며, 효과 수를 반환한다.
        /// </summary>
        public int CountFor(string line)
        {
            FxCue cue = Find(line);
            return cue != null ? cue.Effects.Count : 0;
        }

        /// <summary>
        /// 줄 글의 효과 목록을 넘겨받은 효과들의 복사본으로 바꾼다. 효과가 없으면 그 줄의 연출을 지운다.
        /// line과 effects를 사용하며, _cues를 바꾼다.
        /// </summary>
        public void SetEffects(string line, IReadOnlyList<FxEffect> effects)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            string key = line.Trim();
            FxCue cue = Find(key);
            if (effects == null || effects.Count == 0)
            {
                if (cue != null) _cues.Remove(cue);
                return;
            }
            if (cue == null)
            {
                cue = new FxCue(key);
                _cues.Add(cue);
            }
            cue.Effects.Clear();
            foreach (FxEffect effect in effects)
            {
                if (effect != null) cue.Effects.Add(effect.Clone());
            }
        }
    }
}
