using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>동공 경계의 한 칸과 그곳에서 이어지는 기억, 조합, 대화를 묶는다.</summary>
    [Serializable]
    public sealed class RingMemoryExit
    {
        [Header("동공 입구")]
        [SerializeField, Min(0)] private int _sector;
        [Header("기억과 질문")]
        [SerializeField] private string _fragment;
        [SerializeField] private string _result;
        [SerializeField] private string _talkScene;

        public int Sector => _sector;
        public string Fragment => _fragment;
        public string Result => _result;
        public string TalkScene => _talkScene;
    }

    /// <summary>동공 진입 칸을 해당 기억에 연결한다.</summary>
    [Serializable]
    public sealed class RingMemoryFork
    {
        [Header("한 갈래만 기억하는 스테이지")]
        [SerializeField] private RingMemoryExit[] _exits = Array.Empty<RingMemoryExit>();

        public int Count => _exits.Length;

        /// <summary>
        /// 입구 번호 index의 기억을 반환한다. 범위를 벗어나면 null을 반환한다.
        /// </summary>
        public RingMemoryExit At(int index) => index >= 0 && index < Count ? _exits[index] : null;

        /// <summary>
        /// 배치 layout과 비행 flight의 마지막 칸으로 도착할 기억을 찾는다. 벽과 중간 노드는 선택하지 않는다.
        /// </summary>
        public RingMemoryExit Reached(RingMazeLayout layout, RingFlight flight)
        {
            if (Count == 0 || flight == null || flight.End != RingFlightEnd.Pupil) return null;
            int sector = flight.PupilSector(layout);
            foreach (RingMemoryExit exit in _exits)
                if (exit.Sector == sector) return exit;
            return null;
        }
    }
}
