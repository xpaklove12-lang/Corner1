using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 옵션 창 왼쪽 목록의 항목 하나. 누르거나 방향키로 고르면 그 항목의 설정만 오른쪽에 보인다.
    /// </summary>
    public class OptionsTab : MonoBehaviour, ISelectHandler
    {
        [Header("연결")]
        [Tooltip("이 항목을 고르면 오른쪽에 보일 설정 묶음")]
        [SerializeField] private GameObject _page;
        [Tooltip("지금 보이는 항목임을 알리는 바탕")]
        [SerializeField] private GameObject _mark;
        [Tooltip("항목 이름")]
        [SerializeField] private TMP_Text _label;
        [Tooltip("방향키나 마우스로 고른 곳을 알리는 점선")]
        [SerializeField] private Graphic _focus;
        [Tooltip("같은 목록의 나머지 항목")]
        [SerializeField] private OptionsTab[] _others;

        [Header("글자와 점선 색")]
        [Tooltip("지금 보이는 항목의 이름과 점선 색. 진한 바탕 위에서 읽히는 색으로 둔다")]
        [SerializeField] private Color _shownColor = Color.white;
        [Tooltip("나머지 항목의 이름과 점선 색")]
        [SerializeField] private Color _hiddenColor = Color.black;

        public void OnSelect(BaseEventData eventData)
        {
            foreach (OptionsTab other in _others) other.Show(false);
            Show(true);
        }

        /// <summary>이 항목의 설정 묶음과 바탕을 함께 보이거나 숨긴다. shown을 사용하며, _page와 _mark의 켜짐, _label과 _focus의 색을 바꾼다.</summary>
        private void Show(bool shown)
        {
            _page.SetActive(shown);
            _mark.SetActive(shown);
            _label.color = shown ? _shownColor : _hiddenColor;
            _focus.color = _label.color;
        }
    }
}
