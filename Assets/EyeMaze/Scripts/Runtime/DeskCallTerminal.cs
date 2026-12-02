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
        [Tooltip("지정하면 Call Line 대신 이 대사 파일의 @call 줄을 서술로 쓴다. 파일에 @call이 없으면 바로 들어온다")]
        [SerializeField] private TextAsset _dialogueCsv;
        [Tooltip("지정하면 단말을 눌렀을 때 홀로그램 관리자 목록을 띄우고, 부를 수 있는 칸을 고르면 호출한다. 비우면 바로 호출한다")]
        [SerializeField] private CallHologram _hologram;

        public override bool Available => !_guest.Present;
        public override string Verb => Strings.Get("verb.call");

        /// <summary>
        /// 단말을 누른다. 홀로그램 목록이 있으면 목록을 띄우고 칸을 고른 뒤 호출하고, 없으면 바로 호출한다.
        /// flow와 _hologram을 사용하며, 홀로그램 상태나 글 상자 상태를 바꾼다.
        /// </summary>
        public override void Interact(GameFlow flow)
        {
            if (_hologram != null)
            {
                _hologram.Open(() => Call(flow));
                return;
            }
            Call(flow);
        }

        /// <summary>
        /// 손님을 호출한다. 서술이 있으면 먼저 보여 주고, 다 넘기면 손님이 방에 들어온다.
        /// flow와 _dialogueCsv(없으면 _callLine)를 사용하며, 글 상자 상태와 손님의 등장 상태를 바꾼다.
        /// </summary>
        private void Call(GameFlow flow)
        {
            string line = _dialogueCsv != null ? EndingScript.Get(_dialogueCsv).Text(EndingScript.Call) : Strings.Scene(_callLine);
            if (string.IsNullOrEmpty(line))
            {
                _guest.Present = true;
                return;
            }
            flow.ShowConversation(null, null, new List<string>(line.Split('\n')), () => _guest.Present = true);
        }
    }
}
