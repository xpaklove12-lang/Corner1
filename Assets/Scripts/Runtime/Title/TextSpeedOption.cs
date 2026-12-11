using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 옵션 창의 대사 속도 줄. 이 줄이 골라져 있을 때 좌우 입력으로, 또는 ◀ ▶ 버튼으로 배속 단계를 바꾸고 지금 배속을 글로 보인다.
    /// 같은 오브젝트에 Navigation이 Vertical인 Button을 두어 줄을 고르게 하고, 위아래 이동은 그 Button이 맡는다.
    /// </summary>
    public class TextSpeedOption : MonoBehaviour, IMoveHandler
    {
        [Header("연결")]
        [Tooltip("앞 단계로 바꾸는 버튼")]
        [SerializeField] private Button _prevButton;
        [Tooltip("다음 단계로 바꾸는 버튼")]
        [SerializeField] private Button _nextButton;
        [Tooltip("줄 이름을 넣을 글")]
        [SerializeField] private TMP_Text _nameLabel;
        [Tooltip("지금 배속을 넣을 글")]
        [SerializeField] private TMP_Text _valueLabel;

        [Header("글")]
        [Tooltip("줄 이름")]
        [SerializeField, SceneText] private string _nameText = "scene.titlescreen.textspeed.0";
        [Tooltip("배속 글. 배속 숫자가 들어갈 자리를 {0}으로 적는다")]
        [SerializeField, SceneText] private string _valueFormat = "scene.titlescreen.textspeedvalue.0";

        void OnEnable()
        {
            Loc.LanguageChanged += RefreshTexts;
            RefreshTexts();
            _prevButton.onClick.AddListener(Prev);
            _nextButton.onClick.AddListener(Next);
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= RefreshTexts;
            _prevButton.onClick.RemoveListener(Prev);
            _nextButton.onClick.RemoveListener(Next);
        }

        /// <summary>
        /// 이 줄이 골라져 있을 때 좌우 입력으로 배속 단계를 바꾼다. 위아래는 Selectable이 다른 줄로 옮긴다.
        /// eventData의 방향을 사용하며, 배속 단계와 배속 글을 바꾼다.
        /// </summary>
        public void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) Prev();
            else if (eventData.moveDir == MoveDirection.Right) Next();
        }

        /// <summary>
        /// 앞 단계로 바꾼다. 첫 단계에서는 그대로다.
        /// TextSpeed.Level을 사용하며, 배속 단계와 배속 글을 바꾼다.
        /// </summary>
        private void Prev() => ChangeLevel(TextSpeed.Level - 1);

        /// <summary>
        /// 다음 단계로 바꾼다. 마지막 단계에서는 그대로다.
        /// TextSpeed.Level을 사용하며, 배속 단계와 배속 글을 바꾼다.
        /// </summary>
        private void Next() => ChangeLevel(TextSpeed.Level + 1);

        /// <summary>
        /// 배속 단계를 level로 바꾸고 글과 ◀ ▶ 버튼 상태를 고친다.
        /// level을 사용하며, 배속 단계, 배속 글, 버튼의 누를 수 있음을 바꾼다.
        /// </summary>
        private void ChangeLevel(int level)
        {
            TextSpeed.Set(level);
            RefreshTexts();
        }

        /// <summary>
        /// 줄 이름과 지금 배속을 현재 언어로 넣고, 끝 단계에서는 그쪽 버튼을 막는다.
        /// _nameText, _valueFormat, TextSpeed를 사용하며, 두 글과 ◀ ▶ 버튼의 누를 수 있음을 바꾼다.
        /// </summary>
        private void RefreshTexts()
        {
            _nameLabel.text = Strings.Scene(_nameText);
            _valueLabel.text = string.Format(Strings.Scene(_valueFormat), TextSpeed.Multiplier);
            _prevButton.interactable = TextSpeed.Level > 0;
            _nextButton.interactable = TextSpeed.Level < TextSpeed.LevelCount - 1;
        }
    }
}
