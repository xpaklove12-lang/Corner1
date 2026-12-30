using System;

using UnityEngine;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>눈 하나의 안구 기록. 받을 때 인쇄되어 있던 글과, 주인을 찾은 뒤 채울 빈칸의 말을 담는다. 그 눈의 사건 자료에 연결한다.</summary>
    [CreateAssetMenu(menuName = "EyeMaze/안구 기록", fileName = "EyeRecord")]
    public sealed class EyeRecord : ScriptableObject
    {
        /// <summary>빈칸 하나에 고를 수 있는 말과 맞는 말</summary>
        [Serializable]
        internal sealed class Blank
        {
            [Tooltip("보기로 나오는 말. 하나만 넣으면 고르지 않아도 처음부터 적혀 있다")]
            [SerializeField] private LocalizedString[] _choices = new LocalizedString[0];
            [Tooltip("맞는 말의 번호. 0부터 센다")]
            [SerializeField, Min(0)] private int _answer;

            internal LocalizedString[] Choices => _choices;
            internal int Answer => _answer;
            /// <summary>고르지 않아도 처음부터 적혀 있는 칸인지</summary>
            internal bool Given => _choices.Length == 1;
        }

        [Header("인쇄된 글")]
        [SerializeField] private LocalizedString _heading = new LocalizedString();
        [SerializeField] private LocalizedString _received = new LocalizedString();
        [SerializeField] private LocalizedString _culprit = new LocalizedString();

        [Header("채울 글")]
        [Tooltip("눈 주인의 이름. 비우면 그 사건의 실종자 이름을 적는다")]
        [SerializeField] private LocalizedString _owner = new LocalizedString();
        [SerializeField] private Blank _place = new Blank();
        [Tooltip("그날의 일. {0}에 고른 말이 들어간다")]
        [SerializeField] private LocalizedString _deedLine = new LocalizedString();
        [SerializeField] private Blank _deed = new Blank();

        [Header("도장")]
        [SerializeField] private LocalizedString _stamp = new LocalizedString();
        [SerializeField] private Color _stampColor = new Color32(168, 24, 24, 255);

        internal LocalizedString Heading => _heading;
        internal LocalizedString Received => _received;
        internal LocalizedString Culprit => _culprit;
        internal LocalizedString Owner => _owner;
        internal Blank Place => _place;
        internal LocalizedString DeedLine => _deedLine;
        internal Blank Deed => _deed;
        internal LocalizedString Stamp => _stamp;
        internal Color StampColor => _stampColor;
    }
}
