using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>어두운 사진의 스캔 결과와 수배 전단에 실린 사람들을 담고, 남긴 사람이 맞는지 판정한다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/수배 전단", fileName = "WantedList")]
    public sealed class WantedList : ScriptableObject
    {
        /// <summary>스캔이 읽는 얼굴 특징 하나와 전단에 적는 값</summary>
        [Serializable]
        internal sealed class Feature
        {
            [Tooltip("스캔 결과에 나오는 글. 좌우는 사진에 보이는 대로 적는다")]
            [SerializeField] private LocalizedString _scan;
            [Tooltip("이 특징이 다른 사람을 남기고 보고했을 때의 답. 믿을 수 없는 특징이면 그 특징으로 사람을 지웠을 때의 답")]
            [SerializeField] private LocalizedString _hint;
            [Tooltip("스캔이 잘못 읽어 근거로 쓸 수 없는 특징")]
            [SerializeField] private bool _doubtful;
            [Tooltip("스캔 결과와 같은 값의 번호. 전단에 적는 값의 순서로 센다")]
            [SerializeField, Min(0)] private int _answer;
            [Tooltip("전단에 적는 값. 좌우는 본인 기준으로 적는다. 비우면 전단에 나오지 않는다")]
            [SerializeField] private LocalizedString[] _options;

            internal LocalizedString Scan => _scan;
            internal LocalizedString Hint => _hint;
            internal bool Doubtful => _doubtful;
            internal int Answer => _answer;
            internal LocalizedString[] Options => _options;
        }

        /// <summary>전단에 실린 사람 하나</summary>
        [Serializable]
        internal sealed class Suspect
        {
            [SerializeField] private LocalizedString _name;
            [SerializeField] private LocalizedString _charge;
            [SerializeField, Min(0)] private int _age;
            [Tooltip("특징 순서대로 적은 값의 번호")]
            [SerializeField] private int[] _traits;

            internal LocalizedString Name => _name;
            internal LocalizedString Charge => _charge;
            internal int Age => _age;
            internal int[] Traits => _traits;
        }

        [Header("어두운 사진")]
        [SerializeField] private Texture2D _photo;
        [Tooltip("스캔 결과에 나오는 순서. 전단에 적는 특징을 앞에 둔다")]
        [SerializeField] private Feature[] _features = new Feature[0];

        [Header("수배 전단")]
        [Tooltip("전단에 실리는 순서")]
        [SerializeField] private Suspect[] _suspects = new Suspect[0];

        [Header("보고에 대한 답")]
        [Tooltip("맞는 사람 가운데 일부만 남겼을 때")]
        [SerializeField] private LocalizedString _single;
        [Tooltip("맞는 사람을 모두 지웠을 때")]
        [SerializeField] private LocalizedString _missed;
        [Tooltip("맞는 사람만 모두 남겼을 때")]
        [SerializeField] private LocalizedString _solved;

        internal Texture2D Photo => _photo;
        internal Feature[] Features => _features;
        internal Suspect[] Suspects => _suspects;

        /// <summary>전단 번호 suspect의 특징을 한 줄에 하나씩 현재 언어로 적어 반환한다.</summary>
        internal string TraitsOf(int suspect) => string.Join("\n",
            _suspects[suspect].Traits.Select((value, feature) => _features[feature].Options[value].GetLocalizedString()));

        /// <summary>남긴 사람들의 번호 left를 스캔 결과와 견주어 답을 반환한다. 맞는 사람만 모두 남겼으면 solved를 참으로 바꾼다.</summary>
        internal LocalizedString Judge(IReadOnlyList<int> left, out bool solved)
        {
            List<int> matching = Enumerable.Range(0, _suspects.Length).Where(MatchesScan).ToList();
            solved = left.Count == matching.Count && left.All(matching.Contains);
            if (solved) return _solved;
            if (!left.Any(matching.Contains)) return _missed;
            for (int i = 0; i < _features.Length; i++)
                if (IsClue(i) && !left.All(suspect => Fits(suspect, i))) return _features[i].Hint;
            // 맞는 사람의 일부만 남았다. 믿을 수 없는 특징까지 따랐으면 그 특징을 되묻는다.
            for (int i = 0; i < _features.Length; i++)
                if (_features[i].Doubtful && left.All(suspect => Fits(suspect, i))) return _features[i].Hint;
            return _single;
        }

        /// <summary>특징 번호 feature가 전단과 견줄 수 있는 믿을 만한 단서이면 참을 반환한다.</summary>
        private bool IsClue(int feature) => !_features[feature].Doubtful && _features[feature].Options.Length > 0;

        /// <summary>전단 번호 suspect의 특징 feature가 스캔 결과와 같으면 참을 반환한다.</summary>
        private bool Fits(int suspect, int feature) => _suspects[suspect].Traits[feature] == _features[feature].Answer;

        /// <summary>전단 번호 suspect가 믿을 만한 스캔 결과에 모두 맞으면 참을 반환한다.</summary>
        private bool MatchesScan(int suspect)
        {
            for (int i = 0; i < _features.Length; i++)
                if (IsClue(i) && !Fits(suspect, i)) return false;
            return true;
        }
    }
}
