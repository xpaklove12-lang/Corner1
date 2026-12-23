using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 책상 위의 신문 더미. 누르면 신문을 크게 펼친다.
    /// 판독기에 다가가 있거나 나디아의 메시지를 먼저 읽어야 하는 동안에는 고를 수 없다.
    /// </summary>
    public class DeskNewspaper : FieldInteractable
    {
        [Header("연결")]
        [Tooltip("책상 위의 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("신문이 크게 펼쳐지는 창")]
        [SerializeField] private NewspaperWindow _window;

        public override string Verb => Strings.Get("verb.look");
        public override bool Available => !_window.IsOpen && _reader.IsAtDesk && !_reader.IsHeld;
        /// <summary>읽지 않아도 되는 물건이라 직접 가리켰을 때만 고른다</summary>
        public override bool PointOnly => true;

        /// <summary>
        /// 신문을 펼친다.
        /// flow는 쓰지 않으며, 신문 창의 상태를 바꾼다.
        /// </summary>
        public override void Interact(GameFlow flow) => _window.Open();
    }
}
