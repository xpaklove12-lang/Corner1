using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 주요 기억 문장 하나와, 모으면 바뀌는 질문, 그 질문을 던졌을 때의 대답.
    /// </summary>
    [Serializable]
    public class KeyMemory
    {
        [Tooltip("검은자위를 지나가는 기억 문장")]
        [SerializeField, SceneText] private string _memory;
        [Tooltip("모으면 바뀌는, 상대에게 던질 수 있는 질문")]
        [SerializeField, SceneText(2)] private string _question;
        [Tooltip("질문을 던지면 차례로 나오는 대답 줄. 따옴표로 시작하면 상대의 말, 아니면 서술")]
        [SerializeField, SceneText(2)] private string[] _replies;

        /// <summary>검은자위를 지나가는 기억 문장 (씬 문구 key 또는 원문)</summary>
        public string Memory => _memory;
        /// <summary>모으면 바뀌는 질문 (씬 문구 key 또는 원문)</summary>
        public string Question => _question;
        /// <summary>질문을 던졌을 때의 대답 줄들 (씬 문구 key 또는 원문)</summary>
        public IReadOnlyList<string> Replies => _replies;
    }
}
