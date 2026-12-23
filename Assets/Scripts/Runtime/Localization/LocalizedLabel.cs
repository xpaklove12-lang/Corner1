using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization;

namespace EyeMaze
{
    /// <summary>
    /// Unity Localization String Table 항목을 고정 라벨에 표시한다.
    /// _localizedString을 사용하며, Locale이 바뀌면 _label의 글을 바꾼다.
    /// </summary>
    public class LocalizedLabel : MonoBehaviour
    {
        [Header("글")]
        [Tooltip("글을 넣을 uGUI Text")]
        [SerializeField] private Text _label;
        [Tooltip("Game String Table의 문구")]
        [SerializeField] private LocalizedString _localizedString = new LocalizedString();

        void OnEnable()
        {
            _localizedString.StringChanged += SetText;
        }

        void OnDisable() => _localizedString.StringChanged -= SetText;

        /// <summary>
        /// Unity Localization에서 받아온 글을 라벨에 넣는다.
        /// value를 사용하며, _label의 글을 바꾼다.
        /// </summary>
        private void SetText(string value) => _label.text = value;
    }
}
