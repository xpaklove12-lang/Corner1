using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 서재의 글 칸. 제목, 본문, 고를 수 있는 버튼 줄을 보인다. 버튼은 프리팹에 만들어 둔 것을 켜고 끈다.
    /// </summary>
    public class LibraryPanel : MonoBehaviour
    {
        [Header("칸")]
        [SerializeField] private GameObject _window;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private Button[] _buttons;
        [Tooltip("근거 대조 화면이 열려 있어도 칸이 열린 것으로 본다")]
        [SerializeField] private EvidenceBoard _board;

        public bool IsOpen => _window.activeSelf || _board.IsOpen;

        /// <summary>
        /// 제목, 본문, 버튼 목록으로 칸을 연다.
        /// title, body, options(버튼 글과 눌렀을 때 할 일)를 사용하며, 칸의 내용을 바꾼다.
        /// </summary>
        public void Show(string title, string body, IReadOnlyList<(string label, Action action)> options)
        {
            _window.SetActive(true);
            _title.text = title;
            _body.text = body;
            if (options.Count > _buttons.Length) Debug.LogError($"[서재] 버튼이 {options.Count - _buttons.Length}개 모자란다.", this);
            for (int i = 0; i < _buttons.Length; i++)
            {
                Button button = _buttons[i];
                bool used = i < options.Count;
                button.gameObject.SetActive(used);
                button.onClick.RemoveAllListeners();
                if (!used) continue;
                Action action = options[i].action;
                button.GetComponentInChildren<TMP_Text>().text = options[i].label;
                button.onClick.AddListener(() => action());
            }
        }

        /// <summary>
        /// 칸을 닫는다.
        /// 입력값은 없으며, 칸을 끈다.
        /// </summary>
        public void Close() => _window.SetActive(false);
    }
}
