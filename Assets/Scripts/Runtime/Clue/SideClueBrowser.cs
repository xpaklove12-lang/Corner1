using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 화면 옆에 떠 있는 파편 이름을 키와 마우스로 고르고, 고른 파편의 이름과 설명을 아래 설명 칸에 적는다. 문 화면에 연결하면 문 화면이 가운데 구슬 줄 대신 이 고르기를 쓴다.
    /// 화면을 열고 닫는 것과 끼우기·합치기는 DoorScreen이 맡고, 이 컴포넌트는 고른 단서, 그 강조, 설명 칸만 맡는다.
    /// </summary>
    public class SideClueBrowser : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private SideClueText _side;
        [Tooltip("대화 칸에 글이 떠 있는지 보려고 쓴다. 글이 있는 동안 설명 칸을 내린다")]
        [SerializeField] private EyeMazeDirector _director;

        [Header("설명 칸")]
        [Tooltip("설명 칸을 올리고 내리는 패널")]
        [SerializeField] private RisingPanel _caption;
        [Tooltip("파편 이름을 적는 칸")]
        [SerializeField] private TMP_Text _captionName;
        [Tooltip("파편 설명을 적는 칸")]
        [SerializeField] private Text _captionBody;
        [Tooltip("틀린 까닭이나 조각이라는 안내의 글 색")]
        [SerializeField] private Color _noticeColor = new Color(0.95f, 0.6f, 0.55f, 1f);

        private string _selected;
        private bool _captionWanted;

        /// <summary>지금 고른 단서. 고를 이름이 없으면 null</summary>
        public string Selected => _selected;

        /// <summary>고른 단서 이름 칸. 구슬이 날아갈 출발 자리로 쓴다</summary>
        public RectTransform SelectedRect => _side.RectOf(_selected);

        /// <summary>
        /// 고르기를 시작하며 가장 최근에 뜬 이름을 고른다.
        /// 옆 이름의 고를 수 있는 단서를 사용하며, _selected와 옆 이름 강조를 바꾼다.
        /// </summary>
        public void Begin()
        {
            _selected = null;
            Step(null, false);
        }

        /// <summary>
        /// 고르기를 끝내고 옆 이름 강조를 끈다.
        /// 입력값은 없으며, _selected와 옆 이름 강조를 바꾼다.
        /// </summary>
        public void End()
        {
            _selected = null;
            _side.SetBrowse(false, null, null);
            HideCaption();
        }

        void Update()
        {
            // 대화 칸에 다른 글이 떠 있는 동안에는 같은 자리에 겹치지 않게 내린다.
            _caption.SetShown(_captionWanted && string.IsNullOrEmpty(_director.Messages.Text));
        }

        /// <summary>
        /// 설명 칸을 올리고 이름, 안내, 설명을 적는다. 이름은 구슬 색이고, 안내가 있으면 설명 앞 줄에 안내 색으로 적는다.
        /// title, titleColor, body(설명), notice(없으면 빈 글)를 사용하며, 설명 칸의 글과 색, 올릴지 여부를 바꾼다.
        /// </summary>
        public void ShowCaption(string title, Color titleColor, string body, string notice)
        {
            _captionWanted = true;
            if (_captionName.text != title) _captionName.text = title;
            if (_captionName.color != titleColor) _captionName.color = titleColor;
            string text = string.IsNullOrEmpty(notice) ? body
                : "<color=#" + ColorUtility.ToHtmlStringRGB(_noticeColor) + ">" + notice + "</color>\n" + body;
            if (_captionBody.text != text) _captionBody.text = text;
        }

        /// <summary>
        /// 설명 칸을 내린다.
        /// 입력값은 없으며, 설명 칸을 올릴지 여부를 바꾼다.
        /// </summary>
        public void HideCaption() => _captionWanted = false;

        /// <summary>
        /// 고른 이름을 옮긴다. A D, W S, 방향키는 칸 순서대로 앞뒤로 옮기고, 마우스를 움직여 이름 위에 올리면 그 이름을 고른다. 고른 이름이 사라졌으면 가장 최근 이름을 고른다.
        /// held(합치려고 든 단서, 건너뛴다), input(키와 마우스를 받을지)와 옆 이름 목록을 사용하며, _selected와 옆 이름 강조를 바꾸고 고른 이름이 바뀌었으면 true를 반환한다.
        /// </summary>
        public bool Step(string held, bool input)
        {
            string before = _selected;
            IReadOnlyList<string> list = _side.Selectable();
            int count = list.Count;
            if (count == 0)
            {
                _selected = null;
                _side.SetBrowse(true, null, held);
                return before != null;
            }
            int index = IndexOf(list, _selected);
            int step = 0;
            Keyboard kb = Keyboard.current;
            if (input && kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) step = -1;
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) step = 1;
            }
            index = index < 0 ? count - 1 : (index + step + count) % count;
            // 든 단서는 상대로 고를 수 없어 그 자리를 건너뛴다.
            if (count > 1 && list[index] == held) index = (index + (step < 0 ? count - 1 : 1)) % count;
            if (input) index = HoverSelect(list, index);
            _selected = list[index];
            _side.SetBrowse(true, _selected, held);
            return _selected != before;
        }

        /// <summary>
        /// 고른 이름을 흔들어 지금은 쓸 수 없다고 알린다.
        /// _selected를 사용하며, 옆 이름의 흔들림을 바꾼다.
        /// </summary>
        public void Shake() => _side.Shake(_selected);

        /// <summary>
        /// 단서 이름의 색(구슬 색을 밝힌 색)을 알려 준다. 가운데 이름 글을 같은 색으로 칠할 때 쓴다.
        /// flag를 사용하며, 이름 색을 반환한다.
        /// </summary>
        public Color NameColor(string flag) => _side.NameColor(flag);

        /// <summary>
        /// 마우스를 움직여 이름 위에 올리면 그 이름을 고른다.
        /// list, index와 마우스 자리를 사용하며, 고른 자리 번호를 반환한다.
        /// </summary>
        private int HoverSelect(IReadOnlyList<string> list, int index)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || mouse.delta.ReadValue().sqrMagnitude < 0.01f) return index;
            Vector2 point = mouse.position.ReadValue();
            Canvas canvas = _side.GetComponentInParent<Canvas>().rootCanvas;
            Camera canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            for (int i = 0; i < list.Count; i++)
            {
                RectTransform rect = _side.RectOf(list[i]);
                if (rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, point, canvasCamera)) return i;
            }
            return index;
        }

        /// <summary>
        /// 목록에서 단서의 자리를 찾는다.
        /// list와 flag를 사용하며, 자리 번호를 반환하고 없으면 -1을 반환한다.
        /// </summary>
        private static int IndexOf(IReadOnlyList<string> list, string flag)
        {
            for (int i = 0; i < list.Count; i++) if (list[i] == flag) return i;
            return -1;
        }
    }
}
