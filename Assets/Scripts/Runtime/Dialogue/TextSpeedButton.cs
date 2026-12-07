using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 대화 칸의 배속 버튼. 누를 때마다 다음 배속으로 바꾸고 지금 배속을 글로 보인다.
    /// </summary>
    public class TextSpeedButton : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private Button _button;
        [SerializeField] private Text _label;

        [Header("표시")]
        [Tooltip("배속 숫자가 들어갈 자리를 {0}으로 적는다")]
        [SerializeField] private string _format = "{0:0.0}×";

        void OnEnable()
        {
            _button.onClick.AddListener(Cycle);
            Refresh();
        }

        void OnDisable() => _button.onClick.RemoveListener(Cycle);

        /// <summary>
        /// 다음 배속으로 바꾼다. 누른 버튼이 선택으로 남아 Enter가 다시 누르지 않게 선택을 비운다.
        /// 입력값은 없으며, 배속 설정, 버튼 글, EventSystem 선택을 바꾼다.
        /// </summary>
        private void Cycle()
        {
            GameSound.Play(SoundCue.CursorMove);
            TextSpeed.Next();
            Refresh();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>
        /// 지금 배속을 버튼 글에 쓴다.
        /// TextSpeed와 _format을 사용하며, _label의 글을 바꾼다.
        /// </summary>
        private void Refresh() => _label.text = string.Format(_format, TextSpeed.Multiplier);
    }
}
