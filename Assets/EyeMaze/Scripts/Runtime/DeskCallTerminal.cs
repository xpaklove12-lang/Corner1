using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>책상 위 호출 단말. 누르면 손님을 부르고, 손님이 방에 들어오면 더는 고를 수 없다.</summary>
    public class DeskCallTerminal : FieldInteractable
    {
        [Header("호출")]
        [Tooltip("호출하면 방에 들어오는 사람")]
        [SerializeField] private FieldNPC _guest;
        [Tooltip("단말을 눌렀을 때 손님이 들어오기 전에 나오는 서술. 비우면 바로 들어온다")]
        [SerializeField, SceneText(2)] private string _callLine = "(호출 단말을 누른다. 짧은 신호음이 복도 끝까지 퍼져 나간다.)";

        // 상담을 마치고 나간 손님은 다시 부르지 않도록 조건 추가
        public override bool Available => !_guest.Present && !_guest.Resolved;
        public override string Verb => Strings.Get("verb.call");

        /// <summary>
        /// 손님을 호출한다. 서술이 있으면 먼저 보여 주고, 다 넘기면 손님이 방에 들어온다.
        /// flow와 _callLine을 사용하며, 글 상자 상태와 손님의 등장 상태를 바꾼다.
        /// </summary>
        public override void Interact(GameFlow flow)
        {
            string line = Strings.Scene(_callLine);
            if (string.IsNullOrEmpty(line))
            {
                _guest.Present = true;
                return;
            }
            flow.ShowConversation(null, null, new List<string> { line }, () => _guest.Present = true);
        }
    }
}
