using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>터미널 대화의 한 줄이 하는 일</summary>
    public enum TerminalLineKind
    {
        /// <summary>나디아가 보낸 글</summary>
        Message,
        /// <summary>플레이어의 대답. 입력 줄에 적혀 있다가 보내면 올라간다</summary>
        Reply,
        /// <summary>나디아가 보냈다가 지우는 글. 지운 흔적만 남는다</summary>
        Erased,
        /// <summary>접속이 끊겼다는 알림. 가운데에 뜬 뒤 화면이 꺼지고 대화가 돌아오지 않는다</summary>
        Cutoff = 4,
    }

    /// <summary>터미널 대화의 한 줄.</summary>
    [Serializable]
    public class TerminalLine
    {
        [SerializeField] private TerminalLineKind _kind;
        [SerializeField, SceneText] private string _text;
        [Tooltip("이 줄이 나오기 전에 기다리는 시간(초). 나디아의 글이면 글자 수만큼 더 걸린다. 길게 두면 망설이는 것처럼 보인다")]
        [SerializeField, Min(0f)] private float _waitSeconds = 0.9f;

        public TerminalLineKind Kind => _kind;
        /// <summary>현재 언어로 바꾼 글</summary>
        public string Text => Strings.Scene(_text);
        public float WaitSeconds => _waitSeconds;
    }

    /// <summary>터미널로 한 번 접속해 나누는 대화.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/터미널 대화", fileName = "TerminalTalk")]
    public class TerminalTalk : ScriptableObject
    {
        [Tooltip("위에서부터 차례로 나온다")]
        [SerializeField] private TerminalLine[] _lines = new TerminalLine[0];

        public TerminalLine[] Lines => _lines;
    }
}
