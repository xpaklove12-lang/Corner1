using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 옵션 창의 화면 설정 한 줄. 양옆 버튼이나 좌우 입력으로 앞뒤 값을 고르면 바로 적용하고 저장한다.
    /// </summary>
    public class DisplayOption : MonoBehaviour, IMoveHandler
    {
        /// <summary>이 줄이 고르는 것</summary>
        private enum Kind
        {
            WindowMode,
            Resolution,
        }

        [Header("연결")]
        [Tooltip("이 줄이 고르는 것")]
        [SerializeField] private Kind _kind;
        [Tooltip("앞의 값으로 바꾸는 버튼")]
        [SerializeField] private Button _prevButton;
        [Tooltip("다음 값으로 바꾸는 버튼")]
        [SerializeField] private Button _nextButton;
        [Tooltip("줄 이름을 넣을 글")]
        [SerializeField] private TMP_Text _nameLabel;
        [Tooltip("지금 값을 넣을 글")]
        [SerializeField] private TMP_Text _valueLabel;

        [Header("글")]
        [Tooltip("줄 이름")]
        [SerializeField] private LocalizedString _nameText;
        [Tooltip("값마다 보일 글. 화면 모드는 창 모드, 테두리 없는 창 모드, 전체 화면 순서로 넣는다. 해상도는 비워 둔다")]
        [SerializeField] private LocalizedString[] _valueTexts = new LocalizedString[0];

        private int Count => _kind == Kind.WindowMode ? _valueTexts.Length : DisplaySettings.Sizes.Count;
        private int Index => _kind == Kind.WindowMode ? (int)DisplaySettings.Mode : DisplaySettings.SizeIndex;

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            _prevButton.onClick.AddListener(Prev);
            _nextButton.onClick.AddListener(Next);
            Refresh();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
            _prevButton.onClick.RemoveListener(Prev);
            _nextButton.onClick.RemoveListener(Next);
        }

        /// <summary>
        /// 이 줄이 골라져 있을 때 좌우 입력으로 값을 바꾼다. 위아래는 Selectable이 다른 줄로 옮긴다.
        /// eventData의 방향을 사용하며, 화면 설정과 글을 바꾼다.
        /// </summary>
        public void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) Prev();
            else if (eventData.moveDir == MoveDirection.Right) Next();
        }

        /// <summary>앞의 값으로 바꾼다. 첫 값에서는 그대로다. 입력값은 없으며, 화면 설정과 글을 바꾼다.</summary>
        private void Prev() => Change(Index - 1);

        /// <summary>다음 값으로 바꾼다. 마지막 값에서는 그대로다. 입력값은 없으며, 화면 설정과 글을 바꾼다.</summary>
        private void Next() => Change(Index + 1);

        /// <summary>
        /// 이 줄의 값을 index번째로 바꾸고, 화면 모드를 바꾸면 해상도 줄도 함께 고치도록 화면 설정 줄을 모두 다시 적는다.
        /// index와 _kind를 사용하며, 화면 설정과 글을 바꾼다. 범위를 벗어나면 아무것도 하지 않는다.
        /// </summary>
        private void Change(int index)
        {
            if (index < 0 || index >= Count) return;
            if (_kind == Kind.WindowMode) DisplaySettings.SetMode((DisplayMode)index);
            else DisplaySettings.SetSize(index);
            foreach (DisplayOption row in transform.parent.GetComponentsInChildren<DisplayOption>()) row.Refresh();
        }

        /// <summary>
        /// 줄 이름과 지금 값을 현재 언어로 넣고, 처음과 끝에서는 그쪽 버튼을 막는다.
        /// 화면 설정과 _nameText, _valueTexts를 사용하며, 두 글과 양옆 버튼의 누를 수 있음을 바꾼다.
        /// </summary>
        private void Refresh()
        {
            int index = Index;
            _nameLabel.text = _nameText.GetLocalizedString();
            _valueLabel.text = ValueText(index);
            _prevButton.interactable = index > 0;
            _nextButton.interactable = index < Count - 1;
        }

        /// <summary>
        /// index번째 값을 화면에 보일 글로 바꾼다.
        /// index와 _valueTexts를 사용하며, 정해 둔 글이 있으면 그 글을, 없으면 해상도를 반환한다.
        /// </summary>
        private string ValueText(int index)
        {
            if (index < _valueTexts.Length) return _valueTexts[index].GetLocalizedString();
            IReadOnlyList<Vector2Int> sizes = DisplaySettings.Sizes;
            return sizes[index].x + " × " + sizes[index].y;
        }
    }
}
