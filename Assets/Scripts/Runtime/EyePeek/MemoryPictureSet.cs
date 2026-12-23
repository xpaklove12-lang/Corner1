using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 조각마다 글 대신 보여 줄 기억 그림의 목록. 목록에 없는 조각은 글로 나온다.
    /// </summary>
    [CreateAssetMenu(menuName = "EyeMaze/기억 그림", fileName = "MemoryPictures")]
    public class MemoryPictureSet : ScriptableObject
    {
        /// <summary>
        /// 조각 하나의 기억 그림.
        /// </summary>
        [Serializable]
        public class Entry
        {
            [Tooltip("Flags.csv의 조각 플래그")]
            [SerializeField] private string _flag;
            [Tooltip("눈 안에 펼치는 그림. 정사각형 칸을 가로로 이어 놓으면 차례로 바뀌며 움직인다")]
            [SerializeField] private Texture2D _frames;
            [Tooltip("판독기의 모은 단서에 남는 작은 그림")]
            [SerializeField] private Texture2D _small;

            public string Flag => _flag;
            public Texture2D Frames => _frames;
            public Texture2D Small => _small;
        }

        [Header("그림")]
        [SerializeField] private Entry[] _entries = new Entry[0];

        /// <summary>
        /// 조각의 기억 그림을 찾는다.
        /// flag(조각 플래그)와 _entries를 사용하며, 그림이 없는 조각이면 null을 반환한다.
        /// </summary>
        public Entry Find(string flag) => Array.Find(_entries, entry => entry.Flag == flag);
    }
}
