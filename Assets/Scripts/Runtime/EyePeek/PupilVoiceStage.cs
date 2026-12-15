using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 링 미로 스테이지 하나를 풀었을 때 얻는 조각의 플래그.
    /// 동공에서 나와 눈을 떠다니는 마음의 목소리 줄들(voice)과 조각 설명(text)은 Flags.csv의 그 플래그 줄에서 읽는다.
    /// </summary>
    [Serializable]
    public class PupilVoiceStage
    {
        [Tooltip("얻는 조각의 플래그. Flags.csv의 voice를 눈에 띄우고, text를 이름 칸 없이 대화창 본문에 보인다")]
        [SerializeField] private string _flag;

        /// <summary>
        /// 조각 플래그 하나로 스테이지를 만든다.
        /// flag(비우면 조각이 없는 스테이지)를 사용하며, _flag를 정한다.
        /// </summary>
        public PupilVoiceStage(string flag) => _flag = flag;

        /// <summary>떠다니는 속마음 글. Flags.csv의 voice 칸을 "/"로 나눈 줄들</summary>
        public IReadOnlyList<string> Lines => Flags.VoiceOf(_flag);
        /// <summary>얻는 조각의 플래그 이름</summary>
        public string Flag => _flag;
    }
}
