using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>작업 표시줄의 그림 단추에 현재 상태와 누르면 실행할 동작을 표시한다.</summary>
    public sealed class TaskbarHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("단추와 안내")]
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Image _frame;
        [SerializeField] private Sprite _raised;
        [SerializeField] private Sprite _pressed;

        /// <summary>다음 동작의 이름 action을 안내에 적고 복원할 상태 restore에 맞게 단추의 테두리를 표시한다.</summary>
        internal void SetAction(string action, bool restore)
        {
            _label.text = $"<mark=#FFFBE1FF padding=\"28,28,12,12\">{action}</mark>";
            _frame.sprite = restore ? _pressed : _raised;
        }

        /// <summary>포인터가 단추에 들어온 사건을 받아 안내를 표시한다.</summary>
        public void OnPointerEnter(PointerEventData eventData) => _label.gameObject.SetActive(true);

        /// <summary>포인터가 단추에서 나간 사건을 받아 안내를 숨긴다.</summary>
        public void OnPointerExit(PointerEventData eventData) => _label.gameObject.SetActive(false);

        void OnDisable() => _label.gameObject.SetActive(false);
    }
}
