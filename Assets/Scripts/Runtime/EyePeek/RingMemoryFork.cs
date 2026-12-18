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
        [SerializeField] private string _guideKey;
        [SerializeField] private string _readyKey;
        [Tooltip("이 입구로 발사할 수 있지만 길 안내는 다른 입구를 가리킬 때 보여 줄 문구")]
        [SerializeField] private string _alternateKey;

        [Header("기억과 질문")]
        [SerializeField] private string _fragment;
        [SerializeField] private string _result;
        [SerializeField] private string _talkScene;

        public int Sector => _sector;
        public string GuideKey => _guideKey;
        public string ReadyKey => _readyKey;
        public string AlternateKey => _alternateKey;
        public string Fragment => _fragment;
        public string Result => _result;
        public string TalkScene => _talkScene;
    }

    /// <summary>경로를 미리 볼 때와 실제로 도착할 때 동일한 동공 진입 칸을 읽는다.</summary>
    [Serializable]
    public sealed class RingMemoryFork
    {
        [Header("한 갈래만 기억하는 스테이지")]
        [SerializeField] private string _promptKey;
        [Tooltip("동공의 열린 칸마다 하나씩 넣는다. 힌트는 이 순서대로 돌고 마지막에 꺼진다.")]
        [SerializeField] private RingMemoryExit[] _exits = Array.Empty<RingMemoryExit>();

        public int Count => _exits.Length;

        /// <summary>
        /// 힌트 차례 index를 받아 해당 입구를 돌려준다. 힌트를 끄거나 범위를 벗어나면 null을 돌려준다.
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

        /// <summary>
        /// 현재 도착 가능한 입구 ready와 안내 중인 입구 guide를 받아 발사 전에 보여 줄 문구 키를 반환한다.
        /// </summary>
        public string PromptKey(RingMemoryExit ready, RingMemoryExit guide)
        {
            if (Count == 0) return "";
            if (ready == null) return guide?.GuideKey ?? _promptKey;
            if (guide != null && guide != ready && !string.IsNullOrEmpty(ready.AlternateKey))
                return ready.AlternateKey;
            return ready.ReadyKey;
        }
    }
}
