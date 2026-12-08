using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 주요 기억 칸의 질문을 누르면 상대에게 던지고, 대답을 대화 칸에 한 줄씩 보여 준다.
    /// 클릭이나 Space로 글을 끝까지 보이거나 다음 줄로 넘기고, 대답이 끝나면 대화 칸을 내리고 그 질문을 던진 것으로 표시한다.
    /// </summary>
    public class PeekTalk : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("질문을 고르는 주요 기억 칸")]
        [SerializeField] private KeyMemoryPanel _panel;
        [Tooltip("대답을 보여 주는 대화 칸")]
        [SerializeField] private RisingPanel _box;
        [Tooltip("대화 칸의 본문 글")]
        [SerializeField] private Text _line;
        [Tooltip("대화 칸의 이름 글")]
        [SerializeField] private TMP_Text _name;
        [Tooltip("이름 칸. 서술 줄에서는 숨긴다")]
        [SerializeField] private GameObject _namePlate;
        [Tooltip("글을 다 보였을 때 나오는 넘김 표시")]
        [SerializeField] private GameObject _advanceMark;

        [Header("말하는 사람")]
        [Tooltip("대답하는 사람의 원래 이름. 이름 칸에는 현재 언어 이름으로 나온다")]
        [SerializeField] private string _speakerName = "나디아";

        private Typewriter _typewriter;
        private KeyMemory _asking;
        private int _askingIndex = -1;
        private int _lineIndex;
        private int _closedFrame = -1;

        /// <summary>대화 중이거나 이번 프레임에 대화를 닫아, 다른 클릭을 받으면 안 되는지</summary>
        public bool BlocksClick => _asking != null || _closedFrame == Time.frameCount;

        void Awake()
        {
            _typewriter = _line.GetComponent<Typewriter>();
            _advanceMark.SetActive(false);
        }

        void Update()
        {
            if (_asking == null)
            {
                _panel.Interactable = true;
                TryAsk();
                return;
            }

            bool typing = _typewriter != null && _typewriter.IsTyping;
            _advanceMark.SetActive(!typing && _box.IsRaised);
            if (!AdvancePressed()) return;

            if (typing) _typewriter.Complete();
            else NextLine();
        }

        /// <summary>
        /// 이번 프레임에 주요 기억 칸의 질문을 눌렀으면 그 질문을 던진다.
        /// 마우스 자리와 화면 틀, _panel을 사용하며, 고른 질문이 있으면 대화를 시작한다.
        /// </summary>
        private void TryAsk()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

            Vector2 screen = mouse.position.ReadValue();
            if (!CameraAspectFit.InFrame(screen)) return;
            if (_panel.TryPick(screen, out int index)) Ask(index);
        }

        /// <summary>
        /// 질문 하나를 던지고 대화 칸을 올려 첫 대답을 보인다.
        /// index(주요 기억 칸의 줄 번호)와 _panel을 사용하며, 대화 상태와 대화 칸, 주요 기억 칸의 누르기를 바꾼다.
        /// </summary>
        private void Ask(int index)
        {
            _asking = _panel.Get(index);
            _askingIndex = index;
            _lineIndex = -1;
            _panel.Interactable = false;
            _box.SetShown(true);
            NextLine();
        }

        /// <summary>
        /// 다음 대답 줄을 보인다. 줄이 없으면 대화를 닫는다.
        /// _asking의 대답 줄과 _lineIndex를 사용하며, 본문 글과 이름 칸, _lineIndex를 바꾼다.
        /// </summary>
        private void NextLine()
        {
            _lineIndex++;
            if (_lineIndex >= _asking.Replies.Count)
            {
                Close();
                return;
            }

            string text = Strings.Scene(_asking.Replies[_lineIndex]);
            // 따옴표로 시작하는 줄은 상대의 말이라 이름을 보이고, 서술 줄은 이름을 숨긴다.
            bool speech = text.StartsWith("\"") || text.StartsWith("“");
            _namePlate.SetActive(speech);
            if (speech) _name.text = Strings.Name(_speakerName);
            _advanceMark.SetActive(false);
            Typewriter.SetText(_line, text);
        }

        /// <summary>
        /// 대화를 끝내고 대화 칸을 내린 뒤, 던진 질문을 표시한다.
        /// _askingIndex를 사용하며, 대화 상태와 대화 칸, 주요 기억 칸의 그 줄, _closedFrame을 바꾼다.
        /// </summary>
        private void Close()
        {
            _panel.MarkAsked(_askingIndex);
            _asking = null;
            _askingIndex = -1;
            _box.SetShown(false);
            _advanceMark.SetActive(false);
            _closedFrame = Time.frameCount;
        }

        /// <summary>
        /// 이번 프레임에 글을 넘기는 입력이 있었는지 본다.
        /// 마우스 클릭(누를 수 있는 UI 위와 화면 틀 밖은 뺌)과 Space 키를 사용하며, 넘기면 참을 반환한다.
        /// </summary>
        private static bool AdvancePressed()
        {
            Keyboard keyboard = Keyboard.current;
            return AdvanceClick.PressedThisFrame() || (keyboard != null && keyboard.spaceKey.wasPressedThisFrame);
        }
    }
}
