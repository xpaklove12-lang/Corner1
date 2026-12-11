using System;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 문장 만들기의 글 창. 장소 질문, 위 안내, 상담에서 꺼낼 말 목록, 장소 마침 버튼을 다룬다.
    /// 꺼낼 말 줄을 누르면 몇 번째 줄인지 알린다. UI 오브젝트는 씬에 두고 참조만 한다.
    /// </summary>
    public class SentencePanel : MonoBehaviour
    {
        [Header("질문과 안내")]
        [Tooltip("장소 질문을 넣을 글")]
        [SerializeField] private Text _question;
        [Tooltip("판 규칙이나 마침을 알리는 안내 글")]
        [SerializeField] private Text _status;

        [Header("꺼낼 말")]
        [Tooltip("만든 문장을 하나씩 넣는 줄. 문장 수보다 많은 줄은 숨긴다")]
        [SerializeField] private Text[] _lines;
        [Tooltip("꺼낼 말 줄을 누르는 버튼. _lines와 같은 순서로 둔다")]
        [SerializeField] private Button[] _lineButtons;
        [Tooltip("아직 만들지 못한 줄에 넣는 글")]
        [SerializeField] private string _emptyLine = "……";
        [Tooltip("아직 만들지 못한 줄의 글 색")]
        [SerializeField] private Color _emptyColor = new Color(1f, 1f, 1f, 0.35f);
        [Tooltip("만든 문장의 글 색")]
        [SerializeField] private Color _madeColor = new Color(0.97f, 0.9f, 0.68f, 1f);

        [Header("버튼")]
        [Tooltip("이 장소를 마친다 버튼")]
        [SerializeField] private Button _finish;

        public event Action FinishPressed;
        public event Action<int> LinePressed;

        void Awake()
        {
            _finish.onClick.AddListener(() => FinishPressed?.Invoke());
            _finish.gameObject.SetActive(false);
            for (int i = 0; i < _lineButtons.Length; i++)
            {
                int index = i;
                _lineButtons[i].onClick.AddListener(() => LinePressed?.Invoke(index));
            }
        }

        /// <summary>
        /// 장소 질문을 넣는다.
        /// text를 사용하며, _question의 글을 바꾼다.
        /// </summary>
        public void SetQuestion(string text)
        {
            _question.text = text;
        }

        /// <summary>
        /// 안내 글을 넣는다. 빈 글이면 지운다.
        /// text를 사용하며, _status의 글을 바꾼다.
        /// </summary>
        public void SetStatus(string text)
        {
            _status.text = text;
        }

        /// <summary>
        /// 쓸 줄 수를 정하고 모든 줄을 비운다.
        /// count(문장 수)를 사용하며, 줄의 활성 상태와 글, 색을 바꾼다.
        /// </summary>
        public void ResetLines(int count)
        {
            for (int i = 0; i < _lines.Length; i++)
            {
                _lines[i].gameObject.SetActive(i < count);
                ClearLine(i);
            }
        }

        /// <summary>
        /// 줄 하나를 비운다.
        /// index를 사용하며, 그 줄의 글과 색을 바꾼다.
        /// </summary>
        public void ClearLine(int index)
        {
            if (index >= _lines.Length) return;
            _lines[index].text = _emptyLine;
            _lines[index].color = _emptyColor;
        }

        /// <summary>
        /// 줄 하나에 만든 문장을 넣는다.
        /// index와 text를 사용하며, 그 줄의 글과 색을 바꾼다.
        /// </summary>
        public void SetLine(int index, string text)
        {
            if (index >= _lines.Length) return;
            _lines[index].text = text;
            _lines[index].color = _madeColor;
        }

        /// <summary>
        /// 장소 마침 버튼을 보이거나 숨긴다.
        /// visible을 사용하며, _finish의 활성 상태를 바꾼다.
        /// </summary>
        public void SetFinishVisible(bool visible)
        {
            _finish.gameObject.SetActive(visible);
        }
    }
}
