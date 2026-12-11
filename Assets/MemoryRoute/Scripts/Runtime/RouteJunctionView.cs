using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace MemoryRoute
{
    /// <summary>
    /// 경로 위 분기점 표식. 켜짐/꺼짐 상태를 보여주고, 클릭되면 Clicked를 알린다.
    /// 상태를 바꿀지는 컨트롤러가 정한다.
    /// </summary>
    public class RouteJunctionView : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private Button _button;
        [SerializeField] private Image _image;
        [SerializeField] private TMP_Text _label;

        [Header("표시")]
        [SerializeField] private string _title = "분기";
        [SerializeField] private Color _offColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        [SerializeField] private Color _onColor = new Color(0.9f, 0.9f, 0.9f, 1f);

        [Header("상태")]
        private bool _isOn;

        public bool IsOn => _isOn;

        public event Action<RouteJunctionView> Clicked;

        void Awake()
        {
            _button.onClick.AddListener(HandleButtonClicked);
        }

        void OnDestroy()
        {
            _button.onClick.RemoveListener(HandleButtonClicked);
        }

        /// <summary>
        /// 상태를 isOn으로 정하고 색과 글을 그 상태에 맞게 바꾼다.
        /// </summary>
        public void SetOn(bool isOn)
        {
            _isOn = isOn;
            _image.color = isOn ? _onColor : _offColor;
            _label.text = $"{_title}\n{(isOn ? "켜짐" : "꺼짐")}";
        }

        /// <summary>
        /// 버튼이 클릭에 반응할지를 interactable로 정한다. 기억 완성 뒤 잠글 때 쓴다.
        /// </summary>
        public void SetInteractable(bool interactable)
        {
            _button.interactable = interactable;
        }

        /// <summary>
        /// 버튼 클릭을 받아 Clicked 이벤트로 컨트롤러에 알린다.
        /// </summary>
        private void HandleButtonClicked()
        {
            Clicked?.Invoke(this);
        }
    }
}
