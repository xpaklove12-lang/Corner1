using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 마우스를 올리면 이 버튼을 EventSystem의 선택으로 옮긴다.
    /// 위아래로 고르는 선택지에서 마우스로 가리킨 줄과 키로 고른 줄이 같은 줄이 되게 한다.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class ChoiceHoverSelect : MonoBehaviour, IPointerEnterHandler
    {
        private Selectable _selectable;

        void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        /// <summary>
        /// 마우스가 버튼 위에 들어오면 이 버튼을 선택으로 둔다. 누를 수 없는 버튼이면 무시한다.
        /// eventData를 사용하며, EventSystem의 지금 선택을 바꾼다.
        /// </summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_selectable.IsInteractable() || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
