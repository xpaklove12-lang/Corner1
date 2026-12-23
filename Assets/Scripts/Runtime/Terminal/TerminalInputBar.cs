using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 대화 쪽 아래의 입력 줄. 플레이어가 보낼 대답이 미리 적혀 있고, 줄을 누르면 보낸다. 대답할 것이 없으면 비고 흐려진다.
    /// </summary>
    public class TerminalInputBar : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("입력 줄 전체를 덮는 버튼")]
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _text;
        [Tooltip("글이 적히는 칸의 테두리")]
        [SerializeField] private Image _box;
        [Tooltip("보내기 버튼의 바탕과 테두리, 글")]
        [SerializeField] private Image _send;
        [SerializeField] private Image _sendLine;
        [SerializeField] private TMP_Text _sendText;

        [Header("모습")]
        [SerializeField, SceneText] private string _sendLabel;
        [SerializeField] private Color _ink = Color.white;
        [Tooltip("보낼 대답이 없을 때 테두리와 글의 색")]
        [SerializeField] private Color _dimInk = new Color(0.275f, 0.275f, 0.275f);

        /// <summary>적혀 있는 대답을 보내라고 눌렀을 때</summary>
        public event Action Sent;

        void Awake()
        {
            _button.onClick.AddListener(() => Sent?.Invoke());
            _sendText.text = Strings.Scene(_sendLabel);
            Clear();
        }

        /// <summary>
        /// 보낼 대답을 적고 누를 수 있게 한다.
        /// text(대답)를 사용하며, 적힌 글과 색, 누를 수 있는지를 바꾼다.
        /// </summary>
        public void Write(string text)
        {
            _text.text = text;
            Paint(true);
        }

        /// <summary>
        /// 적힌 글을 비우고 누를 수 없게 한다.
        /// 입력값은 없으며, 적힌 글과 색, 누를 수 있는지를 바꾼다.
        /// </summary>
        public void Clear()
        {
            _text.text = "";
            Paint(false);
        }

        /// <summary>
        /// 보낼 대답이 있는지에 맞춰 칠한다.
        /// ready(보낼 수 있는지)와 색들을 사용하며, 테두리와 버튼, 글의 색, 누를 수 있는지를 바꾼다.
        /// </summary>
        private void Paint(bool ready)
        {
            Color line = ready ? _ink : _dimInk;
            _button.interactable = ready;
            _box.color = line;
            _sendLine.color = line;
            _send.color = ready ? _ink : Color.black;
            _sendText.color = ready ? Color.black : _dimInk;
        }
    }
}
