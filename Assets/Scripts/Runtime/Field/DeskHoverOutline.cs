using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 책상에서 마우스로 가리킨 물건에 테두리를 보인다. 지금 누를 수 있는 물건에만 보이고, 다른 창이 입력을 막는 동안에는 숨긴다.
    /// 가리킨 대상이 정해진 뒤에 그리도록 LateUpdate에서 돈다.
    /// </summary>
    public class DeskHoverOutline : MonoBehaviour
    {
        /// <summary>물건 하나와 그 테두리 그림.</summary>
        [Serializable]
        private class Item
        {
            [SerializeField] private FieldInteractable _target;
            [Tooltip("물건 바깥을 두르는 그림. 가리킬 때만 보인다")]
            [SerializeField] private SpriteRenderer _outline;

            public FieldInteractable Target => _target;
            public SpriteRenderer Outline => _outline;
        }

        [Header("연결")]
        [SerializeField] private GameFlow _flow;
        [SerializeField] private DeskView _deskView;
        [SerializeField] private Item[] _items = new Item[0];

        void LateUpdate()
        {
            // 고를 대상이 없는 상태에서는 책상 화면이 가리킨 대상을 갱신하지 않으므로 둘이 같을 때만 믿는다.
            FieldInteractable pointed = _flow.Nearest == _deskView.Pointed && !ModalInput.Blocks(Modal.Encounter | Modal.Call) ? _deskView.Pointed : null;
            foreach (Item item in _items)
            {
                bool on = pointed != null && item.Target == pointed && pointed.Available;
                if (item.Outline.enabled != on) item.Outline.enabled = on;
            }
        }
    }
}
