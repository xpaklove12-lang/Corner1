using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 확률 패널의 게이지 한 줄. 이름 글, 길이로 보이는 바, 값 글로 이루어진다.
    /// 프리팹에 미리 만들어 둔 줄을 켜고, 글과 바 길이와 색만 바꾼다.
    /// </summary>
    public class OrbGaugeRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [Tooltip("바의 채움. 부모 칸 안에서 왼쪽부터 anchorMax.x만큼 찬다 (anchor는 늘이기 설정)")]
        [SerializeField] private RectTransform _fill;
        [SerializeField] private UnityEngine.UI.Image _fillImage;
        [SerializeField] private TMP_Text _value;

        /// <summary>
        /// 줄의 글, 바 길이, 색을 정하고 줄을 켠다.
        /// label(이름), labelColor(이름 글 색), fillColor(바 색), fraction(0~1 바 길이), value(값 글)를 사용하며, 줄의 모습을 바꾼다.
        /// </summary>
        public void Set(string label, Color labelColor, Color fillColor, float fraction, string value)
        {
            gameObject.SetActive(true);
            _label.text = label;
            _label.color = labelColor;
            _fillImage.color = fillColor;
            _fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            _value.text = value;
        }

        /// <summary>
        /// 줄을 숨긴다.
        /// 입력값은 없으며, 줄의 켜짐을 끈다.
        /// </summary>
        public void Hide() => gameObject.SetActive(false);
    }
}
