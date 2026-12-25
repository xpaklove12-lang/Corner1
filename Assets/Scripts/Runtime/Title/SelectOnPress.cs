using UnityEngine;
using UnityEngine.EventSystems;

namespace EyeMaze
{
    /// <summary>
    /// 누르면 정해 둔 것을 고른 상태로 만든다. 옵션 창의 ◀ ▶ 버튼에 붙여, 버튼을 누르는 동안과 누른 뒤에 그 줄이 강조되게 한다.
    /// </summary>
    public class SelectOnPress : MonoBehaviour, IPointerDownHandler
    {
        [Header("연결")]
        [Tooltip("누르면 고른 상태가 될 것")]
        [SerializeField] private GameObject _target;

        /// <summary>
        /// 누르는 순간 _target을 고른다. 더 바꿀 값이 없어 막힌 버튼을 눌러도 고른다.
        /// eventData는 쓰지 않으며, EventSystem의 고른 것을 바꾼다.
        /// </summary>
        public void OnPointerDown(PointerEventData eventData) => EventSystem.current.SetSelectedGameObject(_target);
    }
}
