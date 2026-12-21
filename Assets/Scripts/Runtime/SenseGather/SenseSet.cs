using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 감각 조각이 담은 감각의 종류. 판독기 단계가 오를수록 쓸 수 있는 감각이 늘어난다.
    /// </summary>
    public enum Sense { Smell, Warmth, Touch, Sound, Sight }

    /// <summary>
    /// 감각 조각 하나. 무슨 감각인지와 그 감각을 적은 글이다.
    /// </summary>
    [Serializable]
    public class SensePiece
    {
        [SerializeField] private Sense _sense;
        [SerializeField, SceneText] private string _text;

        public Sense Sense => _sense;
        public string Text => _text;
    }

    /// <summary>
    /// 같은 순간의 감각 조각들. 다 모으면 상황 하나가 드러난다. 한 상황 안의 조각은 감각이 서로 달라야 한다.
    /// </summary>
    [Serializable]
    public class SenseSituation
    {
        [SerializeField] private SensePiece[] _pieces = new SensePiece[0];

        public SensePiece[] Pieces => _pieces;
    }

    /// <summary>
    /// 기계눈 하나에서 모으는 감각 조각들. 상황의 순서는 그 눈의 조각 플래그 순서와 같다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/감각 모으기", fileName = "SenseSet")]
    public class SenseSet : ScriptableObject
    {
        [Tooltip("이 눈의 상황들. 위에서부터 그 눈의 조각 플래그와 짝이다")]
        [SerializeField] private SenseSituation[] _situations = new SenseSituation[0];

        public SenseSituation[] Situations => _situations;

        void OnValidate()
        {
            for (int s = 0; s < _situations.Length; s++)
            {
                SensePiece[] pieces = _situations[s].Pieces;
                for (int i = 0; i < pieces.Length; i++)
                    for (int j = i + 1; j < pieces.Length; j++)
                        if (pieces[i].Sense == pieces[j].Sense) Debug.LogWarning($"{name}: {s + 1}번 상황에 {pieces[i].Sense} 감각이 둘 있다. 한 상황의 감각은 서로 달라야 모을 수 있다.", this);
            }
        }
    }
}
