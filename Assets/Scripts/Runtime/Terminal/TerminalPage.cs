using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 터미널의 탭 하나로 보이는 쪽의 바탕. 언제 보일지와 언제 만질 수 있는지는 터미널 화면이 정한다.
    /// </summary>
    public abstract class TerminalPage : MonoBehaviour
    {
        [Header("쪽")]
        [Tooltip("이 쪽 전체. 터미널이 이 쪽을 볼 때만 보인다")]
        [SerializeField] private CanvasGroup _group;

        /// <summary>마우스와 키로 만질 수 있는지. 터미널이 이 쪽을 다 펼쳐 보이는 동안만 켠다</summary>
        public bool AcceptsInput { get; set; }

        /// <summary>끝날 때까지 이 쪽을 떠날 수 없는 일을 하는 중인지</summary>
        public virtual bool IsBusy => false;

        /// <summary>아직 보지 않은 새 내용이 있는지. 탭에 점을 켠다</summary>
        public abstract bool HasNews { get; }

        /// <summary>
        /// 이 쪽을 보이거나 숨긴다.
        /// on을 사용하며, 쪽이 보이는지와 누르기를 받는지를 바꾼다.
        /// </summary>
        public virtual void SetShown(bool on)
        {
            _group.alpha = on ? 1f : 0f;
            _group.interactable = on;
            _group.blocksRaycasts = on;
        }

        /// <summary>
        /// 물러나기 입력으로 이 쪽 안에서 닫을 것이 있으면 닫는다.
        /// 입력값은 없으며, 닫은 것이 있어 터미널을 닫지 말아야 하면 true를 반환한다.
        /// </summary>
        public virtual bool TryBack() => false;
    }
}
