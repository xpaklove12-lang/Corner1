using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>꿈에서 아내에게 답할 세 버튼의 선택과 입력을 맡는다.</summary>
    public sealed class DreamAnswers : MonoBehaviour
    {
        public enum Answer { Waiting, Yes, Who, Silent }

        [Header("알아본다, 누구인지 묻는다, 바라본다 순서")]
        [SerializeField] private Button[] _buttons;

        private int _selected;
        private int _shownFrame;

        public Answer Result { get; private set; }

        void Awake()
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                int index = i;
                _buttons[i].onClick.AddListener(() => Choose(index));
            }
        }

        void OnDisable()
        {
            Hide();
        }

        /// <summary>
        /// 이전 대답을 비우고 현재 언어로 세 버튼의 글을 갱신한 뒤 첫 버튼을 선택한다.
        /// </summary>
        public void Show()
        {
            Result = Answer.Waiting;
            _selected = 0;
            _shownFrame = Time.frameCount;
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].gameObject.SetActive(true);
                Draw(i);
            }
            _buttons[0].Select();
        }

        /// <summary>
        /// 선택지에 남은 포커스를 해제하고 세 버튼을 모두 숨긴다.
        /// </summary>
        public void Hide()
        {
            foreach (Button button in _buttons)
            {
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == button.gameObject)
                    EventSystem.current.SetSelectedGameObject(null);
                button.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// 이벤트 시스템이 옮긴 선택 위치를 표시하고 숫자 키와 스페이스 입력을 대답으로 기록한다.
        /// </summary>
        public void Poll()
        {
            if (Result != Answer.Waiting || _shownFrame == Time.frameCount) return;
            GameObject focus = EventSystem.current.currentSelectedGameObject;
            Keyboard keys = Keyboard.current;
            for (int i = 0; i < _buttons.Length; i++)
            {
                if (focus == _buttons[i].gameObject && i != _selected)
                {
                    int before = _selected;
                    _selected = i;
                    Draw(before);
                    Draw(i);
                }
                if (keys != null && (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame
                    || keys[(Key)((int)Key.Numpad1 + i)].wasPressedThisFrame))
                {
                    Choose(i);
                    return;
                }
            }
            if (focus == null) _buttons[_selected].Select();
            if (keys != null && keys.spaceKey.wasPressedThisFrame) Choose(_selected);
        }

        /// <summary>
        /// index에 해당하는 버튼에 번호와 현지화된 대답을 넣고 선택한 항목의 잉크를 진하게 표시한다.
        /// </summary>
        private void Draw(int index)
        {
            string key = index == 0 ? "dream.yes" : index == 1 ? "dream.who" : "dream.silent";
            TMP_Text label = (TMP_Text)_buttons[index].targetGraphic;
            string answer = Strings.Get(key);
            label.text = index == _selected
                ? $"<b>{index + 1}　<u>{answer}</u></b>"
                : $"{index + 1}　{answer}";
            label.color = index == _selected ? Color.black : new Color(0.28f, 0.28f, 0.28f);
        }

        /// <summary>
        /// index를 해당 답으로 확정하고 이 질문에 대한 첫 선택만 기록한다.
        /// </summary>
        private void Choose(int index)
        {
            if (Result != Answer.Waiting || Time.frameCount == _shownFrame) return;
            Result = (Answer)(index + 1);
            PlayMetrics.ChoiceMade("dream", index, _buttons.Length);
        }
    }
}
