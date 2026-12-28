using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>얼굴을 가로로 나눈 칸마다 고른 부위 그림을 끼워 한 얼굴로 보인다. 몽타주와 수배자의 얼굴이 함께 쓴다.</summary>
    public sealed class WantedFace : MonoBehaviour
    {
        [Header("얼굴")]
        [Tooltip("수배 자료에 적힌 부위 순서대로 놓은 칸")]
        [SerializeField] private RawImage[] _strips;

        /// <summary>수배 자료 list의 그림에서 부위마다 parts에 적힌 번호의 자리를 골라 칸에 보인다.</summary>
        internal void Show(WantedList list, IReadOnlyList<int> parts)
        {
            for (int i = 0; i < _strips.Length; i++)
            {
                _strips[i].texture = list.PartSheet;
                _strips[i].uvRect = list.PartArea(i, parts[i]);
            }
        }
    }
}
